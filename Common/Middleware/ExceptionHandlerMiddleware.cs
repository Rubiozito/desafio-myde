using desafioMyde.Common.Exceptions;

namespace desafioMyde.Common.Middleware;

public class ExceptionHandlerMiddleware(RequestDelegate next, ILogger<ExceptionHandlerMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, title) = exception switch
        {
            DuplicatedItemException => (StatusCodes.Status400BadRequest,         "Duplicated Item"),
            BusinessRuleException   => (StatusCodes.Status400BadRequest,         "Business Rule Violation"),
            NotFoundException       => (StatusCodes.Status404NotFound,           "Not Found"),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized,   "Unauthorized"),
            _                       => (StatusCodes.Status500InternalServerError, "Internal Server Error")
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
            logger.LogError(exception, "Unhandled exception: {Message}", exception.Message);
        else
            logger.LogWarning("Domain exception [{Type}]: {Message}", exception.GetType().Name, exception.Message);

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var userMessage = statusCode == StatusCodes.Status500InternalServerError
            ? "An unexpected error occurred. Please try again later."
            : exception.Message;

        await context.Response.WriteAsJsonAsync(new
        {
            title,
            status = statusCode,
            detail = userMessage
        });
    }
}

