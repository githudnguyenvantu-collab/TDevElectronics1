using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using TDevElectronics.Models.Enums;
using TDevElectronics.Services;

namespace TDevElectronics.ViewComponents
{
    /// <summary>
    /// Cầu nối báo giá cho trang Admin → Quote Requests: ghi báo giá từ CSDL vào các khóa mà app.js đọc (aq, qov, qdel, qdet, qrows, qc)
    /// để bảng, bộ lọc và cửa sổ xem/sửa vẫn y như template. Thay đổi của admin được admin-quotes-settings.js gửi về /Admin/Quotes/Sync.
    /// </summary>
    public class QuoteBridgeViewComponent : ViewComponent
    {
        // 4 báo giá gốc có sẵn trong app.js của template (BASE_QUO)
        private static readonly string[] BaseIds = { "Q-2084", "Q-2083", "Q-2078", "Q-2065" };
        private readonly IQuoteService _quotes;
        public QuoteBridgeViewComponent(IQuoteService quotes) => _quotes = quotes;

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var all = await _quotes.GetAllAsync();
            var en = CultureInfo.GetCultureInfo("en-GB");
            var aq = all.Where(q => !BaseIds.Contains(q.Code))
                        .Select(q => new { id = q.Code, co = q.Company, proj = q.ProjectName, amt = q.AmountBeforeTax, status = q.Status.DisplayName() });
            var qov = all.ToDictionary(q => q.Code, q => (object)new { amt = q.AmountBeforeTax, status = q.Status.DisplayName(), note = q.InternalNote ?? "" });
            var qdel = BaseIds.Where(b => all.All(q => q.Code != b));
            var qdet = all.ToDictionary(q => q.Code, q => (object)new
            {
                contact = q.ContactName, email = q.Email, phone = q.Phone ?? "", tax = q.TaxId ?? "", date = q.TargetDeliveryDate ?? "",
                budget = q.Budget ?? "", addr = q.DeliveryAddress ?? "", notes = q.Notes ?? "",
                at = q.CreatedAt.ToString("d MMM yyyy", en),
                lines = q.Items.Select(i => new object[] { i.ProductName, i.Sku, i.Quantity, i.QuotedUnitPrice })
            });
            var max = all.Select(q => int.TryParse(q.Code.AsSpan(2), out var n) ? n : 0).DefaultIfEmpty(2084).Max();
            var json = JsonSerializer.Serialize(new { aq, qov, qdel, qdet, qc = Math.Max(max, 2084) });
            return View("Default", json);
        }
    }
}
