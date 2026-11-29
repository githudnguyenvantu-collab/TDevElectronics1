namespace TDevElectronics.Helpers
{
    /// <summary>
    /// Quy đổi USD (đơn vị tính toán trong code, i18n.js đổi sang VNĐ khi hiển thị) sang VNĐ (đơn vị lưu trong SQL Server).
    /// Tỷ giá lấy từ appsettings (ExchangeRate:UsdToVnd, mặc định 25.000 như script database và cài đặt website).
    /// </summary>
    public static class Money
    {
        public static decimal UsdToVnd { get; set; } = 25000m;
        public static decimal ToVnd(decimal usd) => Math.Round(usd * UsdToVnd, 0, MidpointRounding.AwayFromZero);
        public static decimal ToUsd(decimal vnd) => Math.Round(vnd / UsdToVnd, 2, MidpointRounding.AwayFromZero);
    }
}
