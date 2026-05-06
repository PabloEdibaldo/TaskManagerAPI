using System.Net;
using System.Text.Json;
using TaskManagerAPI.Helpers;

namespace TaskManagerAPI.Middlewares;

/// <summary>
/// Middleware de manejo global de excepciones.
/// Intercepta cualquier excepción no controlada y devuelve
/// una respuesta JSON estandarizada con el código HTTP adecuado.
/// </summary>
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next   = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Excepción no controlada: {Mensaje}", ex.Message);
            await ManejarExcepcionAsync(context, ex);
        }
    }

    private static async Task ManejarExcepcionAsync(HttpContext context, Exception ex)
    {
        context.Response.ContentType = "application/json";

        var (statusCode, mensaje) = ex switch
        {
            UnauthorizedAccessException => (HttpStatusCode.Unauthorized,   "No autorizado."),
            KeyNotFoundException        => (HttpStatusCode.NotFound,       "Recurso no encontrado."),
            ArgumentException           => (HttpStatusCode.BadRequest,     ex.Message),
            InvalidOperationException   => (HttpStatusCode.Conflict,       ex.Message),
            _                           => (HttpStatusCode.InternalServerError, "Error interno del servidor.")
        };

        context.Response.StatusCode = (int)statusCode;

        var respuesta = ApiResponse<object>.Fail(mensaje);
        var json = JsonSerializer.Serialize(respuesta, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        await context.Response.WriteAsync(json);
    }
}
