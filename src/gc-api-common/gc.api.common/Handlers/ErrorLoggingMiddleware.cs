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
        // 1. Check if the endpoint has the DisableBodyLogging attribute.
        //    The endpoint is already resolved here: WebApplication runs UseRouting at the
        //    start of the pipeline, and this middleware is registered after it. MVC copies
        //    action AND controller attributes into endpoint metadata, so the attribute
        //    works on either.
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

    internal const string RedactedValue = "***REDACTED***";

    // Stems matched as a SUBSTRING of the key, case-insensitively, after stripping
    // '_', '-', '.' and spaces — so newPassword, client_secret, accessToken, x-api-key
    // and credit_card are all caught without having to list every spelling (TBD #54:
    // the old exact-match list missed "secret", which is the field /api/auth/login uses).
    private static readonly string[] SensitiveKeyStems =
    {
        "password",
        "passwd",
        "pwd",
        "passphrase",
        "secret",
        "token",
        "apikey",
        "authorization",
        "privatekey",
        "creditcard",
        "cvv"
    };

    // "ssn" matches a whole WORD of the key only (camelCase / snake_case split), because
    // as a substring it hits ordinary names: businessName, className. ssn, user_ssn and
    // customerSSN still match.
    private static readonly HashSet<string> SensitiveKeyWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "ssn"
    };

    internal static bool IsSensitiveKey(string key)
    {
        if (string.IsNullOrEmpty(key)) return false;

        var normalized = new System.Text.StringBuilder(key.Length);
        foreach (var c in key)
        {
            if (c is '_' or '-' or '.' or ' ') continue;
            normalized.Append(char.ToLowerInvariant(c));
        }
        var flat = normalized.ToString();

        foreach (var stem in SensitiveKeyStems)
        {
            if (flat.Contains(stem, StringComparison.Ordinal)) return true;
        }

        foreach (var word in SplitKeyWords(key))
        {
            if (SensitiveKeyWords.Contains(word)) return true;
        }

        return false;
    }

    // Splits "newPwd" -> new, Pwd; "user_ssn" -> user, ssn; "customerSSN" -> customer, SSN.
    private static IEnumerable<string> SplitKeyWords(string key)
    {
        var start = 0;
        for (var i = 1; i <= key.Length; i++)
        {
            var atEnd = i == key.Length;
            var boundary = atEnd
                || key[i] is '_' or '-' or '.' or ' '
                || (char.IsUpper(key[i]) && !char.IsUpper(key[i - 1]));

            if (!boundary) continue;

            var word = key.Substring(start, i - start).Trim('_', '-', '.', ' ');
            if (word.Length > 0) yield return word;
            start = i;
        }
    }

    internal string RedactSensitiveFields(string rawBody)
    {
        if (string.IsNullOrWhiteSpace(rawBody)) return rawBody;

        JsonNode? jsonNode;
        try
        {
            // Attempt to parse the body as a mutable JSON Node
            jsonNode = JsonNode.Parse(rawBody);
        }
        catch (Exception)
        {
            // Not JSON (form-urlencoded, plain text, malformed). There are no keys to redact
            // by, so the content is NEVER logged — only its size (TBD #54).
            return OmittedBody("non-JSON", rawBody);
        }

        // A bare JSON value at the root carries no key to judge it by — validatepassword
        // and validateservicecredential post the secret itself as a JSON string.
        if (jsonNode is null) return rawBody;
        if (jsonNode is JsonValue) return OmittedBody("JSON scalar", rawBody);

        // Recursively search and redact
        RedactNode(jsonNode);
        return jsonNode.ToJsonString();
    }

    private static string OmittedBody(string kind, string rawBody)
        => $"[{kind} body omitted, {System.Text.Encoding.UTF8.GetByteCount(rawBody)} bytes]";

    private void RedactNode(JsonNode node)
    {
        if (node is JsonObject jsonObj)
        {
            // We have to collect keys to update first to avoid modifying the collection while iterating
            var keysToRedact = new List<string>();

            foreach (var kvp in jsonObj)
            {
                if (IsSensitiveKey(kvp.Key))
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
                jsonObj[key] = RedactedValue;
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
