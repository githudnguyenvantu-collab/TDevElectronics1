using System.ComponentModel.DataAnnotations;

namespace TDevElectronics.Models.Entities
{
    /// <summary>Một slide banner trang chủ (dbo.db_HeroSlides). Bảng rỗng = dùng 5 slide mặc định trong Home/Index.cshtml. Tối đa 10, tối thiểu 1.</summary>
    public class HeroSlide
    {
        public int Id { get; set; }
        public int SortOrder { get; set; }
        [MaxLength(80)] public string Pill { get; set; } = string.Empty;
        [MaxLength(120)] public string Title { get; set; } = string.Empty;
        [MaxLength(300)] public string Text { get; set; } = string.Empty;
        [MaxLength(40)] public string Button1Text { get; set; } = string.Empty;
        [MaxLength(300)] public string Button1Link { get; set; } = string.Empty;
        [MaxLength(40)] public string Button2Text { get; set; } = string.Empty;
        [MaxLength(300)] public string Button2Link { get; set; } = string.Empty;
        [MaxLength(120)] public string Note { get; set; } = string.Empty;
        /// <summary>Ảnh nền: data URL jpeg/png/webp hoặc rỗng.</summary>
        public string Background { get; set; } = string.Empty;
        /// <summary>Ảnh lớn / nhỏ: tên ảnh có sẵn (laptop, phone...) hoặc data URL.</summary>
        public string Image1 { get; set; } = string.Empty;
        public string Image2 { get; set; } = string.Empty;
        [MaxLength(60)] public string CaptionTitle { get; set; } = string.Empty;
        [MaxLength(80)] public string CaptionSub { get; set; } = string.Empty;
        /// <summary>Bảng màu 1..5.</summary>
        public int Theme { get; set; } = 1;
    }
}
