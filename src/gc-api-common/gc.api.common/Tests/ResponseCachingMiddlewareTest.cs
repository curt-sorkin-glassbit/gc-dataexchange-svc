using System.Text;
using gc.api.common.handlers;
using gc.api.common.options;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using Xunit;

namespace gc.api.common.tests
{
    public class ResponseCachingMiddlewareTest
    {
        private const string HealthPath = "/health";
        private const string LivePath = "/health/live";
        private const string ReadyPath = "/health/ready";
        private const string ResponseBody = """{"status":"Healthy"}""";

        private static ResponseCacheOptions DefaultOptions() => new()
        {
            TtlMinutes = 10,
            CachedPaths = new List<string> { HealthPath, LivePath, ReadyPath }
        };

        private static IMemoryCache CreateCache() =>
            new MemoryCache(new MemoryCacheOptions());

        private static RequestDelegate FakeNextDelegate(
            string body = ResponseBody,
            int statusCode = 200,
            string contentType = "application/json")
        {
            return context =>
            {
                context.Response.StatusCode = statusCode;
                context.Response.ContentType = contentType;
                var bytes = Encoding.UTF8.GetBytes(body);
                return context.Response.Body.WriteAsync(bytes, 0, bytes.Length);
            };
        }

        private static HttpContext CreateGetContext(string path)
        {
            var context = new DefaultHttpContext();
            context.Request.Method = "GET";
            context.Request.Path = path;
            context.Response.Body = new MemoryStream();
            return context;
        }

        private static string ReadResponseBody(HttpContext context)
        {
            context.Response.Body.Position = 0;
            using var reader = new StreamReader(context.Response.Body);
            return reader.ReadToEnd();
        }

        // ── Options defaults ──────────────────────────────────────────────────

        [Fact]
        public void Options_Defaults_TtlIs10()
        {
            var options = new ResponseCacheOptions();
            Assert.Equal(10.0, options.TtlMinutes);
        }

        [Fact]
        public void Options_Defaults_CachedPathsIsEmpty()
        {
            var options = new ResponseCacheOptions();
            Assert.Empty(options.CachedPaths);
        }

        // ── Cache miss (first request) ────────────────────────────────────────

        [Fact]
        public async Task FirstRequest_CachedPath_ExecutesPipelineAndReturnsBody()
        {
            var callCount = 0;
            RequestDelegate next = context =>
            {
                callCount++;
                context.Response.StatusCode = 200;
                context.Response.ContentType = "application/json";
                var bytes = Encoding.UTF8.GetBytes(ResponseBody);
                return context.Response.Body.WriteAsync(bytes, 0, bytes.Length);
            };

            var middleware = new ResponseCachingMiddleware(next, CreateCache(), DefaultOptions());
            var context = CreateGetContext(HealthPath);

            await middleware.InvokeAsync(context);

            Assert.Equal(1, callCount);
            Assert.Equal(200, context.Response.StatusCode);
            Assert.Equal(ResponseBody, ReadResponseBody(context));
        }

        [Fact]
        public async Task FirstRequest_503Status_CachedCorrectly()
        {
            var middleware = new ResponseCachingMiddleware(
                FakeNextDelegate(statusCode: 503, body: """{"status":"Unhealthy"}"""),
                CreateCache(), DefaultOptions());
            var context = CreateGetContext(HealthPath);

            await middleware.InvokeAsync(context);

            Assert.Equal(503, context.Response.StatusCode);
        }

        // ── Cache hit (subsequent request) ────────────────────────────────────

        [Fact]
        public async Task SecondRequest_ReturnsCachedResponse()
        {
            var callCount = 0;
            RequestDelegate next = context =>
            {
                callCount++;
                context.Response.StatusCode = 200;
                context.Response.ContentType = "application/json";
                var bytes = Encoding.UTF8.GetBytes(ResponseBody);
                return context.Response.Body.WriteAsync(bytes, 0, bytes.Length);
            };

            var cache = CreateCache();
            var middleware = new ResponseCachingMiddleware(next, cache, DefaultOptions());

            // First request — populates cache
            var ctx1 = CreateGetContext(HealthPath);
            await middleware.InvokeAsync(ctx1);

            // Second request — should hit cache
            var ctx2 = CreateGetContext(HealthPath);
            await middleware.InvokeAsync(ctx2);

            Assert.Equal(1, callCount);
            Assert.Equal(200, ctx2.Response.StatusCode);
            Assert.Equal("application/json", ctx2.Response.ContentType);
            Assert.Equal(ResponseBody, ReadResponseBody(ctx2));
        }

        [Fact]
        public async Task CachedResponse_PreservesContentType()
        {
            var middleware = new ResponseCachingMiddleware(
                FakeNextDelegate(contentType: "text/plain"), CreateCache(), DefaultOptions());

            var ctx1 = CreateGetContext(HealthPath);
            await middleware.InvokeAsync(ctx1);

            var ctx2 = CreateGetContext(HealthPath);
            await middleware.InvokeAsync(ctx2);

            Assert.Equal("text/plain", ctx2.Response.ContentType);
        }

