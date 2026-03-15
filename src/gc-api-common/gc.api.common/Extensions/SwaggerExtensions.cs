using gc.api.common.handlers;
using gc.api.common.options;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.OpenApi.Models;

namespace gc.api.common.extensions
{
    public static class SwaggerExtensions
    {
        /// <summary>
        /// Registers SwaggerGen with OAuth2 client_credentials security and binds
        /// SwaggerOptions from the given config section.
        /// </summary>
        public static IServiceCollection AddGlassSwagger(
            this IServiceCollection services,
            IConfiguration configuration,
            string sectionName = "Swagger")
        {
            var options = configuration.GetSection(sectionName)
                .Get<SwaggerOptions>() ?? new SwaggerOptions();
            services.AddSingleton(options);

            services.AddEndpointsApiExplorer();
            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = options.Title,
                    Version = options.Version
                });

                if (options.UseOAuth2Flow)
                {
                    // OAuth2 client_credentials flow — used when this service IS the IdentityServer
                    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                    {
                        Type = SecuritySchemeType.OAuth2,
                        Description = "OAuth2 client_credentials flow via IdentityServer",
                        Flows = new OpenApiOAuthFlows
                        {
                            ClientCredentials = new OpenApiOAuthFlow
                            {
                                TokenUrl = new Uri(options.TokenUrl, UriKind.RelativeOrAbsolute),
                                Scopes = options.Scopes
                            }
                        }
                    });

                    c.AddSecurityRequirement(new OpenApiSecurityRequirement
                    {
                        {
                            new OpenApiSecurityScheme
                            {
                                Reference = new OpenApiReference
                                {
                                    Type = ReferenceType.SecurityScheme,
                                    Id = "Bearer"
                                }
                            },
                            options.Scopes.Keys.ToArray()
                        }
                    });
                }
                else
                {
                    // HTTP Bearer — used when this service validates tokens from an external issuer.
                    // The user obtains a token from the identity provider and pastes it here.
                    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                    {
                        Type = SecuritySchemeType.Http,
                        Scheme = "bearer",
                        BearerFormat = "JWT",
                        Description = "Enter your JWT token (obtain one from the identity provider)"
                    });

                    c.AddSecurityRequirement(new OpenApiSecurityRequirement
                    {
                        {
                            new OpenApiSecurityScheme
                            {
                                Reference = new OpenApiReference
                                {
                                    Type = ReferenceType.SecurityScheme,
                                    Id = "Bearer"
                                }
                            },
                            Array.Empty<string>()
                        }
                    });
                }
            });

            return services;
        }

        /// <summary>
        /// Inserts Swagger middleware into the pipeline.
        /// In non-Development environments, the SwaggerApiKeyMiddleware protects access.
        /// </summary>
        public static IApplicationBuilder UseGlassSwagger(
            this IApplicationBuilder app,
            bool isDevelopment)
        {
            var options = app.ApplicationServices.GetRequiredService<SwaggerOptions>();

            if (!isDevelopment && !options.Enabled)
                return app;

            // In non-Development, require API key to access /swagger routes
            if (!isDevelopment)
            {
                app.UseMiddleware<SwaggerApiKeyMiddleware>();
            }

            app.UseSwagger();
            app.UseSwaggerUI(c =>
            {
                c.OAuthUsePkce();
            });

            return app;
        }
    }
}
