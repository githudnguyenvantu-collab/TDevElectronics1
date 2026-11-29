using System.Security.Cryptography;
using System.Text;

namespace TDevElectronics.Helpers
{
    /// <summary>Mã mời quản trị dạng XXXX-XXXX-XXXX-XXXX-XXXX (20 ký tự, bỏ các ký tự dễ nhầm I, O, 0, 1). Chỉ lưu băm SHA-256.</summary>
    public static class InviteCodeHelper
    {
        private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        public static string Generate()
        {
            var chars = new char[20];
            for (var i = 0; i < chars.Length; i++) chars[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
            var s = new string(chars);
            return string.Join("-", Enumerable.Range(0, 5).Select(i => s.Substring(i * 4, 4)));
        }

        /// <summary>Chữ hoa, bỏ dấu gạch và khoảng trắng, để người dùng gõ có hay không có dấu gạch đều đúng.</summary>
        public static string Normalize(string? code) =>
            new((code ?? "").Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant).ToArray());

        public static string Hash(string? code) =>
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(Normalize(code)))).ToLowerInvariant();

        public static string LastFour(string code) { var n = Normalize(code); return n.Length >= 4 ? n[^4..] : n; }
    }
}
