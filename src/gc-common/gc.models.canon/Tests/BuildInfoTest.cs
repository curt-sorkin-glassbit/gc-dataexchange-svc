using gc.models.canon.telemetry;
using Xunit;

namespace gc.models.canon.tests
{
    public class BuildInfoTest
    {
        [Fact]
        public void Create_SetsAllProperties()
        {
            var info = BuildInfo.Create("linux-x64", "10.0.0", "6.02.01", "20250101120000");

            Assert.Equal("linux-x64", info.Os);
            Assert.Equal("10.0.0", info.CoreVersion);
            Assert.Equal("6.02.01", info.AppVersion);
            Assert.Equal("20250101120000", info.LastBuild);
        }

        [Fact]
        public void DefaultConstructor_AllPropertiesNull()
        {
            var info = new BuildInfo();

            Assert.Null(info.Os);
            Assert.Null(info.CoreVersion);
            Assert.Null(info.AppVersion);
            Assert.Null(info.LastBuild);
        }

        [Fact]
        public void Create_WithEmptyStrings_SetsEmptyValues()
        {
            var info = BuildInfo.Create("", "", "", "");

            Assert.Equal("", info.Os);
            Assert.Equal("", info.CoreVersion);
            Assert.Equal("", info.AppVersion);
            Assert.Equal("", info.LastBuild);
        }
    }
}
