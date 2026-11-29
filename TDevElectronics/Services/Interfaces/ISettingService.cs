using TDevElectronics.Models.ViewModels;

namespace TDevElectronics.Services
{
    /// <summary>Cài đặt website của admin: thông tin website, tỷ giá, banner trang chủ, sản phẩm trang chủ.</summary>
    public interface ISettingService
    {
        Task<SettingsViewModel> GetAsync();
        /// <summary>Lưu thông tin website (tên, tiêu đề, màu, thanh thông báo, bảo trì). Kiểm tra giới hạn ở server.</summary>
        Task<OpResult> SaveSiteAsync(SiteInfoDto info);
        /// <summary>Lưu banner: 1 đến 10 slide, nút chỉ nhận link nội bộ hoặc http(s), ảnh chỉ jpg/png/webp hoặc ảnh có sẵn.</summary>
        Task<OpResult> SaveHeroAsync(IReadOnlyList<HeroSlideDto> slides);
        Task<OpResult> ResetHeroAsync();
        /// <summary>Lưu sản phẩm trang chủ: 4 đến 24 sản phẩm khác nhau, có thật và đang bán.</summary>
        Task<OpResult> SaveHomeProductsAsync(IReadOnlyList<string> keys);
        Task<OpResult> ResetHomeProductsAsync();
        /// <summary>Chuỗi JSON cho cầu nối localStorage (đã cache, tự xóa cache khi có thay đổi).</summary>
        Task<string> GetBridgeJsonAsync(bool includeHero = false);
        void InvalidateBridge();
    }
}
