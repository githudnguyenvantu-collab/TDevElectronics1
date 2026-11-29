using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TDevElectronics.Models.ViewModels;
using TDevElectronics.Services;

namespace TDevElectronics.Controllers
{
    /// <summary>Báo giá của khách (Phần việc D, giai đoạn 2): Rfq, Submit, Index, Detail. Khách chỉ xem báo giá của chính mình.</summary>
    public class QuotesController : Controller
    {
        private readonly IQuoteService _quotes;
        public QuotesController(IQuoteService quotes) => _quotes = quotes;

        private int? CurrentUserId => int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : null;

        // /Quotes/Rfq : form yêu cầu báo giá (menu "Request a Quote")
        [HttpGet]
        public IActionResult Rfq() => View();

        // POST /Quotes/Rfq : dùng khi form bind RfqViewModel
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Rfq(RfqViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                return View();
            }
            var req = new RfqRequest
            {
                Company = model.Company, Project = model.ProjectName, Contact = model.ContactName, Email = model.Email, Phone = model.Phone,
                Tax = model.TaxId, Date = model.TargetDeliveryDate?.ToString("d MMM yyyy"), Budget = model.Budget?.ToString("C2", System.Globalization.CultureInfo.GetCultureInfo("en-US")),
                Addr = model.DeliveryAddress, Notes = model.Notes,
                Lines = model.Lines.Where(l => l.Quantity > 0).Select(l => new RfqLineInput { Sku = l.Sku, Name = l.Sku, Qty = l.Quantity }).ToList()
            };
            var r = await _quotes.SubmitAsync(req, CurrentUserId);
            if (!r.Ok) { TempData["Error"] = r.Message; return View(); }
            TempData["Success"] = $"Quote request {r.Code} sent. We reply within 1 business day.";
            return RedirectToAction(nameof(Detail), new { id = r.Code });
        }

        // POST /Quotes/Submit : form RFQ của template (quotes.js gửi JSON sau khi app.js lưu cục bộ)
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Submit([FromBody] RfqRequest req)
        {
            var r = await _quotes.SubmitAsync(req ?? new(), CurrentUserId);
            return Json(new { ok = r.Ok, message = r.Message, code = r.Code });
        }

        // /Quotes : báo giá của tôi
        [Authorize]
        public async Task<IActionResult> Index() => View(await _quotes.GetForUserAsync(CurrentUserId ?? 0));

        // /Quotes/Detail/Q-2078 : chỉ chủ báo giá mới xem được
        [Authorize]
        public async Task<IActionResult> Detail(string id)
        {
            var q = await _quotes.GetForUserAsync(CurrentUserId ?? 0, id ?? "");
            return q is null ? NotFound() : View(q);
        }
    }
}
