using Xunit;
using gb.models.extensions;

namespace gb.models.tests;

public class StringExtensionsTest
{
    // ── IsBoolString ────────────────────────────────────────────────────────

    [Theory]
    [InlineData("true")]
    [InlineData("True")]
    [InlineData("t")]
    [InlineData("yes")]
    [InlineData("y")]
    [InlineData("1")]
    [InlineData("false")]
    [InlineData("False")]
    [InlineData("f")]
    [InlineData("no")]
    [InlineData("n")]
    [InlineData("0")]
    [InlineData("-1")]
    public void IsBoolString_ValidBoolStrings_ReturnsTrue(string input)
    {
        Assert.True(input.IsBoolString());
    }

    [Theory]
    [InlineData("maybe")]
    [InlineData("2")]
    [InlineData("")]
    [InlineData("yep")]
    public void IsBoolString_InvalidStrings_ReturnsFalse(string input)
    {
        Assert.False(input.IsBoolString());
    }

    // ── IsTrueBoolString ────────────────────────────────────────────────────

    [Theory]
    [InlineData("true")]
    [InlineData("TRUE")]
    [InlineData("True")]
    [InlineData("t")]
    [InlineData("T")]
    [InlineData("yes")]
    [InlineData("YES")]
    [InlineData("y")]
    [InlineData("Y")]
    [InlineData("1")]
    public void IsTrueBoolString_TrueValues_ReturnsTrue(string input)
    {
        Assert.True(input.IsTrueBoolString());
    }

    [Theory]
    [InlineData("  true  ")]
    [InlineData(" y ")]
    [InlineData("  1  ")]
    public void IsTrueBoolString_WithWhitespace_ReturnsTrue(string input)
    {
        Assert.True(input.IsTrueBoolString());
    }

    [Theory]
    [InlineData("false")]
    [InlineData("no")]
    [InlineData("0")]
    [InlineData("")]
    [InlineData("maybe")]
    public void IsTrueBoolString_NonTrueValues_ReturnsFalse(string input)
    {
        Assert.False(input.IsTrueBoolString());
    }

    // ── IsFalseBoolString ───────────────────────────────────────────────────

    [Theory]
    [InlineData("false")]
    [InlineData("FALSE")]
    [InlineData("False")]
    [InlineData("f")]
    [InlineData("F")]
    [InlineData("no")]
    [InlineData("NO")]
    [InlineData("n")]
    [InlineData("N")]
    [InlineData("0")]
    [InlineData("-1")]
    public void IsFalseBoolString_FalseValues_ReturnsTrue(string input)
    {
        Assert.True(input.IsFalseBoolString());
    }

    [Theory]
    [InlineData("  false  ")]
    [InlineData(" n ")]
    [InlineData("  0  ")]
    public void IsFalseBoolString_WithWhitespace_ReturnsTrue(string input)
    {
        Assert.True(input.IsFalseBoolString());
    }

    [Theory]
    [InlineData("true")]
    [InlineData("yes")]
    [InlineData("")]
    [InlineData("nope")]
    public void IsFalseBoolString_NonFalseValues_ReturnsFalse(string input)
    {
        Assert.False(input.IsFalseBoolString());
    }

    // ── SafeSubstring ───────────────────────────────────────────────────────

    [Fact]
    public void SafeSubstring_NormalRange_ReturnsSubstring()
    {
        Assert.Equal("llo", "hello".SafeSubstring(2, 3));
    }

    [Fact]
    public void SafeSubstring_LengthExceedsString_ReturnsTruncated()
    {
        Assert.Equal("lo", "hello".SafeSubstring(3, 100));
    }

    [Fact]
    public void SafeSubstring_StartBeyondLength_ReturnsEmpty()
    {
        Assert.Equal("", "hi".SafeSubstring(10, 5));
    }

    [Fact]
    public void SafeSubstring_NullString_ReturnsEmpty()
    {
        string? s = null;
        Assert.Equal("", s!.SafeSubstring(0, 5));
    }

    [Fact]
    public void SafeSubstring_ZeroLength_ReturnsEmpty()
    {
        Assert.Equal("", "hello".SafeSubstring(0, 0));
    }

    // ── Right ───────────────────────────────────────────────────────────────

    [Fact]
    public void Right_ShorterThanMax_ReturnsFullString()
    {
        Assert.Equal("hello", "hello".Right(10));
    }

    [Fact]
    public void Right_LongerThanMax_ReturnsRightPortion()
    {
        Assert.Equal("lo", "hello".Right(2));
    }

    [Fact]
    public void Right_ExactLength_ReturnsFullString()
    {
        Assert.Equal("hello", "hello".Right(5));
    }

    [Fact]
    public void Right_EmptyString_ReturnsEmpty()
    {
        Assert.Equal("", "".Right(5));
    }

    [Fact]
    public void Right_NullString_ReturnsEmpty()
    {
        string? s = null;
        Assert.Equal("", s!.Right(5));
    }

    // ── Left ────────────────────────────────────────────────────────────────

    [Fact]
    public void Left_ShorterThanMax_ReturnsFullString()
    {
        Assert.Equal("hi", "hi".Left(10));
    }

    [Fact]
    public void Left_LongerThanMax_ReturnsLeftPortion()
    {
        Assert.Equal("he", "hello".Left(2));
    }

    [Fact]
    public void Left_ExactLength_ReturnsFullString()
    {
        Assert.Equal("hello", "hello".Left(5));
    }

