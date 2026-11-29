using Microsoft.AspNetCore.Mvc;
using TDevElectronics.Models.ViewModels;
using TDevElectronics.Services;

namespace TDevElectronics.Controllers
{
    public class ShopController : Controller
    {
        private readonly ICatalogService _catalog;
        public ShopController(ICatalogService catalog) => _catalog = catalog;

        // /Shop?q=&cat=phones&cat=laptops&brand=Apple&min=0&max=1500&stock=true&bulk=true&sort=price-asc&page=2
        public async Task<IActionResult> Index(string? q, string[]? cat, string[]? brand, string? sort,
                                               decimal? min, decimal? max, bool stock = false, bool bulk = false, int page = 1)
        {
            var categories = await _catalog.GetCategoriesAsync();
            // chấp nhận cả slug (phones) lẫn tên (Office Furniture) cho liên kết cũ ?cat=Name
            var catSlugs = (cat ?? Array.Empty<string>())
                .Select(c => categories.FirstOrDefault(x => x.Slug.Equals(c, StringComparison.OrdinalIgnoreCase) || x.Name.Equals(c, StringComparison.OrdinalIgnoreCase))?.Slug)
                .Where(s => s != null).Select(s => s!).Distinct().ToList();
            var brandSet = (brand ?? Array.Empty<string>()).Where(b => !string.IsNullOrWhiteSpace(b)).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var term = q?.Trim();

            // Lượt đếm bên bộ lọc tính trên tập đã lọc bởi tìm kiếm, giá, kho, giá sỉ (chưa lọc danh mục/thương hiệu).
            var baseList = await _catalog.SearchAsync(new CatalogQuery(term, null, null, min, max, stock, bulk));
            sort = ShopViewModel.SortOptions.Any(s => s.Value == sort) ? sort! : "recommended";
            var all = await _catalog.SearchAsync(new CatalogQuery(term, catSlugs, brandSet.ToList(), min, max, stock, bulk, sort));
            var brands = await _catalog.GetBrandsAsync();

            var vm = new ShopViewModel
            {
                Query = term, Sort = sort, Categories = catSlugs, Brands = brandSet.ToList(),
                InStockOnly = stock, BulkOnly = bulk, PriceMin = min, PriceMax = max, Total = all.Count,
                CategoryOptions = categories.Select(c => new FilterOption(c.Slug, c.Name, baseList.Count(p => p.CategorySlug == c.Slug), catSlugs.Contains(c.Slug))).ToList(),
                BrandOptions = brands.Select(b => new FilterOption(b, b, baseList.Count(p => p.Brand == b), brandSet.Contains(b)))
                    .Where(o => o.Count > 0 || o.Selected).ToList(),
            };
            vm.Page = Math.Clamp(page, 1, vm.TotalPages);
            vm.Products = all.Skip((vm.Page - 1) * ShopViewModel.PageSize).Take(ShopViewModel.PageSize).ToList();
            return View(vm);
        }

        // /Shop/Category/phones (route "category" khai báo trong Program.cs)
        public async Task<IActionResult> Category(string slug)
        {
            var cat = await _catalog.FindCategoryAsync(slug);
            if (cat == null) return NotFound();
            // danh mục admin thêm không có trang dựng sẵn trong app.js: dùng bộ lọc cửa hàng
            if (!cat.HasOwnPage) return RedirectToAction(nameof(Index), new { cat = cat.Slug });

            var items = await _catalog.GetByCategoryAsync(cat.Slug);
            var hero = items.FirstOrDefault(p => p.Key == cat.HeroKey) ?? items.FirstOrDefault();
            string M(decimal v) => v.ToString("C0", System.Globalization.CultureInfo.GetCultureInfo("en-US"));

            var bands = new List<PriceBand>
            {
                new($"Under {M(cat.Low)}", cat.BandNotes[0], items.Where(p => p.BasePrice < cat.Low).ToList()),
                new($"{M(cat.Low)} to {M(cat.High - 1)}", cat.BandNotes[1], items.Where(p => p.BasePrice >= cat.Low && p.BasePrice < cat.High).ToList()),
                new($"{M(cat.High)} and up", cat.BandNotes[2], items.Where(p => p.BasePrice >= cat.High).ToList()),
            }.Where(b => b.Items.Count > 0).ToList();

            return View(new CategoryViewModel
            {
                Category = cat, Hero = hero, AllCategories = await _catalog.GetCategoriesAsync(), Products = items, Bands = bands,
                Brands = items.GroupBy(p => p.Brand).Select(g => (g.Key, g.Count())).OrderByDescending(x => x.Item2).ThenBy(x => x.Key).ToList(),
                Types = items.Select(p => p.Type).Where(t => t.Length > 0).Distinct().OrderBy(t => t).ToList(),
            });
        }
    }
}
