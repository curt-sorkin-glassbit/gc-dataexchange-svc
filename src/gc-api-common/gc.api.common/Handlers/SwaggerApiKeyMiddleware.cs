using gc.api.common.options;
using Microsoft.AspNetCore.Http;

namespace gc.api.common.handlers
{
    public class SwaggerApiKeyMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly SwaggerOptions _options;

        public SwaggerApiKeyMiddleware(RequestDelegate next, SwaggerOptions options)
        {
            _next = next;
            _options = options;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var path = context.Request.Path.Value ?? "";

            // Only intercept /swagger routes
            if (!path.StartsWith("/swagger", StringComparison.OrdinalIgnoreCase))
            {
                await _next(context);
                return;
            }

            // If no API key is configured, allow through (dev/unprotected mode)
            if (string.IsNullOrEmpty(_options.ApiKey))
            {
                await _next(context);
                return;
            }

            // Check header first, then query parameter
            var providedKey = context.Request.Headers["X-Swagger-Api-Key"].FirstOrDefault()
                ?? context.Request.Query["key"].FirstOrDefault();

            if (string.Equals(providedKey, _options.ApiKey, StringComparison.Ordinal))
            {
                await _next(context);
                return;
            }

            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "text/plain";
            await context.Response.WriteAsync("Unauthorized — valid API key required to access Swagger");
        }
    }
}
