namespace FinTrack.Api.Common;

/// <summary>Convierte excepciones en respuestas JSON uniformes { status, message }.</summary>
public partial class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ErrorHandlingMiddleware> _logger;

    public ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ApiException ex) when (!context.Response.HasStarted)
        {
            await new ApiError(ex.StatusCode, ex.Message).WriteAsync(context.Response);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // El cliente cerro la conexion: no es un error del servidor
        }
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            LogUnhandled(_logger, ex, context.Request.Method, context.Request.Path);
            await new ApiError(StatusCodes.Status500InternalServerError, "Error interno del servidor").WriteAsync(context.Response);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Error no controlado en {Method} {Path}")]
    private static partial void LogUnhandled(ILogger logger, Exception ex, string method, PathString path);
}
