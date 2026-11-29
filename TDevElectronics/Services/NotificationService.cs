using Microsoft.EntityFrameworkCore;
using TDevElectronics.Data;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Services
{
    public class NotificationService : INotificationService
    {
        private readonly AppDbContext _db;
        private readonly IQuoteService _quotes;

        public NotificationService(AppDbContext db, IQuoteService quotes)
        {
            _db = db;
            _quotes = quotes;
        }

        public async Task<NotificationSummary> GetAsync()
        {
            var pending = await _db.Orders.CountAsync(o => o.Status == OrderStatus.Pending);
            var cancels = await _db.CancelRequests.CountAsync(c => c.Status == CancelRequestStatus.Pending);
            var low = await _db.Products.CountAsync(p => p.IsActive && p.Stock < INotificationService.LowStockBelow);
            // Báo giá (D): đang chờ xử lý = Pending + Under review, đọc từ CSDL
            var quotes = await _quotes.CountWaitingAsync();
            return new NotificationSummary(pending, cancels, quotes, low);
        }
    }
}
