using System;
using System.Collections.Generic;
using System.Text.Json;
using Xunit;
using gb.models.extensions;

namespace gb.models.tests
{
    public class JsonExtensionsTest
    {
        // ── Test types ───────────────────────────────────────────────────────────

        private record SimpleDto(string Name, int Age, bool IsActive);

        private record NestedDto(string Title, SimpleDto Owner, List<string> Tags);

        // ── ToJsonString ─────────────────────────────────────────────────────────

        [Fact]
        public void ToJsonString_SimpleObject_ProducesValidJson()
        {
            var dto = new SimpleDto("Alice", 30, true);

            var result = dto.ToJsonString();

            Assert.NotNull(result);
            Assert.Contains("Alice", result);
            Assert.Contains("30", result);
        }

        [Fact]
        public void ToJsonString_NestedObject_IncludesNestedProperties()
        {
            var dto = new NestedDto(
                "Report",
                new SimpleDto("Bob", 25, false),
                ["finance", "q1"]);

            var result = dto.ToJsonString();

            Assert.Contains("Report", result);
            Assert.Contains("Bob", result);
            Assert.Contains("finance", result);
        }

        [Fact]
        public void ToJsonString_NullObject_ProducesJsonNullLiteral()
        {
            SimpleDto? dto = null;

            var result = dto.ToJsonString();

            Assert.Equal("null", result);
        }

        [Fact]
        public void ToJsonString_String_ProducesQuotedJsonString()
        {
            var result = "hello".ToJsonString();

            Assert.Equal("\"hello\"", result);
        }

        [Fact]
        public void ToJsonString_IntList_ProducesJsonArray()
        {
            var list = new List<int> { 1, 2, 3 };

            var result = list.ToJsonString();

            Assert.Equal("[1,2,3]", result);
        }

        // ── FromJsonString ───────────────────────────────────────────────────────

        [Fact]
        public void FromJsonString_ValidJson_DeserializesCorrectly()
        {
            const string json = """{"Name":"Alice","Age":30,"IsActive":true}""";

            var result = json.FromJsonString<SimpleDto>();

            Assert.NotNull(result);
            Assert.Equal("Alice", result!.Name);
            Assert.Equal(30, result.Age);
            Assert.True(result.IsActive);
        }

        [Fact]
        public void FromJsonString_NestedJson_DeserializesNestedProperties()
        {
            const string json = """
                {
                    "Title":"Report",
                    "Owner":{"Name":"Bob","Age":25,"IsActive":false},
                    "Tags":["finance","q1"]
                }
                """;

            var result = json.FromJsonString<NestedDto>();

            Assert.NotNull(result);
            Assert.Equal("Report", result!.Title);
            Assert.Equal("Bob", result.Owner.Name);
            Assert.Contains("finance", result.Tags);
        }

        [Fact]
        public void FromJsonString_JsonNullLiteral_ReturnsNull()
        {
            var result = "null".FromJsonString<SimpleDto>();

            Assert.Null(result);
        }

        [Fact]
        public void FromJsonString_InvalidJson_ThrowsJsonException()
        {
            Assert.Throws<JsonException>(() => "not-json".FromJsonString<SimpleDto>());
        }

        [Fact]
        public void FromJsonString_EmptyJsonObject_ReturnsDefaultPropertyValues()
        {
            // Records with positional params can't deserialize from {} — use a class target
            var result = "{}".FromJsonString<Dictionary<string, string>>();

            Assert.NotNull(result);
            Assert.Empty(result!);
        }

        // ── Roundtrip ────────────────────────────────────────────────────────────

        [Fact]
        public void ToJsonString_ThenFromJsonString_RoundTripsSimpleObject()
        {
            var original = new SimpleDto("Charlie", 42, true);

            var json   = original.ToJsonString();
            var result = json.FromJsonString<SimpleDto>();

            Assert.Equal(original, result);
        }

        [Fact]
        public void ToJsonString_ThenFromJsonString_RoundTripsNestedObject()
        {
            var original = new NestedDto(
                "Summary",
                new SimpleDto("Dana", 35, false),
                ["ops", "q2", "review"]);

            var json   = original.ToJsonString();
            var result = json.FromJsonString<NestedDto>();

            // Assert.Equivalent performs deep structural comparison, which correctly
            // compares List<string> by contents rather than reference identity.
            Assert.Equivalent(original, result);
        }

        [Fact]
        public void ToJsonString_ThenFromJsonString_RoundTripsList()
        {
            var original = new List<int> { 10, 20, 30 };

            var json   = original.ToJsonString();
            var result = json.FromJsonString<List<int>>();

            Assert.Equal(original, result);
        }

        // ── Edge cases ───────────────────────────────────────────────────────────

        [Fact]
        public void FromJsonString_EmptyString_ThrowsJsonException()
        {
            Assert.Throws<JsonException>(() => string.Empty.FromJsonString<SimpleDto>());
        }

        [Fact]
        public void FromJsonString_ExtraProperties_AreIgnored()
        {
            // System.Text.Json ignores unknown properties by default.
            const string json = """{"Name":"Alice","Age":30,"IsActive":true,"Extra":"ignored"}""";

            var result = json.FromJsonString<SimpleDto>();

            Assert.NotNull(result);
            Assert.Equal("Alice", result!.Name);
            Assert.Equal(30, result.Age);
        }

        [Theory]
        [InlineData(42,    "42")]
        [InlineData(true,  "true")]
        [InlineData(false, "false")]
        public void ToJsonString_Primitive_ProducesBareJsonLiteral(object value, string expected)
        {
            // 'value' is boxed as object; ToJsonString<object> still serializes
            // using the runtime type, producing a bare JSON literal (no quotes).
            Assert.Equal(expected, value.ToJsonString());
        }
    }
}
