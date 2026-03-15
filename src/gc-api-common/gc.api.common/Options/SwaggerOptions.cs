namespace gc.api.common.options
{
    public class SwaggerOptions
    {
        /// <summary>
        /// Enable Swagger outside of the Development environment. Default: false.
        /// </summary>
        public bool Enabled { get; set; } = false;

        /// <summary>
        /// Shared secret required to access Swagger UI in non-Development environments.
        /// Accepted via X-Swagger-Api-Key header or ?key= query parameter.
        /// When empty, the middleware is bypassed (no protection).
        /// </summary>
        public string ApiKey { get; set; } = "";

        /// <summary>
        /// Title shown in the Swagger UI header.
        /// </summary>
        public string Title { get; set; } = "API";

        /// <summary>
        /// API version shown in the Swagger UI header.
        /// </summary>
        public string Version { get; set; } = "v1";

        /// <summary>
        /// When true, Swagger UI shows an OAuth2 client_credentials flow (for IdentityServer services).
        /// When false, Swagger UI shows a simple HTTP Bearer token input instead.
        /// Default: true.
        /// </summary>
        public bool UseOAuth2Flow { get; set; } = true;

        /// <summary>
        /// IdentityServer token endpoint for the OAuth2 client_credentials flow.
        /// Used by Swagger UI "Authorize" button. Only required when UseOAuth2Flow is true.
        /// </summary>
        public string TokenUrl { get; set; } = "/connect/token";

        /// <summary>
        /// Scopes to display in the Swagger UI OAuth2 dialog.
        /// Key = scope name, Value = description.
        /// </summary>
        public Dictionary<string, string> Scopes { get; set; } = new();
    }
}
