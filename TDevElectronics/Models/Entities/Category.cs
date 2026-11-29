using System.ComponentModel.DataAnnotations;

namespace TDevElectronics.Models.Entities
{
    /// <summary>Danh mục sản phẩm. DisplayOrder luôn được dồn lại thành 1..N không trùng mỗi khi thêm, sửa, xóa.</summary>
    public class Category
    {
        public int Id { get; set; }
        [Required, MaxLength(80)] public string Name { get; set; } = string.Empty;
        [Required, MaxLength(80)] public string Slug { get; set; } = string.Empty;
        public int DisplayOrder { get; set; }
        public bool IsActive { get; set; } = true;

        /// <summary>Ảnh thẻ ở trang chủ.</summary>
        [MaxLength(300)] public string? ImageUrl { get; set; }
        /// <summary>Ảnh banner đầu trang danh mục (hai ảnh riêng, mỗi ảnh có nút Remove).</summary>
        [MaxLength(300)] public string? BannerUrl { get; set; }

        // Nội dung trang danh mục (có mặc định, admin không bắt buộc nhập)
        [MaxLength(30)] public string? Icon { get; set; }
        [MaxLength(60)] public string? Pill { get; set; }
        [MaxLength(150)] public string? Title { get; set; }
        [MaxLength(400)] public string? Lead { get; set; }
        [MaxLength(300)] public string? Chips { get; set; }        // cách nhau dấu |
        public decimal? Low { get; set; }
        public decimal? High { get; set; }
        [MaxLength(600)] public string? BandNotes { get; set; }    // 3 câu cách nhau dấu |
        [MaxLength(60)] public string? HeroKey { get; set; }

        public List<Product> Products { get; set; } = new();
    }
}
