using System.Security.Cryptography;

namespace TDevElectronics.Helpers
{
    public static class PasswordHelper
    {
        private const int SaltSize = 16; // 128 bit
        private const int KeySize = 32;  // 256 bit
        private const int Iterations = 100000;

        // Sinh băm có muối ngẫu nhiên (dùng PBKDF2)
        public static (string hash, string salt) HashPassword(string password)
        {
            byte[] saltBytes = RandomNumberGenerator.GetBytes(SaltSize);
            byte[] hashBytes = Rfc2898DeriveBytes.Pbkdf2(
                password,
                saltBytes,
                Iterations,
                HashAlgorithmName.SHA256,
                KeySize);

            return (Convert.ToBase64String(hashBytes), Convert.ToBase64String(saltBytes));
        }

        /// <summary>
        /// Tài khoản mẫu trong script SQL được băm kiểu SHA-256(muối + mật khẩu) dạng 64 ký tự hex (chỉ để demo).
        /// Tài khoản tạo bằng app dùng PBKDF2 (chuỗi Base64 44 ký tự) nên hai kiểu không lẫn nhau.
        /// </summary>
        public static bool IsLegacyHash(string hash) => hash.Length == 64 && hash.All(Uri.IsHexDigit);

        // Kiểm tra mật khẩu nhập vào khớp với hash và salt đã lưu
        public static bool VerifyPassword(string password, string storedHash, string storedSalt)
        {
            if (IsLegacyHash(storedHash))
            {
                // HASHBYTES trên NVARCHAR băm theo UTF-16 little-endian
                var legacy = SHA256.HashData(System.Text.Encoding.Unicode.GetBytes(storedSalt + password));
                return Convert.ToHexString(legacy).Equals(storedHash, StringComparison.OrdinalIgnoreCase);
            }
            try { return VerifyPbkdf2(password, storedHash, storedSalt); }
            catch (FormatException) { return false; }
        }

        private static bool VerifyPbkdf2(string password, string storedHash, string storedSalt)
        {
            byte[] saltBytes = Convert.FromBase64String(storedSalt);
            byte[] hashBytes = Rfc2898DeriveBytes.Pbkdf2(
                password,
                saltBytes,
                Iterations,
                HashAlgorithmName.SHA256,
                KeySize);

            return CryptographicOperations.FixedTimeEquals(hashBytes, Convert.FromBase64String(storedHash));
        }

        // Băm chuỗi SHA-256 (dùng cho mã mời AdminInvite)
        public static string ComputeSha256(string raw)
        {
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(raw);
            byte[] hash = SHA256.HashData(bytes);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }
    }
}