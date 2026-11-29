using System.ComponentModel.DataAnnotations;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Models.Entities
{
    /// <summary>Giao dịch thanh toán của một đơn (dbo.db_Payments). Chỉ lưu 4 số cuối thẻ, không lưu số thẻ đầy đủ hay CVV.</summary>
    public class PaymentRecord
    {
        public const string Pending = "pending", Paid = "paid", Failed = "failed", Cancelled = "cancelled",
            RefundPending = "refund_pending", Refunded = "refunded";

        public int Id { get; set; }
        [Required, MaxLength(24)] public string TxnCode { get; set; } = string.Empty;
        public int OrderId { get; set; }
        public Order? Order { get; set; }
        public PaymentMethod Method { get; set; }
        /// <summary>USD trong code, VNĐ trong SQL (xem DbConverters.UsdAsVnd).</summary>
        public decimal Amount { get; set; }
        [Required, MaxLength(16)] public string Status { get; set; } = Pending;
        [MaxLength(20)] public string? CardBrand { get; set; }
        [MaxLength(4)] public string? CardLast4 { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? PaidAt { get; set; }
    }
}
