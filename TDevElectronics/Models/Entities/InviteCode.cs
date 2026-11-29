using System.ComponentModel.DataAnnotations;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Models.Entities
{
    /// <summary>Bảng dbo.db_AdminInvites. Chỉ lưu băm SHA-256 và 4 ký tự cuối; mã gốc chỉ hiện một lần lúc tạo.</summary>
    public class InviteCode
    {
        public int Id { get; set; }

        [Required, MaxLength(64)] public string CodeHash { get; set; } = string.Empty;
        [Required, MaxLength(4)] public string LastFour { get; set; } = string.Empty;
        [MaxLength(255)] public string? Email { get; set; }

        public int CreatedByUserId { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime ExpiresAt { get; set; }
        public DateTime? UsedAt { get; set; }
        /// <summary>Email của tài khoản admin đã dùng mã (cột UsedEmail của db_AdminInvites).</summary>
        [MaxLength(255)] public string? UsedEmail { get; set; }
        public DateTime? RevokedAt { get; set; }

        public InviteStatus GetStatus(DateTime utcNow) =>
            UsedAt != null ? InviteStatus.Used
            : RevokedAt != null ? InviteStatus.Revoked
            : ExpiresAt <= utcNow ? InviteStatus.Expired
            : InviteStatus.Active;
    }
}
