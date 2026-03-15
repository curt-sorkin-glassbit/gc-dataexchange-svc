namespace gc.api.common.options
{
    public class ResponseCacheOptions
    {
        /// <summary>
        /// Absolute expiration in minutes for cached responses. Default: 10.
        /// </summary>
        public double TtlMinutes { get; set; } = 10.0;

        /// <summary>
        /// Request paths whose responses should be cached.
        /// Matched case-insensitively against the request path.
        /// </summary>
        public List<string> CachedPaths { get; set; } = new();
    }
}
