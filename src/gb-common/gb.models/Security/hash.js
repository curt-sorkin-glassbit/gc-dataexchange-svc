/**
 * FNV-1a 32-bit hash — signed and unsigned variants.
 *
 * CROSS-PLATFORM NOTE: This file is the JavaScript counterpart of HashFnv32u.cs.
 * Both implementations operate on the low byte of each UTF-16 code unit so that
 * the same string produces the same hash value on both sides. This is intentional
 * and is used for tamper detection: hash a value in JS before sending it, then
 * re-hash it in .NET and compare.
 *
 * Requirements:
 *   - Math.imul()  — available in all modern browsers and Node >= 0.12
 *   - >>> 0        — unsigned right-shift forces unsigned 32-bit interpretation
 *
 * Do NOT switch to TextEncoder / UTF-8 bytes without updating HashFnv32u.cs
 * in lockstep, as that would break the cross-platform hash comparison.
 */

const FNV_OFFSET_32 = 0x811c9dc5; // 2166136261
const FNV_PRIME_32  = 0x01000193; // 16777619

/**
 * FNV-1a unsigned 32-bit hash.
 * Matches GlassbitHasher.HashFnv32u() in HashFnv32u.cs.
 *
 * @param {string} str
 * @returns {number} Unsigned 32-bit integer (0 – 4294967295)
 */
function hashFnv32u(str) {
    let hash = FNV_OFFSET_32;
    for (let i = 0; i < str.length; i++) {
        // Low byte of each UTF-16 code unit — matches (char & 0xFF) in .NET.
        hash ^= str.charCodeAt(i) & 0xFF;
        // Math.imul gives correct C-style 32-bit integer multiply with overflow wrapping.
        // >>> 0 keeps hash as an unsigned 32-bit value for the next XOR step.
        hash = Math.imul(hash, FNV_PRIME_32) >>> 0;
    }
    return hash >>> 0;
}

/**
 * FNV-1a signed 32-bit hash.
 * Matches GlassbitHasher.HashFnv32s() in HashFnv32u.cs.
 * Use this variant when comparing against values stored in SQL Server INT columns.
 *
 * @param {string} str
 * @returns {number} Signed 32-bit integer (-2147483648 – 2147483647)
 */
function hashFnv32s(str) {
    return hashFnv32u(str) | 0; // | 0 reinterprets as signed 32-bit
}

// ── Export (supports both ES modules and CommonJS / browser globals) ──────────

if (typeof module !== 'undefined' && module.exports) {
    module.exports = { hashFnv32u, hashFnv32s };
} else if (typeof window !== 'undefined') {
    window.hashFnv32u = hashFnv32u;
    window.hashFnv32s = hashFnv32s;
}
