using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using TDevElectronics.Helpers;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;
using TDevElectronics.Models.ViewModels;
using TDevElectronics.Services;

namespace TDevElectronics.Controllers
{
    /// <summary>
    /// Thanh toán 4 bước (Phần việc C): địa chỉ, giao hàng, thanh toán, xác nhận.
    /// PlaceOrder ghi đơn thật vào SQL Server (transaction, trừ tồn kho); giá luôn đọc lại từ CSDL.
    /// </summary>
    public class CheckoutController : Controller
    {
        private const string LastOrderKey = "tdev.lastOrder";
        private static readonly string[] Months = { "Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec" };
        private readonly ICartService _cart;
        private readonly IOrderService _orders;
        private readonly IAuthService _auth;

        public CheckoutController(ICartService cart, IOrderService orders, IAuthService auth)
        {
            _cart = cart;
            _orders = orders;
            _auth = auth;
        }

        // /Checkout : trang thanh toán (giao diện 4 bước do app.js + cart-checkout.js điều khiển)
        public async Task<IActionResult> Index() => View(new CheckoutViewModel { Cart = await _cart.GetAsync() });

        // POST /Checkout/PlaceOrder : kiểm tra địa chỉ rồi ghi đơn. Không nhận giá từ trình duyệt.
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder([FromBody] PlaceOrderRequest req)
        {
            if (req is null) return BadRequest(new { ok = false, errors = new Dictionary<string, string> { ["form"] = "Invalid request." } });
            var errors = Validate(req);
            foreach (var (field, state) in ModelState)
            {
                if (state.Errors.Count == 0) continue;
                var key = field == nameof(PlaceOrderRequest.CountryCode) ? "country" : char.ToLowerInvariant(field[0]) + field[1..];
                if (!errors.ContainsKey(key)) errors[key] = state.Errors[0].ErrorMessage;
            }
            if (!PaymentMethodInfo.TryParseKey(req.Payment, out _)) errors["payment"] = "Choose a payment method.";
            if (!string.IsNullOrWhiteSpace(req.Ref) && !System.Text.RegularExpressions.Regex.IsMatch(req.Ref, @"^TD-\d{3,8}$")) errors["ref"] = "Invalid order reference.";
            if (errors.Count > 0) return BadRequest(new { ok = false, errors });

            // Giỏ trình duyệt gửi kèm (đã chụp lúc bấm Place Order) ưu tiên; chỉ lấy key và số lượng, giá đọc từ CSDL.
            var source = req.Items.Count > 0
                ? req.Items.GroupBy(i => i.Key).ToDictionary(g => g.Key, g => g.Sum(i => i.Qty))
                : await _cart.GetItemsAsync();

            var userId = int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var uid) ? uid : (int?)null;
            var result = await _orders.PlaceOrderAsync(req, source, userId);
            if (!result.Ok) return BadRequest(new { ok = false, errors = result.Errors });

            var order = result.Order!;
            HttpContext.Session.SetString(LastOrderKey, order.Code);
            _cart.Clear();

            // Lần đặt đầu tiên: nhớ địa chỉ này làm mặc định cho khách đã đăng nhập (lần sau thanh toán tự điền, như Shopee)
            string? savedAddress = null;
            if (userId is int sid)
            {
                var prof = await _auth.GetProfileAsync(sid);
                if (prof is not null && string.IsNullOrWhiteSpace(prof.AddressJson))
                {
                    var clean = new Dictionary<string, string>
                    {
                        ["cc"] = (req.CountryCode ?? "").Trim().ToUpperInvariant(), ["n"] = req.FullName.Trim(), ["co"] = req.Company?.Trim() ?? "", ["e"] = req.Email.Trim(), ["ph"] = req.Phone.Trim(),
                        ["l1"] = req.Line1.Trim(), ["l2"] = req.Line2?.Trim() ?? "", ["w"] = req.Ward?.Trim() ?? "", ["d"] = req.District?.Trim() ?? "",
                        ["c"] = req.City?.Trim() ?? "", ["r"] = req.Region?.Trim() ?? "", ["p"] = req.PostalCode?.Trim() ?? ""
                    };
                    savedAddress = System.Text.Json.JsonSerializer.Serialize(clean);
                    await _auth.SaveProfileAsync(sid, string.IsNullOrWhiteSpace(prof.Company) ? clean["co"] : prof.Company, string.IsNullOrWhiteSpace(prof.Phone) ? clean["ph"] : prof.Phone, savedAddress);
                }
            }

