using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using gc.models.canon.results;

namespace gc.api.common.handlers;

public static class ExceptionHandlerExtensions
{
    /// <summary>
    /// Registers a global exception handler that:
    ///   1. Captures the W3C TraceId (operation_Id in Application Insights) as the user-reportable error ID
    ///   2. Logs the exception via ILogger (→ Application Insights customDimensions["TraceId"])
    ///   3. Returns 500 with a ServiceDataResult where Data = traceId
    ///
    /// User flow:
    ///   - User receives 500 with a traceId in the response body
    ///   - User reports the traceId
    ///   - Operator queries: GET /api/telemetry/operation/{traceId}
    /// </summary>
    public static void UseGlassExceptionHandler(this WebApplication app)
    {
        app.UseExceptionHandler(errorApp =>
        {
            errorApp.Run(async context =>
            {
                var traceId = Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N");
                var path = context.Request.Path.Value ?? "";

                var loggerFactory = context.RequestServices.GetService(typeof(ILoggerFactory)) as ILoggerFactory;
                var logger = loggerFactory?.CreateLogger("GlassExceptionHandler");

                var feature = context.Features.Get<IExceptionHandlerFeature>();
                if (feature != null)
                {
                    logger?.LogError(feature.Error,
                        "Unhandled exception {TraceId} at {Path}", traceId, path);
                }

                context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;
                context.Response.ContentType = "application/json";

                var isDevelopment = app.Environment.IsDevelopment();
                var messages = isDevelopment && feature != null
                    ? new List<string> { feature.Error.Message, feature.Error.StackTrace ?? "" }
                    : new List<string> { "Internal Server Error." };

                var result = ServiceDataResult<string>.Create(
                    "Exception", DateTime.UtcNow.ToString("o"), "500", messages, traceId);

                await context.Response.WriteAsync(
                    JsonSerializer.Serialize(result, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                    }));
            });
        });
    }
}
