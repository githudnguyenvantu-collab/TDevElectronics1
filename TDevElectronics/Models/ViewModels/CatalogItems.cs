using System.Globalization;
using TDevElectronics.Helpers;

namespace TDevElectronics.Models.ViewModels
{
    /// <summary>Bậc giá theo số lượng (USD): từ MinQty trở lên áp dụng Unit.</summary>
    public sealed record TierItem(int MinQty, decimal Unit);
    public sealed record SpecRow(string Label, string Value);
    public sealed record ColorSwatch(string Name, string Hex);

    /// <summary>Danh mục để hiển thị ở cửa hàng (dựng từ entity Category bởi CatalogService).</summary>
    public sealed class CategoryItem
    {
        public required string Slug { get; init; }
        public required string Name { get; init; }
        public string Icon { get; init; } = "box";
        public string Pill { get; init; } = "";
        public string Title { get; init; } = "";
        public string Lead { get; init; } = "";
        public string[] Chips { get; init; } = Array.Empty<string>();
        /// <summary>Key của sản phẩm làm ảnh đại diện ở đầu trang danh mục.</summary>
        public string? HeroKey { get; init; }
        /// <summary>Hai ngưỡng giá chia 3 nhóm: dưới Low, từ Low đến High, từ High trở lên.</summary>
        public decimal Low { get; init; }
        public decimal High { get; init; }
        public string[] BandNotes { get; init; } = new[] { "", "", "" };
        public string? ImageUrl { get; init; }
        public string? BannerUrl { get; init; }
        public int ProductCount { get; init; }
        public int DisplayOrder { get; init; }
        /// <summary>6 danh mục gốc có trang riêng do app.js dựng; danh mục admin thêm dùng /Shop?cat=slug.</summary>
        public bool HasOwnPage => BaseSlugs.Contains(Slug);
        public static readonly HashSet<string> BaseSlugs = new() { "phones", "laptops", "audio", "office-furniture", "printers", "accessories" };
    }

    /// <summary>Sản phẩm để hiển thị ở cửa hàng. Giá luôn tính bằng USD (sản phẩm niêm yết VNĐ đã được quy đổi).</summary>
    public sealed class ProductItem
    {
        public required string Key { get; init; }
        public required string Sku { get; init; }
        public required string Name { get; init; }
        public string Brand { get; init; } = "";
        public required string CategorySlug { get; init; }
        public string CategoryName { get; init; } = "";
        public string Spec { get; init; } = "";
        public required TierItem[] Tiers { get; init; }
        public string? Icon { get; init; }
        public int Tint { get; init; } = 1;
        public string Rating { get; init; } = "4.6";
        public int Reviews { get; init; }
        public string Type { get; init; } = "";
        public int Stock { get; init; }
        public string Description { get; init; } = "";
        public string OverviewTitle { get; init; } = "About this device";
        public string About { get; init; } = "";
        public string[] Highlights { get; init; } = Array.Empty<string>();
        public SpecRow[] Specs { get; init; } = Array.Empty<SpecRow>();
        public string[] Delivery { get; init; } = Array.Empty<string>();
        public string Warranty { get; init; } = "Manufacturer warranty";
        public ColorSwatch[] Colors { get; init; } = Array.Empty<ColorSwatch>();
        public string[] Options { get; init; } = Array.Empty<string>();
        /// <summary>Ảnh chính do admin tải lên (null thì dùng ảnh/biểu tượng mặc định theo class .ph.&lt;key&gt;).</summary>
        public string? ImageUrl { get; init; }
        /// <summary>Tối đa 3 ảnh phụ.</summary>
        public string[] Gallery { get; init; } = Array.Empty<string>();

        public decimal BasePrice => Tiers.OrderBy(t => t.MinQty).First().Unit;
        public bool HasBulk => Tiers.Length > 1;
        public double RatingValue => double.TryParse(Rating, NumberStyles.Float, CultureInfo.InvariantCulture, out var r) ? r : 0;
        public bool InStock => Stock > 0;
        public bool IsLowStock => Stock is > 0 and <= 10;
        public string StockLabel => Stock <= 0 ? "Out of stock" : IsLowStock ? $"Only {Stock} left" : $"In stock · {Stock} available";
        public string PriceText => Fmt.Money(BasePrice);
        /// <summary>Thuộc tính style cho ảnh chính (chỉ khi admin đã tải ảnh lên).</summary>
        public string? ImageStyle => ImageUrl is null ? null :
            $"background-image:url('{ImageUrl.Replace("'", "%27").Replace("\"", "%22")}')!important;background-size:cover;background-position:center;background-repeat:no-repeat";
    }
}