    [Fact]
    public void Left_ZeroLength_ReturnsEmpty()
    {
        Assert.Equal("", "hello".Left(0));
    }

    [Fact]
    public void Left_EmptyString_ReturnsEmpty()
    {
        Assert.Equal("", "".Left(5));
    }

    // ── Pad ─────────────────────────────────────────────────────────────────

    [Fact]
    public void Pad_ShorterThanPadLength_PadsLeft()
    {
        Assert.Equal("007", "7".Pad('0', 3));
    }

    [Fact]
    public void Pad_ExactPadLength_ReturnsUnchanged()
    {
        Assert.Equal("abc", "abc".Pad('0', 3));
    }

    [Fact]
    public void Pad_LongerThanPadLength_ReturnsUnchanged()
    {
        Assert.Equal("abcdef", "abcdef".Pad('0', 3));
    }

    [Fact]
    public void Pad_EmptyString_PadsEntirely()
    {
        Assert.Equal("000", "".Pad('0', 3));
    }

    // ── LastInstance ────────────────────────────────────────────────────────

    [Fact]
    public void LastInstance_MultipleDelims_ReturnsLast()
    {
        Assert.Equal("txt", "file.name.txt".LastInstance('.'));
    }

    [Fact]
    public void LastInstance_SingleSegment_ReturnsWholeString()
    {
        Assert.Equal("hello", "hello".LastInstance('.'));
    }

    [Fact]
    public void LastInstance_TrailingDelim_ReturnsEmpty()
    {
        Assert.Equal("", "hello.".LastInstance('.'));
    }

    // ── SplitToList ────────────────────────────────────────────────────────

    [Fact]
    public void SplitToList_CommaSeparated_SplitsCorrectly()
    {
        var result = "a,b,c".SplitToList(',');

        Assert.Equal(3, result.Count);
        Assert.Equal("a", result[0]);
        Assert.Equal("b", result[1]);
        Assert.Equal("c", result[2]);
    }

    [Fact]
    public void SplitToList_NoDelimiter_ReturnsSingleItem()
    {
        var result = "hello".SplitToList(',');

        Assert.Single(result);
        Assert.Equal("hello", result[0]);
    }

    // ── JoinStringList ─────────────────────────────────────────────────────

    [Fact]
    public void JoinStringList_WithDelimiter_JoinsCorrectly()
    {
        var list = new List<string> { "a", "b", "c" };

        Assert.Equal("a,b,c", list.JoinStringList(","));
    }

    [Fact]
    public void JoinStringList_NoDelimiter_ConcatenatesAll()
    {
        var list = new List<string> { "a", "b", "c" };

        Assert.Equal("abc", list.JoinStringList());
    }

    [Fact]
    public void JoinStringList_EmptyList_ReturnsEmpty()
    {
        var list = new List<string>();

        Assert.Equal("", list.JoinStringList(","));
    }

    // ── Reverse ────────────────────────────────────────────────────────────

    [Fact]
    public void Reverse_NormalString_ReversesCharacters()
    {
        Assert.Equal("olleh", "hello".Reverse());
    }

    [Fact]
    public void Reverse_SingleChar_ReturnsSame()
    {
        Assert.Equal("a", "a".Reverse());
    }

    [Fact]
    public void Reverse_EmptyString_ReturnsEmpty()
    {
        Assert.Equal("", "".Reverse());
    }

    [Fact]
    public void Reverse_Palindrome_ReturnsSame()
    {
        Assert.Equal("racecar", "racecar".Reverse());
    }

    // ── ExtractAllDigits ───────────────────────────────────────────────────

    [Fact]
    public void ExtractAllDigits_MixedString_ReturnsOnlyDigits()
    {
        Assert.Equal("123", "a1b2c3".ExtractAllDigits());
    }

    [Fact]
    public void ExtractAllDigits_NoDigits_ReturnsEmpty()
    {
        Assert.Equal("", "hello".ExtractAllDigits());
    }

    [Fact]
    public void ExtractAllDigits_AllDigits_ReturnsAll()
    {
        Assert.Equal("12345", "12345".ExtractAllDigits());
    }

    [Fact]
    public void ExtractAllDigits_EmptyString_ReturnsEmpty()
    {
        Assert.Equal("", "".ExtractAllDigits());
    }

    [Fact]
    public void ExtractAllDigits_PhoneNumber_ExtractsDigits()
    {
        Assert.Equal("5551234567", "(555) 123-4567".ExtractAllDigits());
    }

    // ── ReduceToSingleDigit ────────────────────────────────────────────────

    [Theory]
    [InlineData(0, 0)]
    [InlineData(5, 5)]
    [InlineData(9, 9)]
    [InlineData(10, 1)]      // 1+0 = 1
    [InlineData(18, 9)]      // 1+8 = 9
    [InlineData(19, 1)]      // 1+9 = 10 → 1+0 = 1
    [InlineData(99, 9)]      // 9+9 = 18 → 1+8 = 9
    [InlineData(123, 6)]     // 1+2+3 = 6
    [InlineData(9999, 9)]
    public void ReduceToSingleDigit_ReturnsDigitalRoot(long input, long expected)
    {
        Assert.Equal(expected, input.ReduceToSingleDigit());
    }

    // ── ToEnumedList ───────────────────────────────────────────────────────

    [Fact]
    public void ToEnumedList_ConvertsToList()
    {
        IEnumerable<string> source = new[] { "a", "b", "c" };

        var result = source.ToEnumedList();

        Assert.IsType<List<string>>(result);
        Assert.Equal(3, result.Count);
    }
}
