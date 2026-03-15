using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;

public class ErrorLoggingMiddleware
{
    private readonly RequestDelegate _next;

    public ErrorLoggingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // 1. Check if the endpoint has the DisableBodyLogging attribute
        var endpoint = context.GetEndpoint();
        var shouldSkipLogging = endpoint?.Metadata.GetMetadata<DisableBodyLoggingAttribute>() != null;

        // 2. Only buffer if we intend to log
        if (!shouldSkipLogging)
        {
            context.Request.EnableBuffering();
        }

        try
        {
            await _next(context);

            if (!shouldSkipLogging && context.Response.StatusCode >= 400)
            {
                await AttachRequestBodyToTelemetryAsync(context);
            }
        }
        catch (Exception ex)
        {
            if (!shouldSkipLogging)
            {
                await AttachRequestBodyToTelemetryAsync(context);
                System.Diagnostics.Activity.Current?.AddTag("ExceptionMessage", ex.Message);
            }
            throw;
        }
    }

    private async Task AttachRequestBodyToTelemetryAsync(HttpContext context)
    {
        if (System.Diagnostics.Activity.Current == null) return;

        context.Request.Body.Position = 0;

        using var reader = new StreamReader(
            context.Request.Body,
            encoding: System.Text.Encoding.UTF8,
            detectEncodingFromByteOrderMarks: false,
            leaveOpen: true);

        var rawBody = await reader.ReadToEndAsync();
        context.Request.Body.Position = 0;

        if (!string.IsNullOrWhiteSpace(rawBody))
        {
            // 1. Redact sensitive fields first
            var safeBody = RedactSensitiveFields(rawBody);

            // 2. Truncate AFTER redaction (so we don't accidentally chop off the closing brackets of the JSON)
            var truncatedBody = safeBody.Length > 8192 ? safeBody.Substring(0, 8192) : safeBody;

            System.Diagnostics.Activity.Current.AddTag("RequestBody", truncatedBody);
        }
    }

    private static readonly HashSet<string> SensitiveKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "pwd",
        "password",
        "passwordConfirm",
        "token",
        "refreshToken",
        "creditCard",
        "cvv",
        "ssn"
    };

    internal string RedactSensitiveFields(string rawBody)
    {
        if (string.IsNullOrWhiteSpace(rawBody)) return rawBody;

        try
        {
            // Attempt to parse the body as a mutable JSON Node
            var jsonNode = JsonNode.Parse(rawBody);

            if (jsonNode != null)
            {
                // Recursively search and redact
                RedactNode(jsonNode);
                return jsonNode.ToJsonString();
            }
        }
        catch
        {
            // If it throws, it means the body isn't valid JSON (e.g., malformed, or plain text).
            // In a strict environment, you might want to return a fixed string like "[Non-JSON Body Redacted]"
            // to be absolutely safe, but returning the raw string is standard.
        }

        return rawBody;
    }

    private void RedactNode(JsonNode node)
    {
        if (node is JsonObject jsonObj)
        {
            // We have to collect keys to update first to avoid modifying the collection while iterating
            var keysToRedact = new List<string>();

            foreach (var kvp in jsonObj)
            {
                if (SensitiveKeys.Contains(kvp.Key))
                {
                    keysToRedact.Add(kvp.Key);
                }
                else if (kvp.Value != null)
                {
                    // If it's a nested object or array, recurse into it
                    RedactNode(kvp.Value);
                }
            }

            // Apply redactions
            foreach (var key in keysToRedact)
            {
                jsonObj[key] = "***REDACTED***";
            }
        }
        else if (node is JsonArray jsonArray)
        {
            foreach (var item in jsonArray)
            {
                if (item != null) RedactNode(item);
            }
        }
    }
}
