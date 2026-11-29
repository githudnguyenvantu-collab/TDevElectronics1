using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using TDevElectronics.Models.ViewModels;
using TDevElectronics.Services;

namespace TDevElectronics.Controllers
{
    /// <summary>Đăng nhập, đăng ký, đăng xuất của khách hàng (views Account/Login, Account/Register).</summary>
    public partial class AccountController : Controller
    {
        private readonly IAuthService _authService;

        public AccountController(IAuthService authService) => _authService = authService;

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true && User.IsInRole("Customer"))
                return RedirectToAction(nameof(Index));
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            if (!ModelState.IsValid) return View(model);

            var (ok, message, user) = await _authService.AuthenticateAsync(model.Email, model.Password, "Customer");
            if (!ok || user is null)
            {
                ModelState.AddModelError(string.Empty, message);
                return View(model);
            }

            var id = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            }, CookieAuthenticationDefaults.AuthenticationScheme);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(id),
                new AuthenticationProperties
                {
                    IsPersistent = model.RememberMe,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddHours(24),   // khách: 24 giờ
                    AllowRefresh = true
                });

            return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? Redirect(returnUrl)
                : RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true) return RedirectToAction(nameof(Index));
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!model.AcceptTerms)
                ModelState.AddModelError(string.Empty, "Please accept the Terms of Service and Privacy Policy to continue.");
            if (!ModelState.IsValid) return View(model);

            var (ok, message, _) = await _authService.RegisterCustomerAsync(model.FullName, model.Email, model.Phone, model.Password);
            if (!ok)
            {
                // Email trùng báo ngay dưới ô Email (giống template), lỗi khác báo ở khung chung
                ModelState.AddModelError(message.Contains("already exists") ? nameof(model.Email) : string.Empty, message);
                return View(model);
            }
            return RedirectToAction(nameof(Login));
        }

        // GET cũng được phép vì app.js và link "Sign out" ở sidebar chuyển hướng bằng link
        [HttpGet, HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        // POST /Account/SaveAvatar : chỉ lưu cho chính người đang đăng nhập (JSON: { avatar: "<json hoặc rỗng>" })
        public sealed record AvatarRequest(string? Avatar);

        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveAvatar([FromBody] AvatarRequest req)
        {
            var r = await _authService.SaveAvatarAsync(CurrentUserId, req?.Avatar);
            return r.Ok ? Json(new { ok = true }) : BadRequest(new { ok = false, error = r.Message });
        }
    }
}
