using System.ComponentModel.DataAnnotations;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Models.Entities
{
    /// <summary>Thương hiệu (dbo.db_Brands).</summary>
    public class Brand
    {
        public int Id { get; set; }
        [Required, MaxLength(80)] public string Name { get; set; } = string.Empty;
    }

    /// <summary>Một dòng thông số kỹ thuật (dbo.db_ProductSpecs).</summary>
    public class ProductSpec
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public Product? Product { get; set; }
        [MaxLength(100)] public string? SpecName { get; set; }
        [MaxLength(300)] public string SpecValue { get; set; } = string.Empty;
        public int SortOrder { get; set; }
    }

    /// <summary>Một ý trong highlight / delivery / warranty (dbo.db_ProductContents).</summary>
    public class ProductContent
    {
        public const string Highlight = "highlight", Delivery = "delivery", Warranty = "warranty";

        public int Id { get; set; }
        public int ProductId { get; set; }
        public Product? Product { get; set; }
        [Required, MaxLength(12)] public string ContentType { get; set; } = Highlight;
        [Required, MaxLength(500)] public string Content { get; set; } = string.Empty;
        public int SortOrder { get; set; }
    }

    /// <summary>
    /// Sản phẩm (dbo.db_Products). Giá lẻ nằm ở cột Price (VNĐ); db_ProductPriceTiers chỉ giữ các bậc từ MinQty = 2 trở lên.
    /// Highlights, Specs, Delivery, Warranty, Brand là thuộc tính tiện lợi ghép từ các bảng con, nên khi đọc phải Include
    /// BrandRef, SpecRows, Contents (CatalogService và ProductsController đã làm).
    /// </summary>
    public class Product
    {
        private static string Cut(string s, int n) => s.Length <= n ? s : s[..n];

        public int Id { get; set; }
        [Required, MaxLength(40)] public string Sku { get; set; } = string.Empty;
        /// <summary>Khóa dùng ở trình duyệt (giỏ hàng, yêu thích, class .ph.&lt;key&gt;). Là cột Slug của SQL.</summary>
        [Required, MaxLength(80)] public string Key { get; set; } = string.Empty;
        [Required, MaxLength(150)] public string Name { get; set; } = string.Empty;

        public int? BrandId { get; set; }
        public Brand? BrandRef { get; set; }
        /// <summary>Tên thương hiệu (chỉ đọc). Muốn đổi thì gán BrandRef.</summary>
        public string? Brand => BrandRef?.Name;

        public int CategoryId { get; set; }
        public Category? Category { get; set; }

        [MaxLength(250)] public string? Spec { get; set; }                  // ShortSpec
        [MaxLength(600)] public string? Description { get; set; }
        [MaxLength(120)] public string? OverviewTitle { get; set; }
        public string? About { get; set; }                                  // Overview
        [MaxLength(600)] public string? Colors { get; set; }                // "Tên|#hex" cách nhau dấu ;
        [MaxLength(600)] public string? Options { get; set; }               // mỗi dòng một lựa chọn
        [MaxLength(40)] public string? Type { get; set; }                   // Tag
        [MaxLength(30)] public string? Icon { get; set; }
        public int Tint { get; set; } = 1;
        public decimal Rating { get; set; } = 4.6m;
        public int Reviews { get; set; }                                    // ReviewCount

        /// <summary>Giá bán lẻ, luôn là VNĐ (DECIMAL(18,0)).</summary>
        public decimal Price { get; set; }
        /// <summary>SQL chỉ lưu VNĐ nên đơn vị giá luôn là Vnd (CatalogService quy đổi sang USD khi hiển thị).</summary>
        public Currency Currency { get; set; } = Currency.Vnd;

        public int Stock { get; set; }
        public bool IsActive { get; set; } = true;
        [MaxLength(500)] public string? MainImageUrl { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        public List<ProductImage> Images { get; set; } = new();
        /// <summary>Các bậc giá theo số lượng từ MinQty = 2 (SQL). Dùng AllTiers để có cả bậc giá lẻ.</summary>
        public List<PriceTier> PriceTiers { get; set; } = new();
        public List<ProductSpec> SpecRows { get; set; } = new();
        public List<ProductContent> Contents { get; set; } = new();

        /// <summary>Bậc giá lẻ (MinQty = 1, lấy từ Price) cộng các bậc theo số lượng.</summary>
        public IEnumerable<PriceTier> AllTiers =>
            new[] { new PriceTier { ProductId = Id, MinQty = 1, UnitPrice = Price } }.Concat(PriceTiers.Where(t => t.MinQty > 1));

        // ---- thuộc tính tiện lợi: mỗi dòng một ý ----
        private string? GetLines(string type)
        {
            var l = Contents.Where(c => c.ContentType == type).OrderBy(c => c.SortOrder).Select(c => c.Content).ToList();
            return l.Count == 0 ? null : string.Join("\n", l);
        }

        private void SetLines(string type, string? value)
        {
            foreach (var c in Contents.Where(c => c.ContentType == type).ToList()) Contents.Remove(c);
            if (string.IsNullOrWhiteSpace(value)) return;
            var i = 0;
            foreach (var line in value.Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                Contents.Add(new ProductContent { ContentType = type, Content = Cut(line, 500), SortOrder = ++i });
        }

        public string? Highlights { get => GetLines(ProductContent.Highlight); set => SetLines(ProductContent.Highlight, value); }
        public string? Delivery { get => GetLines(ProductContent.Delivery); set => SetLines(ProductContent.Delivery, value); }
        public string? Warranty { get => GetLines(ProductContent.Warranty); set => SetLines(ProductContent.Warranty, value); }

        /// <summary>Mỗi dòng "Tên: giá trị" (lưu thành từng dòng ở db_ProductSpecs).</summary>
        public string? Specs
        {
            get => SpecRows.Count == 0 ? null : string.Join("\n", SpecRows.OrderBy(s => s.SortOrder)
                .Select(s => string.IsNullOrEmpty(s.SpecName) ? s.SpecValue : $"{s.SpecName}: {s.SpecValue}"));
            set
            {
                foreach (var s in SpecRows.ToList()) SpecRows.Remove(s);
                if (string.IsNullOrWhiteSpace(value)) return;
                var i = 0;
                foreach (var line in value.Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                {
                    var c = line.IndexOf(':');
                    SpecRows.Add(c > 0
                        ? new ProductSpec { SpecName = Cut(line[..c].Trim(), 100), SpecValue = Cut(line[(c + 1)..].Trim(), 300), SortOrder = ++i }
                        : new ProductSpec { SpecValue = Cut(line, 300), SortOrder = ++i });
                }
            }
        }
    }
}
