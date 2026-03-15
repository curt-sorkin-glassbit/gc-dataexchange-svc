using gc.api.common.handlers;
using gc.api.common.options;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace gc.api.common.extensions
{
    public static class ResponseCachingExtensions
    {
        /// <summary>
        /// Registers IMemoryCache and binds ResponseCacheOptions from the given config section.
        /// </summary>
        public static IServiceCollection AddGlassResponseCaching(
            this IServiceCollection services,
            IConfiguration configuration,
            string sectionName = "ResponseCache")
        {
            services.AddMemoryCache();

            var options = configuration.GetSection(sectionName)
                .Get<ResponseCacheOptions>() ?? new ResponseCacheOptions();
            services.AddSingleton(options);

            return services;
        }

        /// <summary>
        /// Inserts the ResponseCachingMiddleware into the pipeline.
        /// Must be called BEFORE the endpoints that should be cached.
        /// </summary>
        public static IApplicationBuilder UseGlassResponseCaching(this IApplicationBuilder app)
        {
            return app.UseMiddleware<ResponseCachingMiddleware>();
        }
    }
}
