using Microsoft.AspNetCore.Diagnostics;
using ShiftPlanner.Api.Services;

namespace ShiftPlanner.Api.Errors;

public sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetails,
    IHostEnvironment env,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            NotFoundException => (StatusCodes.Status404NotFound, "Ресурс не знайдено"),
            ConflictException => (StatusCodes.Status409Conflict, "Конфлікт із поточним станом ресурсу"),
            BusinessRuleException => (StatusCodes.Status422UnprocessableEntity, "Порушено бізнес-правило"),
            ForbiddenAccessException => (StatusCodes.Status403Forbidden, "Доступ заборонено"),
            OperationCanceledException => (StatusCodes.Status499ClientClosedRequest, "Запит скасовано"),
            _ => (StatusCodes.Status500InternalServerError, "Внутрішня помилка сервера")
        };

        if (status >= 500)
        {
            logger.LogError(exception, "Необроблений виняток");
        }

        var isDomain = status is >= 400 and < 500;
        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new()
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails =
            {
                Status = status,
                Title = title,
                Detail = isDomain || env.IsDevelopment() ? exception.Message : null
            }
        });
    }
}
