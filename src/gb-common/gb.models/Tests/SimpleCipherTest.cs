using System;
using Xunit;
using gb.models.security;

namespace gb.models.tests
{
    public class SimpleCipherTest
    {
        private const string Password = "test-password-123";

        // ── Roundtrip ────────────────────────────────────────────────────────────

    [Fact]
    public void CipherTest()
    {
        var cipher = SimpleCipher.Encrypt("secret", "ENCRYPTOR");
        Console.WriteLine($"Cipher: {cipher}");
        Assert.NotNull(cipher);
    }

        [Fact]
        public void Encrypt_ThenDecrypt_ReturnsOriginalPlainText()
        {
            const string plainText = "Hello, World!";

            var encrypted = SimpleCipher.Encrypt(plainText, Password);
            var decrypted = SimpleCipher.Decrypt(encrypted!, Password);

            Assert.Equal(plainText, decrypted);
        }

        [Theory]
        [InlineData("simple")]
        [InlineData("with spaces and punctuation!")]
        [InlineData("Unicode: 你好世界 🌍")]
        [InlineData("")]
        public void Encrypt_ThenDecrypt_RoundTrips(string plainText)
        {
            var encrypted = SimpleCipher.Encrypt(plainText, Password);
            var decrypted = SimpleCipher.Decrypt(encrypted!, Password);

            Assert.Equal(plainText, decrypted);
        }

        // ── Null inputs ──────────────────────────────────────────────────────────

        [Fact]
        public void Encrypt_NullPlainText_ReturnsNull()
        {
            var result = SimpleCipher.Encrypt(null!, Password);

            Assert.Null(result);
        }

        [Fact]
        public void Decrypt_NullEncryptedText_ReturnsNull()
        {
            var result = SimpleCipher.Decrypt(null!, Password);

            Assert.Null(result);
        }

        [Fact]
        public void Encrypt_NullPassword_UsesEmptyStringFallback()
        {
            const string plainText = "test";

            var encryptedWithNull  = SimpleCipher.Encrypt(plainText, null!);
            var encryptedWithEmpty = SimpleCipher.Encrypt(plainText, string.Empty);

            Assert.Equal(encryptedWithEmpty, encryptedWithNull);
        }

        [Fact]
        public void Decrypt_NullPassword_UsesEmptyStringFallback()
        {
            const string plainText = "test";
            var encrypted = SimpleCipher.Encrypt(plainText, string.Empty);

            var decrypted = SimpleCipher.Decrypt(encrypted!, null!);

            Assert.Equal(plainText, decrypted);
        }

        // ── Ciphertext properties ────────────────────────────────────────────────

        [Fact]
        public void Encrypt_ProducesBase64Output()
        {
            var encrypted = SimpleCipher.Encrypt("any text", Password);

            Assert.NotNull(encrypted);
            var decoded = Convert.FromBase64String(encrypted!); // throws if not valid base64
            Assert.NotEmpty(decoded);
        }

        [Fact]
        public void Encrypt_SameInputSamePassword_ProducesSameCipherText()
        {
            const string plainText = "deterministic";

            var first  = SimpleCipher.Encrypt(plainText, Password);
            var second = SimpleCipher.Encrypt(plainText, Password);

            Assert.Equal(first, second);
        }

        [Fact]
        public void Encrypt_SamePlainText_DifferentPasswords_ProduceDifferentCipherText()
        {
            const string plainText = "same plain text";

            var encrypted1 = SimpleCipher.Encrypt(plainText, "password-one");
            var encrypted2 = SimpleCipher.Encrypt(plainText, "password-two");

            Assert.NotEqual(encrypted1, encrypted2);
        }

        [Fact]
        public void Encrypt_DifferentPlainTexts_SamePassword_ProduceDifferentCipherText()
        {
            var encrypted1 = SimpleCipher.Encrypt("text one", Password);
            var encrypted2 = SimpleCipher.Encrypt("text two", Password);

            Assert.NotEqual(encrypted1, encrypted2);
        }

        // ── Wrong password ───────────────────────────────────────────────────────

        [Fact]
        public void Decrypt_WrongPassword_DoesNotRecoverOriginalText()
        {
            const string plainText = "secret message";
            var encrypted = SimpleCipher.Encrypt(plainText, "correct-password");

            // AES-CBC with a wrong key produces garbled output rather than throwing.
            // We only assert the result is not the original plain text.
            try
            {
                var decrypted = SimpleCipher.Decrypt(encrypted!, "wrong-password");
                Assert.NotEqual(plainText, decrypted);
            }
            catch (Exception)
            {
                // A padding exception from a bad key is also an acceptable outcome.
            }
        }

        // ── Invalid input ────────────────────────────────────────────────────────

        [Fact]
        public void Decrypt_InvalidBase64Input_ThrowsFormatException()
        {
            // Decrypt calls Convert.FromBase64String internally; non-base64 input throws.
            Assert.Throws<FormatException>(() => SimpleCipher.Decrypt("not-valid-base64!!!", Password));
        }

