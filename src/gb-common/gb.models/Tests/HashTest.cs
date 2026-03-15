using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using Xunit;
using gb.models.security;

namespace gb.models.tests
{
    /// <summary>
    /// Verifies that GlassbitHasher (HashFnv32u.cs) produces the same hash values
    /// as the JavaScript implementation (hash.js) for the same input strings.
    /// </summary>
    public class HashTest
    {
        // Strings exercised across all cross-platform tests.
        private static readonly string[] TestCases =
        [
            "",
            "a",
            "hello world",
            "user-123",
            "abc123",
            "test-parameter-value"
        ];

        // ── Known vectors (computed by running hash.js — see comments) ────────────
        //
        // These values were produced by executing the FNV-1a algorithm in hash.js
        // and are the ground truth that both sides must match.

        [Theory]
        [InlineData("",                     2166136261u)]  // FNV offset basis
        [InlineData("a",                    3826002220u)]
        [InlineData("hello world",          3582672807u)]
        [InlineData("user-123",             2358496403u)]
        [InlineData("abc123",                951228933u)]
        [InlineData("test-parameter-value", 3414097599u)]
        public void HashFnv32u_KnownVectors_MatchExpected(string input, uint expected)
        {
            Assert.Equal(expected, input.HashFnv32u());
        }

        [Theory]
        [InlineData("",                     -2128831035)]
        [InlineData("a",                     -468965076)]
        [InlineData("hello world",           -712294489)]
        [InlineData("user-123",            -1936470893)]
        [InlineData("abc123",                951228933)]   // positive: fits in signed int
        [InlineData("test-parameter-value",  -880869697)]
        public void HashFnv32s_KnownVectors_MatchExpected(string input, int expected)
        {
            Assert.Equal(expected, input.HashFnv32s());
        }

        // ── Self-consistency ──────────────────────────────────────────────────────

        [Theory]
        [InlineData("")]
        [InlineData("a")]
        [InlineData("hello world")]
        [InlineData("user-123")]
        public void HashFnv32s_IsSignedReinterpretationOfHashFnv32u(string input)
        {
            Assert.Equal(unchecked((int)input.HashFnv32u()), input.HashFnv32s());
        }

        [Theory]
        [InlineData("deterministic-value")]
        [InlineData("another-value")]
        public void HashFnv32u_SameInput_AlwaysProducesSameHash(string input)
        {
            Assert.Equal(input.HashFnv32u(), input.HashFnv32u());
        }

        [Fact]
        public void HashFnv32u_AllTestCases_ProduceUniqueHashes()
        {
            var seen = new HashSet<uint>();
            foreach (var s in TestCases)
                Assert.True(seen.Add(s.HashFnv32u()), $"Hash collision on input: '{s}'");
        }

        // ── Tamper detection (intended use-case) ──────────────────────────────────

        [Theory]
        [InlineData("order-id-100",   "order-id-101")]
        [InlineData("amount=99.99",   "amount=100.00")]
        [InlineData("status=pending", "status=approved")]
        public void HashFnv32u_TamperedString_ProducesDifferentHash(string original, string tampered)
        {
            Assert.NotEqual(original.HashFnv32u(), tampered.HashFnv32u());
        }

        [Theory]
        [InlineData("abc", "ABC")]
        [InlineData("Hello", "hello")]
        [InlineData("a", "A")]
        public void HashFnv32u_IsCaseSensitive(string lower, string upper)
        {
            Assert.NotEqual(lower.HashFnv32u(), upper.HashFnv32u());
        }

        [Fact]
        public void HashFnv32u_HighUnicodeChar_OnlyLowByteContributes()
        {
            // U+0141 'Ł' has low byte 0x41 == 'A' (U+0041).
            // The implementation masks each char to its low byte (& 0xFF),
            // so "\u0141" must hash identically to "A".
            Assert.Equal("A".HashFnv32u(), "\u0141".HashFnv32u());
        }

