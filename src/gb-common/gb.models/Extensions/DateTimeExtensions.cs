namespace gb.models.extensions
{
    public static class DateTimeExtensions
    {
        private const string ISO8601_FORMAT      = "yyyy-MM-ddTHH:mm:ssK";
        private const string ISO8601_TIME_FORMAT = "HH:mm:ss";

        public static string ToIso8601(this DateTime dt)
        {
            // Unspecified kind produces no offset with the K specifier, making the
            // timestamp ambiguous. Treat it as UTC so the result is always unambiguous.
            if (dt.Kind == DateTimeKind.Unspecified)
                dt = DateTime.SpecifyKind(dt, DateTimeKind.Utc);

            return dt.ToString(ISO8601_FORMAT);
        }

        public static string ToIso8601(this DateTimeOffset dto)
        {
            return dto.ToString(ISO8601_FORMAT);
        }

        public static string ToIso8601(this TimeOnly t)
        {
            return t.ToString(ISO8601_TIME_FORMAT);
        }
    }
}
