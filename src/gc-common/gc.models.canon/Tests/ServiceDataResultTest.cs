using gc.models.canon.results;
using Xunit;

namespace gc.models.canon.tests
{
    public class ServiceDataResultTest
    {
        // ── Create sets all properties ────────────────────────────────────────

        [Fact]
        public void Create_SetsAllProperties()
        {
            var messages = new List<string> { "msg1" };
            var result = ServiceDataResult<string>.Create(
                "success", "2025-01-01T00:00:00Z", "200", messages, "payload");

            Assert.Equal("success", result.ResultType);
            Assert.Equal("2025-01-01T00:00:00Z", result.ResultDateTime);
            Assert.Equal("200", result.HttpCode);
            Assert.Single(result.Messages);
            Assert.Equal("payload", result.Data);
        }

        // ── IsSuccessful for success codes ────────────────────────────────────

        [Theory]
        [InlineData("ok")]
        [InlineData("Ok")]
        [InlineData("OK")]
        [InlineData("200")]
        [InlineData("202")]
        [InlineData("pending")]
        [InlineData("Pending")]
        [InlineData("created")]
        [InlineData("Created")]
        [InlineData("posted")]
        [InlineData("Posted")]
        public void IsSuccessful_SuccessCodes_ReturnsTrue(string httpCode)
        {
            var result = ServiceDataResult<string>.Create(
                "test", "2025-01-01T00:00:00Z", httpCode, new List<string>(), "data");

            Assert.True(result.IsSuccessful());
        }

        // ── IsSuccessful for failure codes ────────────────────────────────────

        [Theory]
        [InlineData("400")]
        [InlineData("401")]
        [InlineData("404")]
        [InlineData("500")]
        [InlineData("error")]
        [InlineData("failed")]
        public void IsSuccessful_FailureCodes_ReturnsFalse(string httpCode)
        {
            var result = ServiceDataResult<string>.Create(
                "test", "2025-01-01T00:00:00Z", httpCode, new List<string>(), "data");

            Assert.False(result.IsSuccessful());
        }

        // ── Works with complex data types ─────────────────────────────────────

        [Fact]
        public void Create_WithListData_StoresCorrectly()
        {
            var data = new List<int> { 1, 2, 3 };
            var result = ServiceDataResult<List<int>>.Create(
                "success", "2025-01-01T00:00:00Z", "200", new List<string>(), data);

            Assert.Equal(3, result.Data.Count);
        }
    }
}
