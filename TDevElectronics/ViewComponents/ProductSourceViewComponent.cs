using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TDevElectronics.Data;
using TDevElectronics.Models.ViewModels;
using TDevElectronics.Services;

namespace TDevElectronics.ViewComponents
{
    /// <summary>
    /// Nguồn thẻ sản phẩm cho app.js (khối #pc-src ẩn) cùng "cầu nối" dữ liệu: ghi sản phẩm, ảnh và danh mục lấy từ CSDL vào
    /// các khóa localStorage mà app.js của template đọc (cprods, pov, catov, ccats, cdel) TRƯỚC KHI app.js chạy.
    /// CSDL luôn là nguồn đúng: mỗi lần tải trang các khóa này được ghi đè.
    /// </summary>
    public class ProductSourceViewComponent : ViewComponent
    {
        private static readonly Dictionary<string, string> DefaultIcon = new()
        {
            ["Phones"] = "phone", ["Laptops"] = "laptop", ["Audio"] = "headphones",
            ["Office Furniture"] = "chair", ["Printers"] = "printer", ["Accessories"] = "plug"
        };
        private static readonly HashSet<string> BaseKeys = new() { "laptop", "headphones", "hub", "phone", "printer", "chair", "airpods" };
        private readonly ICatalogService _catalog;
        private readonly AppDbContext _db;

        public ProductSourceViewComponent(ICatalogService catalog, AppDbContext db)
        {
            _catalog = catalog;
            _db = db;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var products = await _catalog.GetAllAsync();
            var cats = await _db.Categories.AsNoTracking().ToListAsync();

            // 7 sản phẩm gốc của template đã có ảnh trong CSS (.ph.<key>): không gán biểu tượng để không đè ảnh
            var cprods = products.ToDictionary(p => p.Key, p =>
            {
                var d = new Dictionary<string, object?>
                {
                    ["n"] = p.Name, ["b"] = p.Brand, ["c"] = p.CategoryName,
                    ["p"] = p.Tiers.OrderByDescending(t => t.MinQty).Select(t => new[] { (decimal)t.MinQty, t.Unit }).ToArray(),
                    ["s"] = p.Spec, ["x"] = p.Type, ["r"] = p.Rating, ["rv"] = p.Reviews
                };
                if (!BaseKeys.Contains(p.Key))
                {
                    d["i"] = p.Icon ?? DefaultIcon.GetValueOrDefault(p.CategoryName, "plug");
                    d["t"] = Math.Clamp(p.Tint, 1, 3);
                }
                return (object)d;
            });
            var pov = products.ToDictionary(p => p.Key, p => (object)new { img = p.ImageUrl, gl = p.Gallery, stock = p.Stock });

            var catov = new Dictionary<string, object>();
            var ccats = new List<object>();
            foreach (var c in cats)
            {
                var status = c.IsActive ? "Active" : "Hidden";
                if (CategoryItem.BaseSlugs.Contains(c.Slug))
                    catov[c.Slug] = new { order = c.DisplayOrder, status, img = c.ImageUrl, hero = c.BannerUrl };
                else
                    ccats.Add(new { id = c.Slug, name = c.Name, order = c.DisplayOrder, status, img = c.ImageUrl, hero = c.BannerUrl });
            }
            var cdel = CategoryItem.BaseSlugs.Where(b => cats.All(c => c.Slug != b)).ToArray();

            var bridge = JsonSerializer.Serialize(new { cprods, pov, catov, ccats, cdel, keys = products.Select(p => p.Key) });
            return View(new ProductSourceModel(products, bridge));
        }
    }

    public sealed record ProductSourceModel(IReadOnlyList<ProductItem> Products, string BridgeJson);
}
