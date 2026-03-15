namespace gb.models.extensions
{

    public static class StringExtensions
    {

        public static bool IsBoolString(this string? str)
        {
            if (string.IsNullOrEmpty(str)) return false;
            return str.IsTrueBoolString() || str.IsFalseBoolString();
        }

        public static bool IsTrueBoolString(this string? str)
        {
            if (string.IsNullOrEmpty(str)) return false;
            var testStr = str.ToLower().Trim();
            string[] values = { "true", "t", "yes", "y", "1" };
            return values.Contains(testStr);
        }

        public static bool IsFalseBoolString(this string? str)
        {
            if (string.IsNullOrEmpty(str)) return false;
            var testStr = str.ToLower().Trim();
            string[] values = { "false", "f", "no", "n", "0", "-1" };
            return values.Contains(testStr);
        }

        public static List<string> ToEnumedList(this IEnumerable<string> strings)
        {
            return strings.ToList();
        }

        public static string SafeSubstring(this string? value, int startIndex, int length)
        {
            var s = value ?? string.Empty;
            if (startIndex >= s.Length) return string.Empty;
            return s.Substring(startIndex, Math.Min(length, s.Length - startIndex));
        }

        public static string Right(this string? sValue, int iMaxLength)
        {
            if (string.IsNullOrEmpty(sValue)) return string.Empty;
            if (sValue.Length <= iMaxLength) return sValue;
            return sValue.Substring(sValue.Length - iMaxLength, iMaxLength);
        }

        public static string Left(this string? s, int lenFromLeft)
        {
            if (string.IsNullOrEmpty(s) || lenFromLeft == 0) return string.Empty;
            if (s.Length <= lenFromLeft) return s;
            return s.Substring(0, lenFromLeft);
        }

        public static string Pad(this string? s, char padChar, int padLength)
        {
            s ??= string.Empty;
            if (s.Length >= padLength) return s;
            return s.PadLeft(padLength, padChar);
        }

        public static string LastInstance(this string? concatString, char delimChar)
        {
            if (string.IsNullOrEmpty(concatString)) return string.Empty;
            var list = concatString.SplitToList(delimChar);
            return list[list.Count - 1];
        }

        public static List<string> SplitToList(this string splitString, char delimChar)
        {
            return new List<string>(splitString.Split(delimChar));
        }

        public static string JoinStringList(this List<string> stringList, string delimString = "")
        {
            return string.Join(delimString, stringList);
        }

        public static string Reverse(this string? srcString)
        {
            if (string.IsNullOrEmpty(srcString)) return string.Empty;
            char[] charArray = srcString.ToCharArray();
            Array.Reverse(charArray);
            return new string(charArray);
        }

        public static string ExtractAllDigits(this string? srcString)
        {
            if (string.IsNullOrEmpty(srcString)) return string.Empty;
            return new string(srcString.Where(char.IsDigit).ToArray());
        }

        public static long ReduceToSingleDigit(this long n)
        {
            if (n == 0) return 0;
            return (n % 9 == 0) ? 9 : (n % 9);
        }

    }
}
