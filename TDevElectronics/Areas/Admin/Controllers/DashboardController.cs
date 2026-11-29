using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TDevElectronics.Data;
using TDevElectronics.Models.Enums;
using TDevElectronics.Models.ViewModels;
using TDevElectronics.Services;

namespace TDevElectronics.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly AppDbContext _db;
        private readonly IOrderService _orders;
        private readonly INotificationService _notes;
        private readonly ICurrencyService _currency;

        public DashboardController(AppDbContext db, IOrderService orders, INotificationService notes, ICurrencyService currency)
        {
            _db = db; _orders = orders; _notes = notes; _currency = currency;
        }

        public async Task<IActionResult> Index()
        {
            // Doanh thu thực tế: loại các đơn đã hủy
            var revenue = (await _db.Orders.AsNoTracking().Where(o => o.Status != OrderStatus.Cancelled).Select(o => o.Total).ToListAsync()).Sum();
            var n = await _notes.GetAsync();
            var recent = await _orders.SearchAsync(new OrderFilter(PageSize: 5));
            var low = await _db.Products.AsNoTracking().Where(p => p.IsActive && p.Stock < INotificationService.LowStockBelow)
                .OrderBy(p => p.Stock).Take(5).ToListAsync();

            // Số liệu theo tháng và 8 ngày gần nhất (đơn đã hủy không tính). Đơn có công ty người nhận xếp vào "Business".
            var rows = await _db.Orders.AsNoTracking().Where(o => o.Status != OrderStatus.Cancelled)
                .Select(o => new { o.Total, o.CreatedAt, o.Company }).ToListAsync();
            var now = DateTime.UtcNow;
            var m0 = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var pm0 = m0.AddMonths(-1);
            var thisMonth = rows.Where(r => r.CreatedAt >= m0).ToList();
            var prevMonth = rows.Where(r => r.CreatedAt >= pm0 && r.CreatedAt < m0).ToList();
            bool Biz(string? c) => !string.IsNullOrWhiteSpace(c);
            var days = Enumerable.Range(0, 8).Select(i => now.Date.AddDays(i - 7)).ToList();
            var top = await _db.OrderItems.AsNoTracking().Where(i => i.Order!.Status != OrderStatus.Cancelled)
                .GroupBy(i => i.ProductName).Select(g => new { Name = g.Key, Units = g.Sum(i => i.Quantity) })
                .OrderByDescending(x => x.Units).Take(3).ToListAsync();

            return View(new DashboardViewModel
            {
                MonthRevenue = thisMonth.Sum(r => r.Total), PrevMonthRevenue = prevMonth.Sum(r => r.Total),
                MonthOrders = thisMonth.Count, PrevMonthOrders = prevMonth.Count,
                CustomerCount = await _db.Users.CountAsync(x => x.Role == UserRoles.Customer),
                NewCustomersMonth = await _db.Users.CountAsync(x => x.Role == UserRoles.Customer && x.CreatedAt >= m0),
                RetailRevenue = rows.Where(r => !Biz(r.Company)).Sum(r => r.Total), BusinessRevenue = rows.Where(r => Biz(r.Company)).Sum(r => r.Total),
                RetailDaily = days.Select(day => rows.Where(r => !Biz(r.Company) && r.CreatedAt.Date == day).Sum(r => r.Total)).ToList(),
                BusinessDaily = days.Select(day => rows.Where(r => Biz(r.Company) && r.CreatedAt.Date == day).Sum(r => r.Total)).ToList(),
                TopProducts = top.Select(x => (x.Name, x.Units)).ToList(),
                RevenueUsd = revenue, RevenueVnd = _currency.ToVnd(revenue),
                PendingOrders = n.PendingOrders, CancelRequests = n.CancelRequests, NewQuotes = n.NewQuotes, LowStockProducts = n.LowStockProducts,
                RecentOrders = recent.Items.Select(v => v.Order).ToList(),
                LowStock = low.Select(p => new LowStockRow(p.Sku, p.Name, p.Stock)).ToList()
            });
        }
    }
}
