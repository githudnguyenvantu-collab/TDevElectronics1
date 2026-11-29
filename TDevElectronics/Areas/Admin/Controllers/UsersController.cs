using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TDevElectronics.Data;
using TDevElectronics.Helpers;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;
using TDevElectronics.Models.ViewModels;
using TDevElectronics.Services;

namespace TDevElectronics.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private static readonly int[] ExpiryChoices = { 24, 48, 24 * 7, 24 * 30 };
        private readonly AppDbContext _db;

        private readonly IExportService _export;

        public UsersController(AppDbContext db, IExportService export) { _db = db; _export = export; }

        private int Me => int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

        // GET /Admin/Users?keyword=&role=&status=&page=
        public async Task<IActionResult> Index(string? keyword, string? role, string? status, int page = 1)
        {
            const int size = 5000;   // một bảng đầy đủ như template, lọc ngay trong trang
            var q = _db.Users.AsNoTracking().AsQueryable();
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = keyword.Trim().ToLower();
                q = q.Where(u => u.FullName.ToLower().Contains(kw) || u.Email.ToLower().Contains(kw) || (u.Company ?? "").ToLower().Contains(kw));
            }
            if (UserRoles.IsValid(role)) q = q.Where(u => u.Role == role);
            if (Enum.TryParse<UserStatus>(status, true, out var st)) q = q.Where(u => u.IsActive == (st == UserStatus.Active));

            var total = await q.CountAsync();
            page = Math.Clamp(page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)size)));
            var users = await q.OrderByDescending(u => u.CreatedAt).Skip((page - 1) * size).Take(size).ToListAsync();
            return View(new UserListViewModel
            {
                Users = new PagedList<User> { Items = users, Page = page, PageSize = size, Total = total },
                Keyword = keyword, Role = role, Status = status,
                AdminCount = await _db.Users.CountAsync(u => u.Role == UserRoles.Admin),
                CustomerCount = await _db.Users.CountAsync(u => u.Role == UserRoles.Customer),
                InactiveCount = await _db.Users.CountAsync(u => !u.IsActive),
                Invites = await LoadInvitesAsync()
            });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var u = await _db.Users.FindAsync(id);
            if (u == null) return NotFound();
            return View(new UserEditViewModel { Id = u.Id, Email = u.Email, FullName = u.FullName, Company = u.Company, Role = u.Role, IsActive = u.IsActive });
        }

        private bool Ajax => Request.Headers["X-Requested-With"] == "XMLHttpRequest";

        // Sửa tên, công ty, vai trò, trạng thái. Không tự hạ quyền hay khóa mình; luôn còn ít nhất một admin hoạt động.
        // Gọi bằng fetch từ hộp thoại "Edit user" (X-Requested-With) thì trả JSON; gọi từ trang Edit cũ thì giữ nguyên hành vi.
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, UserEditViewModel m)
        {
            var u = await _db.Users.FindAsync(id);
            if (u == null) return NotFound();
            m.Id = id; m.Email = u.Email;
            string? err = null;
            if (!ModelState.IsValid) err = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).Distinct());
            else if (id == Me && (m.Role != UserRoles.Admin || !m.IsActive))
                err = "Bạn không thể hạ quyền hoặc khóa chính tài khoản đang đăng nhập.";
            else if (u.Role == UserRoles.Admin && u.IsActive && (m.Role != UserRoles.Admin || !m.IsActive)
                     && !await _db.Users.AnyAsync(x => x.Id != id && x.Role == UserRoles.Admin && x.IsActive))
                err = "Hệ thống phải còn ít nhất một quản trị viên hoạt động.";
            if (err != null)
            {
                if (Ajax) return Json(new { ok = false, message = err });
                if (ModelState.IsValid) ModelState.AddModelError("", err);
                return View(m);
            }

            u.FullName = m.FullName.Trim();
            u.Company = string.IsNullOrWhiteSpace(m.Company) ? null : m.Company.Trim();
            u.Role = m.Role;
            u.IsActive = m.IsActive;
            u.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            var msg = $"Đã cập nhật tài khoản {u.Email}.";
            if (Ajax) return Json(new { ok = true, message = msg });
            TempData["Success"] = msg;
            return RedirectToAction(nameof(Index));
        }

        // Đổi nhanh Active / Inactive ngay trên danh sách
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(int id)
        {
            var u = await _db.Users.FindAsync(id);
            if (u == null) return NotFound();
            if (id == Me) { TempData["Error"] = "Bạn không thể khóa tài khoản đang đăng nhập của chính mình."; return RedirectToAction(nameof(Index)); }
            if (u.IsActive && u.Role == UserRoles.Admin && !await _db.Users.AnyAsync(x => x.Id != id && x.Role == UserRoles.Admin && x.IsActive))
            { TempData["Error"] = "Hệ thống phải còn ít nhất một quản trị viên hoạt động."; return RedirectToAction(nameof(Index)); }
            u.IsActive = !u.IsActive;
            u.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Đã {(u.IsActive ? "kích hoạt" : "vô hiệu hóa")} tài khoản {u.Email}.";
            return RedirectToAction(nameof(Index));
        }

        // Không xóa: chính mình, admin cuối cùng, tài khoản đã có đơn hoặc liên quan mã mời (chỉ cho Inactive)
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var u = await _db.Users.FindAsync(id);
            if (u == null) return NotFound();
            bool ok = false; string msg;
            if (id == Me) msg = "Bạn không thể xóa tài khoản đang đăng nhập.";
            else if (u.Role == UserRoles.Admin && !await _db.Users.AnyAsync(x => x.Id != id && x.Role == UserRoles.Admin))
                msg = "Phải còn ít nhất một quản trị viên.";
            else if (await _db.Orders.AnyAsync(o => o.UserId == id) || await _db.InviteCodes.AnyAsync(i => i.CreatedByUserId == id || i.UsedEmail == u.Email))
                msg = "Tài khoản này đã có đơn hàng hoặc liên quan mã mời nên không xóa được. Hãy đặt Inactive.";
            else
            {
                _db.Users.Remove(u);
                await _db.SaveChangesAsync();
                ok = true; msg = $"Đã xóa tài khoản {u.Email}.";
            }
            if (Ajax) return Json(new { ok, message = msg });
            TempData[ok ? "Success" : "Error"] = msg;
            return RedirectToAction(nameof(Index));
        }

        // ---------------- mã mời ----------------

        private async Task<List<InviteRow>> LoadInvitesAsync()
        {
            var now = DateTime.UtcNow;
            var list = await _db.InviteCodes.AsNoTracking().OrderByDescending(i => i.CreatedAt).Take(200).ToListAsync();
            var names = await _db.Users.AsNoTracking().Where(u => u.Role == UserRoles.Admin).ToDictionaryAsync(u => u.Id, u => u.FullName);
            return list.Select(i => new InviteRow(i, i.GetStatus(now).ToString(), names.GetValueOrDefault(i.CreatedByUserId))).ToList();
        }

        // GET /Admin/Users/Export?format=pdf|xlsx : hiện xuất CSV, D nối ToExcel/ToPdf sau
        [HttpGet]
        public async Task<IActionResult> Export(string format = "xlsx")
        {
            var list = await _db.Users.AsNoTracking().OrderBy(u => u.Id).ToListAsync();
            var bytes = _export.ToCsv(new[] { "Name", "Email", "Company", "Role", "Status" },
                list.Select(u => (IEnumerable<object?>)new object?[] { u.FullName, u.Email, u.Company, u.Role, u.IsActive ? "Active" : "Inactive" }));
            return File(bytes, "text/csv", "users.csv");
        }

        // GET /Admin/Users/Invites : mã mời kèm trạng thái Active, Used, Expired, Revoked. Mã vừa tạo chỉ hiện một lần.
        [HttpGet]
        public async Task<IActionResult> Invites()
        {
            var now = DateTime.UtcNow;
            var list = await _db.InviteCodes.AsNoTracking().OrderByDescending(i => i.CreatedAt).Take(200).ToListAsync();
            var names = await _db.Users.AsNoTracking().Where(u => u.Role == UserRoles.Admin).ToDictionaryAsync(u => u.Id, u => u.FullName);
            var code = TempData["NewInviteCode"] as string;
            return View(new InviteListViewModel
            {
                Items = list.Select(i => new InviteRow(i, i.GetStatus(now).ToString(), names.GetValueOrDefault(i.CreatedByUserId))).ToList(),
                NewCode = code,
                NewCodeLink = code is null ? null : Url.Action("Register", "Auth", new { area = "Admin", code }, Request.Scheme)
            });
        }

        // Hạn dùng 24 giờ, 48 giờ, 7 ngày hoặc 30 ngày; email tùy chọn
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateInvite(string? email, int hours = 48)
        {
            if (!ExpiryChoices.Contains(hours)) hours = 48;
            email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLower();
            if (email != null && !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(email))
            {
                if (Ajax) return Json(new { ok = false, message = "Email không hợp lệ." });
                TempData["Error"] = "Email không hợp lệ.";
                return RedirectToAction(nameof(Invites));
            }

            var raw = InviteCodeHelper.Generate();
            _db.InviteCodes.Add(new InviteCode
            {
                CodeHash = InviteCodeHelper.Hash(raw), LastFour = InviteCodeHelper.LastFour(raw), Email = email,
                CreatedByUserId = Me, ExpiresAt = DateTime.UtcNow.AddHours(hours)
            });
            await _db.SaveChangesAsync();

            if (Ajax)
            {
                var link = Url.Action("Register", "Auth", new { area = "Admin", code = raw, email }, Request.Scheme);
                return Json(new { ok = true, code = raw, link, email, expires = Fmt.DateTime(DateTime.UtcNow.AddHours(hours)) });
            }
            TempData["NewInviteCode"] = raw;      // chỉ hiện một lần; trong CSDL chỉ còn băm SHA-256
            TempData["Success"] = "Đã tạo mã mời quản trị. Hãy sao chép ngay, mã sẽ không hiện lại.";
            return RedirectToAction(nameof(Invites));
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RevokeInvite(int id)
        {
            var i = await _db.InviteCodes.FindAsync(id);
            if (i != null && i.UsedAt == null && i.RevokedAt == null)
            {
                i.RevokedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
                if (Ajax) return Json(new { ok = true, message = "Invite code revoked" });
                TempData["Success"] = "Đã thu hồi mã mời.";
            }
            else if (Ajax) return Json(new { ok = false, message = "That invite code no longer exists." });
            return RedirectToAction(nameof(Invites));
        }

        // Xóa khỏi danh sách (mã đã dùng, hết hạn hoặc thu hồi; mã còn hiệu lực phải thu hồi trước)
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveInvite(int id)
        {
            var i = await _db.InviteCodes.FindAsync(id);
            if (i == null) return Ajax ? Json(new { ok = false, message = "That invite code no longer exists." }) : RedirectToAction(nameof(Invites));
            if (i.GetStatus(DateTime.UtcNow) == InviteStatus.Active)
            {
                if (Ajax) return Json(new { ok = false, message = "Hãy thu hồi mã còn hiệu lực trước khi xóa." });
                TempData["Error"] = "Hãy thu hồi mã còn hiệu lực trước khi xóa.";
            }
            else
            {
                _db.InviteCodes.Remove(i); await _db.SaveChangesAsync();
                if (Ajax) return Json(new { ok = true, message = "Invite code removed" });
                TempData["Success"] = "Đã xóa mã mời khỏi danh sách.";
            }
            return RedirectToAction(nameof(Invites));
        }
    }
}
