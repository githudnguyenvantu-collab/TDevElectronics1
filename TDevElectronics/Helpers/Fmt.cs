using System.Globalization;

namespace TDevElectronics.Helpers
{
    /// <summary>Định dạng hiển thị dùng chung. Cửa hàng in giá theo USD, i18n.js quy đổi sang VNĐ trong trình duyệt.</summary>
    public static class Fmt
    {
        private static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");
        private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");

        public static string Money(decimal usd) => usd.ToString("C2", Us);
        public static string Vnd(decimal vnd) => vnd.ToString("N0", Vi) + " ₫";
        public static string Date(DateTime utc) => utc.ToLocalTime().ToString("dd MMM yyyy", Us);
        public static string DateTime(DateTime utc) => utc.ToLocalTime().ToString("dd MMM yyyy HH:mm", Us);
    }
}
