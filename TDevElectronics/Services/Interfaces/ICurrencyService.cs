namespace TDevElectronics.Services
{
    /// <summary>Quy đổi VND/USD theo tỷ giá lưu ở bảng SiteSetting (Admin → Settings → Website). Mặc định 25.000.</summary>
    public interface ICurrencyService
    {
        decimal UsdToVndRate { get; }
        decimal ToVnd(decimal usd);
        decimal ToUsd(decimal vnd);
        string FormatVnd(decimal usd);
        string FormatUsd(decimal usd);
        /// <summary>Đọc lại tỷ giá từ CSDL (gọi lúc khởi động).</summary>
        Task RefreshAsync();
        /// <summary>Lưu tỷ giá mới (1.000 đến 1.000.000) và áp dụng ngay cho cả cửa hàng và admin.</summary>
        Task<OpResult> SetUsdToVndAsync(decimal rate);
    }
}
