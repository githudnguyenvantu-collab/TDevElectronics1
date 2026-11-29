using Microsoft.AspNetCore.Mvc;
using TDevElectronics.Services;

namespace TDevElectronics.Controllers
{
    /// <summary>
    /// Trả JSON cho chatbot khách (Phần việc D, giai đoạn 2).
    /// Config: cài đặt chatbot lưu CSDL. Products(q): danh sách sản phẩm từ CatalogService để chatbot tìm theo tên hoặc hãng
    /// ở mọi trang (kể cả trang không có thẻ sản phẩm như Cart, Checkout, Account). Giai đoạn 2 đổi sang CatalogService của B.
    /// </summary>
    [Route("Chatbot")]
    public class ChatbotController : Controller
    {
        private readonly ICatalogService _catalog;
        private readonly IChatbotService _bots;
        public ChatbotController(ICatalogService catalog, IChatbotService bots) { _catalog = catalog; _bots = bots; }

        // GET /Chatbot/Config : cài đặt chatbot khách lấy từ CSDL (Admin → Settings → Chatbot)
        [HttpGet("Config")]
        public async Task<IActionResult> Config() => Json((await _bots.GetAsync()).Cust);

        // GET /Chatbot/Products?q=macbook   (bỏ q thì trả toàn bộ, tối đa 60 sản phẩm)
        [HttpGet("Products")]
        public async Task<IActionResult> Products(string? q)
        {
            var list = await _catalog.SearchAsync(new CatalogQuery(q));
            return Json(list.Take(60).Select(p => new
            {
                k = p.Key,                       // khóa sản phẩm, chatbot mở /Product/Detail/{k}
                n = p.Name,
                b = p.Brand.ToUpperInvariant(),
                p = p.PriceText,
                d = p.Spec
            }));
        }
    }
}
