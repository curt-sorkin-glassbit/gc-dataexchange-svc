using System.Diagnostics;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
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

        // ── Keys matched by stem, not exact name (TBD #54) ─────────────────────

        [Theory]
        [InlineData("secret")]
        [InlineData("Secret")]
        [InlineData("clientSecret")]
        [InlineData("client_secret")]
        [InlineData("newPassword")]
        [InlineData("currentPassword")]
        [InlineData("NewPassword")]
        [InlineData("temp_password")]
        [InlineData("passwd")]
        [InlineData("newPwd")]
        [InlineData("accessToken")]
        [InlineData("access_token")]
        [InlineData("id_token")]
        [InlineData("apiKey")]
        [InlineData("api_key")]
        [InlineData("x-api-key")]
        [InlineData("Authorization")]
        [InlineData("credit_card")]
        [InlineData("creditCardNumber")]
        [InlineData("cardCvv")]
        [InlineData("user_ssn")]
        [InlineData("customerSSN")]
        public void RedactSensitiveFields_KeyContainingSensitiveStem_IsRedacted(string key)
        {
            var json = $"{{\"{key}\": \"hunter2\", \"name\": \"Alice\"}}";

            var result = _middleware.RedactSensitiveFields(json);

            Assert.DoesNotContain("hunter2", result);
            var node = JsonNode.Parse(result)!.AsObject();
            Assert.Equal("***REDACTED***", node[key]!.GetValue<string>());
            Assert.Equal("Alice", node["name"]!.GetValue<string>());
        }

        [Fact]
        public void RedactSensitiveFields_LoginBody_SecretIsRedacted()
        {
            var json = """{"clientId": "bob@acme", "secret": "Hunter2!Hunter2!", "scope": "obs"}""";

            var result = _middleware.RedactSensitiveFields(json);

            Assert.DoesNotContain("Hunter2", result);
            var node = JsonNode.Parse(result)!.AsObject();
            Assert.Equal("***REDACTED***", node["secret"]!.GetValue<string>());
            Assert.Equal("bob@acme", node["clientId"]!.GetValue<string>());
        }

        [Fact]
        public void RedactSensitiveFields_NestedClientSecret_IsRedacted()
        {
            var json = """{"client": {"clientId": "svc-1", "clientSecret": "s3cr3t-value"}, "app": "obs"}""";

            var result = _middleware.RedactSensitiveFields(json);

            Assert.DoesNotContain("s3cr3t-value", result);
            var client = JsonNode.Parse(result)!["client"]!.AsObject();
            Assert.Equal("***REDACTED***", client["clientSecret"]!.GetValue<string>());
            Assert.Equal("svc-1", client["clientId"]!.GetValue<string>());
        }

        [Fact]
        public void RedactSensitiveFields_SecretInsideArrayOfObjects_IsRedacted()
        {
            var json = """{"bindings": [{"name": "a", "auth": {"api_key": "k-1"}}, {"name": "b", "auth": {"apiKey": "k-2"}}]}""";

            var result = _middleware.RedactSensitiveFields(json);

            Assert.DoesNotContain("k-1", result);
            Assert.DoesNotContain("k-2", result);
            Assert.Contains("\"name\":\"a\"", result);
        }

        [Theory]
        [InlineData("businessName")]
        [InlineData("className")]
        [InlineData("username")]
        [InlineData("clientId")]
        [InlineData("description")]
        public void RedactSensitiveFields_OrdinaryKey_IsNotRedacted(string key)
        {
            var json = $"{{\"{key}\": \"keep-me\"}}";

            var result = _middleware.RedactSensitiveFields(json);

            Assert.Equal("keep-me", JsonNode.Parse(result)![key]!.GetValue<string>());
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
        public void RedactSensitiveFields_NonJsonBody_IsOmitted()
        {
            var plainText = "this is not json";

            var result = _middleware.RedactSensitiveFields(plainText);

            Assert.DoesNotContain("not json", result);
            Assert.Equal("[non-JSON body omitted, 16 bytes]", result);
        }

        [Fact]
        public void RedactSensitiveFields_FormUrlEncodedBody_IsOmitted()
        {
            var form = "username=bob&password=hunter2";

            var result = _middleware.RedactSensitiveFields(form);

            Assert.DoesNotContain("hunter2", result);
            Assert.StartsWith("[non-JSON body omitted", result);
        }

        [Fact]
        public void RedactSensitiveFields_MalformedJson_IsOmitted()
        {
            var json = """{"clientId": "bob", "secret": "hunter2" """;

            var result = _middleware.RedactSensitiveFields(json);

            Assert.DoesNotContain("hunter2", result);
            Assert.StartsWith("[non-JSON body omitted", result);
        }

        // ── Bare JSON value at the root (validatepassword posts the password itself) ──

        [Theory]
        [InlineData("\"Hunter2!Hunter2!\"")]
        [InlineData("123456")]
        [InlineData("true")]
        public void RedactSensitiveFields_BareScalarRoot_IsOmitted(string body)
        {
            var result = _middleware.RedactSensitiveFields(body);

            Assert.DoesNotContain("Hunter2", result);
            Assert.StartsWith("[JSON scalar body omitted", result);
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

        // ── The middleware itself: what reaches the Activity tag ───────────────

        private static async Task<string?> RunAndCaptureBodyTag(string body, int status, params object[] endpointMetadata)
        {
            var context = new DefaultHttpContext();
            context.Request.Method = "POST";
            context.Request.ContentType = "application/json";
            context.Request.Body = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(body));
            context.SetEndpoint(new Endpoint(_ => Task.CompletedTask, new EndpointMetadataCollection(endpointMetadata), "test"));

            var middleware = new ErrorLoggingMiddleware(ctx =>
            {
                ctx.Response.StatusCode = status;
                return Task.CompletedTask;
            });

            using var activity = new Activity("ErrorLoggingMiddlewareTest").Start();
            await middleware.InvokeAsync(context);
            return activity.GetTagItem("RequestBody") as string;
        }

        [Fact]
        public async Task InvokeAsync_FailedLogin_LogsBodyWithSecretRedacted()
        {
            var tag = await RunAndCaptureBodyTag("""{"clientId": "bob", "secret": "Hunter2!Hunter2!"}""", 401);

            Assert.NotNull(tag);
            Assert.DoesNotContain("Hunter2", tag);
            Assert.Contains("bob", tag);
        }

        [Fact]
        public async Task InvokeAsync_FailedRequest_NormalBodyStillLogs()
        {
            var tag = await RunAndCaptureBodyTag("""{"lotId": "L-42", "grade": "A"}""", 400);

            Assert.NotNull(tag);
            var node = JsonNode.Parse(tag!)!.AsObject();
            Assert.Equal("L-42", node["lotId"]!.GetValue<string>());
            Assert.Equal("A", node["grade"]!.GetValue<string>());
        }

        [Fact]
        public async Task InvokeAsync_BareStringBody_ContentNeverLogged()
        {
            var tag = await RunAndCaptureBodyTag("\"Hunter2!Hunter2!\"", 400);

            Assert.NotNull(tag);
            Assert.DoesNotContain("Hunter2", tag);
        }

        [Fact]
        public async Task InvokeAsync_DisableBodyLoggingEndpoint_LogsNothing()
        {
            var tag = await RunAndCaptureBodyTag(
                """{"clientId": "bob", "secret": "Hunter2!Hunter2!"}""", 401, new DisableBodyLoggingAttribute());

            Assert.Null(tag);
        }

        [Fact]
        public async Task InvokeAsync_SuccessfulRequest_LogsNothing()
        {
            var tag = await RunAndCaptureBodyTag("""{"lotId": "L-42"}""", 200);

            Assert.Null(tag);
        }
    }
}
