using System.Net;
using System.Threading.RateLimiting;
using gc.api.common.options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;
using Polly.CircuitBreaker;
using Polly.Fallback;
using Polly.RateLimiting;
using Polly.Timeout;

namespace gc.api.common.extensions
{
    public static class HttpClientBuilderExtensions
    {
        /// <summary>
        /// Adds a Polly v8 resilience pipeline to the HttpClient, configured from a named entry
        /// inside <paramref name="parentSection"/>. Pipeline order (outer → inner):
        ///   Fallback → RateLimiter → TotalTimeout → Retry → CircuitBreaker → AttemptTimeout
        /// </summary>
        /// <param name="builder">The <see cref="IHttpClientBuilder"/> to configure.</param>
        /// <param name="configuration">The application configuration root.</param>
        /// <param name="pipelineName">
        ///   Key of the pipeline inside <paramref name="parentSection"/>.
        ///   Defaults to <c>"Default"</c>, resolving to <c>"ResiliencePipelines:Default"</c>.
        ///   Pass any other name (e.g. <c>"SendGrid"</c>) to use a client-specific set of options.
        ///   Missing fields fall back to the <see cref="ResiliencePipelineOptions"/> property defaults.
        /// </param>
        /// <param name="parentSection">
        ///   Top-level appsettings key that contains all named pipeline objects.
        ///   Defaults to <c>"ResiliencePipelines"</c>.
        /// </param>
        public static IHttpClientBuilder AddGlassResilienceHandler(
            this IHttpClientBuilder builder,
            IConfiguration configuration,
            string pipelineName = "Default",
            string parentSection = "ResiliencePipelines")
        {
            var options = configuration.GetSection(parentSection).GetSection(pipelineName)
                .Get<ResiliencePipelineOptions>() ?? new ResiliencePipelineOptions();

            builder.AddResilienceHandler(pipelineName, pipeline =>
            {
                // strategies are added outermost → innermost (first added = first to execute)
                // 1. Outermost: surface a friendly ServiceUnavailable response when everything else fails.
                pipeline.AddFallback(new FallbackStrategyOptions<HttpResponseMessage>
                {
                    ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
                        .Handle<BrokenCircuitException>()
                        .Handle<TimeoutRejectedException>()
                        .Handle<RateLimiterRejectedException>()
                        .Handle<HttpRequestException>(),
                    FallbackAction = _ => ValueTask.FromResult(
                        Outcome.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                        {
                            Content = new StringContent(options.Fallback.Message)
                        }))
                });

                // 2. Gate outbound throughput before spending time budget.
                pipeline.AddRateLimiter(new SlidingWindowRateLimiter(
                    new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = options.RateLimiter.PermitLimit,
                        Window = TimeSpan.FromSeconds(options.RateLimiter.WindowSeconds),
                        QueueLimit = options.RateLimiter.QueueLimit,
                        SegmentsPerWindow = 4,
                        AutoReplenishment = true
                    }));

                // 3. Absolute deadline for the whole operation, including all retry delays.
                pipeline.AddTimeout(TimeSpan.FromSeconds(options.Timeout.TotalTimeoutSeconds));

                // 4. Retry with exponential backoff and decorrelated jitter (built into Polly v8).
                //    TimeoutRejectedException from strategy 6 is treated as a retriable failure.
                pipeline.AddRetry(new HttpRetryStrategyOptions
                {
                    MaxRetryAttempts = options.Retry.MaxRetryAttempts,
                    BackoffType = DelayBackoffType.Exponential,
                    UseJitter = true,
                    Delay = TimeSpan.FromSeconds(options.Retry.MedianFirstRetryDelaySeconds),
                    ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
                        .Handle<HttpRequestException>()
                        .Handle<TimeoutRejectedException>()
                        .HandleResult(r => (int)r.StatusCode >= 500
                                        || r.StatusCode == HttpStatusCode.RequestTimeout
                                        || r.StatusCode == HttpStatusCode.TooManyRequests)
                });

                // 5. Trip the circuit after sustained failures, short-circuiting future retries.
                pipeline.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
                {
                    FailureRatio = options.CircuitBreaker.FailureRatioThreshold,
                    MinimumThroughput = options.CircuitBreaker.MinimumThroughput,
                    SamplingDuration = TimeSpan.FromSeconds(options.CircuitBreaker.SamplingDurationSeconds),
                    BreakDuration = TimeSpan.FromSeconds(options.CircuitBreaker.BreakDurationSeconds)
                });

                // 6. Innermost: per-attempt deadline. TimeoutRejectedException bubbles up to Retry (4).
                pipeline.AddTimeout(TimeSpan.FromSeconds(options.Timeout.AttemptTimeoutSeconds));
            });

            return builder;
        }
    }
}
