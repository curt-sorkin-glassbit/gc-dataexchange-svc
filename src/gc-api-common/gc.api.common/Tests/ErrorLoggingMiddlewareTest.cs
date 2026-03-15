using System.Text.Json.Nodes;
using Xunit;

namespace gc.api.common.tests
{
    public class ErrorLoggingMiddlewareTest
    {
        private readonly ErrorLoggingMiddleware _middleware;

        public ErrorLoggingMiddlewareTest()
        {
            _middleware = new ErrorLoggingMiddleware(_ => Task.CompletedTask);
        }

        // ── Single sensitive field ──────────────────────────────────────────────

        [Theory]
        [InlineData("password")]
        [InlineData("Password")]
        [InlineData("PASSWORD")]
        [InlineData("pwd")]
        [InlineData("passwordConfirm")]
        [InlineData("token")]
        [InlineData("refreshToken")]
        [InlineData("creditCard")]
        [InlineData("cvv")]
        [InlineData("ssn")]
        public void RedactSensitiveFields_SingleKey_IsRedacted(string key)
        {
            var json = $"{{\"{key}\": \"secret-value\", \"name\": \"Alice\"}}";

            var result = _middleware.RedactSensitiveFields(json);

            var node = JsonNode.Parse(result)!.AsObject();
            Assert.Equal("***REDACTED***", node[key]!.GetValue<string>());
            Assert.Equal("Alice", node["name"]!.GetValue<string>());
        }

        // ── Non-sensitive fields are untouched ──────────────────────────────────

        [Fact]
        public void RedactSensitiveFields_NoSensitiveKeys_ReturnsUnchanged()
        {
            var json = """{"username": "bob", "email": "bob@test.com"}""";

            var result = _middleware.RedactSensitiveFields(json);

            var node = JsonNode.Parse(result)!.AsObject();
            Assert.Equal("bob", node["username"]!.GetValue<string>());
            Assert.Equal("bob@test.com", node["email"]!.GetValue<string>());
        }

        // ── Multiple sensitive fields in one object ─────────────────────────────

        [Fact]
        public void RedactSensitiveFields_MultipleSensitiveKeys_AllRedacted()
        {
            var json = """{"password": "p@ss", "cvv": "123", "name": "Alice"}""";

            var result = _middleware.RedactSensitiveFields(json);

            var node = JsonNode.Parse(result)!.AsObject();
            Assert.Equal("***REDACTED***", node["password"]!.GetValue<string>());
            Assert.Equal("***REDACTED***", node["cvv"]!.GetValue<string>());
            Assert.Equal("Alice", node["name"]!.GetValue<string>());
        }

        // ── Nested objects ──────────────────────────────────────────────────────

        [Fact]
        public void RedactSensitiveFields_NestedObject_RedactsDeeply()
        {
            var json = """{"user": {"name": "Alice", "password": "secret"}}""";

            var result = _middleware.RedactSensitiveFields(json);

            var node = JsonNode.Parse(result)!.AsObject();
            var user = node["user"]!.AsObject();
            Assert.Equal("Alice", user["name"]!.GetValue<string>());
            Assert.Equal("***REDACTED***", user["password"]!.GetValue<string>());
        }

        // ── Arrays of objects ───────────────────────────────────────────────────

        [Fact]
        public void RedactSensitiveFields_ArrayOfObjects_RedactsEachElement()
        {
            var json = """{"users": [{"name": "A", "ssn": "111"}, {"name": "B", "ssn": "222"}]}""";

            var result = _middleware.RedactSensitiveFields(json);

            var arr = JsonNode.Parse(result)!["users"]!.AsArray();
            Assert.Equal("***REDACTED***", arr[0]!["ssn"]!.GetValue<string>());
            Assert.Equal("***REDACTED***", arr[1]!["ssn"]!.GetValue<string>());
            Assert.Equal("A", arr[0]!["name"]!.GetValue<string>());
        }

        // ── Non-JSON input ──────────────────────────────────────────────────────

        [Fact]
        public void RedactSensitiveFields_NonJsonBody_ReturnsOriginal()
        {
            var plainText = "this is not json";

            var result = _middleware.RedactSensitiveFields(plainText);

            Assert.Equal(plainText, result);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(null)]
        public void RedactSensitiveFields_EmptyOrNull_ReturnsAsIs(string? input)
        {
            var result = _middleware.RedactSensitiveFields(input!);

            Assert.Equal(input, result);
        }

        // ── Case insensitivity ──────────────────────────────────────────────────

        [Fact]
        public void RedactSensitiveFields_CaseInsensitive_RedactsRegardlessOfCase()
        {
            var json = """{"PASSWORD": "p1", "CreditCard": "4111", "SSN": "999"}""";

            var result = _middleware.RedactSensitiveFields(json);

            var node = JsonNode.Parse(result)!.AsObject();
            Assert.Equal("***REDACTED***", node["PASSWORD"]!.GetValue<string>());
            Assert.Equal("***REDACTED***", node["CreditCard"]!.GetValue<string>());
            Assert.Equal("***REDACTED***", node["SSN"]!.GetValue<string>());
        }
    }
}
