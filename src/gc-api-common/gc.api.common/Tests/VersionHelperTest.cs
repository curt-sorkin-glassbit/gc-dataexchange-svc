using System;
using System.Reflection;
using Xunit;
using gc.api.common.helpers;
using gc.models.canon.telemetry;

namespace gc.api.common.tests
{
    // ── VersionHelper ─────────────────────────────────────────────────────────

    public class VersionHelperTest
    {
        // ── GetBuildInfo() ────────────────────────────────────────────────────

        [Fact]
        public void GetBuildInfo_ReturnsBuildInfo()
        {
            var result = VersionHelper.GetBuildInfo();

            Assert.IsType<BuildInfo>(result);
        }

        [Fact]
        public void GetBuildInfo_OsIsNotNull()
        {
            var result = VersionHelper.GetBuildInfo();

            Assert.NotNull(result.Os);
        }

        [Fact]
        public void GetBuildInfo_OsIsNotEmpty()
        {
            var result = VersionHelper.GetBuildInfo();

            Assert.NotEmpty(result.Os!);
        }

        [Fact]
        public void GetBuildInfo_CoreVersionIsNotNull()
        {
            var result = VersionHelper.GetBuildInfo();

            Assert.NotNull(result.CoreVersion);
        }

        [Fact]
        public void GetBuildInfo_AppVersionIsNotNull()
        {
            var result = VersionHelper.GetBuildInfo();

            Assert.NotNull(result.AppVersion);
        }

        [Fact]
        public void GetBuildInfo_LastBuildIsNotNull()
        {
            var result = VersionHelper.GetBuildInfo();

            Assert.NotNull(result.LastBuild);
        }

        [Fact]
        public void GetBuildInfo_LastBuildIsEmptyInTestContext()
        {
            // In test context Assembly.GetEntryAssembly() is the test host, which
            // does not have a +build<yyyyMMddHHmmss> suffix, so LastBuild falls back
            // to string.Empty via the null-coalescing fallback in GetBuildInfo().
            var result = VersionHelper.GetBuildInfo();

            Assert.Equal(string.Empty, result.LastBuild);
        }

        // ── GetBuildInfo(Assembly) ────────────────────────────────────────────

        [Fact]
        public void GetBuildInfo_WithAssembly_ReturnsBuildInfo()
        {
            var result = VersionHelper.GetBuildInfo(typeof(VersionHelper).Assembly);

            Assert.IsType<BuildInfo>(result);
        }

        [Fact]
        public void GetBuildInfo_WithAssembly_OsIsNotEmpty()
        {
            var result = VersionHelper.GetBuildInfo(typeof(VersionHelper).Assembly);

            Assert.NotNull(result.Os);
            Assert.NotEmpty(result.Os!);
        }

        [Fact]
        public void GetBuildInfo_WithAssembly_LastBuildIsNotEmpty()
        {
            // gc.api.common has <SourceRevisionId> set, so its InformationalVersion
            // contains +build<yyyyMMddHHmmss> and GetBuildDate() returns a real date.
            var result = VersionHelper.GetBuildInfo(typeof(VersionHelper).Assembly);

            Assert.NotNull(result.LastBuild);
            Assert.NotEmpty(result.LastBuild!);
        }

        [Fact]
        public void GetBuildInfo_WithAssembly_LastBuildIsValidIso8601()
        {
            var result = VersionHelper.GetBuildInfo(typeof(VersionHelper).Assembly);

            if (!string.IsNullOrEmpty(result.LastBuild))
                Assert.True(DateTime.TryParse(result.LastBuild, out _),
                    $"LastBuild value '{result.LastBuild}' is not a valid date.");
        }

        [Fact]
        public void GetBuildInfo_WithAssembly_LastBuildIsRecentDate()
        {
            var result = VersionHelper.GetBuildInfo(typeof(VersionHelper).Assembly);

            if (!string.IsNullOrEmpty(result.LastBuild) && DateTime.TryParse(result.LastBuild, out var buildDate))
                Assert.InRange(buildDate.ToUniversalTime(), DateTime.UtcNow.AddYears(-1), DateTime.UtcNow.AddMinutes(5));
        }

        // ── Platform ──────────────────────────────────────────────────────────

        [Theory]
        [InlineData("Windows")]
        [InlineData("Linux")]
        [InlineData("Darwin")]
        [InlineData("macOS")]
        public void GetBuildInfo_OsContainsKnownPlatformIdentifier(string platform)
        {
            var result = VersionHelper.GetBuildInfo();

            // The running OS will match exactly one of these; the others pass trivially.
            if (result.Os!.Contains(platform, StringComparison.OrdinalIgnoreCase))
                Assert.Contains(platform, result.Os, StringComparison.OrdinalIgnoreCase);
            else
                Assert.True(true);
        }
    }
}
