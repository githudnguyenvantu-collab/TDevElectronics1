using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using TDevElectronics.Data;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.ViewModels;

namespace TDevElectronics.Services
{
    public class SettingService : ISettingService
    {
        public const string BridgeCacheKey = "tdev-site-bridge";
        public const int MinSlides = 1, MaxSlides = 10, MinHome = 4, MaxHome = 24;
        private const int MaxImageChars = 3_500_000;     // ~2,6 MB ảnh sau khi mã hóa base64

        private static readonly string[] Preset = { "laptop", "phone", "headphones", "airpods", "hub", "printer", "chair" };
        private static readonly Regex ImageRe = new(@"^data:image/(jpeg|png|webp);base64,[A-Za-z0-9+/=]+$", RegexOptions.Compiled);
        // Giống LINKRE của hero.js: chặn javascript:, data:, vbscript:, khoảng trắng, dấu nháy
        private static readonly Regex LinkRe = new(@"^(?!\s*(javascript|data|vbscript):)[^\s""'<>\\]{1,300}$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex ColorRe = new(@"^#[0-9a-fA-F]{6}$", RegexOptions.Compiled);

        private readonly AppDbContext _db;
        private readonly ICurrencyService _fx;
        private readonly ICatalogService _catalog;
        private readonly IMemoryCache _cache;
        private readonly IChatbotService _bots;

        public SettingService(AppDbContext db, ICurrencyService fx, ICatalogService catalog, IMemoryCache cache, IChatbotService bots)
        { _db = db; _fx = fx; _catalog = catalog; _cache = cache; _bots = bots; }

        // ---------- đọc ----------
        public async Task<SettingsViewModel> GetAsync()
        {
            var kv = await _db.SiteSettings.AsNoTracking().ToDictionaryAsync(s => s.Key, s => s.Value);
            string S(string k, string d) => kv.TryGetValue(k, out var v) ? v : d;
            var site = new SiteInfoDto
            {
                Site = S(SiteSetting.StoreNameKey, "TDev"),
                Hero = S(SiteSetting.HeadlineKey, ""),
                HeroSub = S(SiteSetting.SubtextKey, ""),
                Brand = S(SiteSetting.BrandKey, "#3B5BFF"),
                AnnOn = S(SiteSetting.AnnouncementOnKey, "0") == "1",
                Ann = S(SiteSetting.AnnouncementKey, "Free delivery on orders over $500."),
                Mnt = S(SiteSetting.MaintenanceKey, "0") == "1"
            };

            var slides = await _db.HeroSlides.AsNoTracking().OrderBy(s => s.SortOrder).ToListAsync();
            var home = await _db.HomepageProducts.AsNoTracking().OrderBy(h => h.SortOrder).Select(h => h.ProductKey).ToListAsync();
            return new SettingsViewModel
            {
                Site = site,
                ExchangeRate = _fx.UsdToVndRate,
                Hero = slides.Count == 0 ? null : slides.Select(s => new HeroSlideDto
                {
                    Pill = s.Pill, Title = s.Title, Text = s.Text, B1t = s.Button1Text, B1l = s.Button1Link, B2t = s.Button2Text, B2l = s.Button2Link,
                    Note = s.Note, Bg = s.Background, I1 = s.Image1, I2 = s.Image2, Ct = s.CaptionTitle, Cs = s.CaptionSub, Th = s.Theme
                }).ToList(),
                HomeProducts = home.Count == 0 ? null : new HomeProductsDto { Keys = home }
            };
        }

        public async Task<string> GetBridgeJsonAsync(bool includeHero = false)
        {
            var key = BridgeCacheKey + (includeHero ? ":hero" : "");
            if (_cache.TryGetValue(key, out string? cached) && cached != null) return cached;
            var s = await GetAsync();
            var chat = await _bots.GetAsync();
            // Banner có thể chứa ảnh nền (vài MB): chỉ gửi cho trang chủ và trang Settings
            object payload = includeHero
                ? new { cfg = s.Site, fx = s.ExchangeRate, homeprods = s.HomeProducts, chatbot = chat, hero = s.Hero, withHero = true }
                : new { cfg = s.Site, fx = s.ExchangeRate, homeprods = s.HomeProducts, chatbot = chat, hero = (object?)null, withHero = false };
            var json = JsonSerializer.Serialize(payload);
            _cache.Set(key, json, TimeSpan.FromMinutes(10));
            return json;
        }

        public void InvalidateBridge() { _cache.Remove(BridgeCacheKey); _cache.Remove(BridgeCacheKey + ":hero"); }

        // ---------- thông tin website + tỷ giá ----------
        public async Task<OpResult> SaveSiteAsync(SiteInfoDto info)
        {
            var name = Cut(info.Site, 40);
            if (name.Length == 0) name = "TDev";
            var brand = (info.Brand ?? "").Trim();
            if (!ColorRe.IsMatch(brand)) return new(false, "Brand colour must look like #3B5BFF.");
            var values = new Dictionary<string, string>
            {
                [SiteSetting.StoreNameKey] = name,
                [SiteSetting.HeadlineKey] = Cut(info.Hero, 120),
                [SiteSetting.SubtextKey] = Cut(info.HeroSub, 240),
                [SiteSetting.BrandKey] = brand.ToUpperInvariant(),
                [SiteSetting.AnnouncementOnKey] = info.AnnOn ? "1" : "0",
                [SiteSetting.AnnouncementKey] = Cut(info.Ann, 200),
                [SiteSetting.MaintenanceKey] = info.Mnt ? "1" : "0"
            };
            var rows = await _db.SiteSettings.Where(s => values.Keys.Contains(s.Key)).ToDictionaryAsync(s => s.Key);
            foreach (var (k, v) in values)
            {
                if (rows.TryGetValue(k, out var r)) { r.Value = v; r.UpdatedAt = DateTime.UtcNow; }
                else _db.SiteSettings.Add(new SiteSetting { Key = k, Value = v });
            }
            await _db.SaveChangesAsync();
            InvalidateBridge();
            return new(true, "Website settings saved.");
        }

        // ---------- banner ----------
        public async Task<OpResult> SaveHeroAsync(IReadOnlyList<HeroSlideDto> slides)
        {
            if (slides.Count < MinSlides) return new(false, "The banner needs at least 1 slide.");
            if (slides.Count > MaxSlides) return new(false, $"The banner can have at most {MaxSlides} slides.");
            var list = new List<HeroSlide>();
            var i = 0;
            foreach (var s in slides)
            {
                i++;
                if (Cut(s.Title, 120).Length == 0 && Cut(s.Pill, 80).Length == 0) return new(false, $"Slide {i} needs a title.");
                foreach (var (label, link) in new[] { ("Button 1", s.B1l), ("Button 2", s.B2l) })
                    if (!string.IsNullOrWhiteSpace(link) && !LinkOk(link))
                        return new(false, $"Slide {i}: {label} link must be an internal page or an http(s) address.");
                if (!string.IsNullOrEmpty(s.Bg) && (s.Bg.Length > MaxImageChars || !ImageRe.IsMatch(s.Bg))) return new(false, $"Slide {i}: the background must be a JPG, PNG or WebP image under 2.5 MB.");
                foreach (var img in new[] { s.I1, s.I2 })
                    if (!string.IsNullOrEmpty(img) && !Preset.Contains(img) && (img.Length > MaxImageChars || !ImageRe.IsMatch(img)))
                        return new(false, $"Slide {i}: pictures must be JPG, PNG or WebP images under 2.5 MB.");
                list.Add(new HeroSlide
                {
                    SortOrder = i, Pill = Cut(s.Pill, 80), Title = Cut(s.Title, 120), Text = Cut(s.Text, 300),
                    Button1Text = Cut(s.B1t, 40), Button1Link = (s.B1l ?? "").Trim(), Button2Text = Cut(s.B2t, 40), Button2Link = (s.B2l ?? "").Trim(),
                    Note = Cut(s.Note, 120), Background = s.Bg ?? "", Image1 = s.I1 ?? "", Image2 = s.I2 ?? "",
                    CaptionTitle = Cut(s.Ct, 60), CaptionSub = Cut(s.Cs, 80), Theme = s.Th is >= 1 and <= 5 ? s.Th : 1
                });
            }
            await using var tx = await _db.Database.BeginTransactionAsync();
            _db.HeroSlides.RemoveRange(_db.HeroSlides);
            await _db.SaveChangesAsync();
            _db.HeroSlides.AddRange(list);
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            InvalidateBridge();
            return new(true, "Banner saved.");
        }

        public async Task<OpResult> ResetHeroAsync()
        {
            _db.HeroSlides.RemoveRange(_db.HeroSlides);
            await _db.SaveChangesAsync();
            InvalidateBridge();
            return new(true, "Default banner restored.");
        }

        // ---------- sản phẩm trang chủ ----------
        public async Task<OpResult> SaveHomeProductsAsync(IReadOnlyList<string> keys)
        {
            var clean = keys.Select(k => (k ?? "").Trim()).Where(k => k.Length > 0).Distinct().ToList();
            if (clean.Count < MinHome) return new(false, $"Choose at least {MinHome} products.");
            if (clean.Count > MaxHome) return new(false, $"Choose at most {MaxHome} products.");
            var found = await _catalog.FindManyAsync(clean);      // chỉ sản phẩm đang bán (đã ẩn thì không có)
            var bad = clean.FirstOrDefault(k => !found.ContainsKey(k));
            if (bad != null) return new(false, $"Product “{bad}” is not available.");
            await using var tx = await _db.Database.BeginTransactionAsync();
            _db.HomepageProducts.RemoveRange(_db.HomepageProducts);
            await _db.SaveChangesAsync();
            var n = 0;
            _db.HomepageProducts.AddRange(clean.Select(k => new HomepageProduct { ProductKey = k, SortOrder = ++n }));
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            InvalidateBridge();
            return new(true, "Homepage products saved.");
        }

        public async Task<OpResult> ResetHomeProductsAsync()
        {
            _db.HomepageProducts.RemoveRange(_db.HomepageProducts);
            await _db.SaveChangesAsync();
            InvalidateBridge();
            return new(true, "Default homepage products restored.");
        }

        /// <summary>Nút banner chỉ nhận link nội bộ (shop.html, /Shop) hoặc http(s); mọi scheme khác (javascript:, data:, mailto:...) bị chặn.</summary>
        private static bool LinkOk(string? link)
        {
            var l = (link ?? "").Trim();
            if (!LinkRe.IsMatch(l)) return false;
            return !Regex.IsMatch(l, @"^[a-z][a-z0-9+.\-]*:", RegexOptions.IgnoreCase) || Regex.IsMatch(l, @"^https?://", RegexOptions.IgnoreCase);
        }

        private static string Cut(string? s, int n) { s = (s ?? "").Trim(); return s.Length > n ? s[..n] : s; }
    }
}
