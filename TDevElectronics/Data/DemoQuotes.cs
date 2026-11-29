using Microsoft.EntityFrameworkCore;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Data
{
    /// <summary>Chỉ môi trường Development: nạp 4 báo giá mẫu giống template (Q-2084, Q-2083, Q-2078, Q-2065) khi bảng còn trống.</summary>
    public static class DemoQuotes
    {
        public static async Task SeedAsync(AppDbContext db)
        {
            if (await db.Quotes.AnyAsync()) return;
            var customer = await db.Users.AsNoTracking().Where(u => u.Role == UserRoles.Customer).OrderBy(u => u.Id).FirstOrDefaultAsync();
            Quote Q(string code, string co, string proj, decimal amt, QuoteStatus st, params QuoteItem[] items) => new()
            {
                Code = code, Company = co, ProjectName = proj, AmountBeforeTax = amt, Status = st, UserId = customer?.Id,
                ContactName = customer?.FullName ?? "Alex Morgan", Email = customer?.Email ?? "alex.morgan@northstarlabs.com",
                CreatedAt = DateTime.UtcNow.AddDays(-(2090 - int.Parse(code[2..]))), Items = items.ToList()
            };
            db.Quotes.AddRange(
                Q("Q-2084", "Northstar Labs", "25-device rollout", 26700m, QuoteStatus.UnderReview,
                    new QuoteItem { Sku = "LAP-M4", ProductName = "MacBook Air M4", Quantity = 25, QuotedUnitPrice = 999m },
                    new QuoteItem { Sku = "ACC-HUB", ProductName = "Anker 565 USB-C Hub", Quantity = 25, QuotedUnitPrice = 69m }),
                Q("Q-2083", "Vertex Studio", "Creator laptop refresh", 6380m, QuoteStatus.Pending),
                Q("Q-2078", "Northstar Labs", "Audio team upgrade", 4980m, QuoteStatus.Quoted,
                    new QuoteItem { Sku = "AUD-XM5", ProductName = "Sony WH-1000XM5", Quantity = 20, QuotedUnitPrice = 249m }),
                Q("Q-2065", "Northstar Labs", "Mobile accessories", 2180m, QuoteStatus.Accepted));
            await db.SaveChangesAsync();
        }
    }
}