        // ── Non-cached paths bypass cache ─────────────────────────────────────

        [Fact]
        public async Task NonCachedPath_AlwaysCallsNext()
        {
            var callCount = 0;
            RequestDelegate next = context => { callCount++; return Task.CompletedTask; };

            var middleware = new ResponseCachingMiddleware(next, CreateCache(), DefaultOptions());

            var ctx1 = CreateGetContext("/api/test");
            await middleware.InvokeAsync(ctx1);
            var ctx2 = CreateGetContext("/api/test");
            await middleware.InvokeAsync(ctx2);

            Assert.Equal(2, callCount);
        }

        // ── POST requests bypass cache ────────────────────────────────────────

        [Fact]
        public async Task PostRequest_CachedPath_BypassesCache()
        {
            var callCount = 0;
            RequestDelegate next = context => { callCount++; return Task.CompletedTask; };

            var middleware = new ResponseCachingMiddleware(next, CreateCache(), DefaultOptions());

            var context = new DefaultHttpContext();
            context.Request.Method = "POST";
            context.Request.Path = HealthPath;
            context.Response.Body = new MemoryStream();

            await middleware.InvokeAsync(context);
            await middleware.InvokeAsync(context);

            Assert.Equal(2, callCount);
        }

        // ── Different paths cached independently ──────────────────────────────

        [Fact]
        public async Task DifferentPaths_CachedSeparately()
        {
            var callCount = 0;
            RequestDelegate next = context =>
            {
                callCount++;
                context.Response.StatusCode = 200;
                context.Response.ContentType = "application/json";
                var body = $"{{\"path\":\"{context.Request.Path}\"}}";
                var bytes = Encoding.UTF8.GetBytes(body);
                return context.Response.Body.WriteAsync(bytes, 0, bytes.Length);
            };

            var cache = CreateCache();
            var middleware = new ResponseCachingMiddleware(next, cache, DefaultOptions());

            var ctx1 = CreateGetContext(HealthPath);
            await middleware.InvokeAsync(ctx1);

            var ctx2 = CreateGetContext(LivePath);
            await middleware.InvokeAsync(ctx2);

            // Both paths hit the pipeline (not sharing a cache entry)
            Assert.Equal(2, callCount);

            // Subsequent requests hit cache
            var ctx3 = CreateGetContext(HealthPath);
            await middleware.InvokeAsync(ctx3);
            var ctx4 = CreateGetContext(LivePath);
            await middleware.InvokeAsync(ctx4);

            Assert.Equal(2, callCount);

            Assert.Contains("/health\"", ReadResponseBody(ctx3));
            Assert.Contains("/health/live\"", ReadResponseBody(ctx4));
        }

        // ── Case-insensitive path matching ────────────────────────────────────

        [Fact]
        public async Task PathMatch_IsCaseInsensitive()
        {
            var callCount = 0;
            RequestDelegate next = context =>
            {
                callCount++;
                context.Response.StatusCode = 200;
                context.Response.ContentType = "application/json";
                var bytes = Encoding.UTF8.GetBytes(ResponseBody);
                return context.Response.Body.WriteAsync(bytes, 0, bytes.Length);
            };

            var cache = CreateCache();
            var middleware = new ResponseCachingMiddleware(next, cache, DefaultOptions());

            var ctx1 = CreateGetContext("/Health");
            await middleware.InvokeAsync(ctx1);

            var ctx2 = CreateGetContext("/HEALTH");
            await middleware.InvokeAsync(ctx2);

            Assert.Equal(1, callCount);
            Assert.Equal(ResponseBody, ReadResponseBody(ctx2));
        }

        // ── Empty CachedPaths caches nothing ──────────────────────────────────

        [Fact]
        public async Task EmptyCachedPaths_NothingIsCached()
        {
            var callCount = 0;
            RequestDelegate next = context => { callCount++; return Task.CompletedTask; };

            var options = new ResponseCacheOptions { CachedPaths = new List<string>() };
            var middleware = new ResponseCachingMiddleware(next, CreateCache(), options);

            var ctx1 = CreateGetContext(HealthPath);
            await middleware.InvokeAsync(ctx1);
            var ctx2 = CreateGetContext(HealthPath);
            await middleware.InvokeAsync(ctx2);

            Assert.Equal(2, callCount);
        }

        // ── CachedResponse record ─────────────────────────────────────────────

        [Fact]
        public void CachedResponse_StoresAllFields()
        {
            var body = Encoding.UTF8.GetBytes("test");
            var cached = new CachedResponse(200, "text/plain", body);

            Assert.Equal(200, cached.StatusCode);
            Assert.Equal("text/plain", cached.ContentType);
            Assert.Equal(body, cached.Body);
        }
    }
}
