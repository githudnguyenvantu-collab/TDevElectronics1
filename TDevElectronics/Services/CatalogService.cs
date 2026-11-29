using Microsoft.EntityFrameworkCore;
using TDevElectronics.Data;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;
using TDevElectronics.Models.ViewModels;

namespace TDevElectronics.Services
{
    public class CatalogService : ICatalogService
    {
        private readonly AppDbContext _db;
        private readonly ICurrencyService _fx;

        public CatalogService(AppDbContext db, ICurrencyService fx)
        {
            _db = db;
            _fx = fx;
        }

        // ---------------- danh mục ----------------

        public async Task<IReadOnlyList<CategoryItem>> GetCategoriesAsync()
        {
            var cats = await _db.Categories.AsNoTracking().Where(c => c.IsActive).OrderBy(c => c.DisplayOrder).ToListAsync();
            var counts = await _db.Products.AsNoTracking().Where(p => p.IsActive).Select(p => p.CategoryId).ToListAsync();
            var byCat = counts.GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
            return cats.Select(c => ToItem(c, byCat.GetValueOrDefault(c.Id))).ToList();
        }

        public async Task<CategoryItem?> FindCategoryAsync(string? slugOrName)
        {
            if (string.IsNullOrWhiteSpace(slugOrName)) return null;
            var key = slugOrName.Trim().ToLower();
            var c = await _db.Categories.AsNoTracking().FirstOrDefaultAsync(x => x.IsActive && (x.Slug.ToLower() == key || x.Name.ToLower() == key));
            if (c is null) return null;
            var n = await _db.Products.CountAsync(p => p.IsActive && p.CategoryId == c.Id);
            return ToItem(c, n);
        }

        // ---------------- sản phẩm ----------------

        private IQueryable<Product> Active() =>
            _db.Products.AsNoTracking().Include(p => p.Category).Include(p => p.BrandRef).Include(p => p.Images)
                .Include(p => p.PriceTiers).Include(p => p.SpecRows).Include(p => p.Contents).AsSplitQuery()
                .Where(p => p.IsActive && p.Category != null && p.Category.IsActive);

        public async Task<IReadOnlyList<ProductItem>> GetAllAsync()
        {
            var list = await Active().OrderBy(p => p.Category!.DisplayOrder).ThenBy(p => p.Id).ToListAsync();
            return list.Select(ToItem).ToList();
        }

        public async Task<ProductItem?> FindProductAsync(string? skuOrKey)
        {
            if (string.IsNullOrWhiteSpace(skuOrKey)) return null;
            var k = skuOrKey.Trim().ToLower();
            var p = await Active().FirstOrDefaultAsync(x => x.Sku.ToLower() == k)
                    ?? await Active().FirstOrDefaultAsync(x => x.Key.ToLower() == k);
            return p is null ? null : ToItem(p);
        }

        public async Task<Dictionary<string, ProductItem>> FindManyAsync(IEnumerable<string> keysOrSkus)
        {
            var keys = keysOrSkus.Where(k => !string.IsNullOrWhiteSpace(k)).Select(k => k.Trim().ToLower()).Distinct().ToList();
            var result = new Dictionary<string, ProductItem>(StringComparer.OrdinalIgnoreCase);
            if (keys.Count == 0) return result;
            var list = await Active().Where(p => keys.Contains(p.Key.ToLower()) || keys.Contains(p.Sku.ToLower())).ToListAsync();
            foreach (var p in list)
            {
                var item = ToItem(p);
                result[item.Key] = item;
                result[item.Sku] = item;
            }
            return result;
        }

        public async Task<IReadOnlyList<ProductItem>> GetByCategoryAsync(string slug)
        {
            var s = slug.Trim().ToLower();
            var list = await Active().Where(p => p.Category!.Slug.ToLower() == s).OrderBy(p => p.Id).ToListAsync();
            return list.Select(ToItem).ToList();
        }

        public async Task<IReadOnlyList<ProductItem>> RelatedAsync(ProductItem product, int take = 4)
        {
            var all = await GetAllAsync();
            return all.Where(x => x.Key != product.Key)
                .OrderByDescending(x => x.CategorySlug == product.CategorySlug)
                .ThenByDescending(x => x.RatingValue)
                .Take(take).ToList();
        }

        public async Task<IReadOnlyList<string>> GetBrandsAsync()
        {
            var all = await GetAllAsync();
            return all.Where(p => p.Brand.Length > 0).GroupBy(p => p.Brand)
                .OrderByDescending(g => g.Count()).ThenBy(g => g.Key).Select(g => g.Key).ToList();
        }