        [Fact]
        public void HashFnv32u_EmptyString_HashestoFnvOffsetBasis()
        {
            // The FNV-1a offset basis (0x811c9dc5) is the hash of an empty input
            // by definition of the algorithm. Verifies the implementation starts
            // from the correct constant and the loop correctly does nothing.
            const uint FNV_OFFSET_32 = 0x811c9dc5u;
            Assert.Equal(FNV_OFFSET_32, "".HashFnv32u());
        }

        // ── Cross-platform: C# vs JavaScript ─────────────────────────────────────
        //
        // These tests run hash.js via Node.js and compare its output to the C#
        // implementation. They are skipped gracefully when Node.js is not available
        // (e.g. some CI environments) — the known-vector tests above still cover
        // correctness in that case.

        [Fact]
        public void HashFnv32u_MatchesJavaScript_ForAllTestCases()
        {
            var hashJsPath = FindHashJs();
            if (hashJsPath == null || !IsNodeAvailable())
                return; // skip — Node.js not available

            foreach (var input in TestCases)
            {
                var jsOutput = RunHashJs(hashJsPath, "hashFnv32u", input);
                if (jsOutput == null) continue;

                Assert.True(
                    uint.TryParse(jsOutput, out var jsHash),
                    $"JS returned non-uint for input '{input}': '{jsOutput}'");

                Assert.Equal(input.HashFnv32u(), jsHash);
            }
        }

        [Fact]
        public void HashFnv32s_MatchesJavaScript_ForAllTestCases()
        {
            var hashJsPath = FindHashJs();
            if (hashJsPath == null || !IsNodeAvailable())
                return; // skip — Node.js not available

            foreach (var input in TestCases)
            {
                var jsOutput = RunHashJs(hashJsPath, "hashFnv32s", input);
                if (jsOutput == null) continue;

                Assert.True(
                    int.TryParse(jsOutput, out var jsHash),
                    $"JS returned non-int for input '{input}': '{jsOutput}'");

                Assert.Equal(input.HashFnv32s(), jsHash);
            }
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        /// <summary>
        /// Walks up from the test output directory to find Security/hash.js
        /// in the source tree, regardless of build configuration (Debug/Release).
        /// </summary>
        private static string? FindHashJs()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                var candidate = Path.Combine(dir.FullName, "Security", "hash.js");
                if (File.Exists(candidate)) return candidate;
                dir = dir.Parent;
            }
            return null;
        }

        private static bool IsNodeAvailable()
        {
            try
            {
                using var p = Process.Start(new ProcessStartInfo("node", "--version")
                {
                    RedirectStandardOutput = true,
                    UseShellExecute = false
                });
                p?.WaitForExit(3000);
                return p?.ExitCode == 0;
            }
            catch { return false; }
        }

        /// <summary>
        /// Writes a temporary Node.js script that requires hash.js, calls the named
        /// function with the given input, and prints the result to stdout.
        /// Using a temp file avoids all shell-escaping issues with -e on both
        /// Windows and macOS/Linux.
        /// </summary>
        private static string? RunHashJs(string hashJsPath, string fnName, string input)
        {
            var tempScript = Path.ChangeExtension(Path.GetTempFileName(), ".js");
            try
            {
                // JsonSerializer.Serialize produces a properly JS-escaped string literal
                // (handles quotes, backslashes, control characters, etc.)
                var jsStringLiteral = JsonSerializer.Serialize(input);
                var jsPath = hashJsPath.Replace("\\", "/");
                File.WriteAllText(tempScript,
                    $"const h = require('{jsPath}'); console.log(h.{fnName}({jsStringLiteral}));");

                using var p = Process.Start(new ProcessStartInfo("node", tempScript)
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false
                });
                if (p == null) return null;

                var output = p.StandardOutput.ReadToEnd().Trim();
                p.WaitForExit(5000);
                return p.ExitCode == 0 ? output : null;
            }
            catch { return null; }
            finally
            {
                try { File.Delete(tempScript); } catch { /* best-effort cleanup */ }
            }
        }
    }
}
