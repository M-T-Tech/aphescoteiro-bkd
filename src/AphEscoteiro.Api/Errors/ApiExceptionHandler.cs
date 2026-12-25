using AphEscoteiro.Application.Common;
using AphEscoteiro.Infrastructure.Persistences;
using Microsoft.AspNetCore.Diagnostics;

namespace AphEscoteiro.Api.Errors;

/// <summary>Converte exceções em respostas de erro e registra as inesperadas no log.</summary>
public class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        switch (exception)
        {
            case AppException app:
                await ApiErrorWriter.WriteAsync(context, StatusFor(app.Kind), app.Code, app.Message);
                break;

            case BadHttpRequestException bad:
                await ApiErrorWriter.WriteAsync(context, bad.StatusCode);
                break;

            case var _ when DatabaseErrors.IsUnavailable(exception):
                logger.LogError(exception, "Banco de dados indisponível em {Method} {Path}", context.Request.Method, context.Request.Path);
                await ApiErrorWriter.WriteAsync(context, StatusCodes.Status503ServiceUnavailable);
                break;

            default:
                // O .NET 10 não registra exceções já tratadas por um IExceptionHandler; sem isto, o 500 sumiria do log.
                logger.LogError(exception, "Erro inesperado em {Method} {Path}", context.Request.Method, context.Request.Path);
                await ApiErrorWriter.WriteAsync(context, StatusCodes.Status500InternalServerError);
                break;
        }
        return true;
    }

    private static int StatusFor(ErrorKind kind) => kind switch
    {
        ErrorKind.Validation => StatusCodes.Status422UnprocessableEntity,
        ErrorKind.Unauthorized => StatusCodes.Status401Unauthorized,
        ErrorKind.Forbidden => StatusCodes.Status403Forbidden,
        ErrorKind.NotFound => StatusCodes.Status404NotFound,
        ErrorKind.Conflict => StatusCodes.Status409Conflict,
        ErrorKind.Unavailable => StatusCodes.Status503ServiceUnavailable,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };
}
