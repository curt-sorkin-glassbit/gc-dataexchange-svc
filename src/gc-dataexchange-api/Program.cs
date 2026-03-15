using gc.app.providers.sql;
using gc.app.interfaces;
using gc.app.models.options;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Serilog;
using Serilog.Events;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Data.SqlClient;

using gc.api.common.extensions;
using gc.api.common.handlers;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using OpenTelemetry.Resources;

// ── Bootstrap Serilog ──────────────────────────────────────────────────────────
Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
                .Enrich.FromLogContext()
                .WriteTo.Console()
                .CreateBootstrapLogger();

try
{
    Log.Information("Loading API Services...");
    var builder = WebApplication.CreateBuilder(args);

    // ── Health Checks ──────────────────────────────────────────────────────────
    var healthChecks = builder.Services.AddHealthChecks()
        .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["live"])
        .AddCheck("memory", () =>
        {
            var thresholdMb = builder.Configuration.GetValue<long>("Health:MemoryThresholdMb", 512);
            var allocatedMb = GC.GetTotalMemory(forceFullCollection: false) / 1024 / 1024;
            return allocatedMb < thresholdMb
                ? HealthCheckResult.Healthy($"{allocatedMb} MB allocated")
                : HealthCheckResult.Degraded($"{allocatedMb} MB allocated — approaching limit");
        }, tags: ["live", "ready"])
        .AddSqlServer(
            sp => sp.GetRequiredService<IConfiguration>().GetConnectionString("MraDb")!,
            name: "sql-write",
            tags: ["ready"])
        .AddCheck("sql-latency", () =>
        {
            var warningMs  = builder.Configuration.GetValue<int>("Health:SqlLatencyWarningMs", 500);
            var criticalMs = builder.Configuration.GetValue<int>("Health:SqlLatencyCriticalMs", 2000);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            using var conn = new SqlConnection(builder.Configuration.GetConnectionString("MraDb"));
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT 1";
            cmd.ExecuteScalar();
            sw.Stop();
            return sw.ElapsedMilliseconds < warningMs
                ? HealthCheckResult.Healthy($"{sw.ElapsedMilliseconds} ms")
                : sw.ElapsedMilliseconds < criticalMs
                    ? HealthCheckResult.Degraded($"{sw.ElapsedMilliseconds} ms — slow")
                    : HealthCheckResult.Unhealthy($"{sw.ElapsedMilliseconds} ms — too slow");
        }, tags: ["ready"]);

    // Downstream service ping checks — configured via Health:Services in appsettings
    foreach (var svc in builder.Configuration.GetSection("Health:Services").GetChildren())
    {
        var name = svc["Name"];
        var url  = svc["PingUrl"];
        if (!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(url))
            healthChecks.AddUrlGroup(new Uri(url), name: name, tags: ["ready"]);
    }

    // ── OpenTelemetry + Azure Monitor (traces, metrics, logs → Application Insights) ──
    var azureMonitorConnectionString = builder.Configuration["AzureMonitor:ConnectionString"];
    if (!string.IsNullOrWhiteSpace(azureMonitorConnectionString))
    {
        builder.Services.AddOpenTelemetry()
            .UseAzureMonitor(o => o.ConnectionString = azureMonitorConnectionString)
            .ConfigureResource(r => r.AddAttributes(new Dictionary<string, object>
            {
                { "service.name", "gc-dataexchange-api" },
                { "service.namespace", "glasschain" },
                { "service.instance.id", Environment.MachineName }
            }));
    }

    // ── Serilog — writeToProviders forwards logs to Azure Monitor ──────────────
    builder.Host.UseSerilog((ctx, lc) => lc
        .WriteTo.Console()
        .ReadFrom.Configuration(ctx.Configuration),
        writeToProviders: true);

    // ── Core Services ──────────────────────────────────────────────────────────
    builder.Services.AddControllers(options =>
        options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);

    // CORS
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("appPolicy", policy =>
        {
            policy
            .WithOrigins(builder.Configuration["AllowedOrigins"] ?? "")
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
        });
    });

    // Swagger/OpenAPI — API key protected in non-Development environments + OAuth2 client_credentials
    builder.Services.AddGlassSwagger(builder.Configuration);

    // ── JWT Bearer Authentication — validates tokens issued by gc-auth-svc ─────
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.Authority = builder.Configuration["Jwt:Authority"];
            options.Audience = builder.Configuration["Jwt:Audience"];
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true
            };
        });

    // ── Authorization Policies ─────────────────────────────────────────────────
    // Each policy requires service:dataexchange:api (coarse gate) plus the
    // specific scope for that endpoint.
    builder.Services.AddAuthorizationBuilder()
        .AddPolicy("NabcDataClient", policy =>
        {
            policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme);
            policy.RequireClaim("scope", "service:dataexchange:api");
            policy.RequireClaim("scope", "service:dataexchange:nabc:reader");
        })
        .AddPolicy("AdapterDataService", policy =>
        {
            policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme);
            policy.RequireClaim("scope", "service:dataexchange:api");
            policy.RequireClaim("scope", "service:dataexchange:nabc:writer");
        })
        .AddPolicy("NabcFilterClient", policy =>
        {
            policy.AddAuthenticationSchemes(JwtBearerDefaults.AuthenticationScheme);
            policy.RequireClaim("scope", "service:dataexchange:api");
            policy.RequireClaim("scope", "service:dataexchange:nabc:reader", "service:dataexchange:nabc:writer");
        });

    // Descriptive 401/403 responses for auth troubleshooting.
    builder.Services.AddSingleton<IAuthorizationMiddlewareResultHandler,
        gc.api.common.handlers.DevAuthorizationResultHandler>();

    // ── Data Access ────────────────────────────────────────────────────────────
    builder.Services.Configure<DbConnectionOptions>(
        builder.Configuration.GetSection("ConnectionStrings"));
    builder.Services.AddSingleton(resolver =>
        resolver.GetRequiredService<IOptions<DbConnectionOptions>>().Value);
    builder.Services.AddScoped<IWmsHistoryProvider, SqlWmsHistoryProvider>();

    // ── Response Caching (health endpoints) ───────────────────────────────────
    builder.Services.AddGlassResponseCaching(builder.Configuration);

    // ── Build & Configure Pipeline ─────────────────────────────────────────────
    Log.Information("Building API Services...");
    var app = builder.Build();

    app.UseCors();

    // Global exception handler — catches unhandled exceptions, logs with TraceId, returns 500+traceId
    app.UseGlassExceptionHandler();

    // Swagger — API key protected in non-Development environments
    app.UseGlassSwagger(app.Environment.IsDevelopment());

    app.UseSerilogRequestLogging();
    app.UseHttpsRedirection();
    app.UseAuthentication();
    app.UseAuthorization();

    // Cache health check responses
    app.UseGlassResponseCaching();

    // Liveness — is the process alive?
    app.MapHealthChecks("/health/live", new HealthCheckOptions
    {
        Predicate = r => r.Tags.Contains("live"),
        ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
    }).AllowAnonymous();

    // Readiness — can the service handle traffic?
    app.MapHealthChecks("/health/ready", new HealthCheckOptions
    {
        Predicate = r => r.Tags.Contains("ready"),
        ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
    }).AllowAnonymous();

    // Full — all checks combined
    app.MapHealthChecks("/health", new HealthCheckOptions
    {
        ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
    }).AllowAnonymous();

    // Error logging middleware — captures request body on errors and exceptions
    app.UseMiddleware<ErrorLoggingMiddleware>();

    app.MapControllers();

    app.MapGet("/", () => "Hello from Glassbit");

    Log.Information("Starting Data Exchange API Service...");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Unhandled Exception");
}
finally
{
    Log.Information("Data Exchange API Service Shutdown complete");
    Log.CloseAndFlush();
}
