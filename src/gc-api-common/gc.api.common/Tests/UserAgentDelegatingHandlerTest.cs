using System.Net;
using System.Net.Http.Headers;
using gc.api.common.handlers;
using Xunit;

namespace gc.api.common.tests
{
    public class UserAgentDelegatingHandlerTest
    {
        // ── Constructor with name and version ─────────────────────────────────

        [Fact]
        public void Constructor_WithNameAndVersion_SetsUserAgentValues()
        {
            var handler = new UserAgentDelegatingHandler("TestApp", "1.0.0");

            Assert.Equal(2, handler.UserAgentValues.Count);
            Assert.Equal("TestApp", handler.UserAgentValues[0].Product!.Name);
            Assert.Equal("1.0.0", handler.UserAgentValues[0].Product!.Version);
        }

        [Fact]
        public void Constructor_WithSpacesInName_ReplacesWithDash()
        {
            var handler = new UserAgentDelegatingHandler("My Test App", "2.0.0");

            Assert.Equal("My-Test-App", handler.UserAgentValues[0].Product!.Name);
        }

        // ── Null argument validation ──────────────────────────────────────────

        [Fact]
        public void Constructor_NullName_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new UserAgentDelegatingHandler(null!, "1.0.0"));
        }

        [Fact]
        public void Constructor_NullVersion_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new UserAgentDelegatingHandler("App", null!));
        }

        [Fact]
        public void Constructor_NullUserAgentValues_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new UserAgentDelegatingHandler((List<ProductInfoHeaderValue>)null!));
        }

        // ── Constructor with custom values ────────────────────────────────────

        [Fact]
        public void Constructor_WithCustomValues_StoresThem()
        {
            var values = new List<ProductInfoHeaderValue>
            {
                new ProductInfoHeaderValue("CustomApp", "3.0.0")
            };
            var handler = new UserAgentDelegatingHandler(values);

            Assert.Single(handler.UserAgentValues);
            Assert.Equal("CustomApp", handler.UserAgentValues[0].Product!.Name);
        }

        // ── SendAsync adds User-Agent header ──────────────────────────────────

        [Fact]
        public async Task SendAsync_NoExistingUserAgent_AddsHeader()
        {
            var handler = new UserAgentDelegatingHandler("TestApp", "1.0.0")
            {
                InnerHandler = new StubHandler()
            };
            var client = new HttpClient(handler);
            var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/test");

            await client.SendAsync(request);

            Assert.True(request.Headers.UserAgent.Any());
        }

        [Fact]
        public async Task SendAsync_ExistingUserAgent_DoesNotOverwrite()
        {
            var handler = new UserAgentDelegatingHandler("TestApp", "1.0.0")
            {
                InnerHandler = new StubHandler()
            };
            var client = new HttpClient(handler);
            var request = new HttpRequestMessage(HttpMethod.Get, "http://localhost/test");
            request.Headers.UserAgent.Add(new ProductInfoHeaderValue("ExistingApp", "9.0.0"));

            await client.SendAsync(request);

            Assert.Single(request.Headers.UserAgent);
            Assert.Equal("ExistingApp", request.Headers.UserAgent.First().Product!.Name);
        }

        // ── OS comment is included ────────────────────────────────────────────

        [Fact]
        public void Constructor_IncludesOsComment()
        {
            var handler = new UserAgentDelegatingHandler("TestApp", "1.0.0");

            var osValue = handler.UserAgentValues[1];
            Assert.NotNull(osValue.Comment);
        }

        // ── Stub inner handler for SendAsync tests ────────────────────────────

        private class StubHandler : HttpMessageHandler
        {
            protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request, CancellationToken cancellationToken)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
            }
        }
    }
}
