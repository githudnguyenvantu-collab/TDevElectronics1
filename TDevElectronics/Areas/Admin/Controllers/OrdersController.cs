using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TDevElectronics.Models.Entities;
using TDevElectronics.Services;

namespace TDevElectronics.Areas.Admin.Controllers
{
    /// <summary>
    /// Quản lý đơn hàng (C). Luồng hủy: khách gửi yêu cầu (Account/CancelRequest), admin duyệt (ApproveCancel)
    /// hoặc từ chối kèm lý do (RejectCancel); admin cũng hủy trực tiếp (Cancel) kèm lý do.
    /// </summary>
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class OrdersController : Controller
    {
        private readonly IOrderService _orders;
        private readonly IExportService _export;

        public OrdersController(IOrderService orders, IExportService export)
        {
            _orders = orders; _export = export;
        }

        // GET /Admin/Orders?tab=all|Pending|Processing|Shipped|Delivered|Cancelled|CancelRequests&q=&page=
        public async Task<IActionResult> Index(string? tab, string? q, int page = 1)
        {
            tab = string.IsNullOrEmpty(tab) ? "all" : tab;
            var f = new OrderFilter(tab == "CancelRequests" ? null : tab, q, tab == "CancelRequests", page, 5000);   // một bảng đầy đủ như template, lọc ngay trong trang
            ViewBag.Tab = tab;
            ViewBag.Query = q;
            return View(await _orders.SearchAsync(f));
        }

        // Nội dung hộp thoại "Order TD-xxxx" (giống template); admin-crud.js nạp vào .mdl
        public async Task<IActionResult> Quick(string id)
        {
            var o = await _orders.GetDetailAsync(id);
            return o is null ? NotFound() : PartialView("_OrderModal", o);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id) => Done(id, await _orders.DeleteAsync(id), true);

        public async Task<IActionResult> Detail(string id)
        {
            var o = await _orders.GetDetailAsync(id);
            return o is null ? NotFound() : View(o);
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(string id, string status, string? reason)
            => Done(id, status == "Cancelled" ? await _orders.CancelAsync(id, reason, Me) : await _orders.UpdateStatusAsync(id, status));

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(string id, string? reason) => Done(id, await _orders.CancelAsync(id, reason, Me));

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveCancel(string id) => Done(id, await _orders.ApproveCancelAsync(id));

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectCancel(string id, string? reason) => Done(id, await _orders.RejectCancelAsync(id, reason));

        // Đang xuất CSV; khi D hoàn thành IExportService (ClosedXML, QuestPDF) chỉ cần đổi sang ToExcel / ToPdf
        public async Task<IActionResult> Export(string? tab, string? q, string format = "xlsx")
        {
            var page = await _orders.SearchAsync(new OrderFilter(tab is "all" or "CancelRequests" ? null : tab, q, tab == "CancelRequests", 1, 5000));
            var bytes = _export.ToCsv(
                new[] { "Order", "Customer", "Company", "Email", "Date", "Items", "Total (USD)", "Payment", "Status" },
                page.Items.Select(v => (IEnumerable<object?>)new object?[]
                    { v.Order.Id, v.Order.Customer, v.Order.Company, v.Order.Email, v.Order.Date, v.Order.Items, v.Order.Total, v.Order.Payment, v.Status }));
            return File(bytes, "text/csv", "orders.csv");
        }

        private int? Me => int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var n) ? n : null;

        private IActionResult Done(string id, OpResult r, bool toList = false)
        {
            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest") return Json(new { ok = r.Ok, message = r.Message });
            if (toList) { TempData[r.Ok ? "Success" : "Error"] = r.Message; return RedirectToAction(nameof(Index)); }
            TempData[r.Ok ? "Success" : "Error"] = r.Message;
            return RedirectToAction(nameof(Detail), new { id });
        }
    }
}
