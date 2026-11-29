using System.ComponentModel.DataAnnotations;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Models.Entities
{
    /// <summary>
    /// Đơn hàng (dbo.db_Orders). Mọi số tiền trong code tính bằng USD; khi lưu được quy đổi sang VNĐ theo tỷ giá (xem DbConverters.UsdAsVnd).
    /// Địa chỉ giao nằm ngay trên đơn (các cột Ship*). Thông tin hủy đơn và trạng thái thanh toán lấy từ bảng
    /// db_OrderCancellations và db_Payments (cần Include CancelRequests và Payments khi đọc).
    /// </summary>
    public class Order
    {
        public int Id { get; set; }
        [Required, MaxLength(20)] public string Code { get; set; } = string.Empty;   // TD-1049
        /// <summary>Null = khách vãng lai (DbPatch cho phép cột UserId của db_Orders nhận NULL).</summary>
        public int? UserId { get; set; }
        public User? User { get; set; }

        [MaxLength(100)] public string CustomerName { get; set; } = string.Empty;     // ReceiverName
        [MaxLength(255)] public string CustomerEmail { get; set; } = string.Empty;    // ReceiverEmail
        [MaxLength(120)] public string? Company { get; set; }                         // ReceiverCompany
        [MaxLength(20)] public string? Phone { get; set; }                            // ReceiverPhone

        // Địa chỉ giao hàng, chụp tại thời điểm đặt
        [MaxLength(60)] public string ShipCountry { get; set; } = "Việt Nam";
        [MaxLength(200)] public string ShipStreet { get; set; } = string.Empty;
        [MaxLength(100)] public string? ShipWard { get; set; }
        [MaxLength(100)] public string? ShipDistrict { get; set; }
        [MaxLength(100)] public string? ShipProvince { get; set; }
        [MaxLength(12)] public string? ShipPostalCode { get; set; }

        /// <summary>Địa chỉ gọn trên một dòng (ghép từ các cột Ship*).</summary>
        public string ShippingAddress => string.Join(", ",
            new[] { ShipStreet, ShipWard, ShipDistrict, ShipProvince, ShipPostalCode, ShipCountry }
                .Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s!.Trim()));

        public PaymentMethod Payment { get; set; }
        public OrderStatus Status { get; set; } = OrderStatus.Pending;

        public decimal Subtotal { get; set; }
        public decimal Shipping { get; set; }            // ShippingFee
        public decimal Tax { get; set; }                 // VatAmount
        public decimal Fee { get; set; }                 // PaymentFee (phụ phí COD)
        public decimal Total { get; set; }
        public decimal VatRate { get; set; } = 10m;      // VAT 10% như script database

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? UpdatedAt { get; set; }

        public List<OrderItem> Items { get; set; } = new();
        public List<CancelRequest> CancelRequests { get; set; } = new();
        public List<PaymentRecord> Payments { get; set; } = new();

        /// <summary>Bản ghi hủy đã có hiệu lực (khách được duyệt hoặc admin hủy thẳng) của đơn đã hủy.</summary>
        private CancelRequest? Cancellation => Status != OrderStatus.Cancelled ? null
            : CancelRequests.Where(c => c.Status is CancelRequestStatus.Approved or CancelRequestStatus.Direct)
                .OrderByDescending(c => c.ResolvedAt ?? c.CreatedAt).FirstOrDefault();

        public string? CancelReason => Cancellation?.Reason;
        /// <summary>"Customer" hoặc "Admin".</summary>
        public string? CancelledBy => Cancellation is null ? null
            : Cancellation.Status == CancelRequestStatus.Direct || Cancellation.RequesterRole == "admin" ? "Admin" : "Customer";
        public DateTime? CancelledAt => Cancellation is null ? null : Cancellation.ResolvedAt ?? Cancellation.CreatedAt;

        /// <summary>Chữ hiển thị trạng thái thanh toán (từ giao dịch mới nhất; chưa có giao dịch thì theo phương thức).</summary>
        public string PaymentStatus
        {
            get
            {
                var p = Payments.OrderByDescending(x => x.Id).FirstOrDefault();
                return p?.Status switch
                {
                    PaymentRecord.Paid => "Paid",
                    PaymentRecord.RefundPending => "Refund pending",
                    PaymentRecord.Refunded => "Refunded",
                    PaymentRecord.Cancelled => "Cancelled",
                    PaymentRecord.Failed => "Failed",
                    _ => Payment.Status()
                };
            }
        }

        /// <summary>Đơn đã thanh toán trước (không phải COD, chuyển khoản, Net30) bị hủy thì chờ hoàn tiền.</summary>
        public bool NeedsRefund => Status == OrderStatus.Cancelled &&
            Payment is PaymentMethod.Card or PaymentMethod.Paypal or PaymentMethod.Apple or PaymentMethod.Google or PaymentMethod.Qr or PaymentMethod.Bnpl;
    }
}
