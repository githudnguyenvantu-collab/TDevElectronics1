using System.ComponentModel.DataAnnotations;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Models.Entities
{
    /// <summary>
    /// Bảng dbo.db_OrderCancellations: yêu cầu hủy đơn của khách (bắt buộc lý do) hoặc bản ghi admin hủy thẳng (Status = Direct).
    /// Admin duyệt hoặc từ chối kèm lý do để khách xem.
    /// </summary>
    public class CancelRequest
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public Order? Order { get; set; }
        [Required, MaxLength(500)] public string Reason { get; set; } = string.Empty;
        public CancelRequestStatus Status { get; set; } = CancelRequestStatus.Pending;
        [MaxLength(500)] public string? RejectReason { get; set; }

        /// <summary>Người gửi yêu cầu (khách) hoặc admin hủy thẳng.</summary>
        public int RequestedBy { get; set; }
        /// <summary>"customer" hoặc "admin" (CHECK constraint trong SQL).</summary>
        [Required, MaxLength(10)] public string RequesterRole { get; set; } = "customer";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? ResolvedAt { get; set; }
    }
}
