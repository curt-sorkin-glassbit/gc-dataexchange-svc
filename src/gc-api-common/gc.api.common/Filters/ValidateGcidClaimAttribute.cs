using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using gc.app.models;

namespace gc.api.common.filters;

/// <summary>
/// Validates consistency across three sources: JWT claim, route parameters,
/// and request body properties.
///
/// Checks performed (when all sources are present):
///   1. Route gcid vs JWT client_gcid claim (authorization)
///   2. Body gcid (IGcidOwned) vs JWT client_gcid claim (authorization)
///   3. Route gcid vs body gcid — must match if both are present
///   4. Route app vs body app (IAppOwned) — must match if both are present
///
/// Passes unconditionally when gcid == "all" (global administrator clients).
/// Returns 401 Unauthorized for claim mismatches, 400 Bad Request for
/// route-vs-body mismatches.
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public class ValidateGcidClaimAttribute : Attribute, IAsyncActionFilter
{
    private readonly string _routeParamName;

    public ValidateGcidClaimAttribute(string routeParamName = "gcid")
    {
        _routeParamName = routeParamName;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var claimGcid = GetClaimGcid(context);

        var routeGcid = context.RouteData.Values.TryGetValue(_routeParamName, out var rv)
            ? rv?.ToString() : null;

        var routeApp = context.RouteData.Values.TryGetValue("app", out var ra)
            ? ra?.ToString() : null;

        // 1. Route gcid vs JWT claim
        if (routeGcid != null && !IsAuthorized(routeGcid, claimGcid))
        {
            context.Result = new UnauthorizedObjectResult(
                $"Route gcid '{routeGcid}' does not match user Gcid claim.");
            return;
        }

        // Check body models
        foreach (var arg in context.ActionArguments.Values)
        {
            // 2. Body gcid vs JWT claim + 3. Route gcid vs body gcid
            if (arg is IGcidOwned owned)
            {
                if (!IsAuthorized(owned.Gcid, claimGcid))
                {
                    context.Result = new UnauthorizedObjectResult(
                        $"Body gcid '{owned.Gcid}' does not match user Gcid claim.");
                    return;
                }

                if (routeGcid != null && !string.IsNullOrEmpty(owned.Gcid)
                    && !owned.Gcid.Equals(routeGcid, StringComparison.OrdinalIgnoreCase))
                {
                    context.Result = new BadRequestObjectResult(
                        $"Body gcid '{owned.Gcid}' does not match route gcid '{routeGcid}'.");
                    return;
                }
            }

            // 4. Route app vs body app
            if (arg is IAppOwned appOwned)
            {
                if (routeApp != null && !string.IsNullOrEmpty(appOwned.App)
                    && !appOwned.App.Equals(routeApp, StringComparison.OrdinalIgnoreCase))
                {
                    context.Result = new BadRequestObjectResult(
                        $"Body app '{appOwned.App}' does not match route app '{routeApp}'.");
                    return;
                }
            }
        }

        await next();
    }

    private static string? GetClaimGcid(ActionExecutingContext context)
    {
        var identity = context.HttpContext.User.Identity as ClaimsIdentity;
        return identity?.FindFirst("client_gcid")?.Value;
    }

    private static bool IsAuthorized(string? gcid, string? claimGcid)
    {
        if (string.IsNullOrEmpty(gcid)) return true;
        if (!string.IsNullOrEmpty(claimGcid) && claimGcid.Equals("all", StringComparison.OrdinalIgnoreCase)) return true;
        return !string.IsNullOrEmpty(claimGcid) && claimGcid == gcid;
    }
}
