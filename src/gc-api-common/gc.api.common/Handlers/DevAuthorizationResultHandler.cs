using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace gc.api.common.handlers;

/// <summary>
/// Authorization result handler that returns descriptive error messages when
/// authorization fails, instead of the default empty 401/403 response.
///
/// Verbose diagnostics are enabled when EITHER condition is met:
///   1. The app is running in the Development environment (always-on), OR
///   2. The request includes an X-Debug-Auth header whose value matches
///      the AuthDiagnostics:Secret configuration value (for non-Development environments).
///
/// When neither condition is met, the handler delegates to the default ASP.NET Core
/// behavior (empty 401/403 responses).
/// </summary>
public class DevAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();
    private readonly bool _isDevelopment;
    private readonly string? _debugSecret;

    public DevAuthorizationResultHandler(
        IConfiguration configuration,
        Microsoft.Extensions.Hosting.IHostEnvironment environment)
    {
        _isDevelopment = environment.EnvironmentName == "Development";
        _debugSecret = configuration["AuthDiagnostics:Secret"];
    }

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Succeeded)
        {
            await _default.HandleAsync(next, context, policy, authorizeResult);
            return;
        }

        // Determine whether to show verbose diagnostics
        if (!ShouldShowDiagnostics(context))
        {
            await _default.HandleAsync(next, context, policy, authorizeResult);
            return;
        }

        // Not authenticated at all
        if (!context.User.Identity?.IsAuthenticated ?? true)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new
            {
                error = "Unauthorized",
                message = "No valid authentication token was provided."
            });
            return;
        }

        // Extract policy name from endpoint metadata
        var policyName = context.GetEndpoint()?.Metadata
            .GetOrderedMetadata<AuthorizeAttribute>()
            .Select(a => a.Policy)
            .FirstOrDefault(p => !string.IsNullOrEmpty(p));

        // Authenticated but missing required claims/scopes
        var requiredClaims = policy.Requirements
            .OfType<ClaimsAuthorizationRequirement>()
            .Select(r => new
            {
                claimType = r.ClaimType,
                allowedValues = r.AllowedValues?.ToList() ?? []
            })
            .ToList();

        var userScopes = context.User.Claims
            .Where(c => c.Type == "scope")
            .Select(c => c.Value)
            .ToList();

        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.Response.WriteAsJsonAsync(new
        {
            error = "Forbidden",
            message = $"Token is valid but does not satisfy the required policy{(policyName != null ? $" '{policyName}'" : "")}.",
            policyName,
            requiredClaims,
            tokenScopes = userScopes
        });
    }

    private bool ShouldShowDiagnostics(HttpContext context)
    {
        if (_isDevelopment)
            return true;

        if (string.IsNullOrEmpty(_debugSecret))
            return false;

        var headerValue = context.Request.Headers["X-Debug-Auth"].FirstOrDefault();
        return !string.IsNullOrEmpty(headerValue) && headerValue == _debugSecret;
    }
}
