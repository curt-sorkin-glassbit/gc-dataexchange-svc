using System.Collections.Concurrent;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Caching.Memory;
using gc.api.common.options;

namespace gc.api.common.handlers
{
    /// <summary>
    /// Caches HTTP responses for configured paths using IMemoryCache.
    /// Uses per-key semaphores to prevent thundering herd on cold-cache requests.
    /// </summary>
    public class ResponseCachingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly IMemoryCache _cache;
        private readonly ResponseCacheOptions _options;
        private readonly HashSet<string> _cachedPaths;
        private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();

        public ResponseCachingMiddleware(
            RequestDelegate next,
            IMemoryCache cache,
            ResponseCacheOptions options)
        {
            _next = next;
            _cache = cache;
            _options = options;
            _cachedPaths = new HashSet<string>(
                options.CachedPaths ?? Enumerable.Empty<string>(),
                StringComparer.OrdinalIgnoreCase);
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var path = context.Request.Path.Value ?? string.Empty;

            if (!HttpMethods.IsGet(context.Request.Method) || !_cachedPaths.Contains(path))
            {
                await _next(context);
                return;
            }

            var cacheKey = $"rc:{path.ToLowerInvariant()}";

            // Fast path: cache hit
            if (_cache.TryGetValue(cacheKey, out CachedResponse? cached) && cached != null)
            {
                await WriteCachedResponse(context, cached);
                return;
            }

            // Slow path: acquire per-key semaphore to prevent thundering herd
            var semaphore = _locks.GetOrAdd(cacheKey, _ => new SemaphoreSlim(1, 1));
            await semaphore.WaitAsync(context.RequestAborted);
            try
            {
                // Double-check after acquiring lock
                if (_cache.TryGetValue(cacheKey, out cached) && cached != null)
                {
                    await WriteCachedResponse(context, cached);
                    return;
                }

                // Execute the real pipeline, capturing the response body
                var originalBodyStream = context.Response.Body;
                try
                {
                    using var captureStream = new MemoryStream();
                    context.Response.Body = captureStream;

                    await _next(context);

                    captureStream.Position = 0;
                    var bodyBytes = captureStream.ToArray();

                    var entry = new CachedResponse(
                        context.Response.StatusCode,
                        context.Response.ContentType ?? "application/json",
                        bodyBytes);

                    _cache.Set(cacheKey, entry, new MemoryCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(_options.TtlMinutes)
                    });

                    captureStream.Position = 0;
                    await captureStream.CopyToAsync(originalBodyStream);
                }
                finally
                {
                    context.Response.Body = originalBodyStream;
                }
            }
            finally
            {
                semaphore.Release();
            }
        }

        private static async Task WriteCachedResponse(HttpContext context, CachedResponse cached)
        {
            context.Response.StatusCode = cached.StatusCode;
            context.Response.ContentType = cached.ContentType;
            context.Response.ContentLength = cached.Body.Length;
            await context.Response.Body.WriteAsync(cached.Body);
        }
    }

    /// <summary>
    /// Immutable snapshot of an HTTP response stored in IMemoryCache.
    /// </summary>
    public sealed record CachedResponse(int StatusCode, string ContentType, byte[] Body);
}
