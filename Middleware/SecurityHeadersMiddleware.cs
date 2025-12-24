namespace Compliance_Tracker.Middleware;

public class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;
    private readonly bool _isAzureAppService;

    public SecurityHeadersMiddleware(RequestDelegate next, IWebHostEnvironment env)
    {
        _next = next;
        // Detect Azure App Service
        _isAzureAppService = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WEBSITE_INSTANCE_ID"));
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // X-Content-Type-Options: Prevent MIME type sniffing
        context.Response.Headers.Append("X-Content-Type-Options", "nosniff");

        // X-Frame-Options: Prevent clickjacking (allow same-origin for document preview)
        context.Response.Headers.Append("X-Frame-Options", "SAMEORIGIN");

        // X-XSS-Protection: Enable browser XSS protection
        context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");

        // Referrer-Policy: Control referrer information
        context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");

        // Content-Security-Policy: Restrict resource loading
        // Updated for Azure App Service compatibility
        var cspBuilder = new System.Text.StringBuilder();
        cspBuilder.Append("default-src 'self'; ");
        cspBuilder.Append("script-src 'self' 'unsafe-inline' 'unsafe-eval'; "); // SignalR requires unsafe-eval
        cspBuilder.Append("style-src 'self' 'unsafe-inline'; ");
        cspBuilder.Append("img-src 'self' data: https:; ");
        cspBuilder.Append("font-src 'self' data:; ");
        cspBuilder.Append("connect-src 'self' wss: https:; "); // Allow WebSocket for SignalR
        cspBuilder.Append("frame-ancestors 'self'; ");
        
        // Add upgrade-insecure-requests for Azure HTTPS
        if (_isAzureAppService)
        {
            cspBuilder.Append("upgrade-insecure-requests;");
        }
        
        context.Response.Headers.Append("Content-Security-Policy", cspBuilder.ToString());

        // Permissions-Policy: Control browser features
        context.Response.Headers.Append("Permissions-Policy",
            "geolocation=(), " +
            "microphone=(), " +
            "camera=()");
        
        // Strict-Transport-Security: Force HTTPS (only if running on HTTPS)
        if (context.Request.IsHttps || _isAzureAppService)
        {
            context.Response.Headers.Append("Strict-Transport-Security", 
                "max-age=31536000; includeSubDomains; preload");
        }

        await _next(context);
    }
}

public static class SecurityHeadersMiddlewareExtensions
{
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<SecurityHeadersMiddleware>();
    }
}
