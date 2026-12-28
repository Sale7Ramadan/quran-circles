using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using QuranCircles.Api.Features.Files;
using QuranCircles.Data.FileStorage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using QuranCircles.Api.Authentication;
using QuranCircles.Api.Bootstrap;
using QuranCircles.Api.Errors;
using QuranCircles.Api.Features.Notifications;
using QuranCircles.BS;
using QuranCircles.BS.Features.Auth;
using QuranCircles.BS.Features.Notifications;
using QuranCircles.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseDefaultServiceProvider(options =>
{
    options.ValidateOnBuild = true;
    options.ValidateScopes = true;
});

builder.Logging.ClearProviders().AddJsonConsole();

builder.Services.AddControllers(options =>
    options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider()));
builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = ApiProblemDetails.Customize);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddDataProtection();
builder.Services.AddDataServices(builder.Configuration);
builder.Services.AddBusinessServices();
builder.Services.AddScoped<CurrentUser>();
builder.Services.AddScoped<ICurrentUser>(sp => sp.GetRequiredService<CurrentUser>());
builder.Services.AddAccountAuthentication();
builder.Services.AddAccountLimits();
builder.AddImages();
builder.Services.Configure<NotificationDispatchOptions>(builder.Configuration.GetSection("Notifications"));
builder.Services.AddSingleton<IFcmSender, FirebaseFcmSender>();
builder.Services.AddHostedService<NotificationWorker>();

if (builder.Environment.IsDevelopment())
{
    builder.Services.AddOpenApi("v1", options =>
    {
        options.AddDocumentTransformer((document, _, _) =>
        {
            document.Info.Title = "Quran Circles API";
            document.Info.Version = "v1";
            document.AddComponent("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT"
            });
            return Task.CompletedTask;
        });
        options.AddOperationTransformer((operation, context, _) =>
        {
            if (!context.Description.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
            {
                operation.Security = [new OpenApiSecurityRequirement
                {
                    [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
                }];
            }
            return Task.CompletedTask;
        });
    });
}

var app = builder.Build();

if (args is [DevelopmentAdmin.Command])
{
    Environment.ExitCode = await DevelopmentAdmin.RunAsync(app);
    return;
}

app.UseExceptionHandler();
app.UseStatusCodePages(context => ApiProblemDetails.WriteAsync(context.HttpContext));
if (!app.Environment.IsDevelopment()) app.UseHsts();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.UseSwaggerUI(options =>
    {
        options.DocumentTitle = "Quran Circles API";
        options.SwaggerEndpoint("/openapi/v1.json", "Quran Circles API v1");
        options.UseRequestInterceptor("""
            function(request) {
                const url = new URL(request.url, location.href);
                if (url.origin === location.origin && url.pathname.startsWith('/api/v1/auth/')
                    && ['POST', 'DELETE'].includes(request.method.toUpperCase())) {
                    return fetch('/api/v1/auth/csrf-token', { cache: 'no-store' })
                        .then(response => {
                            if (!response.ok) throw new Error('Unable to obtain CSRF token');
                            return response.json();
                        })
                        .then(data => {
                            request.headers['X-CSRF-Token'] = data.token;
                            return request;
                        });
                }
                return request;
            }
            """);
    });
}

app.Services.GetRequiredService<LocalFileStorage>().ClearInterruptedUploads();
_ = app.Services.GetRequiredService<AccessTokens>();
app.UseRouting();
app.Use(async (context, next) =>
{
    if (context.GetEndpoint() is null)
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }
    await next();
});
app.UseMiddleware<ClientProtection>();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.MapControllers();
app.Run();
