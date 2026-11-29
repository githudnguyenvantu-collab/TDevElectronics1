using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TDevElectronics.Models.Enums;
using TDevElectronics.Models.ViewModels;
using TDevElectronics.Services;

namespace TDevElectronics.Areas.Admin.Controllers
{
    /// <summary>Thân yêu cầu Sync: key là tên mục như trong template (cfg, fx, hero, homeprods, chatbot), value là JSON của mục đó, null nghĩa là khôi phục mặc định.</summary>
    public sealed class SettingsSyncRequest
    {
        public string Key { get; set; } = "";
        public JsonElement? Value { get; set; }
    }

    /// <summary>
    /// Cài đặt website (Phần việc D, giai đoạn 2): tỷ giá, thông tin website, banner, sản phẩm trang chủ, chatbot.
    /// Giao diện do app.js, hero.js, chatbot.js dựng y như template. Mọi thay đổi đi qua Sync, được kiểm tra giới hạn ở server rồi lưu CSDL.
    /// </summary>
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class SettingsController : Controller
    {
        private static readonly JsonSerializerOptions Json_ = new() { PropertyNameCaseInsensitive = true };
        private readonly ISettingService _settings;
        private readonly IChatbotService _bots;
        private readonly ICurrencyService _fx;

        public SettingsController(ISettingService settings, IChatbotService bots, ICurrencyService fx)
        { _settings = settings; _bots = bots; _fx = fx; }

        public IActionResult Index() => View();

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Sync([FromBody] SettingsSyncRequest req)
        {
            if (req is null || string.IsNullOrEmpty(req.Key)) return Json(new { ok = false, message = "Nothing to save." });
            var v = req.Value is { ValueKind: not JsonValueKind.Null and not JsonValueKind.Undefined } e ? e : (JsonElement?)null;
            try
            {
                OpResult r = req.Key switch
                {
                    "cfg" when v != null => await _settings.SaveSiteAsync(v.Value.Deserialize<SiteInfoDto>(Json_) ?? new()),
                    "fx" when v != null && v.Value.TryGetDecimal(out var rate) => await _fx.SetUsdToVndAsync(rate),
                    "hero" when v != null => await _settings.SaveHeroAsync(v.Value.Deserialize<List<HeroSlideDto>>(Json_) ?? new()),
                    "hero" => await _settings.ResetHeroAsync(),
                    "homeprods" when v != null => await _settings.SaveHomeProductsAsync((v.Value.Deserialize<HomeProductsDto>(Json_) ?? new()).Keys),
                    "homeprods" => await _settings.ResetHomeProductsAsync(),
                    "chatbot" when v != null => await _bots.SaveAsync(v.Value.Deserialize<ChatbotSettingsViewModel>(Json_) ?? new()),
                    "chatbot" => await _bots.ResetAsync(),
                    _ => new OpResult(true, "Ignored.")      // khóa khác (giao diện, thông báo của admin) chỉ lưu ở trình duyệt
                };
                if (r.Ok) _settings.InvalidateBridge();
                return Json(new { ok = r.Ok, message = r.Message });
            }
            catch (JsonException) { return Json(new { ok = false, message = "The data could not be read." }); }
        }
    }
}
