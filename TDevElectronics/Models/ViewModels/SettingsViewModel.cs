using System.Text.Json.Serialization;

namespace TDevElectronics.Models.ViewModels
{
    /// <summary>Thông tin website (Settings → Website). Tên thuộc tính JSON trùng khóa của trang template (site, hero, heroSub...).</summary>
    public sealed class SiteInfoDto
    {
        [JsonPropertyName("site")] public string Site { get; set; } = "TDev";
        [JsonPropertyName("hero")] public string Hero { get; set; } = "";
        [JsonPropertyName("heroSub")] public string HeroSub { get; set; } = "";
        [JsonPropertyName("brand")] public string Brand { get; set; } = "#3B5BFF";
        [JsonPropertyName("annOn")] public bool AnnOn { get; set; }
        [JsonPropertyName("ann")] public string Ann { get; set; } = "Free delivery on orders over $500.";
        [JsonPropertyName("mnt")] public bool Mnt { get; set; }
    }

    /// <summary>Một slide banner trang chủ; khóa JSON giống hero.js (pill, title, text, b1t, b1l, b2t, b2l, note, bg, i1, i2, ct, cs, th).</summary>
    public sealed class HeroSlideDto
    {
        [JsonPropertyName("pill")] public string Pill { get; set; } = "";
        [JsonPropertyName("title")] public string Title { get; set; } = "";
        [JsonPropertyName("text")] public string Text { get; set; } = "";
        [JsonPropertyName("b1t")] public string B1t { get; set; } = "";
        [JsonPropertyName("b1l")] public string B1l { get; set; } = "";
        [JsonPropertyName("b2t")] public string B2t { get; set; } = "";
        [JsonPropertyName("b2l")] public string B2l { get; set; } = "";
        [JsonPropertyName("note")] public string Note { get; set; } = "";
        [JsonPropertyName("bg")] public string Bg { get; set; } = "";
        [JsonPropertyName("i1")] public string I1 { get; set; } = "";
        [JsonPropertyName("i2")] public string I2 { get; set; } = "";
        [JsonPropertyName("ct")] public string Ct { get; set; } = "";
        [JsonPropertyName("cs")] public string Cs { get; set; } = "";
        [JsonPropertyName("th")] public int Th { get; set; } = 1;
    }

    /// <summary>Danh sách sản phẩm trang chủ: {"keys":["laptop",...]}.</summary>
    public sealed class HomeProductsDto
    {
        [JsonPropertyName("keys")] public List<string> Keys { get; set; } = new();
    }

    /// <summary>Dữ liệu cầu nối nạp vào localStorage cho trang (xem SiteBridgeViewComponent).</summary>
    public sealed class SettingsViewModel
    {
        public SiteInfoDto Site { get; set; } = new();
        public decimal ExchangeRate { get; set; } = 25000m;
        public List<HeroSlideDto>? Hero { get; set; }            // null = banner mặc định
        public HomeProductsDto? HomeProducts { get; set; }       // null = 12 sản phẩm mặc định
    }
}
