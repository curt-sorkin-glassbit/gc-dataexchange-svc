namespace gc.api.common.policies
{
    /// <summary>
    /// Deprecated: all three policy methods have been removed.
    /// </summary>
    /// <remarks>
    /// The Polly v7 policy factory methods previously in this class have been replaced by the
    /// Polly v8 resilience-pipeline model. Use
    /// <see cref="gc.api.common.extensions.HttpClientBuilderExtensions.AddGlassResilienceHandler"/>
    /// instead, which reads strategy options from appsettings and composes the full pipeline:
    /// Fallback → RateLimiter → TotalTimeout → Retry → CircuitBreaker → AttemptTimeout.
    /// </remarks>
    [System.Obsolete(
        "Use IHttpClientBuilder.AddGlassResilienceHandler(IConfiguration) " +
        "(gc.api.common.extensions) to register a config-driven Polly v8 resilience pipeline.",
        error: false)]
    public static class HttpClientPolicyList { }
}
