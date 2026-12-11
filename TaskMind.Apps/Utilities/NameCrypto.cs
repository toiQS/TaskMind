using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace TaskMind.Apps.Utilities
{
    public static class NameCrypto
    { // Tạo khóa 1 lần rồi cất an toàn (không viết cứng trong code)
        public static byte[] NewKey() => RandomNumberGenerator.GetBytes(32);

        public static string Encrypt(string plainText, byte[] key)
        {
            var plain = Encoding.UTF8.GetBytes(plainText);
            var nonce = RandomNumberGenerator.GetBytes(12);
            var cipher = new byte[plain.Length];
            var tag = new byte[16];

            using var aes = new AesGcm(key, 16);
            aes.Encrypt(nonce, plain, cipher, tag);

            // nonce | tag | cipher
            var all = new byte[12 + 16 + cipher.Length];
            nonce.CopyTo(all, 0);
            tag.CopyTo(all, 12);
            cipher.CopyTo(all, 28);

            // Base64 an toàn cho tên file/URL
            return Convert.ToBase64String(all).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        }

        public static string Decrypt(string token, byte[] key)
        {
            var b64 = token.Replace('-', '+').Replace('_', '/');
            b64 = b64.PadRight(b64.Length + (4 - b64.Length % 4) % 4, '=');
            var all = Convert.FromBase64String(b64);

            var nonce = all.AsSpan(0, 12);
            var tag = all.AsSpan(12, 16);
            var cipher = all.AsSpan(28);
            var plain = new byte[cipher.Length];

            using var aes = new AesGcm(key, 16);
            aes.Decrypt(nonce, cipher, tag, plain); // sai khóa/dữ liệu bị sửa sẽ ném CryptographicException

            return Encoding.UTF8.GetString(plain);
        }
    }
}
