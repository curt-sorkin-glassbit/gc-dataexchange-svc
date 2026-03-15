using gc.models.canon.results;
using Xunit;

namespace gc.models.canon.tests
{
    public class DbResultTest
    {
        // ── Create with defaults ──────────────────────────────────────────────

        [Fact]
        public void Create_WithDefaults_HasNoError()
        {
            var result = DbResult<string>.Create("hello", "Ok");

            Assert.Equal("hello", result.Data);
            Assert.Equal("Ok", result.Status);
            Assert.False(result.HasError);
            Assert.False(result.IsRecordNotFound);
            Assert.Empty(result.Messages);
        }

        // ── Create with error ─────────────────────────────────────────────────

        [Fact]
        public void Create_WithError_SetsErrorFlags()
        {
            var messages = new List<string> { "Something went wrong", "Details here" };
            var result = DbResult<int>.Create(0, "Exception", hasError: true, messages: messages);

            Assert.Equal(0, result.Data);
            Assert.Equal("Exception", result.Status);
            Assert.True(result.HasError);
            Assert.False(result.IsRecordNotFound);
            Assert.Equal(2, result.Messages.Count);
            Assert.Equal("Something went wrong", result.Messages[0]);
        }

        // ── Create with RecordNotFound ────────────────────────────────────────

        [Fact]
        public void Create_RecordNotFound_SetsFlag()
        {
            var result = DbResult<string>.Create(
                default!, "RecordNotFound", hasError: true,
                messages: new List<string> { "No Record found" },
                isRecordNotFound: true);

            Assert.True(result.HasError);
            Assert.True(result.IsRecordNotFound);
            Assert.Equal("RecordNotFound", result.Status);
        }

        // ── Null messages defaults to empty list ──────────────────────────────

        [Fact]
        public void Create_NullMessages_DefaultsToEmptyList()
        {
            var result = DbResult<string>.Create("data", "Ok", messages: null);

            Assert.NotNull(result.Messages);
            Assert.Empty(result.Messages);
        }

        // ── Default constructor ───────────────────────────────────────────────

        [Fact]
        public void DefaultConstructor_InitializesDefaults()
        {
            var result = new DbResult<string> { Status = "Ok" };

            Assert.Null(result.Data);
            Assert.Equal("Ok", result.Status);
            Assert.False(result.HasError);
            Assert.False(result.IsRecordNotFound);
            Assert.Empty(result.Messages);
        }

        // ── Works with complex types ──────────────────────────────────────────

        [Fact]
        public void Create_WithComplexType_StoresData()
        {
            var list = new List<string> { "a", "b", "c" };
            var result = DbResult<List<string>>.Create(list, "Ok");

            Assert.Equal(3, result.Data!.Count);
            Assert.Equal("a", result.Data[0]);
        }
    }
}
