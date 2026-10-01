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
/// Returns 403 Forbidden for claim mismatches, 400 Bad Request for route-vs-body mismatches —
/// both with the standard envelope, so clients can show `messages`.
///
/// ⚠️ VENDORED: identical copies live in every service's gc-api-common. Change them together.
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
            context.Result = Forbidden($"This account belongs to a different organisation than '{routeGcid}', "
                                       + "so it cannot reach that organisation's data.");
            return;
        }

        // ⭐ CASE-INSENSITIVE, then CANONICAL (2026-09-30, Curt). gcids are lowercase by convention but
        // "CG" in a hand-typed URL or an integration used to fail as a 401. Accepting it is only safe if
        // nothing downstream sees "CG": SQL compares case-insensitively, but dictionaries, cache keys and
        // plain == checks do not, and a tenant id that is equal-but-not-identical is how isolation
        // checks quietly disagree. So the action receives the CLAIM's spelling, never the route's.
        if (routeGcid != null && !string.IsNullOrEmpty(claimGcid) && !IsGlobal(claimGcid)
            && routeGcid != claimGcid)
        {
            context.RouteData.Values[_routeParamName] = claimGcid;
            if (context.ActionArguments.ContainsKey(_routeParamName))
                context.ActionArguments[_routeParamName] = claimGcid;
            routeGcid = claimGcid;
        }

        // Check body models
        foreach (var arg in context.ActionArguments.Values)
        {
            // 2. Body gcid vs JWT claim + 3. Route gcid vs body gcid
            if (arg is IGcidOwned owned)
            {
                if (!IsAuthorized(owned.Gcid, claimGcid))
                {
                    context.Result = Forbidden($"The record is for organisation '{owned.Gcid}', which this account does not belong to.");
                    return;
                }

                if (routeGcid != null && !string.IsNullOrEmpty(owned.Gcid)
                    && !owned.Gcid.Equals(routeGcid, StringComparison.OrdinalIgnoreCase))
                {
                    context.Result = BadRequest(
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
                    context.Result = BadRequest(
                        $"Body app '{appOwned.App}' does not match route app '{routeApp}'.");
                    return;
                }
            }
        }

        await next();
    }

    // ⭐ 403, not 401 (2026-09-30, Curt). The caller authenticated fine — they are not entitled to that
    // tenant. A 401 told clients their token was bad: both webapps treat a 401 as "session expired" and
    // sign the user out, and an integration would refresh a perfectly good token and retry for ever.
    // ⭐ Same envelope shape as ServiceDataResult (resultType/httpCode/messages), which is what every
    // client reads its error text from; a bare string body showed as "HTTP 401" and nothing else.
    private static ObjectResult Forbidden(string message) =>
        new(Envelope("Forbidden", "403", message)) { StatusCode = 403 };

    private static ObjectResult BadRequest(string message) =>
        new(Envelope("BadRequest", "400", message)) { StatusCode = 400 };

    private static object Envelope(string resultType, string httpCode, string message) => new
    {
        resultType,
        resultDateTime = DateTime.UtcNow.ToString("o"),
        httpCode,
        messages = new[] { message },
    };

    private static string? GetClaimGcid(ActionExecutingContext context)
    {
        var identity = context.HttpContext.User.Identity as ClaimsIdentity;
        return identity?.FindFirst("client_gcid")?.Value;
    }

    private static bool IsGlobal(string? claimGcid) =>
        !string.IsNullOrEmpty(claimGcid) && claimGcid.Equals("all", StringComparison.OrdinalIgnoreCase);

    private static bool IsAuthorized(string? gcid, string? claimGcid)
    {
        if (string.IsNullOrEmpty(gcid)) return true;
        if (IsGlobal(claimGcid)) return true;
        return !string.IsNullOrEmpty(claimGcid) && claimGcid.Equals(gcid, StringComparison.OrdinalIgnoreCase);
    }
}
