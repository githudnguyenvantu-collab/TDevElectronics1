using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using TDevElectronics.Data;
using TDevElectronics.Helpers;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Services
{
    public class AuthService : IAuthService
    {
        private const int MaxFailedAttempts = 8;
        private const int LockoutMinutes = 15;
        private const int InviteAttemptsPerWindow = 5;
        private const int MaxAvatarChars = 150_000;
        private static readonly Regex AvatarImg = new(@"^data:image/(jpeg|png|webp);base64,[A-Za-z0-9+/=]+$", RegexOptions.Compiled);
        private const string BadLogin = "Username/email or password is incorrect.";

        private readonly AppDbContext _db;
        private readonly IMemoryCache _cache;

        public AuthService(AppDbContext db, IMemoryCache cache)
        {
            _db = db;
            _cache = cache;
        }

        // Số lần đăng nhập sai theo email, giữ trong bộ nhớ (SQL không có cột khóa tài khoản)
        private sealed class LoginTracker { public int Count; public DateTime? Last; public DateTime? LockedUntil; }

        private LoginTracker Tracker(string mail) =>
            _cache.GetOrCreate("login:" + mail, e => { e.SlidingExpiration = TimeSpan.FromMinutes(LockoutMinutes * 2); return new LoginTracker(); })!;

        public async Task<(bool Success, string Message, User? User)> AuthenticateAsync(string email, string password, string requiredRole)
        {
            var mail = (email ?? "").Trim().ToLower();
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == mail);
            if (user == null) return (false, BadLogin, null);   // cùng một thông báo, không lộ email có tồn tại hay không

            var now = DateTime.UtcNow;
            var t = Tracker(mail);
            lock (t)
            {
                if (t.LockedUntil.HasValue && t.LockedUntil > now)
                {
                    var remaining = Math.Ceiling((t.LockedUntil.Value - now).TotalMinutes);
                    return (false, $"Too many attempts. Please wait {remaining} minutes and try again.", null);
                }
            }

            if (!PasswordHelper.VerifyPassword(password ?? "", user.PasswordHash, user.PasswordSalt))
            {
                lock (t)
                {
                    // chỉ tính các lần sai trong cùng cửa sổ 15 phút
                    t.Count = t.Last.HasValue && now - t.Last.Value < TimeSpan.FromMinutes(LockoutMinutes) ? t.Count + 1 : 1;
                    t.Last = now;
                    if (MaxFailedAttempts - t.Count <= 0) { t.LockedUntil = now.AddMinutes(LockoutMinutes); t.Count = 0; }
                }
                return (false, BadLogin, null);
            }

            if (!user.IsActive) return (false, "Your account has been deactivated.", null);
            if (requiredRole == UserRoles.Admin && user.Role != UserRoles.Admin)
                return (false, "This account does not have access to the admin console.", null);

            // Hai cổng đăng nhập tách biệt: tài khoản admin không đăng nhập được bằng form của khách hàng (và ngược lại)
            if (requiredRole == UserRoles.Customer && user.Role != UserRoles.Customer)
                return (false, "This is an admin account. Please sign in from the Admin console.", null);

            lock (t) { t.Count = 0; t.Last = null; t.LockedUntil = null; }

            // Tài khoản mẫu của script SQL dùng băm SHA-256 đơn giản: nâng lên PBKDF2 ngay lần đăng nhập đầu
            if (PasswordHelper.IsLegacyHash(user.PasswordHash))
            {
                var (h, s) = PasswordHelper.HashPassword(password ?? "");
                user.PasswordHash = h; user.PasswordSalt = s; user.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync();
            }
            return (true, "Đăng nhập thành công.", user);
        }

        public async Task<(bool Success, string Message, User? User)> RegisterCustomerAsync(string fullName, string email, string phone, string password)
        {
            var mail = email.Trim().ToLower();
            if (await _db.Users.AnyAsync(u => u.Email.ToLower() == mail)) return (false, "An account with this email already exists. Sign in instead.", null);
            var (hash, salt) = PasswordHelper.HashPassword(password);
            var user = new User
            {
                FullName = fullName.Trim(), Email = mail, Phone = Trunc(phone?.Trim(), 20), PasswordHash = hash, PasswordSalt = salt,
                Role = UserRoles.Customer, IsActive = true
            };
            _db.Users.Add(user);
            await _db.SaveChangesAsync();
            return (true, "Đăng ký thành công.", user);
        }

        private static string? Trunc(string? v, int n) => v is null || v.Length <= n ? v : v[..n];

        private bool RateLimited(string? ip)
        {
            var key = "adm-reg:" + (ip ?? "?");
            var list = _cache.GetOrCreate(key, e => { e.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(15); return new List<DateTime>(); })!;
            lock (list)
            {
                list.RemoveAll(t => DateTime.UtcNow - t > TimeSpan.FromMinutes(15));
                if (list.Count >= InviteAttemptsPerWindow) return true;
                list.Add(DateTime.UtcNow);
                return false;
            }
        }

        public async Task<(bool Success, string Message, User? User)> RegisterAdminByInviteAsync(string fullName, string email, string password, string inviteCode, string? ip)
        {
            if (RateLimited(ip)) return (false, "Too many attempts. Please wait 15 minutes and try again.", null);
            if (string.IsNullOrWhiteSpace(password) || password.Length < 12) return (false, "Use 12+ characters with upper-case, lower-case and a number.", null);

            const string bad = "This invite code is invalid, expired, revoked or already used.";
            var hash = InviteCodeHelper.Hash(inviteCode);
            var mail = email.Trim().ToLower();

            await using var tx = await _db.Database.BeginTransactionAsync();
            var invite = await _db.InviteCodes.FirstOrDefaultAsync(i => i.CodeHash == hash);
            if (invite is null || invite.GetStatus(DateTime.UtcNow) != InviteStatus.Active) return (false, bad, null);
            if (!string.IsNullOrEmpty(invite.Email) && !invite.Email.Equals(mail, StringComparison.OrdinalIgnoreCase))
                return (false, "This invite code is only valid for the email it was issued to.", null);
            if (await _db.Users.AnyAsync(u => u.Email.ToLower() == mail)) return (false, "An account with this email already exists.", null);

            var (ph, salt) = PasswordHelper.HashPassword(password);
            var admin = new User { FullName = fullName.Trim(), Email = mail, PasswordHash = ph, PasswordSalt = salt, Role = UserRoles.Admin, IsActive = true };
            _db.Users.Add(admin);
            invite.UsedAt = DateTime.UtcNow;      // đánh dấu đã dùng trong cùng transaction
            invite.UsedEmail = mail;
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            return (true, "Đăng ký tài khoản quản trị thành công.", admin);
        }

        public async Task<OpResult> SaveAvatarAsync(int userId, string? avatarJson)
        {
            var user = await _db.Users.FindAsync(userId);
            if (user is null) return new(false, "Không tìm thấy tài khoản.");
            if (string.IsNullOrWhiteSpace(avatarJson)) { user.AvatarJson = null; }
            else
            {
                if (avatarJson.Length > MaxAvatarChars) return new(false, "Ảnh đại diện quá lớn.");
                try
                {
                    using var doc = JsonDocument.Parse(avatarJson);
                    var root = doc.RootElement;
                    var img = root.TryGetProperty("img", out var i) && i.ValueKind == JsonValueKind.String ? i.GetString() : null;
                    if (img is null || !AvatarImg.IsMatch(img)) return new(false, "Ảnh đại diện phải là JPG, PNG hoặc WebP.");
                    // chỉ giữ các trường số đã biết (kéo, phóng, xoay, lật, bo góc) để không lưu dữ liệu lạ
                    var clean = new Dictionary<string, object> { ["img"] = img };
                    foreach (var p in root.EnumerateObject())
                        if (p.Name != "img" && p.Value.ValueKind is JsonValueKind.Number) clean[p.Name] = p.Value.GetDouble();
                        else if (p.Name != "img" && p.Value.ValueKind is JsonValueKind.True or JsonValueKind.False) clean[p.Name] = p.Value.GetBoolean();
                    avatarJson = JsonSerializer.Serialize(clean);
                }
                catch (JsonException) { return new(false, "Dữ liệu ảnh đại diện không hợp lệ."); }
                user.AvatarJson = avatarJson;
            }
            user.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return new(true, "Đã lưu ảnh đại diện.");
        }

        public async Task<UserProfile?> GetProfileAsync(int userId)
        {
            var u = await _db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == userId);
            return u is null ? null : new UserProfile(u.FullName, u.Email, u.Company, u.Phone, u.AddressJson, u.AvatarJson);
        }

        public async Task<OpResult> SaveProfileAsync(int userId, string? company, string? phone, string? addressJson)
        {
            var u = await _db.Users.FindAsync(userId);
            if (u is null) return new(false, "Không tìm thấy tài khoản.");
            u.Company = string.IsNullOrWhiteSpace(company) ? null : Trunc(company.Trim(), 120);
            u.Phone = string.IsNullOrWhiteSpace(phone) ? null : Trunc(phone.Trim(), 20);
            u.AddressJson = string.IsNullOrWhiteSpace(addressJson) ? null : addressJson;
            u.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return new(true, "Đã lưu hồ sơ giao hàng.");
        }

        public async Task<string?> GetAvatarAsync(int userId) =>
            (await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId))?.AvatarJson;
    }
}
