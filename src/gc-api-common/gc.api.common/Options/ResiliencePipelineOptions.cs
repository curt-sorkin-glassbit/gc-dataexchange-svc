namespace gc.api.common.options
{
    /// <summary>
    /// Top-level options block bound from an appsettings section (e.g. "ResiliencePipeline").
    /// All nested classes carry safe defaults that match the former hardcoded values so existing
    /// deployments work without a config change.
    /// </summary>
    public class ResiliencePipelineOptions
    {
        public RateLimiterPipelineOptions RateLimiter { get; set; } = new();
        public TimeoutPipelineOptions Timeout { get; set; } = new();
        public RetryPipelineOptions Retry { get; set; } = new();
        public CircuitBreakerPipelineOptions CircuitBreaker { get; set; } = new();
        public FallbackPipelineOptions Fallback { get; set; } = new();
    }

    /// <summary>Sliding-window rate limiter applied before the retry loop.</summary>
    public class RateLimiterPipelineOptions
    {
        /// <summary>Maximum requests permitted per window.</summary>
        public int PermitLimit { get; set; } = 100;

        /// <summary>Length of the sliding window in seconds.</summary>
        public int WindowSeconds { get; set; } = 1;

        /// <summary>Maximum requests that may queue when the limit is reached.</summary>
        public int QueueLimit { get; set; } = 10;
    }

    /// <summary>Two-tier timeout: one for the entire operation and one per retry attempt.</summary>
    public class TimeoutPipelineOptions
    {
        /// <summary>
        /// Absolute deadline for the whole request chain (including all retries).
        /// Must be less than <c>HttpClient.Timeout</c> on the consuming client.
        /// </summary>
        public double TotalTimeoutSeconds { get; set; } = 90.0;

        /// <summary>Per-attempt deadline. A <see cref="Polly.Timeout.TimeoutRejectedException"/>
        /// thrown here is caught by the retry strategy.</summary>
        public double AttemptTimeoutSeconds { get; set; } = 15.0;
    }

    /// <summary>Exponential-backoff retry with decorrelated jitter (Polly v8 built-in).</summary>
    public class RetryPipelineOptions
    {
        public int MaxRetryAttempts { get; set; } = 5;

        /// <summary>Median delay before the first retry (seconds).</summary>
        public double MedianFirstRetryDelaySeconds { get; set; } = 3.0;
    }

    /// <summary>Ratio-based circuit breaker (replaces the v7 count-based breaker).</summary>
    public class CircuitBreakerPipelineOptions
    {
        /// <summary>Fraction of requests that must fail to trip the breaker (0.0 – 1.0).</summary>
        public double FailureRatioThreshold { get; set; } = 0.5;

        /// <summary>Minimum requests in the sampling window before the ratio is evaluated.</summary>
        public int MinimumThroughput { get; set; } = 4;

        /// <summary>Length of the failure-rate sampling window in seconds.</summary>
        public double SamplingDurationSeconds { get; set; } = 30.0;

        /// <summary>How long the circuit stays open after tripping (seconds).</summary>
        public double BreakDurationSeconds { get; set; } = 5.0;
    }

    /// <summary>Last-resort fallback returned when all strategies are exhausted.</summary>
    public class FallbackPipelineOptions
    {
        public string Message { get; set; } = "Requested Timed out";
    }
}
