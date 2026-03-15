using System;

namespace gb.models.security
{
    // FNV-1a 32-bit hash — signed and unsigned variants.
    //
    // CROSS-PLATFORM NOTE: This implementation intentionally matches the
    // JavaScript implementation in hash.js. Both operate on the low byte of
    // each UTF-16 code unit (charCodeAt(i) & 0xFF in JS; char & 0xFF in .NET).
    // Do NOT switch to UTF-8 byte encoding without updating hash.js in lockstep,
    // as that would break the tamper-detection check.
    public static class GlassbitHasher
    {
        private const uint FNV_OFFSET_32 = 0x811c9dc5;  // 2166136261
        private const uint FNV_PRIME_32  = 0x01000193;  // 16777619

        /// <summary>
        /// FNV-1a unsigned 32-bit hash. Matches the JavaScript hashFnv32u() in hash.js.
        /// </summary>
        public static uint HashFnv32u(this string s)
        {
            uint hash = FNV_OFFSET_32;
            for (int i = 0; i < s.Length; i++)
            {
                // Low byte of each UTF-16 code unit — matches charCodeAt(i) & 0xFF in JS.
                hash ^= (byte)(s[i] & 0xFF);
                hash = unchecked(hash * FNV_PRIME_32);
            }
            return hash;
        }

        /// <summary>
        /// FNV-1a signed 32-bit hash. Use this variant when storing in SQL Server INT columns.
        /// Matches the JavaScript hashFnv32s() in hash.js.
        /// </summary>
        public static int HashFnv32s(this string s) => unchecked((int)s.HashFnv32u());
    }
}
