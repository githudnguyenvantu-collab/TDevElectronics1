namespace TDevElectronics.Services
{
    /// <summary>Số liệu cho chuông thông báo của admin.</summary>
    public sealed record NotificationSummary(int PendingOrders, int CancelRequests, int NewQuotes, int LowStockProducts)
    {
        public int Total => PendingOrders + CancelRequests + NewQuotes + LowStockProducts;
    }

    /// <summary>Đếm đơn chờ xử lý, yêu cầu hủy, báo giá cần phản hồi và sản phẩm sắp hết hàng (tồn kho dưới 5).</summary>
    public interface INotificationService
    {
        public const int LowStockBelow = 5;
        Task<NotificationSummary> GetAsync();
    }
}
