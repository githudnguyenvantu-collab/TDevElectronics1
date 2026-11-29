using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TDevElectronics.Data;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;
using TDevElectronics.Models.ViewModels;
using TDevElectronics.Services;

namespace TDevElectronics.Areas.Admin.Controllers
{
    /// <summary>Quản lý sản phẩm (B): tìm kiếm, tab trạng thái, phân trang, form dùng chung Create/Edit, ảnh chính + tối đa 3 ảnh phụ.</summary>
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ProductsController : Controller
    {
        private readonly AppDbContext _db;
        private readonly IImageService _images;
        private readonly IExportService _export;
        private readonly ICurrencyService _fx;

        public ProductsController(AppDbContext db, IImageService images, IExportService export, ICurrencyService fx)
        {
            _db = db; _images = images; _export = export; _fx = fx;
        }

        // GET /Admin/Products?status=all|active|hidden|low&q=&categoryId=&page=
        public async Task<IActionResult> Index(string? status, string? q, int? categoryId, int page = 1)
        {
            const int size = 5000;
            status = status is "active" or "hidden" or "low" ? status : "all";
            var all = _db.Products.AsNoTracking();
            var counts = new Dictionary<string, int>
            {
                ["all"] = await all.CountAsync(),
                ["active"] = await all.CountAsync(p => p.IsActive),
                ["hidden"] = await all.CountAsync(p => !p.IsActive),
                ["low"] = await all.CountAsync(p => p.Stock < INotificationService.LowStockBelow)
            };

            var query = all.Include(p => p.Category).AsQueryable();
            if (status == "active") query = query.Where(p => p.IsActive);
            else if (status == "hidden") query = query.Where(p => !p.IsActive);
            else if (status == "low") query = query.Where(p => p.Stock < INotificationService.LowStockBelow);
            if (categoryId > 0) query = query.Where(p => p.CategoryId == categoryId);
            if (!string.IsNullOrWhiteSpace(q))
            {
                var kw = q.Trim().ToLower();
                query = query.Where(p => p.Name.ToLower().Contains(kw) || p.Sku.ToLower().Contains(kw) || (p.BrandRef != null && p.BrandRef.Name.ToLower().Contains(kw)));
            }

            var total = await query.CountAsync();
            page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)size)));
            var rows = await query.OrderByDescending(p => p.Id).Skip((page - 1) * size).Take(size).ToListAsync();

            return View(new ProductListViewModel
            {
                Status = status, Keyword = q, CategoryId = categoryId, Counts = counts,
                Categories = (await _db.Categories.AsNoTracking().OrderBy(c => c.DisplayOrder).ToListAsync()).Select(c => (c.Id, c.Name)).ToList(),
                Products = new PagedList<ProductRow>
                {
                    Page = page, PageSize = size, Total = total,
                    Items = rows.Select(p => new ProductRow(p.Id, p.Name, p.Sku, p.Key, p.Category?.Name ?? "", "VND",
                        p.Price, p.Stock, p.IsActive, p.MainImageUrl)).ToList()
                }
            });
        }

        public async Task<IActionResult> Create() => View(await Fill(new AdminProductFormViewModel()));

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AdminProductFormViewModel m)
        {
            await Validate(m, null);
            if (!ModelState.IsValid) return View(await Fill(m));
            var p = new Product();
            try { await Apply(p, m); }
            catch (ArgumentException ex) { ModelState.AddModelError("", ex.Message); return View(await Fill(m)); }
            _db.Products.Add(p);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Đã thêm sản phẩm {p.Name}.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var p = await _db.Products.AsNoTracking().Include(x => x.PriceTiers).Include(x => x.Images).Include(x => x.BrandRef).Include(x => x.SpecRows).Include(x => x.Contents).AsSplitQuery().FirstOrDefaultAsync(x => x.Id == id);
            if (p is null) return NotFound();
            var tiers = p.PriceTiers.Where(t => t.MinQty > 1).OrderBy(t => t.MinQty).ToList();
            return View(await Fill(new AdminProductFormViewModel
            {
                Id = p.Id, Name = p.Name, Sku = p.Sku, CategoryId = p.CategoryId, Brand = p.Brand, Spec = p.Spec, Type = p.Type,
                Description = p.Description, Warranty = p.Warranty, Price = p.Price, Currency = "VND",
                Stock = p.Stock, IsActive = p.IsActive, About = p.About, Highlights = p.Highlights, Specs = p.Specs, Delivery = p.Delivery,
                Tiers = tiers.Where(t => t.MinQty > 1).Select(t => new TierInput { MinQty = t.MinQty, UnitPrice = t.UnitPrice }).ToList(),
                MainImageUrl = p.MainImageUrl, GalleryUrls = p.Images.OrderBy(i => i.SortOrder).Select(i => i.Url).ToList()
            }));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, AdminProductFormViewModel m)
        {
            var p = await _db.Products.Include(x => x.PriceTiers).Include(x => x.Images).Include(x => x.BrandRef).Include(x => x.SpecRows).Include(x => x.Contents).AsSplitQuery().FirstOrDefaultAsync(x => x.Id == id);
            if (p is null) return NotFound();
            m.Id = id;
            m.MainImageUrl = p.MainImageUrl; m.GalleryUrls = p.Images.OrderBy(i => i.SortOrder).Select(i => i.Url).ToList();
            await Validate(m, id);
            if (!ModelState.IsValid) return View(await Fill(m));
            try { await Apply(p, m); }
            catch (ArgumentException ex) { ModelState.AddModelError("", ex.Message); return View(await Fill(m)); }
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Đã cập nhật sản phẩm {p.Name}.";
            return RedirectToAction(nameof(Index));
        }

        // Có hộp thoại xác nhận ở trình duyệt (admin-catalog.js). Đơn cũ vẫn giữ SKU và tên sản phẩm.
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var p = await _db.Products.Include(x => x.Images).FirstOrDefaultAsync(x => x.Id == id);
            if (p is null) return NotFound();
            // SQL không cho xóa sản phẩm đã nằm trong đơn hàng: chỉ ẩn khỏi cửa hàng, giữ nguyên dữ liệu đơn cũ
            if (await _db.OrderItems.AnyAsync(i => i.ProductId == id))
            {
                p.IsActive = false; p.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
                TempData["Success"] = $"Sản phẩm {p.Name} đã có trong đơn hàng nên không xóa được. Đã chuyển sang trạng thái Hidden.";
                return RedirectToAction(nameof(Index));
            }
            _images.Delete(p.MainImageUrl);
            foreach (var i in p.Images) _images.Delete(i.Url);
            _db.Products.Remove(p);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Đã xóa sản phẩm {p.Name}.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Export(string format = "xlsx")
        {
            var list = await _db.Products.AsNoTracking().Include(p => p.Category).Include(p => p.BrandRef).OrderBy(p => p.Id).ToListAsync();
            var bytes = _export.ToCsv(new[] { "Product", "SKU", "Category", "Brand", "Price", "Currency", "Stock", "Status" },
                list.Select(p => (IEnumerable<object?>)new object?[]
                {
                    p.Name, p.Sku, p.Category?.Name, p.Brand, p.Price,
                    "VND", p.Stock, p.IsActive ? "Active" : "Hidden"
                }));
            return File(bytes, "text/csv", "products.csv");
        }

        // ---------------- hỗ trợ ----------------

        private async Task<AdminProductFormViewModel> Fill(AdminProductFormViewModel m)
        {
            m.Categories = (await _db.Categories.AsNoTracking().OrderBy(c => c.DisplayOrder).ToListAsync()).Select(c => (c.Id, c.Name)).ToList();
            // luôn hiển thị 3 dòng bảng giá để nhập thêm
            while (m.Tiers.Count < 3) m.Tiers.Add(new TierInput());
            return m;
        }

        private async Task Validate(AdminProductFormViewModel m, int? id)
        {
            if (await _db.Products.AnyAsync(p => p.Sku.ToLower() == m.Sku.ToLower() && p.Id != id))
                ModelState.AddModelError(nameof(m.Sku), "SKU này đã tồn tại.");
            if (!await _db.Categories.AnyAsync(c => c.Id == m.CategoryId)) ModelState.AddModelError(nameof(m.CategoryId), "Danh mục không tồn tại.");
            if (m.Currency is not ("USD" or "VND")) ModelState.AddModelError(nameof(m.Currency), "Đơn vị tiền không hợp lệ.");

            var tiers = m.Tiers.Where(t => t.MinQty > 0 || t.UnitPrice > 0).ToList();
            if (tiers.Any(t => t.MinQty < 2)) ModelState.AddModelError("", "Bảng giá theo số lượng: số lượng tối thiểu phải từ 2 (giá bán lẻ đã nhập ở trên).");
            else if (tiers.Select(t => t.MinQty).Distinct().Count() != tiers.Count) ModelState.AddModelError("", "Bảng giá có số lượng tối thiểu bị trùng.");
            else if (tiers.Any(t => t.UnitPrice <= 0 || t.UnitPrice > m.Price)) ModelState.AddModelError("", "Giá theo số lượng phải lớn hơn 0 và không cao hơn giá bán lẻ.");

            var keptGallery = m.GalleryUrls.Count(u => !m.RemoveGallery.Contains(u));
            if (keptGallery + m.GalleryFiles.Count(f => f.Length > 0) > ProductImage.MaxPerProduct)
                ModelState.AddModelError("", $"Tối đa {ProductImage.MaxPerProduct} ảnh phụ.");
        }

        private static string MakeKey(string sku) => Regex.Replace(sku.Trim().ToLowerInvariant(), @"[^a-z0-9\-]+", "-").Trim('-');

        private async Task Apply(Product p, AdminProductFormViewModel m)
        {
            var isNew = p.Id == 0;
            p.Name = m.Name.Trim(); p.Sku = m.Sku.Trim(); p.CategoryId = m.CategoryId;
            if (isNew)
            {
                var key = MakeKey(p.Sku);
                var baseKey = key; var n = 2;
                while (await _db.Products.AnyAsync(x => x.Key == key)) key = $"{baseKey}-{n++}";
                p.Key = key;
            }
            var brandName = Clean(m.Brand);
            if (brandName is not null && brandName.Length > 80) brandName = brandName[..80];
            // Thương hiệu nằm ở bảng db_Brands: dùng lại nếu đã có, chưa có thì tạo mới
            p.BrandRef = brandName is null ? null
                : await _db.Brands.FirstOrDefaultAsync(b => b.Name == brandName) ?? new Brand { Name = brandName };
            p.Spec = Clean(m.Spec); p.Type = Clean(m.Type); p.Description = Clean(m.Description); p.Warranty = Clean(m.Warranty);
            p.About = Clean(m.About); p.Highlights = Lines(m.Highlights); p.Specs = Lines(m.Specs); p.Delivery = Lines(m.Delivery);
            p.Stock = m.Stock; p.IsActive = m.IsActive; p.UpdatedAt = DateTime.UtcNow;

            // SQL chỉ lưu VNĐ: giá nhập bằng USD được quy đổi theo tỷ giá. Giá lẻ ở cột Price, các bậc từ 2 trở lên ở db_ProductPriceTiers
            decimal Vnd(decimal x) => Math.Round(m.Currency == "USD" ? x * _fx.UsdToVndRate : x, 0, MidpointRounding.AwayFromZero);
            p.Price = Vnd(m.Price);
            _db.PriceTiers.RemoveRange(p.PriceTiers.ToList());
            p.PriceTiers.Clear();
            foreach (var t in m.Tiers.Where(t => t.MinQty >= 2 && t.UnitPrice > 0).OrderBy(t => t.MinQty))
                p.PriceTiers.Add(new PriceTier { MinQty = t.MinQty, UnitPrice = Vnd(t.UnitPrice) });

            // ảnh chính
            if (m.RemoveMain && p.MainImageUrl != null) { _images.Delete(p.MainImageUrl); p.MainImageUrl = null; }
            if (m.MainImage is { Length: > 0 })
            {
                var url = await _images.SaveAsync(m.MainImage, ImageKind.Main);
                _images.Delete(p.MainImageUrl); p.MainImageUrl = url;
            }
            // ảnh phụ: bỏ ảnh được đánh dấu xóa, thêm ảnh mới, tối đa 3
            foreach (var img in p.Images.Where(i => m.RemoveGallery.Contains(i.Url)).ToList())
            { _images.Delete(img.Url); p.Images.Remove(img); _db.ProductImages.Remove(img); }
            foreach (var f in m.GalleryFiles.Where(f => f.Length > 0))
            {
                if (p.Images.Count >= ProductImage.MaxPerProduct) break;
                p.Images.Add(new ProductImage { Url = await _images.SaveAsync(f, ImageKind.Gallery) });
            }
            var order = 1;                                   // SQL: SortOrder từ 1 đến 3
            foreach (var img in p.Images) img.SortOrder = order++;
        }

        private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();
        private static string? Lines(string? s) =>
            string.IsNullOrWhiteSpace(s) ? null : string.Join("\n", s.Replace("\r", "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
    }
}
