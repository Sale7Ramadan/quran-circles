using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace QuranCircles.Api.Errors;

internal static class ApiProblemDetails
{
    public static string TraceId(HttpContext context) =>
        Activity.Current?.Id ?? context.TraceIdentifier;

    public static void Customize(ProblemDetailsContext context) =>
        Apply(context.HttpContext, context.ProblemDetails);

    public static Task WriteAsync(HttpContext context, string? safeTitle = null, string? field = null)
    {
        var problem = new ProblemDetails { Status = context.Response.StatusCode };
        Apply(context, problem);
        if (safeTitle != null)
        {
            problem.Title = safeTitle;
            if (field != null)
                problem.Extensions["errors"] = new Dictionary<string, string[]> { [field] = [safeTitle] };
        }
        return context.Response.WriteAsJsonAsync(problem, options: null,
            contentType: "application/problem+json", cancellationToken: context.RequestAborted);
    }

    private static void Apply(HttpContext context, ProblemDetails problem)
    {
        var status = problem.Status ?? context.Response.StatusCode;
        var (code, title) = status switch
        {
            400 when problem is HttpValidationProblemDetails =>
                ("VALIDATION_ERROR", "يرجى التحقق من البيانات المدخلة."),
            400 => ("BAD_REQUEST", "الطلب غير صالح."),
            401 => ("UNAUTHORIZED", "يرجى تسجيل الدخول."),
            403 => ("FORBIDDEN", "ليس لديك صلاحية لتنفيذ هذه العملية."),
            404 => ("NOT_FOUND", "المورد المطلوب غير موجود."),
            409 => ("CONFLICT", "تعارض الطلب مع الحالة الحالية للبيانات."),
            413 => ("PAYLOAD_TOO_LARGE", "حجم الطلب يتجاوز الحد المسموح."),
            415 => ("UNSUPPORTED_MEDIA_TYPE", "نوع المحتوى غير مدعوم."),
            429 => ("TOO_MANY_REQUESTS", "عدد الطلبات كبير. يرجى المحاولة لاحقاً."),
            500 => ("INTERNAL_SERVER_ERROR", "حدث خطأ غير متوقع. يرجى المحاولة مرة أخرى."),
            503 => ("SERVICE_UNAVAILABLE", "الخدمة غير متاحة مؤقتاً. يرجى المحاولة لاحقاً."),
            _ => ($"HTTP_{status}", "تعذّر تنفيذ الطلب.")
        };

        problem.Status = status;
        problem.Title = title;
        problem.Detail = null;
        problem.Instance = null;
        problem.Extensions["code"] = code;
        problem.Extensions["traceId"] = TraceId(context);

        if (problem is HttpValidationProblemDetails validation)
        {
            FormatErrors(validation.Errors);
        }
    }

    private static void FormatErrors(IDictionary<string, string[]> errors)
    {
        // A failed JSON conversion also reports the missing action argument.
        // Only the JSON path identifies the field the client needs to correct.
        var paths = errors.Keys.Where(key => key.StartsWith('$') || key.Length == 0).ToArray();
        if (paths.Length > 0)
        {
            errors.Clear();
            foreach (var path in paths)
            {
                if (path.StartsWith("$.", StringComparison.Ordinal))
                {
                    var field = JsonNamingPolicy.CamelCase.ConvertName(path[2..]);
                    errors[field] = ["تحقّق من نوع القيمة المدخلة وصيغتها."];
                }
                else
                {
                    errors["body"] = ["أرسل بيانات الطلب بصيغة JSON صالحة."];
                }
            }
            return;
        }

        // Never echo submitted values or raw model-binding messages.
        foreach (var key in errors.Keys)
        {
            errors[key] = ["قيمة الحقل غير صالحة."];
        }
    }
}
