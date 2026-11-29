using System.ComponentModel.DataAnnotations;

namespace TDevElectronics.Models.Entities
{
    /// <summary>
    /// Nội dung chỉnh sửa của một trang (Settings → Edit pages), lưu ở dbo.db_PageEdits.
    /// Mỗi trang là MỘT dòng (ElementKey = "__json", Lang = "all", ContentType = "block") chứa toàn bộ JSON chữ, ảnh và khối mới.
    /// </summary>
    public class PageContent
    {
        public const string JsonKey = "__json";

        public int Id { get; set; }
        [Required, MaxLength(40)] public string PageKey { get; set; } = string.Empty;
        [Required, MaxLength(60)] public string ElementKey { get; set; } = JsonKey;
        [Required, MaxLength(3)] public string Lang { get; set; } = "all";
        [Required, MaxLength(10)] public string ContentType { get; set; } = "block";
        public string DataJson { get; set; } = "{}";
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