            return Json(new
            {
                ok = true, orderRef = order.Code, total = order.Total, payment = order.Payment.DisplayName(), txn = order.Payments.FirstOrDefault()?.TxnCode,
                status = order.PaymentStatus, eta = EtaText(),
                successUrl = Url.Action("Success", "Checkout", new { id = order.Code })
            });
        }

        // /Checkout/Success/TD-1049 : xác nhận đơn vừa đặt (chủ đơn hoặc người vừa đặt trong phiên này)
        public async Task<IActionResult> Success(string? id)
        {
            id ??= HttpContext.Session.GetString(LastOrderKey);
            if (string.IsNullOrEmpty(id)) return RedirectToAction("Index", "Cart");
            var order = await _orders.GetDetailAsync(id);
            if (order is null) return RedirectToAction("Index", "Cart");

            var uid = int.TryParse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var u) ? u : (int?)null;
            var owner = uid != null && order.UserId == uid;
            var justPlaced = HttpContext.Session.GetString(LastOrderKey) == order.Code;
            if (!owner && !justPlaced) return NotFound();

            return View(new OrderSummary
            {
                Ref = order.Code, PlacedAt = order.CreatedAt.ToLocalTime(), Name = order.CustomerName, Email = order.CustomerEmail,
                ShipTo = order.ShippingAddress, PaymentKey = order.Payment.Key(), PaymentName = order.Payment.DisplayName(),
                PaymentStatus = order.PaymentStatus, Eta = EtaText(), Subtotal = order.Subtotal, Shipping = order.Shipping,
                Tax = order.Tax, Fee = order.Fee, Total = order.Total,
                Lines = order.Items.Select(l => new OrderSummaryLine { Name = l.ProductName, Sku = l.Sku, Qty = l.Quantity, Unit = l.UnitPrice, Line = l.LineTotal }).ToList()
            });
        }

        // ---------------- kiểm tra dữ liệu ----------------

        internal static Dictionary<string, string> Validate(PlaceOrderRequest r)
        {
            var e = new Dictionary<string, string>();
            var cc = (r.CountryCode ?? "").Trim().ToUpperInvariant();

            if ((r.FullName ?? "").Trim().Length < 2) e["fullName"] = "Enter your full name.";
            if (!new EmailAddressAttribute().IsValid((r.Email ?? "").Trim())) e["email"] = "Enter a valid email address.";
            if (!CountryData.IsKnownCountry(cc))
            {
                e["country"] = "Choose a country.";
                return e;
            }
            if (!CountryData.IsValidPhone(cc, r.Phone))
                e["phone"] = cc == "VN" ? "Enter a valid Vietnamese phone number, e.g. 0912 345 678."
                                        : "Enter a valid phone number, including the country code.";

            if (string.IsNullOrWhiteSpace(r.Line1)) e["line1"] = "Enter your street address.";
            if (cc == "VN" && string.IsNullOrWhiteSpace(r.Ward)) e["ward"] = "Enter your ward / commune.";
            if (cc != "VN" && string.IsNullOrWhiteSpace(r.City)) e["city"] = "Enter your city.";

            if (CountryData.IsRegionRequired(cc) && string.IsNullOrWhiteSpace(r.Region))
                e["region"] = "Choose or enter your state / province.";
            else
            {
                var list = CountryData.Regions(cc);
                if (list.Count > 0 && !string.IsNullOrWhiteSpace(r.Region) &&
                    !list.Any(x => x.Code.Equals(r.Region!.Trim(), StringComparison.OrdinalIgnoreCase) ||
                                   x.Name.Equals(r.Region!.Trim(), StringComparison.OrdinalIgnoreCase)))
                    e["region"] = "Choose a state / province from the list.";
            }

            if (!CountryData.IsValidPostalCode(cc, r.PostalCode))
            {
                var rule = CountryData.PostalRuleFor(cc);
                e["postalCode"] = string.IsNullOrWhiteSpace(r.PostalCode)
                    ? "Enter your postal code."
                    : $"Enter a valid postal code ({rule?.Hint}).";
            }
            return e;
        }

        /// <summary>Ngày giao dự kiến: 4 đến 5 ngày nữa, định dạng giống ETA trong app.js (ví dụ "Nov 13–14").</summary>
        private static string EtaText()
        {
            var a = DateTime.Today.AddDays(4);
            var b = DateTime.Today.AddDays(5);
            return $"{Months[a.Month - 1]} {a.Day}–{(a.Month == b.Month ? "" : Months[b.Month - 1] + " ")}{b.Day}";
        }
    }
}
