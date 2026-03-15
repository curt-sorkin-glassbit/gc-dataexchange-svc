using gc.api.common.extensions;
using gc.api.common.options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace gc.api.common.tests
{
    /// <summary>
    /// Tests for <see cref="ResiliencePipelineOptions"/> defaults and config-binding,
    /// and for <see cref="HttpClientBuilderExtensions.AddGlassResilienceHandler"/>.
    /// (Replaces the former HttpClientPolicyListTests that covered the removed Polly v7 factory methods.)
    /// </summary>
    public class ResiliencePipelineOptionsTests
    {
        // ── Default value tests ────────────────────────────────────────────────

        [Fact]
        public void Defaults_RateLimiter_PermitLimit_Is100()
        {
            var opts = new ResiliencePipelineOptions();
            Assert.Equal(100, opts.RateLimiter.PermitLimit);
        }

        [Fact]
        public void Defaults_RateLimiter_WindowSeconds_Is1()
        {
            var opts = new ResiliencePipelineOptions();
            Assert.Equal(1, opts.RateLimiter.WindowSeconds);
        }

        [Fact]
        public void Defaults_RateLimiter_QueueLimit_Is10()
        {
            var opts = new ResiliencePipelineOptions();
            Assert.Equal(10, opts.RateLimiter.QueueLimit);
        }

        [Fact]
        public void Defaults_Timeout_TotalTimeoutSeconds_Is90()
        {
            var opts = new ResiliencePipelineOptions();
            Assert.Equal(90.0, opts.Timeout.TotalTimeoutSeconds);
        }

        [Fact]
        public void Defaults_Timeout_AttemptTimeoutSeconds_Is15()
        {
            var opts = new ResiliencePipelineOptions();
            Assert.Equal(15.0, opts.Timeout.AttemptTimeoutSeconds);
        }

        [Fact]
        public void Defaults_Retry_MaxRetryAttempts_Is5()
        {
            var opts = new ResiliencePipelineOptions();
            Assert.Equal(5, opts.Retry.MaxRetryAttempts);
        }

        [Fact]
        public void Defaults_Retry_MedianFirstRetryDelaySeconds_Is3()
        {
            var opts = new ResiliencePipelineOptions();
            Assert.Equal(3.0, opts.Retry.MedianFirstRetryDelaySeconds);
        }

        [Fact]
        public void Defaults_CircuitBreaker_FailureRatioThreshold_Is0Point5()
        {
            var opts = new ResiliencePipelineOptions();
            Assert.Equal(0.5, opts.CircuitBreaker.FailureRatioThreshold);
        }

        [Fact]
        public void Defaults_CircuitBreaker_MinimumThroughput_Is4()
        {
            var opts = new ResiliencePipelineOptions();
            Assert.Equal(4, opts.CircuitBreaker.MinimumThroughput);
        }

        [Fact]
        public void Defaults_CircuitBreaker_SamplingDurationSeconds_Is30()
        {
            var opts = new ResiliencePipelineOptions();
            Assert.Equal(30.0, opts.CircuitBreaker.SamplingDurationSeconds);
        }

        [Fact]
        public void Defaults_CircuitBreaker_BreakDurationSeconds_Is5()
        {
            var opts = new ResiliencePipelineOptions();
            Assert.Equal(5.0, opts.CircuitBreaker.BreakDurationSeconds);
        }

        [Fact]
        public void Defaults_Fallback_Message_IsRequestedTimedOut()
        {
            var opts = new ResiliencePipelineOptions();
            Assert.Equal("Requested Timed out", opts.Fallback.Message);
        }

        // ── Config-binding tests (nested "ResiliencePipelines:Name:..." structure) ──

        [Fact]
        public void ConfigBinding_Retry_MaxRetryAttempts_OverridesDefault()
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ResiliencePipelines:Default:Retry:MaxRetryAttempts"] = "3"
                })
                .Build();

            var opts = config.GetSection("ResiliencePipelines").GetSection("Default")
                .Get<ResiliencePipelineOptions>() ?? new ResiliencePipelineOptions();

            Assert.Equal(3, opts.Retry.MaxRetryAttempts);
        }

        [Fact]
        public void ConfigBinding_CircuitBreaker_BreakDurationSeconds_OverridesDefault()
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ResiliencePipelines:Default:CircuitBreaker:BreakDurationSeconds"] = "10"
                })
                .Build();

            var opts = config.GetSection("ResiliencePipelines").GetSection("Default")
                .Get<ResiliencePipelineOptions>() ?? new ResiliencePipelineOptions();

            Assert.Equal(10.0, opts.CircuitBreaker.BreakDurationSeconds);
        }

        [Fact]
        public void ConfigBinding_Fallback_Message_OverridesDefault()
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ResiliencePipelines:Default:Fallback:Message"] = "Service unavailable"
                })
                .Build();

            var opts = config.GetSection("ResiliencePipelines").GetSection("Default")
                .Get<ResiliencePipelineOptions>() ?? new ResiliencePipelineOptions();

            Assert.Equal("Service unavailable", opts.Fallback.Message);
        }

        [Fact]
        public void ConfigBinding_NamedPipeline_ReadsCorrectSection()
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ResiliencePipelines:Default:Retry:MaxRetryAttempts"] = "5",
                    ["ResiliencePipelines:SendGrid:Retry:MaxRetryAttempts"] = "2"
                })
                .Build();

            var defaultOpts = config.GetSection("ResiliencePipelines").GetSection("Default")
                .Get<ResiliencePipelineOptions>() ?? new ResiliencePipelineOptions();
            var sendGridOpts = config.GetSection("ResiliencePipelines").GetSection("SendGrid")
                .Get<ResiliencePipelineOptions>() ?? new ResiliencePipelineOptions();

            Assert.Equal(5, defaultOpts.Retry.MaxRetryAttempts);
            Assert.Equal(2, sendGridOpts.Retry.MaxRetryAttempts);
        }

        // ── AddGlassResilienceHandler registration tests ────────────────────────

        [Fact]
        public void AddGlassResilienceHandler_WithEmptyConfig_ReturnsBuilder()
        {
            var services = new ServiceCollection();
            var config = new ConfigurationBuilder().Build();
            var builder = services.AddHttpClient("test");

            var result = builder.AddGlassResilienceHandler(config);

            Assert.NotNull(result);
        }

        [Fact]
        public void AddGlassResilienceHandler_WithNamedPipeline_ReturnsBuilder()
        {
            var services = new ServiceCollection();
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ResiliencePipelines:SendGrid:Retry:MaxRetryAttempts"] = "2"
                })
                .Build();
            var builder = services.AddHttpClient("sendgrid");

            var result = builder.AddGlassResilienceHandler(config, "SendGrid");

            Assert.NotNull(result);
        }

        [Fact]
        public void AddGlassResilienceHandler_WithCustomParentSection_ReturnsBuilder()
        {
            var services = new ServiceCollection();
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["MyPipelines:Default:Retry:MaxRetryAttempts"] = "2"
                })
                .Build();
            var builder = services.AddHttpClient("test");

            var result = builder.AddGlassResilienceHandler(config, "Default", "MyPipelines");

            Assert.NotNull(result);
        }

        [Fact]
        public void AddGlassResilienceHandler_WithFullOptions_CanBuildServiceProvider()
        {
            var services = new ServiceCollection();
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ResiliencePipelines:Default:RateLimiter:PermitLimit"] = "50",
                    ["ResiliencePipelines:Default:Timeout:TotalTimeoutSeconds"] = "60",
                    ["ResiliencePipelines:Default:Timeout:AttemptTimeoutSeconds"] = "10",
                    ["ResiliencePipelines:Default:Retry:MaxRetryAttempts"] = "3",
                    ["ResiliencePipelines:Default:CircuitBreaker:BreakDurationSeconds"] = "10",
                    ["ResiliencePipelines:Default:Fallback:Message"] = "Custom error"
                })
                .Build();

            services.AddHttpClient("test")
                .AddGlassResilienceHandler(config);

            // If registration fails, Build() will throw
            using var provider = services.BuildServiceProvider();
            Assert.NotNull(provider);
        }
    }
}
