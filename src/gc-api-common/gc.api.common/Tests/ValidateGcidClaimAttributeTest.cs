using System.Security.Claims;
using gc.api.common.filters;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Xunit;

namespace gc.api.common.tests
{
    /// <summary>
    /// The tenant gate on every {gcid} route. ⚠️ VENDORED — the same file (and this test) belongs in
    /// every service's gc-api-common.
    /// </summary>
    public class ValidateGcidClaimAttributeTest
    {
        private static (ActionExecutingContext Ctx, Func<bool> Ran) Run(string? claimGcid, string routeGcid)
        {
            var http = new DefaultHttpContext();
            if (claimGcid != null)
                http.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim("client_gcid", claimGcid)], "test"));

            var route = new RouteData();
            route.Values["gcid"] = routeGcid;
            var ctx = new ActionExecutingContext(
                new ActionContext(http, route, new ActionDescriptor()),
                [], new Dictionary<string, object?> { ["gcid"] = routeGcid }, controller: new object());

            var ran = false;
            new ValidateGcidClaimAttribute().OnActionExecutionAsync(ctx, () =>
            {
                ran = true;
                return Task.FromResult(new ActionExecutedContext(ctx, [], controller: new object()));
            }).GetAwaiter().GetResult();
            return (ctx, () => ran);
        }

        [Fact]
        public void Matching_gcid_passes()
        {
            var (ctx, ran) = Run("cg", "cg");
            Assert.True(ran());
            Assert.Null(ctx.Result);
        }

        // ⭐ Accepted case-insensitively, then CANONICALISED: the action must see the claim's spelling,
        // or dictionaries and == checks downstream disagree about which tenant this is.
        [Fact]
        public void Different_case_passes_and_the_action_sees_the_claims_spelling()
        {
            var (ctx, ran) = Run("cg", "CG");
            Assert.True(ran());
            Assert.Equal("cg", ctx.ActionArguments["gcid"]);
            Assert.Equal("cg", ctx.RouteData.Values["gcid"]);
        }

        // ⭐ 403 not 401: authenticated, just not entitled. Webapps sign the user out on a 401.
        [Fact]
        public void Another_tenant_is_403_with_a_message()
        {
            var (ctx, ran) = Run("cg", "bfresh");
            Assert.False(ran());
            var result = Assert.IsType<ObjectResult>(ctx.Result);
            Assert.Equal(403, result.StatusCode);
            var messages = (string[])result.Value!.GetType().GetProperty("messages")!.GetValue(result.Value)!;
            Assert.Contains("bfresh", messages.Single());
        }

        [Fact]
        public void No_claim_is_refused()
        {
            var (ctx, ran) = Run(null, "cg");
            Assert.False(ran());
            Assert.Equal(403, Assert.IsType<ObjectResult>(ctx.Result).StatusCode);
        }

        // Global administrators carry client_gcid "all" and keep the route's own gcid.
        [Fact]
        public void Global_admin_passes_without_rewriting()
        {
            var (ctx, ran) = Run("all", "bfresh");
            Assert.True(ran());
            Assert.Equal("bfresh", ctx.ActionArguments["gcid"]);
        }
    }
}
