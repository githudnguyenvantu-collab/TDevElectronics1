using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TDevElectronics.Models.ViewModels;
using TDevElectronics.Services;

namespace TDevElectronics.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AuthController : Controller
    {
        private readonly IAuthService _auth;
        public AuthController(IAuthService auth) => _auth = auth;

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.IsInRole("Admin")) return RedirectToAction("Index", "Dashboard");
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            if (!ModelState.IsValid) return View(model);

            var (ok, message, user) = await _auth.AuthenticateAsync(model.Email, model.Password, "Admin");
            if (!ok || user == null)
            {
                ModelState.AddModelError(string.Empty, message);
                return View(model);
            }

            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role)
            }, CookieAuthenticationDefaults.AuthenticationScheme);

            // Admin hết phiên sau 30 phút không thao tác (cookie trượt, không lưu lâu dài)
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity),
                new AuthenticationProperties { IsPersistent = false, AllowRefresh = true, ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(30) });

            return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
                ? Redirect(returnUrl)
                : RedirectToAction("Index", "Dashboard");
        }

        [HttpGet]
        public IActionResult Register(string? code = null)
        {
            if (User.IsInRole("Admin")) return RedirectToAction("Index", "Dashboard");
            return View(new AdminRegisterViewModel { InviteCode = code ?? "" });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(AdminRegisterViewModel model)
        {
            if (!model.AcceptTerms)
                ModelState.AddModelError(string.Empty, "Please confirm that you understand this account has access to customer, order and pricing data.");
            if (!ModelState.IsValid) return View(model);
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            var (ok, message, _) = await _auth.RegisterAdminByInviteAsync(model.FullName, model.Email, model.Password, model.InviteCode, ip);
            if (!ok)
            {
                ModelState.AddModelError(string.Empty, message);
                return View(model);
            }
            return RedirectToAction("Login", new { registered = true });
        }

        [Authorize(Roles = "Admin"), HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Auth", new { area = "Admin" });
        }

        public sealed record AvatarRequest(string? Avatar);

        // POST /Admin/Auth/SaveAvatar : chỉ lưu cho chính admin đang đăng nhập
        [Authorize(Roles = "Admin"), HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveAvatar([FromBody] AvatarRequest req)
        {
            var id = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);
            var r = await _auth.SaveAvatarAsync(id, req?.Avatar);
            return r.Ok ? Json(new { ok = true }) : BadRequest(new { ok = false, error = r.Message });
        }
    }
}
