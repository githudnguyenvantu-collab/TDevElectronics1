using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TDevElectronics.Services;

namespace TDevElectronics.Areas.Admin.Controllers
{
    /// <summary>
    /// Settings → Edit pages (B). Trình chỉnh sửa (page-edit.js) chạy trong iframe của trang khách khi ?pe=1&amp;embed=1.
    /// Mọi thao tác ghi đều kiểm tra vai trò Admin và mã CSRF ở server; nội dung được lọc trước khi lưu.
    /// </summary>
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class PagesController : Controller
    {
        public sealed record SaveRequest(string Key, JsonNode? Data);
        public sealed record ResetRequest(string Key);

        private readonly IPageContentService _pages;
        private readonly IImageService _images;

        public PagesController(IPageContentService pages, IImageService images)
        {
            _pages = pages;
            _images = images;
        }

        [HttpGet]
        public async Task<IActionResult> Load(string key)
        {
            if (!_pages.IsKnown(key)) return NotFound();
            return Content(await _pages.GetJsonAsync(key) ?? "{}", "application/json");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Save([FromBody] SaveRequest req)
        {
            var r = await _pages.SaveAsync(req?.Key ?? "", req?.Data);
            return r.Ok ? Json(new { ok = true, message = r.Message }) : BadRequest(new { ok = false, error = r.Message });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Reset([FromBody] ResetRequest req)
        {
            if (!_pages.IsKnown(req?.Key)) return BadRequest(new { ok = false });
            await _pages.ResetAsync(req!.Key);
            return Json(new { ok = true });
        }

        // Tải ảnh lên (JPG, PNG, WebP, tối đa 5 MB), trả đường dẫn /uploads/...
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadImage(IFormFile file)
        {
            try { return Json(new { ok = true, url = await _images.SaveAsync(file, ImageKind.Banner) }); }
            catch (ArgumentException ex) { return BadRequest(new { ok = false, error = ex.Message }); }
        }
    }
}
