using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using TDevElectronics.Data;
using TDevElectronics.Helpers;
using TDevElectronics.Models.Entities;

namespace TDevElectronics.Services
{
    public class PageContentService : IPageContentService
    {
        private static readonly Regex TextKey = new(@"^d?t\d{1,4}$", RegexOptions.Compiled);
        private static readonly Regex ImgKey = new(@"^d?i\d{1,4}$", RegexOptions.Compiled);
        private static readonly Regex BlockId = new(@"^[a-z0-9]{4,24}$", RegexOptions.Compiled);
        private readonly AppDbContext _db;

        public PageContentService(AppDbContext db) => _db = db;

        public IReadOnlyList<PageInfo> Pages { get; } = new List<PageInfo>
        {
            new("home", "/", "Trang chủ", "Home", "p"),
            new("/Shop", "/Shop", "Sản phẩm", "Products", "p"),
            new("business-buying", "/Home/BusinessBuying", "Mua cho doanh nghiệp", "Business buying", "p"),
            new("rfq", "/Quotes/Rfq", "Yêu cầu báo giá", "Request a Quote", "p"),
            new("about", "/Home/About", "Giới thiệu", "About Us", "p"),
            new("support", "/Home/Support", "Hỗ trợ", "Support", "p"),
            new("privacy", "/Home/Privacy", "Chính sách bảo mật", "Privacy Policy", "p"),
            new("terms", "/Home/Terms", "Điều khoản dịch vụ", "Terms of Service", "p"),
            new("cat-phones", "/Shop/Category/phones", "Điện thoại", "Phones", "c"),
            new("cat-laptops", "/Shop/Category/laptops", "Laptop", "Laptops", "c"),
            new("cat-audio", "/Shop/Category/audio", "Âm thanh", "Audio", "c"),
            new("cat-office-furniture", "/Shop/Category/office-furniture", "Nội thất văn phòng", "Office Furniture", "c"),
            new("cat-printers", "/Shop/Category/printers", "Máy in", "Printers", "c"),
            new("cat-accessories", "/Shop/Category/accessories", "Phụ kiện", "Accessories", "c"),
        };

        public bool IsKnown(string? key) => key != null && Pages.Any(p => p.Key == key);

        public async Task<string?> GetJsonAsync(string key) =>
            IsKnown(key) ? (await _db.PageContents.AsNoTracking().FirstOrDefaultAsync(p => p.PageKey == key && p.ElementKey == PageContent.JsonKey && p.Lang == "all"))?.DataJson : null;

        public async Task<OpResult> SaveAsync(string key, JsonNode? data)
        {
            if (!IsKnown(key)) return new(false, "Trang không hợp lệ.");
            var clean = Sanitize(data as JsonObject);
            var row = await _db.PageContents.FirstOrDefaultAsync(p => p.PageKey == key && p.ElementKey == PageContent.JsonKey && p.Lang == "all");

            var empty = clean["t"]!.AsObject().Count == 0 && clean["i"]!.AsObject().Count == 0 && clean["b"]!.AsArray().Count == 0;
            if (empty)
            {
                if (row != null) { _db.PageContents.Remove(row); await _db.SaveChangesAsync(); }
                return new(true, "Đã khôi phục trang về bản gốc.");
            }
            var json = clean.ToJsonString();
            if (json.Length > 400_000) return new(false, "Nội dung trang quá lớn.");
            if (row is null) _db.PageContents.Add(new PageContent { PageKey = key, DataJson = json });
            else { row.DataJson = json; row.UpdatedAt = DateTime.UtcNow; }
            await _db.SaveChangesAsync();
            return new(true, "Đã lưu thay đổi của trang.");
        }

        public async Task ResetAsync(string key)
        {
            var row = await _db.PageContents.FirstOrDefaultAsync(p => p.PageKey == key && p.ElementKey == PageContent.JsonKey && p.Lang == "all");
            if (row != null) { _db.PageContents.Remove(row); await _db.SaveChangesAsync(); }
        }

        // ---- lọc dữ liệu: chỉ nhận đúng cấu trúc { t:{khóa:{all|vi|en}}, i:{khóa:{src,alt}}, b:[{id,h,p,img,cap}] } ----

        private static string Str(JsonNode? n, int max)
        {
            var s = n is JsonValue v && v.TryGetValue<string>(out var x) ? x : "";
            s = new string(s.Where(c => !char.IsControl(c) || c is '\n').ToArray()).Replace("<", "").Replace(">", "");
            return s.Length > max ? s[..max] : s;
        }

        private static JsonObject Sanitize(JsonObject? src)
        {
            var t = new JsonObject(); var i = new JsonObject(); var b = new JsonArray();
            if (src?["t"] is JsonObject to)
                foreach (var (k, v) in to.Take(500))
                {
                    if (!TextKey.IsMatch(k) || v is not JsonObject o) continue;
                    var r = new JsonObject();
                    foreach (var lang in new[] { "all", "vi", "en" })
                    {
                        var val = o[lang] is JsonValue jv && jv.TryGetValue<string>(out var sv) ? HtmlSanitizerHelper.Clean(sv) : "";
                        if (!string.IsNullOrWhiteSpace(val)) r[lang] = val;
                    }
                    if (r.Count > 0) t[k] = r;
                }
            if (src?["i"] is JsonObject io)
                foreach (var (k, v) in io.Take(200))
                {
                    if (!ImgKey.IsMatch(k) || v is not JsonObject o) continue;
                    var url = HtmlSanitizerHelper.CleanImageUrl(o["src"] is JsonValue jv && jv.TryGetValue<string>(out var s) ? s : null);
                    if (url != null) i[k] = new JsonObject { ["src"] = url, ["alt"] = Str(o["alt"], 200) };
                }
            if (src?["b"] is JsonArray ba)
                foreach (var n in ba.Take(30))
                {
                    if (n is not JsonObject o) continue;
                    var id = o["id"] is JsonValue jv && jv.TryGetValue<string>(out var s) ? s : "";
                    if (!BlockId.IsMatch(id)) continue;
                    var img = HtmlSanitizerHelper.CleanImageUrl(o["img"] is JsonValue ij && ij.TryGetValue<string>(out var us) ? us : null) ?? "";
                    var blk = new JsonObject { ["id"] = id, ["h"] = Str(o["h"], 200), ["p"] = Str(o["p"], 3000), ["img"] = img, ["cap"] = Str(o["cap"], 300) };
                    if ((string)blk["h"]! != "" || (string)blk["p"]! != "" || img != "") b.Add(blk);
                }
            return new JsonObject { ["t"] = t, ["i"] = i, ["b"] = b };
        }
    }
}
