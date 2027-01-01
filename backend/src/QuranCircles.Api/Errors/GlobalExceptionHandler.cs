using Microsoft.AspNetCore.Diagnostics;
using QuranCircles.BS.Features.Library;
using QuranCircles.BS.Features.Files;
using QuranCircles.BS.Features.Accounts;
using QuranCircles.BS.Features.CircleLevels;
using QuranCircles.BS.Features.Circles;
using QuranCircles.BS.Features.Education;
using QuranCircles.BS.Features.EducationLevels;
using QuranCircles.BS.Features.Enrollments;
using QuranCircles.BS.Features.Guardians;
using QuranCircles.BS.Features.Notifications;
using QuranCircles.BS.Features.Mosques;
using QuranCircles.BS.Features.Students;
using QuranCircles.BS.Features.Teachers;

namespace QuranCircles.Api.Errors;

internal sealed class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is ImageException image)
        {
            httpContext.Response.StatusCode = image.Error switch
            {
                ImageError.TooLarge => 413,
                ImageError.Unsupported => 415,
                ImageError.ScanUnavailable => 503,
                ImageError.Missing => 404,
                ImageError.Conflict => 409,
                _ => 400
            };
            await ApiProblemDetails.WriteAsync(httpContext, image.Error switch
            {
                ImageError.ScanUnavailable => "تعذّر فحص الملف مؤقتاً.",
                ImageError.Invalid => "الصورة تالفة أو متحركة أو خارج الحدود المسموحة.",
                _ => null
            });
            return true;
        }

        if (exception is EducationException educationFailure)
        {
            httpContext.Response.StatusCode = educationFailure.Error switch
            {
                EducationError.Missing => 404,
                EducationError.Conflict => 409,
                _ => 400
            };
            await ApiProblemDetails.WriteAsync(httpContext, educationFailure.SafeTitle);
            return true;
        }

        if (exception is EnrollmentException enrollmentFailure)
        {
            httpContext.Response.StatusCode = enrollmentFailure.Error switch
            {
                EnrollmentError.Missing => 404,
                EnrollmentError.Conflict => 409,
                _ => 400
            };
            await ApiProblemDetails.WriteAsync(httpContext, enrollmentFailure.SafeTitle);
            return true;
        }

        if (exception is CircleException circleFailure)
        {
            httpContext.Response.StatusCode = circleFailure.Error switch
            {
                CircleError.Missing => 404,
                CircleError.Conflict => 409,
                _ => 400
            };
            await ApiProblemDetails.WriteAsync(httpContext, circleFailure.SafeTitle);
            return true;
        }

        if (exception is LibraryException library)
        {
            httpContext.Response.StatusCode = library.Error switch
            {
                LibraryError.NotFound => 404,
                LibraryError.Conflict => 409,
                _ => 400
            };
            await ApiProblemDetails.WriteAsync(httpContext, library.Message);
            return true;
        }

        if (exception is CircleLevelException circleLevelFailure)
        {
            httpContext.Response.StatusCode = circleLevelFailure.Error switch
            {
                CircleLevelError.NotFound => 404,
                CircleLevelError.Conflict => 409,
                _ => 400
            };
            await ApiProblemDetails.WriteAsync(httpContext, circleLevelFailure.SafeTitle);
            return true;
        }

        if (exception is NotificationInboxException inboxFailure)
        {
            httpContext.Response.StatusCode = inboxFailure.Error == NotificationInboxError.Missing ? 404 : 400;
            await ApiProblemDetails.WriteAsync(httpContext, inboxFailure.SafeTitle);
            return true;
        }

        if (exception is DeviceRegistrationException deviceFailure)
        {
            httpContext.Response.StatusCode = deviceFailure.Error == DeviceRegistrationError.Conflict ? 409 : 400;
            await ApiProblemDetails.WriteAsync(httpContext, deviceFailure.SafeTitle);
            return true;
        }

        if (exception is GuardianException guardianFailure)
        {
            httpContext.Response.StatusCode = guardianFailure.Error switch
            {
                GuardianError.Missing => 404,
                GuardianError.Conflict => 409,
                _ => 400
            };
            await ApiProblemDetails.WriteAsync(httpContext, guardianFailure.SafeTitle);
            return true;
        }

        if (exception is StudentException studentFailure)
        {
            httpContext.Response.StatusCode = studentFailure.Error switch
            {
                StudentError.Missing => 404,
                StudentError.Conflict => 409,
                _ => 400
            };
            await ApiProblemDetails.WriteAsync(httpContext, studentFailure.SafeTitle);
            return true;
        }

        if (exception is TeacherException teacherFailure)
        {
            httpContext.Response.StatusCode = teacherFailure.Error switch
            {
                TeacherError.Missing => 404,
                TeacherError.Conflict => 409,
                _ => 400
            };
            await ApiProblemDetails.WriteAsync(httpContext, teacherFailure.SafeTitle);
            return true;
        }

        if (exception is EducationLevelException levelFailure)
        {
            httpContext.Response.StatusCode = levelFailure.Error switch
            {
                EducationLevelError.NotFound => 404,
                EducationLevelError.Conflict => 409,
                _ => 400
            };
            await ApiProblemDetails.WriteAsync(httpContext, levelFailure.SafeTitle);
            return true;
        }

        if (exception is MosqueException mosqueFailure)
        {
            httpContext.Response.StatusCode = mosqueFailure.Error switch
            {
                MosqueError.NotFound => 404,
                MosqueError.Conflict => 409,
                _ => 400
            };
            await ApiProblemDetails.WriteAsync(httpContext, mosqueFailure.SafeTitle);
            return true;
        }

        if (exception is AccountException failure)
        {
            httpContext.Response.StatusCode = failure.Error switch
            {
                AccountError.Unauthorized => 401,
                AccountError.Forbidden => 403,
                AccountError.Missing => 404,
                AccountError.Conflict => 409,
                AccountError.PasswordRejected => 400,
                AccountError.InvalidInput => 400,
                AccountError.PasswordCheckUnavailable => 503,
                _ => 500
            };
            if (failure.Error == AccountError.Unauthorized)
                httpContext.Response.Headers.WWWAuthenticate = "Bearer";
            await ApiProblemDetails.WriteAsync(httpContext, failure.SafeTitle, failure.Field);
            return true;
        }

        if (exception is BadHttpRequestException badRequest)
        {
            httpContext.Response.StatusCode = badRequest.StatusCode;
        }
        else
        {
            httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
            // Exception messages can contain request values or database details.
            logger.LogError("Unhandled {ExceptionType}. TraceId: {TraceId}",
                exception.GetType().Name, ApiProblemDetails.TraceId(httpContext));
        }

        await ApiProblemDetails.WriteAsync(httpContext);
        return true;
    }
}
