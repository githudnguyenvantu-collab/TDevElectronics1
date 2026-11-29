using TDevElectronics.Models.Entities;

namespace TDevElectronics.Services
{
    public interface IAuthService
    {
        /// <summary>Đăng nhập. Khóa 15 phút sau 8 lần sai trong 15 phút. requiredRole = "Admin" thì chỉ admin được vào.</summary>
        Task<(bool Success, string Message, User? User)> AuthenticateAsync(string email, string password, string requiredRole);
        Task<(bool Success, string Message, User? User)> RegisterCustomerAsync(string fullName, string email, string phone, string password);
        /// <summary>Đăng ký admin bằng mã mời. Giới hạn 5 lần thử mỗi IP trong 15 phút, mật khẩu tối thiểu 12 ký tự.</summary>
        Task<(bool Success, string Message, User? User)> RegisterAdminByInviteAsync(string fullName, string email, string password, string inviteCode, string? ip);
        /// <summary>Lưu ảnh đại diện cho chính người đang đăng nhập (null = xóa ảnh).</summary>
        Task<OpResult> SaveAvatarAsync(int userId, string? avatarJson);
        Task<string?> GetAvatarAsync(int userId);
        /// <summary>Hồ sơ giao hàng đã lưu của khách (điện thoại, công ty, địa chỉ mặc định).</summary>
        Task<UserProfile?> GetProfileAsync(int userId);
        Task<OpResult> SaveProfileAsync(int userId, string? company, string? phone, string? addressJson);
    }

    public sealed record UserProfile(string Name, string Email, string? Company, string? Phone, string? AddressJson, string? AvatarJson = null);
}
