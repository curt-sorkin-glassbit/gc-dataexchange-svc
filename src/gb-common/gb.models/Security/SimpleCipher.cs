using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace gb.models.security
{
    public static class SimpleCipher
    {
        /// <summary>
        /// Encrypt a string.
        /// </summary>
        /// <param name="plainText">String to be encrypted</param>
        /// <param name="password">Password</param>
        public static string? Encrypt(string plainText, string password)
        {
            if (plainText == null)
            {
                return null;
            }

            if (password == null)
            {
                password = string.Empty;
            }

            // Get the bytes of the string
            var bytesToBeEncrypted = Encoding.UTF8.GetBytes(plainText);

            // Hash the password with SHA256
            var passwordBytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));

            var bytesEncrypted = Encrypt(bytesToBeEncrypted, passwordBytes);

            return Convert.ToBase64String(bytesEncrypted);
        }

        /// <summary>
        /// Encrypt a string using a custom salt.
        /// </summary>
        /// <param name="plainText">String to be encrypted</param>
        /// <param name="password">Password</param>
        /// <param name="salt">Salt string used to derive the encryption key</param>
        public static string? Encrypt(string plainText, string password, string salt)
        {
            if (plainText == null)
            {
                return null;
            }

            if (password == null)
            {
                password = string.Empty;
            }

            var bytesToBeEncrypted = Encoding.UTF8.GetBytes(plainText);
            var passwordBytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
            var saltBytes = SHA256.HashData(Encoding.UTF8.GetBytes(salt ?? string.Empty));

            var bytesEncrypted = Encrypt(bytesToBeEncrypted, passwordBytes, saltBytes);

            return Convert.ToBase64String(bytesEncrypted);
        }

        /// <summary>
        /// Decrypt a string.
        /// </summary>
        /// <param name="encryptedText">String to be decrypted</param>
        /// <param name="password">Password used during encryption</param>
        /// <exception cref="FormatException"></exception>
        public static string? Decrypt(string encryptedText, string password)
        {
            if (encryptedText == null)
            {
                return null;
            }

            if (password == null)
            {
                password = string.Empty;
            }

            // Get the bytes of the string
            var bytesToBeDecrypted = Convert.FromBase64String(encryptedText);

            // Hash the password with SHA256
            var passwordBytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));

            var bytesDecrypted = Decrypt(bytesToBeDecrypted, passwordBytes);

            return Encoding.UTF8.GetString(bytesDecrypted);
        }

        /// <summary>
        /// Decrypt a string using a custom salt.
        /// </summary>
        /// <param name="encryptedText">String to be decrypted</param>
        /// <param name="password">Password used during encryption</param>
        /// <param name="salt">Salt string used during encryption</param>
        /// <exception cref="FormatException"></exception>
        public static string? Decrypt(string encryptedText, string password, string salt)
        {
            if (encryptedText == null)
            {
                return null;
            }

            if (password == null)
            {
                password = string.Empty;
            }

            var bytesToBeDecrypted = Convert.FromBase64String(encryptedText);
            var passwordBytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
            var saltBytes = SHA256.HashData(Encoding.UTF8.GetBytes(salt ?? string.Empty));

            var bytesDecrypted = Decrypt(bytesToBeDecrypted, passwordBytes, saltBytes);

            return Encoding.UTF8.GetString(bytesDecrypted);
        }

        private static byte[] Encrypt(byte[] bytesToBeEncrypted, byte[] passwordBytes)
        {
            // Set your salt here, change it to meet your flavor:
            // The salt bytes must be at least 8 bytes.
            var saltBytes = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

            return Encrypt(bytesToBeEncrypted, passwordBytes, saltBytes);
        }

        private static byte[] Decrypt(byte[] bytesToBeDecrypted, byte[] passwordBytes)
        {
            // Set your salt here, change it to meet your flavor:
            // The salt bytes must be at least 8 bytes.
            var saltBytes = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

            return Decrypt(bytesToBeDecrypted, passwordBytes, saltBytes);
        }

        private static byte[] Encrypt(byte[] bytesToBeEncrypted, byte[] passwordBytes, byte[] saltBytes)
        {
            using var ms = new MemoryStream();
            using var aes = Aes.Create();

            aes.KeySize = 256;
            aes.BlockSize = 128;
            aes.Mode = CipherMode.CBC;

            var derived = Rfc2898DeriveBytes.Pbkdf2(passwordBytes, saltBytes, 1000, HashAlgorithmName.SHA256, aes.KeySize / 8 + aes.BlockSize / 8);
            aes.Key = derived[..(aes.KeySize / 8)];
            aes.IV  = derived[(aes.KeySize / 8)..];

            using (var cs = new CryptoStream(ms, aes.CreateEncryptor(), CryptoStreamMode.Write))
            {
                cs.Write(bytesToBeEncrypted, 0, bytesToBeEncrypted.Length);
                cs.Close();
            }

            return ms.ToArray();
        }

        private static byte[] Decrypt(byte[] bytesToBeDecrypted, byte[] passwordBytes, byte[] saltBytes)
        {
            using var ms = new MemoryStream();
            using var aes = Aes.Create();

            aes.KeySize = 256;
            aes.BlockSize = 128;
            aes.Mode = CipherMode.CBC;

            var derived = Rfc2898DeriveBytes.Pbkdf2(passwordBytes, saltBytes, 1000, HashAlgorithmName.SHA256, aes.KeySize / 8 + aes.BlockSize / 8);
            aes.Key = derived[..(aes.KeySize / 8)];
            aes.IV  = derived[(aes.KeySize / 8)..];

            using (var cs = new CryptoStream(ms, aes.CreateDecryptor(), CryptoStreamMode.Write))
            {
                cs.Write(bytesToBeDecrypted, 0, bytesToBeDecrypted.Length);
                cs.Close();
            }

            return ms.ToArray();
        }
    }
}
