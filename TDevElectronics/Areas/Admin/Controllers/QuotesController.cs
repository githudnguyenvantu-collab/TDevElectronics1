using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TDevElectronics.Models.Enums;
using TDevElectronics.Services;

namespace TDevElectronics.Areas.Admin.Controllers
{
    /// <summary>
    /// Quản lý yêu cầu báo giá (Phần việc D, giai đoạn 2): Index, Detail, UpdateStatus, Sync, Export (Excel, PDF, CSV).
    /// Danh sách và cửa sổ xem/sửa vẫn do app.js dựng như template; dữ liệu lấy từ CSDL qua QuoteBridge, thay đổi gửi về Sync.
    /// </summary>
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class QuotesController : Controller
    {
        private readonly IQuoteService _quotes;
        private readonly IExportService _export;
        private readonly INotificationService _notes;

        public QuotesController(IQuoteService quotes, IExportService export, INotificationService notes)
        { _quotes = quotes; _export = export; _notes = notes; }

        public async Task<IActionResult> Index() => View(await _quotes.GetAllAsync());

        public async Task<IActionResult> Detail(string id)
        {
            var q = await _quotes.GetAsync(id ?? "");
            return q is null ? NotFound() : View(q);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(string id, string status)
        {
            var r = await _quotes.UpdateStatusAsync(id, status);
            TempData[r.Ok ? "Success" : "Error"] = r.Message;
            return RedirectToAction(nameof(Detail), new { id });
        }

        /// <summary>admin-quotes-settings.js gửi toàn bộ thay đổi trên trang (tạo, sửa, xóa) dạng JSON.</summary>
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Sync([FromBody] AdminQuoteSync sync)
        {
            var r = await _quotes.SyncAdminAsync(sync ?? new());
            return Json(new { ok = r.Ok, message = r.Message });
        }

        /// <summary>format = xlsx | pdf | csv. status ("Under review", "Quoted"...) và q lọc giống bộ lọc trên màn hình.</summary>
        public async Task<IActionResult> Export(string format = "xlsx", string? status = null, string? q = null)
        {
            var list = (await _quotes.GetAllAsync()).AsEnumerable();
            if (!string.IsNullOrWhiteSpace(status) && !status.Equals("all", StringComparison.OrdinalIgnoreCase) && QuoteStatusInfo.TryParseDisplay(status, out var st))
                list = list.Where(x => x.Status == st);
            if (!string.IsNullOrWhiteSpace(q))
            {
                var k = q.Trim();
                list = list.Where(x => x.Code.Contains(k, StringComparison.OrdinalIgnoreCase) || x.Company.Contains(k, StringComparison.OrdinalIgnoreCase)
                                    || x.ProjectName.Contains(k, StringComparison.OrdinalIgnoreCase));
            }
            var headers = new[] { "Quote", "Company", "Contact", "Project", "Before tax (USD)", "Status", "Date" };
            var rows = list.Select(x => (IEnumerable<object?>)new object?[]
                { x.Code, x.Company, x.ContactName, x.ProjectName, x.AmountBeforeTax, x.Status.DisplayName(), x.CreatedAt.ToLocalTime() }).ToList();
            var stamp = DateTime.Now.ToString("yyyyMMdd");
            return (format ?? "").ToLowerInvariant() switch
            {
                "pdf" => File(_export.ToPdf("Quote requests", headers, rows), ExportContentTypes.Pdf, $"quotes-{stamp}.pdf"),
                "csv" => File(_export.ToCsv(headers, rows), ExportContentTypes.Csv, $"quotes-{stamp}.csv"),
                _ => File(_export.ToExcel("Quotes", headers, rows), ExportContentTypes.Xlsx, $"quotes-{stamp}.xlsx")
            };
        }
    }
}