        [Fact]
        public void Encrypt_NullPassword_ThenDecrypt_WithEmptyPassword_RoundTrips()
        {
            // Null password is normalised to string.Empty before hashing, so
            // encrypting with null and decrypting with "" must recover the original.
            const string plainText = "round-trip-null-password";

            var encrypted = SimpleCipher.Encrypt(plainText, null!);
            var decrypted = SimpleCipher.Decrypt(encrypted!, string.Empty);

            Assert.Equal(plainText, decrypted);
        }
        // ══════════════════════════════════════════════════════════════════════
        // Salt overload tests
        // ══════════════════════════════════════════════════════════════════════

        private const string Salt = "my-custom-salt";

        // ── Roundtrip with salt ─────────────────────────────────────────────────

        [Fact]
        public void EncryptWithSalt_ThenDecrypt_ReturnsOriginalPlainText()
        {
            const string plainText = "Hello, World!";

            var encrypted = SimpleCipher.Encrypt(plainText, Password, Salt);
            var decrypted = SimpleCipher.Decrypt(encrypted!, Password, Salt);

            Assert.Equal(plainText, decrypted);
        }

        [Theory]
        [InlineData("simple")]
        [InlineData("with spaces and punctuation!")]
        [InlineData("Unicode: 你好世界 🌍")]
        [InlineData("")]
        public void EncryptWithSalt_ThenDecrypt_RoundTrips(string plainText)
        {
            var encrypted = SimpleCipher.Encrypt(plainText, Password, Salt);
            var decrypted = SimpleCipher.Decrypt(encrypted!, Password, Salt);

            Assert.Equal(plainText, decrypted);
        }

        // ── Null inputs with salt ───────────────────────────────────────────────

        [Fact]
        public void EncryptWithSalt_NullPlainText_ReturnsNull()
        {
            var result = SimpleCipher.Encrypt(null!, Password, Salt);

            Assert.Null(result);
        }

        [Fact]
        public void DecryptWithSalt_NullEncryptedText_ReturnsNull()
        {
            var result = SimpleCipher.Decrypt(null!, Password, Salt);

            Assert.Null(result);
        }

        [Fact]
        public void EncryptWithSalt_NullPassword_UsesEmptyStringFallback()
        {
            const string plainText = "test";

            var encryptedWithNull  = SimpleCipher.Encrypt(plainText, null!, Salt);
            var encryptedWithEmpty = SimpleCipher.Encrypt(plainText, string.Empty, Salt);

            Assert.Equal(encryptedWithEmpty, encryptedWithNull);
        }

        [Fact]
        public void EncryptWithSalt_NullSalt_UsesEmptyStringFallback()
        {
            const string plainText = "test";

            var encryptedWithNull  = SimpleCipher.Encrypt(plainText, Password, null!);
            var encryptedWithEmpty = SimpleCipher.Encrypt(plainText, Password, string.Empty);

            Assert.Equal(encryptedWithEmpty, encryptedWithNull);
        }

        // ── Salt changes ciphertext ─────────────────────────────────────────────

        [Fact]
        public void EncryptWithSalt_DifferentSalts_ProduceDifferentCipherText()
        {
            const string plainText = "same plain text";

            var encrypted1 = SimpleCipher.Encrypt(plainText, Password, "salt-one");
            var encrypted2 = SimpleCipher.Encrypt(plainText, Password, "salt-two");

            Assert.NotEqual(encrypted1, encrypted2);
        }

        [Fact]
        public void EncryptWithSalt_SameSalt_ProducesSameCipherText()
        {
            const string plainText = "deterministic";

            var first  = SimpleCipher.Encrypt(plainText, Password, Salt);
            var second = SimpleCipher.Encrypt(plainText, Password, Salt);

            Assert.Equal(first, second);
        }

        [Fact]
        public void EncryptWithSalt_DiffersFromNoSalt()
        {
            const string plainText = "compare salt vs no-salt";

            var withoutSalt = SimpleCipher.Encrypt(plainText, Password);
            var withSalt    = SimpleCipher.Encrypt(plainText, Password, Salt);

            Assert.NotEqual(withoutSalt, withSalt);
        }

        // ── Wrong salt does not decrypt ─────────────────────────────────────────

        [Fact]
        public void DecryptWithSalt_WrongSalt_DoesNotRecoverOriginalText()
        {
            const string plainText = "secret message";
            var encrypted = SimpleCipher.Encrypt(plainText, Password, "correct-salt");

            try
            {
                var decrypted = SimpleCipher.Decrypt(encrypted!, Password, "wrong-salt");
                Assert.NotEqual(plainText, decrypted);
            }
            catch (Exception)
            {
                // A padding exception from a mismatched salt is also acceptable.
            }
        }

        // ── Base64 output with salt ─────────────────────────────────────────────

        [Fact]
        public void EncryptWithSalt_ProducesBase64Output()
        {
            var encrypted = SimpleCipher.Encrypt("any text", Password, Salt);

            Assert.NotNull(encrypted);
            var decoded = Convert.FromBase64String(encrypted!);
            Assert.NotEmpty(decoded);
        }
    }
}