        public async Task<IReadOnlyList<ProductItem>> SearchAsync(CatalogQuery q)
        {
            IEnumerable<ProductItem> r = await GetAllAsync();
            var term = q.Term?.Trim();
            if (!string.IsNullOrEmpty(term))
                r = r.Where(p => $"{p.Name} {p.Brand} {p.CategoryName} {p.Spec} {p.Type}".Contains(term, StringComparison.OrdinalIgnoreCase));
            if (q.Categories is { Count: > 0 })
            {
                var cats = await GetCategoriesAsync();
                var slugs = q.Categories
                    .Select(c => cats.FirstOrDefault(x => x.Slug.Equals(c, StringComparison.OrdinalIgnoreCase) || x.Name.Equals(c, StringComparison.OrdinalIgnoreCase))?.Slug)
                    .Where(s => s != null).ToHashSet();
                r = r.Where(p => slugs.Contains(p.CategorySlug));
            }
            if (q.Brands is { Count: > 0 })
            {
                var brands = q.Brands.ToHashSet(StringComparer.OrdinalIgnoreCase);
                r = r.Where(p => brands.Contains(p.Brand));
            }
            if (q.MinPrice.HasValue) r = r.Where(p => p.BasePrice >= q.MinPrice.Value);
            if (q.MaxPrice.HasValue) r = r.Where(p => p.BasePrice <= q.MaxPrice.Value);
            if (q.InStockOnly) r = r.Where(p => p.InStock);
            if (q.BulkOnly) r = r.Where(p => p.HasBulk);
            r = q.Sort switch
            {
                "price-asc" => r.OrderBy(p => p.BasePrice),
                "price-desc" => r.OrderByDescending(p => p.BasePrice),
                "rating" => r.OrderByDescending(p => p.RatingValue).ThenByDescending(p => p.Reviews),
                _ => r
            };
            return r.ToList();
        }

        // ---------------- ánh xạ entity -> view model ----------------

        private static string[] Lines(string? s) =>
            (s ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        private decimal ToUsd(decimal v, Currency c) => c == Currency.Vnd ? _fx.ToUsd(v) : v;

        private ProductItem ToItem(Product p)
        {
            var tiers = p.AllTiers.OrderBy(t => t.MinQty).Select(t => new TierItem(t.MinQty, ToUsd(t.UnitPrice, p.Currency))).ToArray();
            if (tiers.Length == 0) tiers = new[] { new TierItem(1, 0m) };

            var specs = Lines(p.Specs).Select(l =>
            {
                var i = l.IndexOf(':');
                return i > 0 ? new SpecRow(l[..i].Trim(), l[(i + 1)..].Trim()) : new SpecRow(l, "");
            }).ToArray();

            var colors = (p.Colors ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(c => c.Split('|')).Where(a => a.Length == 2)
                .Select(a => new ColorSwatch(a[0], a[1])).ToArray();

            return new ProductItem
            {
                Key = p.Key, Sku = p.Sku, Name = p.Name, Brand = p.Brand ?? "",
                CategorySlug = p.Category?.Slug ?? "", CategoryName = p.Category?.Name ?? "",
                Spec = p.Spec ?? "", Tiers = tiers, Icon = p.Icon, Tint = p.Tint,
                Rating = p.Rating.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), Reviews = p.Reviews,
                Type = p.Type ?? "", Stock = p.Stock,
                Description = p.Description ?? p.Spec ?? "",
                OverviewTitle = string.IsNullOrWhiteSpace(p.OverviewTitle) ? "About this device" : p.OverviewTitle!,
                About = p.About ?? "", Highlights = Lines(p.Highlights), Specs = specs, Delivery = Lines(p.Delivery),
                Warranty = string.IsNullOrWhiteSpace(p.Warranty) ? "Manufacturer warranty" : p.Warranty!,
                Colors = colors, Options = Lines(p.Options),
                ImageUrl = p.MainImageUrl,
                Gallery = p.Images.OrderBy(i => i.SortOrder).Take(ProductImage.MaxPerProduct).Select(i => i.Url).ToArray()
            };
        }

        private static CategoryItem ToItem(Category c, int count)
        {
            string[] Split(string? s) => (s ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var notes = Split(c.BandNotes);
            return new CategoryItem
            {
                Slug = c.Slug, Name = c.Name, Icon = c.Icon ?? "box", Pill = c.Pill ?? c.Name,
                Title = c.Title ?? c.Name,
                Lead = c.Lead ?? $"Browse everything in {c.Name}.",
                Chips = Split(c.Chips), HeroKey = c.HeroKey,
                Low = c.Low ?? 100, High = c.High ?? 500,
                BandNotes = new[] { notes.ElementAtOrDefault(0) ?? "", notes.ElementAtOrDefault(1) ?? "", notes.ElementAtOrDefault(2) ?? "" },
                ImageUrl = c.ImageUrl, BannerUrl = c.BannerUrl, ProductCount = count, DisplayOrder = c.DisplayOrder
            };
        }
    }
}
