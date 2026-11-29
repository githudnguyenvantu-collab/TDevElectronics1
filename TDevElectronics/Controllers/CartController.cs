using Microsoft.AspNetCore.Mvc;
using TDevElectronics.Services;

namespace TDevElectronics.Controllers
{
    /// <summary>Dữ liệu một dòng giỏ hàng gửi từ trình duyệt.</summary>
    public sealed record CartItemRequest(string Key, int Qty = 1);

    /// <summary>
    /// Giỏ hàng (Phần việc C). Trang /Cart hiển thị giao diện giỏ; các action POST giữ bản sao giỏ trong Session
    /// (key và số lượng; giá, tồn kho đọc thật từ CSDL, có bậc giá theo số lượng, ship và VAT) và trả JSON tổng tiền.
    /// Trình duyệt vẫn giữ giỏ trong localStorage để giao diện phản hồi ngay; cart-checkout.js đồng bộ lên đây qua Sync.
    /// </summary>
    public class CartController : Controller
    {
        private readonly ICartService _cart;
        public CartController(ICartService cart) => _cart = cart;

        // /Cart : trang giỏ hàng
        public async Task<IActionResult> Index() => View(await _cart.GetAsync());

        // Các POST dưới đây chỉ đổi giỏ trong Session của chính người gọi (không ghi CSDL, không lộ dữ liệu người khác)
        [HttpPost, IgnoreAntiforgeryToken]
        public async Task<IActionResult> Add([FromBody] CartItemRequest req) => Json((await _cart.AddAsync(req.Key, req.Qty)).ToJson());

        [HttpPost, IgnoreAntiforgeryToken]
        public async Task<IActionResult> Update([FromBody] CartItemRequest req) => Json((await _cart.SetQuantityAsync(req.Key, req.Qty)).ToJson());

        [HttpPost, IgnoreAntiforgeryToken]
        public async Task<IActionResult> Remove([FromBody] CartItemRequest req) => Json((await _cart.RemoveAsync(req.Key)).ToJson());

        // POST /Cart/Sync : thay toàn bộ giỏ bằng bản của trình duyệt (key → số lượng), dùng cho cart-checkout.js
        [HttpPost, IgnoreAntiforgeryToken]
        public async Task<IActionResult> Sync([FromBody] Dictionary<string, int> items) =>
            Json((await _cart.SyncAsync(items ?? new Dictionary<string, int>())).ToJson());
    }
}
