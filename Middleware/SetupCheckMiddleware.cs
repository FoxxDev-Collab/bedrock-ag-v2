using Compliance_Tracker.Services;

namespace Compliance_Tracker.Middleware;

public class SetupCheckMiddleware
{
    private readonly RequestDelegate _next;

    public SetupCheckMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ISetupService setupService)
    {
        // Skip if already going to setup or accessing static files
        var path = context.Request.Path.Value?.ToLower() ?? string.Empty;

        if (path.StartsWith("/setup") ||
            path.StartsWith("/api/status") ||
            path.StartsWith("/css") ||
            path.StartsWith("/js") ||
            path.StartsWith("/lib") ||
            path.StartsWith("/favicon") ||
            path.StartsWith("/_framework") ||
            path.StartsWith("/_blazor"))
        {
            await _next(context);
            return;
        }

        // Check if setup is complete using the SetupService
        var isSetupComplete = setupService.IsSetupComplete();

        if (!isSetupComplete)
        {
            context.Response.Redirect("/Setup");
            return;
        }

        await _next(context);
    }
}

public static class SetupCheckMiddlewareExtensions
{
    public static IApplicationBuilder UseSetupCheck(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<SetupCheckMiddleware>();
    }
}
