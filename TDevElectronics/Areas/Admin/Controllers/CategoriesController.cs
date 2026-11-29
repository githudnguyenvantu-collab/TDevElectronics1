using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TDevElectronics.Data;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.ViewModels;
using TDevElectronics.Services;

namespace TDevElectronics.Areas.Admin.Controllers
{
    /// <summary>Quản lý danh mục (B): thêm, sửa, xóa, hai ảnh riêng (thẻ trang chủ, banner), thứ tự luôn dồn lại 1..N.</summary>
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class CategoriesController : Controller
    {
        private readonly AppDbContext _db;
        private readonly IImageService _images;
        private readonly IExportService _export;

        public CategoriesController(AppDbContext db, IImageService images, IExportService export)
        {
            _db = db; _images = images; _export = export;
        }

        public async Task<IActionResult> Index()
        {
            var cats = await _db.Categories.AsNoTracking().OrderBy(c => c.DisplayOrder).ToListAsync();
            var counts = (await _db.Products.AsNoTracking().Select(p => p.CategoryId).ToListAsync())
                .GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
            return View(cats.Select(c => new CategoryRow(c.Id, c.Name, c.Slug, c.DisplayOrder, c.IsActive,
                counts.GetValueOrDefault(c.Id), c.ImageUrl, CategoryItem.BaseSlugs.Contains(c.Slug))).ToList());
        }

        public async Task<IActionResult> Create() =>
            View(new CategoryFormViewModel { DisplayOrder = await _db.Categories.CountAsync() + 1 });

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CategoryFormViewModel m)
        {
            if (await _db.Categories.AnyAsync(c => c.Slug == m.Slug)) ModelState.AddModelError(nameof(m.Slug), "Slug này đã tồn tại.");
            if (await _db.Categories.AnyAsync(c => c.Name == m.Name.Trim())) ModelState.AddModelError(nameof(m.Name), "Tên danh mục này đã tồn tại.");
            if (!ModelState.IsValid) return View(m);

            // SQL yêu cầu DisplayOrder >= 1; Renumber bên dưới sẽ đặt lại đúng vị trí
            var c = new Category { Name = m.Name.Trim(), Slug = m.Slug, IsActive = m.IsActive, DisplayOrder = Math.Max(1, m.DisplayOrder), Pill = m.Name.Trim(), Title = m.Name.Trim(), Icon = "box" };
            try { await ApplyImages(c, m); }
            catch (ArgumentException ex) { ModelState.AddModelError("", ex.Message); return View(m); }
            _db.Categories.Add(c);
            await _db.SaveChangesAsync();
            await Renumber(c, m.DisplayOrder);
            TempData["Success"] = $"Đã thêm danh mục {c.Name}.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var c = await _db.Categories.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
            if (c is null) return NotFound();
            return View(ToForm(c));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, CategoryFormViewModel m)
        {
            var c = await _db.Categories.FirstOrDefaultAsync(x => x.Id == id);
            if (c is null) return NotFound();
            m.Id = id; m.SlugLocked = CategoryItem.BaseSlugs.Contains(c.Slug);
            if (m.SlugLocked) { m.Slug = c.Slug; ModelState.Remove(nameof(m.Slug)); }
            m.ImageUrl = c.ImageUrl; m.BannerUrl = c.BannerUrl;
            if (await _db.Categories.AnyAsync(x => x.Slug == m.Slug && x.Id != id)) ModelState.AddModelError(nameof(m.Slug), "Slug này đã tồn tại.");
            if (await _db.Categories.AnyAsync(x => x.Name == m.Name.Trim() && x.Id != id)) ModelState.AddModelError(nameof(m.Name), "Tên danh mục này đã tồn tại.");
            if (!ModelState.IsValid) return View(m);

            c.Name = m.Name.Trim(); c.Slug = m.Slug; c.IsActive = m.IsActive;
            try { await ApplyImages(c, m); }
            catch (ArgumentException ex) { ModelState.AddModelError("", ex.Message); return View(m); }
            await _db.SaveChangesAsync();
            await Renumber(c, m.DisplayOrder);
            TempData["Success"] = $"Đã cập nhật danh mục {c.Name}. Số thứ tự các danh mục được dồn lại 1..N.";
            return RedirectToAction(nameof(Index));
        }

        // Không cho xóa khi danh mục còn sản phẩm
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var c = await _db.Categories.FirstOrDefaultAsync(x => x.Id == id);
            if (c is null) return NotFound();
            var n = await _db.Products.CountAsync(p => p.CategoryId == id);
            if (n > 0) { TempData["Error"] = $"Danh mục {c.Name} còn {n} sản phẩm. Hãy chuyển sang danh mục khác trước."; return RedirectToAction(nameof(Index)); }
            _images.Delete(c.ImageUrl); _images.Delete(c.BannerUrl);
            _db.Categories.Remove(c);
            await _db.SaveChangesAsync();
            await Renumber(null, 0);
            TempData["Success"] = $"Đã xóa danh mục {c.Name}.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Export(string format = "xlsx")
        {
            var cats = await _db.Categories.AsNoTracking().OrderBy(c => c.DisplayOrder).ToListAsync();
            var counts = (await _db.Products.AsNoTracking().Select(p => p.CategoryId).ToListAsync()).GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
            var bytes = _export.ToCsv(new[] { "Order", "Category", "Slug", "Products", "Status" },
                cats.Select(c => (IEnumerable<object?>)new object?[] { c.DisplayOrder, c.Name, c.Slug, counts.GetValueOrDefault(c.Id), c.IsActive ? "Active" : "Hidden" }));
            return File(bytes, "text/csv", "categories.csv");
        }

        // ---------------- hỗ trợ ----------------

        private static CategoryFormViewModel ToForm(Category c) => new()
        {
            Id = c.Id, Name = c.Name, Slug = c.Slug, DisplayOrder = c.DisplayOrder, IsActive = c.IsActive,
            ImageUrl = c.ImageUrl, BannerUrl = c.BannerUrl, SlugLocked = CategoryItem.BaseSlugs.Contains(c.Slug)
        };

        private async Task ApplyImages(Category c, CategoryFormViewModel m)
        {
            if (m.RemoveImage && c.ImageUrl != null) { _images.Delete(c.ImageUrl); c.ImageUrl = null; }
            if (m.RemoveBanner && c.BannerUrl != null) { _images.Delete(c.BannerUrl); c.BannerUrl = null; }
            if (m.ImageFile is { Length: > 0 })
            {
                var url = await _images.SaveAsync(m.ImageFile, ImageKind.Gallery);
                _images.Delete(c.ImageUrl); c.ImageUrl = url;
            }
            if (m.BannerFile is { Length: > 0 })
            {
                var url = await _images.SaveAsync(m.BannerFile, ImageKind.Banner);
                _images.Delete(c.BannerUrl); c.BannerUrl = url;
            }
        }

        /// <summary>Đặt danh mục <paramref name="moving"/> vào vị trí mong muốn rồi dồn tất cả thành 1..N không trùng.</summary>
        private async Task Renumber(Category? moving, int position)
        {
            var all = await _db.Categories.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Id).ToListAsync();
            if (moving != null)
            {
                all.RemoveAll(c => c.Id == moving.Id);
                all.Insert(Math.Clamp(position - 1, 0, all.Count), moving);
            }
            for (var i = 0; i < all.Count; i++) all[i].DisplayOrder = i + 1;
            await _db.SaveChangesAsync();
        }
    }
}
