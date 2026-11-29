using System.ComponentModel.DataAnnotations;

namespace TDevElectronics.Models.Entities
{
    /// <summary>Bảng dbo.db_Users. IsActive ↔ cột Status; Role lưu chữ thường trong SQL (xem DbConverters).</summary>
    public class User
    {
        public int Id { get; set; }

        [Required, MaxLength(100)]
        public string FullName { get; set; } = string.Empty;

        [Required, MaxLength(255), EmailAddress]
        public string Email { get; set; } = string.Empty;

        [MaxLength(120)]
        public string? Company { get; set; }

        [MaxLength(20)]
        public string? Phone { get; set; }

        [Required, MaxLength(256)]
        public string PasswordHash { get; set; } = string.Empty;

        [Required, MaxLength(64)]
        public string PasswordSalt { get; set; } = string.Empty;

        /// <summary>"Customer" hoặc "Admin" (hằng ở Models/Enums/UserRole.cs).</summary>
        [Required, MaxLength(20)]
        public string Role { get; set; } = "Customer";

        public bool IsActive { get; set; } = true;

        /// <summary>Ảnh đại diện đã thu nhỏ (data URL) cùng thông số kéo, phóng, xoay, lật, bo góc (JSON). Cột AvatarJson do DbPatch bổ sung.</summary>
        public string? AvatarJson { get; set; }

        /// <summary>Địa chỉ giao hàng mặc định (JSON: cc, n, co, e, ph, l1, l2, w, d, c, r, p) để thanh toán tự điền. Cột AddressJson do DbPatch bổ sung.</summary>
        public string? AddressJson { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
    }
}
