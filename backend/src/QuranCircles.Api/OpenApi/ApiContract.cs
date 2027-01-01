using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.OpenApi;
using QuranCircles.Api.Authentication;
using QuranCircles.Api.Features.Files;

namespace QuranCircles.Api.OpenApi;

// Development documentation only. Runtime authorization is enforced independently.
internal static class ApiContract
{
    internal static void Configure(OpenApiOptions options)
    {
        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info.Title = "Quran Circles API";
            document.Info.Version = "v1";
            document.Info.Description = "HTTPS only. Dates for attendance use Asia/Damascus. " +
                "For updates send the version returned by the server. On conflict reload before retrying.";
            document.AddComponent("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT"
            });
            document.AddComponent("ApiProblem", new OpenApiSchema
            {
                Type = JsonSchemaType.Object,
                Required = new HashSet<string> { "status", "title", "code", "traceId" },
                Properties = new Dictionary<string, IOpenApiSchema>
                {
                    ["status"] = new OpenApiSchema { Type = JsonSchemaType.Integer },
                    ["title"] = Text(),
                    ["code"] = Text(),
                    ["traceId"] = Text(),
                    ["errors"] = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        AdditionalProperties = new OpenApiSchema { Type = JsonSchemaType.Array, Items = Text() }
                    }
                }
            });
            return Task.CompletedTask;
        });
        options.AddOperationTransformer(Describe);
    }

    private static OpenApiSchema Text() => new() { Type = JsonSchemaType.String };

    private static Task Describe(OpenApiOperation operation, OpenApiOperationTransformerContext context,
        CancellationToken cancellationToken)
    {
        if (context.Description.ActionDescriptor is not ControllerActionDescriptor action)
            return Task.CompletedTask;

        var metadata = action.EndpointMetadata;
        var anonymous = metadata.OfType<IAllowAnonymous>().Any();
        operation.OperationId = $"{action.ControllerName}_{action.ActionName}";
        if (!anonymous)
        {
            operation.Security = [new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
            }];
            // Multiple Authorize attributes must all pass.
            var groups = metadata.OfType<IAuthorizeData>().Where(x => !string.IsNullOrWhiteSpace(x.Roles))
                .Select(x => x.Roles!.Split(',', StringSplitOptions.TrimEntries)).ToArray();
            operation.Description = groups.Length == 0 ? "Authenticated account." :
                "Roles: " + string.Join(", ", groups[0].Where(role => groups.All(g => g.Contains(role)))) +
                ". Resource scope and business rules still apply.";
        }

        DescribeRequest(operation, action);
        var upload = operation.RequestBody?.Content?.ContainsKey("multipart/form-data") == true;
        var write = context.Description.HttpMethod != "GET";
        operation.Responses ??= new();
        // MVC infers text/plain for complex DTOs and a JSON body for empty range errors.
        foreach (var (status, response) in operation.Responses)
        {
            if (status == "416") response.Content?.Clear();
            else if (response.Content?.ContainsKey("application/json") == true)
                response.Content.Remove("text/plain");
        }

        void Problem(string status, string description)
        {
            operation.Responses.TryAdd(status, new OpenApiResponse
            {
                Description = description,
                Content = new Dictionary<string, IOpenApiMediaType>
                {
                    ["application/problem+json"] = new OpenApiMediaType()
                    {
                        Schema = new OpenApiSchemaReference("ApiProblem", context.Document)
                    }
                }
            });
        }

        if (operation.RequestBody != null || operation.Parameters?.Count > 0)
            Problem("400", "Invalid request or field validation failure.");
        if (!anonymous || action.ActionName is "Login" or "Refresh")
            Problem("401", "Invalid credentials or expired session.");
        if (!anonymous || action.ControllerName == "Auth")
            Problem("403", "Role or client not permitted.");
        if (operation.Parameters?.Any(p => p.In == ParameterLocation.Path) == true || !anonymous)
            Problem("404", "Resource missing or outside the current scope.");
        if (write && !anonymous) Problem("409", "Conflict with the current state or record version.");
        if (operation.OperationId == "Reports_Export") Problem("409", "Narrow the export to at most 2000 rows.");
        if (upload) Problem("413", "Upload exceeds the size limit.");
        if (operation.RequestBody != null) Problem("415", "Unsupported content type.");
        if (!anonymous || metadata.OfType<EnableRateLimitingAttribute>().Any())
            Problem("429", "Too many requests. Observe Retry-After.");
        Problem("500", "Unexpected server error.");
        if (upload || operation.OperationId is "Users_Reset" or "Auth_ChangePassword" or "Teachers_Create" or
            "Students_Create" or "Guardians_Create" or "MosqueAdmins_Create")
            Problem("503", "A required verification service is temporarily unavailable.");
        return Task.CompletedTask;
    }

    private static void DescribeRequest(OpenApiOperation operation, ControllerActionDescriptor action)
    {
        if (action.EndpointMetadata.OfType<CookieOperationAttribute>().Any())
        {
            Header(operation, "X-Client", "Android for the native app. Omit for web.");
            Header(operation, "X-CSRF-Token", "Web only. Obtain from GET /api/v1/auth/csrf-token.");
            operation.Description = (operation.Description + " Android: omit cookies and browser headers. " +
                "Web uses a secure cookie and CSRF.").Trim();
            if (action.ActionName is "Login" or "Refresh")
                operation.Description += " Android receives refreshToken in JSON. Send it in the renewal body.";
        }
        if (operation.OperationId == "CircleAttendance_Save")
            operation.Description += " Date: yyyy-MM-dd in Damascus. Send only changed students. " +
                "Status 1 present, 2 absent, 3 excused. Omit version for new records and include it for existing ones. " +
                "Omitted notes stay unchanged. Null clears notes. Reload after 204 or 409.";
        if (operation.OperationId == "Reports_Read")
            operation.Description += " For Student and Guardian use reportType=students with an authorized studentId.";
        if (operation.OperationId == "AdminLibrary_Upload")
            operation.Description += " Reuse X-Upload-Id for a retry of the same file in the same section. " +
                "A new attachment returns 201, a replay returns 200.";
        if (action.ActionName == "FileById")
            Header(operation, "Range", "Optional byte range for MP3 audio, e.g. bytes=1024-.");

        // The multipart reader consumes the stream directly, outside MVC model binding.
        if (operation.OperationId == "AdminLibrary_Upload" ||
            action.MethodInfo.GetParameters().Any(p => p.ParameterType == typeof(ImageUploadRequest)))
        {
            operation.RequestBody = new OpenApiRequestBody
            {
                Required = true,
                Content = new Dictionary<string, IOpenApiMediaType>
                {
                    ["multipart/form-data"] = new OpenApiMediaType()
                    {
                        Schema = new OpenApiSchema
                        {
                            Type = JsonSchemaType.Object,
                            Required = new HashSet<string> { "file" },
                            Properties = new Dictionary<string, IOpenApiSchema>
                            {
                                ["file"] = new OpenApiSchema { Type = JsonSchemaType.String, Format = "binary" }
                            }
                        }
                    }
                }
            };
        }
        foreach (var parameter in operation.Parameters?.OfType<OpenApiParameter>() ?? [])
        {
            if (parameter.In == ParameterLocation.Query && parameter.Name != null)
                parameter.Name = JsonNamingPolicy.CamelCase.ConvertName(parameter.Name);
            if (parameter.Name == "reportType")
                parameter.Description = "overview, circles, teachers, students, attendance, recitations, revisions or examinations; subject to role and scope.";
            if (parameter.Name is "X-Record-Version" or "X-Upload-Id") parameter.Required = true;
            if (operation.OperationId == "Reports_Export" && parameter.Name == "format")
            {
                parameter.Required = true;
                parameter.Description = "pdf or xlsx";
            }
        }

        // The shared attendance query is broader than the filters each read actually uses.
        if (operation.Parameters != null && action.ControllerName.EndsWith("Attendance", StringComparison.Ordinal))
        {
            bool summary = action.ActionName == "Summary";
            operation.Parameters = operation.Parameters.Where(p =>
                !(summary && p.Name is "page" or "pageSize") &&
                !(action.ControllerName == "CircleAttendance" && p.Name is "status")).ToList();
        }
    }

    private static void Header(OpenApiOperation operation, string name, string description)
    {
        operation.Parameters ??= [];
        operation.Parameters.Add(new OpenApiParameter
        {
            In = ParameterLocation.Header, Name = name, Description = description, Schema = Text()
        });
    }
}
