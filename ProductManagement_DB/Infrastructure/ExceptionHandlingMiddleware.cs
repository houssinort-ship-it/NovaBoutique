using System.Diagnostics;

namespace ProductManagement_DB.Infrastructure;

/// <summary>
/// Middleware global de gestion des exceptions :
/// journalise l'erreur avec un identifiant de corrélation et renvoie une page 500 soignée.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate next;
    private readonly ILogger<ExceptionHandlingMiddleware> logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        this.next = next;
        this.logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex) when (!context.Response.HasStarted)
        {
            var traceId = Activity.Current?.Id ?? context.TraceIdentifier;
            logger.LogError(ex, "Erreur non gérée ({Method} {Path}) — trace {TraceId}",
                context.Request.Method, context.Request.Path, traceId);

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;

            if (context.Request.IsApiRequest())
            {
                context.Response.ContentType = "application/problem+json";
                await context.Response.WriteAsJsonAsync(new
                {
                    type = "https://httpstatuses.io/500",
                    title = "Une erreur interne est survenue.",
                    status = 500,
                    traceId
                });
                return;
            }

            context.Response.Redirect($"/Home/StatusCode?code=500&traceId={Uri.EscapeDataString(traceId)}");
        }
    }
}

public static class HttpRequestExtensions
{
    public static bool IsApiRequest(this HttpRequest request) =>
        request.Path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
        || request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);
}
