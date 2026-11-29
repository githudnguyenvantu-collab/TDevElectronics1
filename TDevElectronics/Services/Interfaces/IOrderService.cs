using TDevElectronics.Models.Entities;
using TDevElectronics.Models.ViewModels;

namespace TDevElectronics.Services
{
    public readonly record struct OpResult(bool Ok, string Message);

    /// <summary>Một dòng trong danh sách đơn (khách và admin dùng chung).</summary>
    public sealed record OrderRow(string Id, string Customer, string Company, string Email, DateTime Date,
        int Items, decimal Total, string Status, string Payment, string Address);

    /// <summary>Đơn kèm trạng thái hiện tại và các lý do hủy (nếu có).</summary>
    public sealed record OrderView(OrderRow Order, string Status, string? CancelReason, string? RejectReason)
    {
        /// <summary>Khách đã gửi yêu cầu hủy và đang chờ admin duyệt.</summary>
        public bool HasPendingCancel => CancelReason is not null && Status is not ("Delivered" or "Cancelled");
        public bool CustomerCanCancel => Status is "Pending" or "Processing" && CancelReason is null;
        public bool AdminCanCancel => Status is not ("Delivered" or "Cancelled");
    }

    /// <summary>Một giao dịch thanh toán của khách (trang My account, mục Payment history).</summary>
    public sealed record PaymentRow(string TxnCode, string OrderCode, DateTime Date, string Method, decimal Amount, string Status);

    public sealed record OrderFilter(string? Status = null, string? Keyword = null, bool CancelRequestsOnly = false, int Page = 1, int PageSize = 10);

    public sealed class OrderPage
    {
        public IReadOnlyList<OrderView> Items { get; init; } = Array.Empty<OrderView>();
        public int Total { get; init; }
        public int Page { get; init; }
        public int PageSize { get; init; }
        public int TotalPages => Math.Max(1, (int)Math.Ceiling(Total / (double)PageSize));
        /// <summary>Số đơn theo từng trạng thái cho các tab (khóa "all", "CancelRequests" và tên trạng thái).</summary>
        public IReadOnlyDictionary<string, int> Counts { get; init; } = new Dictionary<string, int>();
    }

    public sealed class PlaceOrderResult
    {
        public Order? Order { get; init; }
        public Dictionary<string, string> Errors { get; init; } = new();
        public bool Ok => Order is not null && Errors.Count == 0;
    }

    public interface IOrderService
    {
        decimal CalculateVat(decimal subtotal);
        /// <summary>Đặt hàng trong một transaction: đọc giá và tồn kho thật từ CSDL, trừ kho, lưu đơn, địa chỉ, sinh mã đơn.</summary>
        Task<PlaceOrderResult> PlaceOrderAsync(PlaceOrderRequest req, IReadOnlyDictionary<string, int> items, int? userId);
        Task<OrderPage> SearchAsync(OrderFilter filter);
        Task<IReadOnlyList<OrderView>> GetForUserAsync(int userId);
        Task<IReadOnlyList<PaymentRow>> GetPaymentsForUserAsync(int userId);
        /// <summary>Đơn đầy đủ (kèm dòng hàng, thanh toán, yêu cầu hủy) theo mã TD-xxxx.</summary>
        Task<Order?> GetDetailAsync(string code);
        Task<OpResult> UpdateStatusAsync(string code, string status);
        Task<OpResult> RequestCancelAsync(string code, int userId, string reason);   // khách gửi yêu cầu
        Task<OpResult> CancelAsync(string code, string? reason, int? adminId = null);  // admin hủy trực tiếp
        Task<OpResult> ApproveCancelAsync(string code);
        Task<OpResult> RejectCancelAsync(string code, string? reason);
        Task<OpResult> DeleteAsync(string code);   // admin xóa hẳn đơn (như nút Delete của template)
    }
}
