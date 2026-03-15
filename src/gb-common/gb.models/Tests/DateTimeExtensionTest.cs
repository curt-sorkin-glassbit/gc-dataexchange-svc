using System;
using System.Globalization;
using Xunit;
using gb.models.extensions;

namespace gb.models.tests
{
    public class DateTimeExtensionTest
    {
        // ── DateTime overload ────────────────────────────────────────────────────

        [Theory]
        [InlineData(DateTimeKind.Utc,        "2022-05-01T01:03:01Z")]
        [InlineData(DateTimeKind.Unspecified, "2022-05-01T01:03:01Z")]
        public void ToIso8601_UtcOrUnspecifiedDateTime_ProducesZSuffix(DateTimeKind kind, string expected)
        {
            // Unspecified is normalized to UTC so both produce the unambiguous "Z" suffix.
            var dt = new DateTime(2022, 5, 1, 1, 3, 1, kind);

            Assert.Equal(expected, dt.ToIso8601());
        }

        [Fact]
        public void ToIso8601_LocalDateTime_ProducesOffsetSuffix()
        {
            var dt = new DateTime(2022, 5, 1, 1, 3, 1, DateTimeKind.Local);

            var result = dt.ToIso8601();

            // Exact offset is machine-dependent; verify shape only.
            Assert.Matches(@"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}[+-]\d{2}:\d{2}$", result);
        }

        [Fact]
        public void ToIso8601_DateTime_DoesNotIncludeFractionalSeconds()
        {
            var dt = new DateTime(2022, 5, 1, 1, 3, 1, 500, DateTimeKind.Utc); // 500 ms

            Assert.DoesNotContain(".", dt.ToIso8601());
        }

        [Fact]
        public void ToIso8601_DateTime_SingleDigitMonthAndDay_ArePadded()
        {
            var dt = new DateTime(2022, 1, 5, 0, 0, 0, DateTimeKind.Utc); // January 5th

            Assert.Equal("2022-01-05T00:00:00Z", dt.ToIso8601());
        }

        [Fact]
        public void ToIso8601_DateTime_MinValue_FormatsCorrectly()
        {
            // DateTime.MinValue is Kind=Unspecified; normalized to UTC by the implementation.
            Assert.Equal("0001-01-01T00:00:00Z", DateTime.MinValue.ToIso8601());
        }

        [Fact]
        public void ToIso8601_DateTime_MaxValue_FormatsCorrectly()
        {
            // DateTime.MaxValue is Kind=Unspecified; normalized to UTC by the implementation.
            Assert.Equal("9999-12-31T23:59:59Z", DateTime.MaxValue.ToIso8601());
        }

        [Fact]
        public void ToIso8601_DateTime_RoundTripsViaDateTimeParse()
        {
            // The ISO string must be parseable back to the same UTC moment.
            // Milliseconds are intentionally discarded by the format, so use a whole-second value.
            var original = new DateTime(2022, 8, 15, 10, 30, 45, DateTimeKind.Utc);

            var parsed = DateTime.Parse(
                original.ToIso8601(),
                null,
                DateTimeStyles.RoundtripKind);

            Assert.Equal(original, parsed);
        }

        // ── DateTimeOffset overload ──────────────────────────────────────────────

        [Theory]
        [InlineData(-7,  0, "2022-05-01T01:03:01-07:00")]
        [InlineData( 5, 30, "2022-05-01T01:03:01+05:30")]
        [InlineData( 0,  0, "2022-05-01T01:03:01+00:00")]
        public void ToIso8601_DateTimeOffset_KnownOffsets_FormatCorrectly(int hours, int minutes, string expected)
        {
            var dto = new DateTimeOffset(2022, 5, 1, 1, 3, 1, new TimeSpan(hours, minutes, 0));

            Assert.Equal(expected, dto.ToIso8601());
        }

        [Fact]
        public void ToIso8601_DateTimeOffset_DoesNotIncludeFractionalSeconds()
        {
            var dto = new DateTimeOffset(2022, 5, 1, 1, 3, 1, 500, TimeSpan.Zero); // 500 ms

            Assert.DoesNotContain(".", dto.ToIso8601());
        }

        // ── TimeOnly overload ────────────────────────────────────────────────────

        [Theory]
        [InlineData( 0,  0,  0, "00:00:00")]  // midnight / MinValue
        [InlineData(12,  0,  0, "12:00:00")]  // noon
        [InlineData(14, 30, 45, "14:30:45")]  // general case
        [InlineData( 1,  2,  3, "01:02:03")]  // single-digit components are padded
        public void ToIso8601_TimeOnly_KnownValues_FormatCorrectly(int h, int m, int s, string expected)
        {
            Assert.Equal(expected, new TimeOnly(h, m, s).ToIso8601());
        }

        [Fact]
        public void ToIso8601_TimeOnly_MaxValue_FormatsAs235959()
        {
            // TimeOnly.MaxValue is 23:59:59.9999999; ToIso8601 truncates to whole seconds.
            Assert.Equal("23:59:59", TimeOnly.MaxValue.ToIso8601());
        }

        [Fact]
        public void ToIso8601_TimeOnly_DoesNotIncludeFractionalSeconds()
        {
            var t = new TimeOnly(9, 5, 3, 999); // 999 ms

            Assert.DoesNotContain(".", t.ToIso8601());
        }

        [Fact]
        public void ToIso8601_TimeOnly_HasNoTimezoneComponent()
        {
            // TimeOnly has no Kind or UTC offset, so the output must be a bare HH:mm:ss
            // with no Z, +, or - timezone indicator.
            var result = new TimeOnly(14, 30, 45).ToIso8601();

            Assert.DoesNotMatch(@"[Z+\-]\d", result);
        }

        // ── Consistency between overloads ────────────────────────────────────────

        [Fact]
        public void ToIso8601_DateTimeUtc_AndEquivalentDateTimeOffset_ProduceDifferentSuffix()
        {
            // DateTime UTC → "Z"; DateTimeOffset zero offset → "+00:00"
            var dt  = new DateTime(2022, 5, 1, 0, 0, 0, DateTimeKind.Utc);
            var dto = new DateTimeOffset(2022, 5, 1, 0, 0, 0, TimeSpan.Zero);

            Assert.Equal("2022-05-01T00:00:00Z",      dt.ToIso8601());
            Assert.Equal("2022-05-01T00:00:00+00:00", dto.ToIso8601());
        }

        [Theory]
        [InlineData(DateTimeKind.Utc)]
        [InlineData(DateTimeKind.Local)]
        [InlineData(DateTimeKind.Unspecified)]
        public void ToIso8601_AllKinds_AlwaysContainTimezoneIndicator(DateTimeKind kind)
        {
            var dt = new DateTime(2022, 6, 15, 12, 0, 0, kind);

            var result = dt.ToIso8601();

            // Every result must end with Z or ±HH:mm — never a bare time with no indicator.
            Assert.Matches(@"(Z|[+-]\d{2}:\d{2})$", result);
        }
    }
}
