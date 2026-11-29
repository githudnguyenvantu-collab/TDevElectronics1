using Microsoft.AspNetCore.Mvc;
using TDevElectronics.Services;

namespace TDevElectronics.ViewComponents
{
    /// <summary>
    /// Cầu nối cài đặt website (D): ghi cài đặt lấy từ CSDL (tên cửa hàng, màu, thanh thông báo, bảo trì, tỷ giá, banner, sản phẩm trang chủ, chatbot)
    /// vào các khóa localStorage mà app.js, hero.js, home-products.js, chatbot.js đọc, TRƯỚC KHI các script đó chạy.
    /// CSDL luôn là nguồn đúng. Giao diện vì thế giữ nguyên như template; admin-quotes-settings.js gửi mọi thay đổi ngược về server.
    /// </summary>
    public class SiteBridgeViewComponent : ViewComponent
    {
        private readonly ISettingService _settings;
        public SiteBridgeViewComponent(ISettingService settings) => _settings = settings;

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var rd = ViewContext.RouteData.Values;
            var controller = rd["controller"]?.ToString();
            var action = rd["action"]?.ToString();
            var area = rd["area"]?.ToString();
            var needHero = (controller == "Home" && action == "Index") || (area == "Admin" && controller == "Settings");
            return View("Default", await _settings.GetBridgeJsonAsync(needHero));
        }
    }
}
