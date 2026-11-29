using System.ComponentModel.DataAnnotations;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Models.Entities
{
    /// <summary>Yêu cầu báo giá (RFQ) của khách doanh nghiệp (dbo.db_Quotes). Tiền tính USD, lưu VNĐ như đơn hàng.</summary>
    public class Quote
    {
        public int Id { get; set; }
        [Required, MaxLength(20)] public string Code { get; set; } = string.Empty;   // Q-2084
        /// <summary>Null = báo giá tạo tay bởi admin hoặc khách đã bị xóa.</summary>
        public int? UserId { get; set; }
        public User? User { get; set; }
        [Required, MaxLength(150)] public string Company { get; set; } = string.Empty;
        [MaxLength(100)] public string ContactName { get; set; } = string.Empty;
        [MaxLength(150)] public string Email { get; set; } = string.Empty;
        [MaxLength(30)] public string? Phone { get; set; }
        [MaxLength(40)] public string? TaxId { get; set; }
        [Required, MaxLength(150)] public string ProjectName { get; set; } = string.Empty;
        [MaxLength(40)] public string? TargetDeliveryDate { get; set; }
        [MaxLength(40)] public string? Budget { get; set; }
        [MaxLength(300)] public string? DeliveryAddress { get; set; }
        [MaxLength(1000)] public string? Notes { get; set; }
        /// <summary>Ghi chú nội bộ của admin (ô "Internal note").</summary>
        [MaxLength(500)] public string? InternalNote { get; set; }
        public QuoteStatus Status { get; set; } = QuoteStatus.UnderReview;
        public decimal AmountBeforeTax { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }
        public List<QuoteItem> Items { get; set; } = new();
    }
}
