using System.ComponentModel.DataAnnotations;

namespace TDevElectronics.Models.Entities
{
    /// <summary>Cấu hình chung dạng khóa/giá trị (dbo.db_SiteSettings): tỷ giá, tên cửa hàng, thanh thông báo, chế độ bảo trì...</summary>
    public class SiteSetting
    {
        /// <summary>Khóa có sẵn trong script SQL (giá trị mặc định 25000).</summary>
        public const string ExchangeRateKey = "ExchangeRateUsdVnd";
        public const string StoreNameKey = "Site.Name";
        public const string HeadlineKey = "Site.Headline";
        public const string SubtextKey = "Site.Subtext";
        public const string BrandKey = "Site.Brand";
        public const string AnnouncementOnKey = "Site.AnnouncementOn";
        public const string AnnouncementKey = "Site.Announcement";
        /// <summary>Khóa có sẵn trong script SQL (0 = tắt, 1 = bật chế độ bảo trì).</summary>
        public const string MaintenanceKey = "MaintenanceMode";

        /// <summary>Cột SettingKey (varchar 60) của script SQL.</summary>
        [Key, MaxLength(60)] public string Key { get; set; } = string.Empty;
        /// <summary>Cột SettingValue (nvarchar 1000).</summary>
        [MaxLength(1000)] public string Value { get; set; } = string.Empty;
        /// <summary>Cột Description (nvarchar 200, cho phép null).</summary>
        [MaxLength(200)] public string? Description { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
