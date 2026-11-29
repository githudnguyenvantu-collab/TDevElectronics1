using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TDevElectronics.Models.ViewModels;
using TDevElectronics.Services;

namespace TDevElectronics.Controllers
{
    /// <summary>
    /// Khu tài khoản khách hàng: Index, Orders, CancelRequest, Settings (đọc đơn thật của người đang đăng nhập).
    /// Login, Register, Logout, SaveAvatar nằm ở AccountController.Auth.cs (cùng class partial).
    /// </summary>
    public partial class AccountController : Controller
    {
        private int CurrentUserId => int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var id) ? id : 0;

        // /Account : tổng quan, đơn hàng, yêu thích, hồ sơ (app.js đổi tab theo ?view=). Mọi số liệu lấy từ CSDL của chính người đăng nhập.
        [Authorize]
        public async Task<IActionResult> Index([FromServices] IOrderService orders, [FromServices] IAuthService auth, [FromServices] IQuoteService quotes)
        {
            var uid = CurrentUserId;
            var mine = await orders.GetForUserAsync(uid);
            var pays = await orders.GetPaymentsForUserAsync(uid);
            var profile = await auth.GetProfileAsync(uid);
            var qs = await quotes.GetForUserAsync(uid);
            return View(new AccountViewModel
            {
                FullName = profile?.Name ?? User.Identity?.Name ?? "",
                Email = profile?.Email ?? User.FindFirst(ClaimTypes.Email)?.Value ?? "",
                Company = profile?.Company ?? "",
                JobTitle = "",
                Phone = profile?.Phone ?? "",
                AddressJson = profile?.AddressJson ?? "",
                OrderCount = mine.Count,
                CancellableCount = mine.Count(o => o.CustomerCanCancel),
                Orders = mine.Take(5).ToList(),
                Payments = pays.Take(10).ToList(),
                OpenQuotes = qs.Count(q => q.Status is Models.Enums.QuoteStatus.Pending or Models.Enums.QuoteStatus.UnderReview or Models.Enums.QuoteStatus.Quoted),
                QuotesReady = qs.Count(q => q.Status == Models.Enums.QuoteStatus.Quoted)
            });
        }

        public sealed record ProfileRequest(string? Company, string? Phone, System.Text.Json.JsonElement Address);

        // POST /Account/SaveProfile : lưu địa chỉ giao hàng mặc định (thanh toán sẽ tự điền). Kiểm tra bằng đúng luật của Checkout.
        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveProfile([FromBody] ProfileRequest req, [FromServices] IAuthService auth)
        {
            if (req is null || req.Address.ValueKind != System.Text.Json.JsonValueKind.Object)
                return BadRequest(new { ok = false, errors = new Dictionary<string, string> { ["form"] = "Invalid request." } });
            string G(string k) => req.Address.TryGetProperty(k, out var v) && v.ValueKind == System.Text.Json.JsonValueKind.String ? (v.GetString() ?? "").Trim() : "";
            var a = new PlaceOrderRequest
            {
                FullName = G("n"),
                Company = G("co"),
                Email = G("e"),
                Phone = G("ph"),
                CountryCode = G("cc").ToUpperInvariant(),
                Line1 = G("l1"),
                Line2 = G("l2"),
                Ward = G("w"),
                District = G("d"),
                City = G("c"),
                Region = G("r"),
                PostalCode = G("p")
            };
            var errors = CheckoutController.Validate(a);
            if (errors.Count > 0) return BadRequest(new { ok = false, errors });
            string C(string v, int n) => v.Length <= n ? v : v[..n];
            var clean = new Dictionary<string, string>
            {
                ["cc"] = a.CountryCode,
                ["n"] = C(a.FullName, 100),
                ["co"] = C(a.Company ?? "", 120),
                ["e"] = C(a.Email, 150),
                ["ph"] = C(a.Phone, 30),
                ["l1"] = C(a.Line1, 200),
                ["l2"] = C(a.Line2 ?? "", 200),
                ["w"] = C(a.Ward ?? "", 100),
                ["d"] = C(a.District ?? "", 100),
                ["c"] = C(a.City ?? "", 100),
                ["r"] = C(a.Region ?? "", 100),
                ["p"] = C(a.PostalCode ?? "", 20)
            };
            var json = System.Text.Json.JsonSerializer.Serialize(clean);
            var r = await auth.SaveProfileAsync(CurrentUserId, clean["co"], clean["ph"], json);
            return r.Ok ? Json(new { ok = true, address = clean }) : BadRequest(new { ok = false, errors = new Dictionary<string, string> { ["form"] = r.Message } });
        }

        // /Account/Orders : danh sách đơn dựng ở server, mỗi đơn có nút gửi yêu cầu hủy kèm lý do
        [Authorize]
        public async Task<IActionResult> Orders([FromServices] IOrderService orders) =>
            View(await orders.GetForUserAsync(CurrentUserId));

        // POST /Account/CancelRequest : đơn giữ nguyên trạng thái, chờ admin duyệt hoặc từ chối
        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelRequest(CancelRequestViewModel model, [FromServices] IOrderService orders)
        {
            if (!ModelState.IsValid)
            {
                TempData["Error"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                return RedirectToAction(nameof(Orders));
            }

            var reason = model.Reason == "Khác" ? $"Khác: {model.Detail!.Trim()}" : model.Reason;
            var r = await orders.RequestCancelAsync(model.OrderId, CurrentUserId, reason);
            TempData[r.Ok ? "Success" : "Error"] = r.Message;
            return RedirectToAction(nameof(Orders));
        }

        // /Account/Settings : giao diện sáng/tối, nhận email (app.js lưu lựa chọn)
        [Authorize]
        public IActionResult Settings() => View();
    }
}
