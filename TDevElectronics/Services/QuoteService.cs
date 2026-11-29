using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using TDevElectronics.Data;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Services
{
    /// <summary>Báo giá lưu CSDL: khách gửi RFQ và chỉ xem báo giá của mình, admin xem và sửa tất cả.</summary>
    public class QuoteService : IQuoteService
    {
        private static readonly Regex CodeRe = new(@"^Q-\d{4,7}$", RegexOptions.Compiled);
        private const int FirstNumber = 2084;
        private readonly AppDbContext _db;
        private readonly ICatalogService _catalog;

        public QuoteService(AppDbContext db, ICatalogService catalog) { _db = db; _catalog = catalog; }

        public async Task<IReadOnlyList<Quote>> GetAllAsync() =>
            (await _db.Quotes.AsNoTracking().Include(q => q.Items).ToListAsync()).OrderByDescending(Number).ToList();

        public Task<Quote?> GetAsync(string code) =>
            _db.Quotes.AsNoTracking().Include(q => q.Items).FirstOrDefaultAsync(q => q.Code == code);

        public async Task<IReadOnlyList<Quote>> GetForUserAsync(int userId) =>
            (await _db.Quotes.AsNoTracking().Include(q => q.Items).Where(q => q.UserId == userId).ToListAsync()).OrderByDescending(Number).ToList();

        public Task<Quote?> GetForUserAsync(int userId, string code) =>
            _db.Quotes.AsNoTracking().Include(q => q.Items).FirstOrDefaultAsync(q => q.Code == code && q.UserId == userId);

        public Task<int> CountWaitingAsync() =>
            _db.Quotes.CountAsync(q => q.Status == QuoteStatus.Pending || q.Status == QuoteStatus.UnderReview);

        // ---------- khách gửi RFQ ----------
        public async Task<SubmitQuoteResult> SubmitAsync(RfqRequest r, int? userId)
        {
            var company = Cut(r.Company, 150); var project = Cut(r.Project, 150); var email = Cut(r.Email, 150);
            if (company.Length == 0) return new(false, "Enter the company name.", null);
            if (project.Length == 0) return new(false, "Enter the project name.", null);
            if (!new EmailAddressAttribute().IsValid(email)) return new(false, "Enter a valid business email.", null);
            var lines = (r.Lines ?? new()).Where(l => l.Qty > 0).ToList();
            if (lines.Count == 0) return new(false, "Add at least one device quantity.", null);
            if (lines.Count > 50 || lines.Any(l => l.Qty > 100_000)) return new(false, "Check the quantities.", null);

            // giá tính lại ở server theo bảng giá bậc thang của sản phẩm thật
            var found = await _catalog.FindManyAsync(lines.Select(l => l.Sku).Where(s => !string.IsNullOrWhiteSpace(s)));
            var items = new List<QuoteItem>();
            foreach (var l in lines)
            {
                found.TryGetValue(l.Sku ?? "", out var p);
                var unit = p is null ? 0m : p.Tiers.Where(t => t.MinQty <= l.Qty).OrderByDescending(t => t.MinQty).Select(t => t.Unit).FirstOrDefault(p.Tiers.Length > 0 ? p.Tiers.OrderBy(t => t.MinQty).First().Unit : 0m);
                items.Add(new QuoteItem { Sku = Cut(p?.Sku ?? l.Sku, 40), ProductName = Cut(p?.Name ?? l.Name, 150), Quantity = l.Qty, QuotedUnitPrice = unit });
            }

            for (var attempt = 0; attempt < 3; attempt++)
            {
                var code = await NextCodeAsync(attempt == 0 ? r.Code : null);
                var q = new Quote
                {
                    Code = code, UserId = userId, Company = company, ContactName = Cut(r.Contact, 100), Email = email, Phone = NullIfEmpty(r.Phone, 30),
                    TaxId = NullIfEmpty(r.Tax, 40), ProjectName = project, TargetDeliveryDate = NullIfEmpty(r.Date, 40), Budget = NullIfEmpty(r.Budget, 40),
                    DeliveryAddress = NullIfEmpty(r.Addr, 300), Notes = NullIfEmpty(r.Notes, 1000), Status = QuoteStatus.UnderReview,
                    AmountBeforeTax = items.Sum(i => i.QuotedUnitPrice * i.Quantity), Items = items.Select(i => new QuoteItem
                        { Sku = i.Sku, ProductName = i.ProductName, Quantity = i.Quantity, QuotedUnitPrice = i.QuotedUnitPrice }).ToList()
                };
                _db.Quotes.Add(q);
                try { await _db.SaveChangesAsync(); return new(true, $"Quote request {code} sent", code); }
                catch (DbUpdateException) { _db.Entry(q).State = EntityState.Detached; }   // trùng mã do hai khách gửi cùng lúc: thử mã kế tiếp
            }
            return new(false, "Could not save the request. Please try again.", null);
        }

        // ---------- admin ----------
        public async Task<OpResult> UpdateStatusAsync(string code, string status)
        {
            var q = await _db.Quotes.FirstOrDefaultAsync(x => x.Code == code);
            if (q is null) return new(false, "Quote not found.");
            if (!QuoteStatusInfo.TryParseDisplay(status, out var s) || !QuoteStatusInfo.AdminChoices.Contains(s)) return new(false, "Invalid status.");
            q.Status = s; q.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return new(true, $"{code} moved to {s.DisplayName()}.");
        }

        public async Task<OpResult> SyncAdminAsync(AdminQuoteSync sync)
        {
            if (sync.Aq.Count > 500 || sync.Qov.Count > 2000 || sync.Qdel.Count > 2000) return new(false, "Too many changes at once.");
            var deleted = sync.Qdel.Where(c => CodeRe.IsMatch(c ?? "")).ToHashSet();
            var all = await _db.Quotes.ToDictionaryAsync(q => q.Code);

            foreach (var code in deleted)
                if (all.TryGetValue(code, out var del)) { _db.Quotes.Remove(del); all.Remove(code); }

            foreach (var n in sync.Aq)
            {
                if (!CodeRe.IsMatch(n.Id ?? "") || deleted.Contains(n.Id!) || all.ContainsKey(n.Id!)) continue;
                var company = Cut(n.Co, 150); var project = Cut(n.Proj, 150);
                if (company.Length == 0 || project.Length == 0 || n.Amt <= 0 || n.Amt > 10_000_000_000m) continue;
                if (!QuoteStatusInfo.TryParseDisplay(n.Status, out var st)) st = QuoteStatus.Quoted;
                var q = new Quote { Code = n.Id!, Company = company, ProjectName = project, AmountBeforeTax = n.Amt, Status = st };
                _db.Quotes.Add(q); all[q.Code] = q;
            }

            foreach (var (code, ov) in sync.Qov)
            {
                if (!all.TryGetValue(code, out var q)) continue;
                if (ov.Amt is { } a && a > 0 && a <= 10_000_000_000m) q.AmountBeforeTax = a;
                if (ov.Status != null && QuoteStatusInfo.TryParseDisplay(ov.Status, out var s) && QuoteStatusInfo.AdminChoices.Contains(s)) q.Status = s;
                if (ov.Note != null) q.InternalNote = NullIfEmpty(ov.Note, 500);
                q.UpdatedAt = DateTime.UtcNow;
            }
            await _db.SaveChangesAsync();
            return new(true, "Saved.");
        }

        // ---------- hỗ trợ ----------
        private async Task<string> NextCodeAsync(string? proposed)
        {
            if (proposed != null && CodeRe.IsMatch(proposed) && !await _db.Quotes.AnyAsync(q => q.Code == proposed)) return proposed;
            var codes = await _db.Quotes.Select(q => q.Code).ToListAsync();
            var max = codes.Select(NumberOf).DefaultIfEmpty(FirstNumber).Max();
            return "Q-" + (Math.Max(max, FirstNumber) + 1);
        }

        private static int Number(Quote q) => NumberOf(q.Code);
        private static int NumberOf(string code) => int.TryParse(code.AsSpan(code.IndexOf('-') + 1), out var n) ? n : 0;
        private static string Cut(string? s, int n) { s = (s ?? "").Trim(); return s.Length > n ? s[..n] : s; }
        private static string? NullIfEmpty(string? s, int n) { var c = Cut(s, n); return c.Length == 0 ? null : c; }
    }
}
