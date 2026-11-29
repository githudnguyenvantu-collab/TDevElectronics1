using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using TDevElectronics.Data;
using TDevElectronics.Helpers;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;
using TDevElectronics.Models.ViewModels;

namespace TDevElectronics.Services
{
    /// <summary>Đơn hàng thật trong SQL Server. Giá và tồn kho luôn đọc lại từ CSDL, không tin dữ liệu từ trình duyệt.</summary>
    public class OrderService : IOrderService
    {
        private readonly AppDbContext _db;

        private readonly ICurrencyService _fx;
        public OrderService(AppDbContext db, ICurrencyService fx) { _db = db; _fx = fx; }

        public decimal CalculateVat(decimal subtotal) => Math.Round(subtotal * CartViewModel.TaxPercent / 100m, 2, MidpointRounding.AwayFromZero);

        // ---------------- đặt hàng ----------------

        public async Task<PlaceOrderResult> PlaceOrderAsync(PlaceOrderRequest req, IReadOnlyDictionary<string, int> items, int? userId)
        {
            var errors = new Dictionary<string, string>();
            if (!PaymentMethodInfo.TryParseKey(req.Payment, out var method)) errors["payment"] = "Choose a payment method.";

            // gộp theo SKU/key, số lượng hợp lệ 1..MaxQuantity
            var wanted = items.Where(kv => kv.Value > 0).GroupBy(kv => kv.Key.Trim().ToLowerInvariant())
                .ToDictionary(g => g.Key, g => Math.Clamp(g.Sum(x => x.Value), 1, CartViewModel.MaxQuantity));
            if (wanted.Count == 0) errors["cart"] = "Your cart is empty.";
            if (errors.Count > 0) return new PlaceOrderResult { Errors = errors };

            await using var tx = await _db.Database.BeginTransactionAsync();
            try
            {
                var keys = wanted.Keys.ToList();
                var products = await _db.Products.Include(p => p.PriceTiers).Include(p => p.Category)
                    .Where(p => p.IsActive && p.Category!.IsActive && (keys.Contains(p.Key.ToLower()) || keys.Contains(p.Sku.ToLower())))
                    .ToListAsync();

                // gộp các khóa cùng trỏ về một sản phẩm (key và SKU), số lượng tối đa MaxQuantity
                var perProduct = new Dictionary<int, (Product P, int Qty)>();
                foreach (var (k, qty) in wanted)
                {
                    var p = products.FirstOrDefault(x => x.Key.ToLower() == k || x.Sku.ToLower() == k);
                    if (p is null) { errors["cart"] = "A product in your cart is no longer available."; continue; }
                    perProduct[p.Id] = perProduct.TryGetValue(p.Id, out var cur) ? (p, Math.Min(cur.Qty + qty, CartViewModel.MaxQuantity)) : (p, qty);
                }
                var lines = new List<OrderItem>();
                foreach (var (p, qty) in perProduct.Values)
                {
                    if (p.Stock < qty) { errors["cart"] = $"Not enough stock for {p.Name} (only {p.Stock} left)."; continue; }
                    lines.Add(new OrderItem { ProductId = p.Id, Sku = p.Sku, ProductName = p.Name, Quantity = qty, UnitPrice = UnitUsd(p, qty, _fx) });
                    p.Stock -= qty;
                }
                if (errors.Count > 0) { await tx.RollbackAsync(); return new PlaceOrderResult { Errors = errors }; }

                var subtotal = lines.Sum(l => l.LineTotal);
                var shipping = subtotal >= CartViewModel.FreeShippingFrom ? 0m : CartViewModel.ShippingFlat;
                var tax = Math.Round(subtotal * CartViewModel.TaxPercent, MidpointRounding.AwayFromZero) / 100m;
                var fee = method.Fee();

                var country = CountryData.Find(req.CountryCode)!;
                var region = req.Region?.Trim();
                var city = string.IsNullOrWhiteSpace(req.City) ? region : req.City.Trim();
                // SQL chỉ có cột Quận/huyện và Tỉnh/thành: thành phố khác tỉnh (ngoài Việt Nam) đi vào cột Quận/huyện
                var district = string.Join(", ", new[] { req.District?.Trim(), string.Equals(city, region, StringComparison.OrdinalIgnoreCase) ? null : city }
                    .Where(x => !string.IsNullOrWhiteSpace(x)));
                var street = string.Join(", ", new[] { req.Line1?.Trim(), req.Line2?.Trim() }.Where(x => !string.IsNullOrWhiteSpace(x)));

                var code = await NextCodeAsync(req.Ref);
                var total = subtotal + shipping + tax + fee;
                // Thẻ / ví điện tử / QR coi như đã thanh toán ngay; COD, chuyển khoản, Net 30, trả góp chờ thanh toán
                var paidNow = method is PaymentMethod.Card or PaymentMethod.Paypal or PaymentMethod.Apple or PaymentMethod.Google or PaymentMethod.Qr;

                var order = new Order
                {
                    Code = code,
                    UserId = userId,
                    CustomerName = Cut((req.FullName ?? "").Trim(), 100)!,
                    CustomerEmail = Cut((req.Email ?? "").Trim(), 255)!,
                    Company = Cut(req.Company?.Trim(), 120),
                    Phone = Cut((req.Phone ?? "").Trim(), 20),
                    ShipCountry = country.Code == "VN" ? "Việt Nam" : country.NameEn,
                    ShipStreet = Cut(street, 200)!,
                    ShipWard = Cut(req.Ward?.Trim(), 100),
                    ShipDistrict = Cut(district, 100),
                    ShipProvince = Cut(region ?? city, 100),
                    ShipPostalCode = Cut(req.PostalCode?.Trim(), 12),
                    Payment = method,
                    Status = OrderStatus.Pending,
                    Subtotal = subtotal,
                    Shipping = shipping,
                    Tax = tax,
                    Fee = fee,
                    Total = total,
                    VatRate = CartViewModel.TaxPercent,
                    Items = lines
                };
                order.Payments.Add(new PaymentRecord
                {
                    TxnCode = await NextTxnCodeAsync(),
                    Method = method,
                    Amount = total,
                    Status = paidNow ? PaymentRecord.Paid : PaymentRecord.Pending,
                    PaidAt = paidNow ? DateTime.UtcNow : null
                });
                _db.Orders.Add(order);
                await _db.SaveChangesAsync();
                await tx.CommitAsync();
                return new PlaceOrderResult { Order = order };
            }
            catch (DbUpdateConcurrencyException)
            {
                await tx.RollbackAsync();
                return new PlaceOrderResult { Errors = { ["cart"] = "Stock changed while you were checking out. Please review your cart and try again." } };
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                return new PlaceOrderResult { Errors = { ["cart"] = "Lỗi hệ thống: " + (ex.InnerException?.Message ?? ex.Message) } };
            }
        }

        private static string? Cut(string? v, int n) => v is null || v.Length <= n ? v : v[..n];

        private static decimal UnitUsd(Product p, int qty, ICurrencyService fx)
        {
            var tiers = p.AllTiers.ToList();
            var tier = tiers.Where(t => qty >= t.MinQty).OrderByDescending(t => t.MinQty).FirstOrDefault()
                       ?? tiers.OrderBy(t => t.MinQty).First();
            return p.Currency == Currency.Vnd ? fx.ToUsd(tier.UnitPrice) : tier.UnitPrice;
        }

        /// <summary>Lấy số kế tiếp của SEQUENCE bằng ADO.NET thuần (SqlQueryRaw bọc subquery nên NEXT VALUE FOR có thể lỗi), chạy chung transaction hiện tại.</summary>
        private async Task<long> NextSeqAsync(string seq)
        {
            var conn = _db.Database.GetDbConnection();
            if (conn.State != System.Data.ConnectionState.Open) await conn.OpenAsync();
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = $"SELECT NEXT VALUE FOR {seq}";
            cmd.Transaction = _db.Database.CurrentTransaction?.GetDbTransaction();
            var v = await cmd.ExecuteScalarAsync();
            return Convert.ToInt64(v);
        }

        /// <summary>Mã đơn: dùng mã trình duyệt đã hiển thị nếu còn trống, ngược lại lấy số kế tiếp của SEQUENCE dbo.seq_OrderCode (bắt đầu TD-1049).</summary>
        private async Task<string> NextCodeAsync(string? preferred)
        {
            if (!string.IsNullOrWhiteSpace(preferred) && System.Text.RegularExpressions.Regex.IsMatch(preferred, @"^TD-\d{3,8}$")
                && !await _db.Orders.AnyAsync(o => o.Code == preferred))
                return preferred;
            for (var i = 0; i < 25; i++)
            {
                var code = "TD-" + await NextSeqAsync("dbo.seq_OrderCode");
                if (!await _db.Orders.AnyAsync(o => o.Code == code)) return code;
            }
            throw new InvalidOperationException("Không cấp được mã đơn hàng mới.");
        }

        private async Task<string> NextTxnCodeAsync() => "TXN-" + await NextSeqAsync("dbo.seq_TxnCode");

        // ---------------- truy vấn ----------------

        private static OrderView ToView(Order o)
        {
            var pending = o.CancelRequests.Where(c => c.Status == CancelRequestStatus.Pending).OrderByDescending(c => c.CreatedAt).FirstOrDefault();
            var rejected = o.CancelRequests.Where(c => c.Status == CancelRequestStatus.Rejected).OrderByDescending(c => c.ResolvedAt).FirstOrDefault();
            var row = new OrderRow(o.Code, o.CustomerName, o.Company ?? "", o.CustomerEmail, o.CreatedAt.ToLocalTime(),
                o.Items.Sum(i => i.Quantity), o.Total, o.Status.ToString(), o.Payment.DisplayName(), o.ShippingAddress);
            // lý do hủy: yêu cầu đang chờ, hoặc (đơn đã hủy) lý do đã ghi
            return new OrderView(row, o.Status.ToString(), pending?.Reason ?? (o.Status == OrderStatus.Cancelled ? o.CancelReason : null),
                pending is null ? rejected?.RejectReason : null);
        }

        public async Task<OrderPage> SearchAsync(OrderFilter f)
        {
            var all = _db.Orders.AsNoTracking();
            var counts = new Dictionary<string, int> { ["all"] = await all.CountAsync() };
            foreach (var s in Enum.GetValues<OrderStatus>())
                counts[s.ToString()] = await all.CountAsync(o => o.Status == s);
            counts["CancelRequests"] = await all.CountAsync(o => o.CancelRequests.Any(c => c.Status == CancelRequestStatus.Pending));

            var q = all.Include(o => o.Items).Include(o => o.CancelRequests).Include(o => o.Payments).AsQueryable();
            if (f.CancelRequestsOnly) q = q.Where(o => o.CancelRequests.Any(c => c.Status == CancelRequestStatus.Pending));
            else if (Enum.TryParse<OrderStatus>(f.Status, true, out var st)) q = q.Where(o => o.Status == st);
            if (!string.IsNullOrWhiteSpace(f.Keyword))
            {
                var kw = f.Keyword.Trim().ToLower();
                q = q.Where(o => o.Code.ToLower().Contains(kw) || o.CustomerName.ToLower().Contains(kw) || o.CustomerEmail.ToLower().Contains(kw));
            }
            var total = await q.CountAsync();
            var size = Math.Clamp(f.PageSize, 1, 5000);
            var page = Math.Clamp(f.Page, 1, Math.Max(1, (int)Math.Ceiling(total / (double)size)));
            var rows = await q.OrderByDescending(o => o.CreatedAt).Skip((page - 1) * size).Take(size).ToListAsync();
            return new OrderPage { Items = rows.Select(ToView).ToList(), Total = total, Page = page, PageSize = size, Counts = counts };
        }

        public async Task<IReadOnlyList<OrderView>> GetForUserAsync(int userId)
        {
            var rows = await _db.Orders.AsNoTracking().Include(o => o.Items).Include(o => o.CancelRequests).Include(o => o.Payments)
                .Where(o => o.UserId == userId).OrderByDescending(o => o.CreatedAt).ToListAsync();
            return rows.Select(ToView).ToList();
        }

        public async Task<IReadOnlyList<PaymentRow>> GetPaymentsForUserAsync(int userId)
        {
            var rows = await _db.Payments.AsNoTracking().Include(p => p.Order)
                .Where(p => p.Order != null && p.Order.UserId == userId).OrderByDescending(p => p.Id).ToListAsync();
            return rows.Select(p => new PaymentRow(p.TxnCode, p.Order!.Code, (p.PaidAt ?? p.Order.CreatedAt),
                p.Method.DisplayName(), p.Amount, p.Status == PaymentRecord.Paid ? "Paid" : p.Method.Status())).ToList();
        }

        public Task<Order?> GetDetailAsync(string code) =>
            _db.Orders.AsNoTracking().Include(o => o.Items).Include(o => o.CancelRequests).Include(o => o.Payments).AsSplitQuery()
                .FirstOrDefaultAsync(o => o.Code == code);

        // ---------------- trạng thái và hủy đơn ----------------

        private Task<Order?> Load(string code) =>
            _db.Orders.Include(o => o.Items).Include(o => o.CancelRequests).Include(o => o.Payments).AsSplitQuery().FirstOrDefaultAsync(o => o.Code == code);

        /// <summary>Đơn bị hủy thì cộng lại tồn kho các sản phẩm còn tồn tại.</summary>
        private async Task RestoreStock(Order o)
        {
            var ids = o.Items.Where(i => i.ProductId != null).Select(i => i.ProductId!.Value).ToList();
            var products = await _db.Products.Where(p => ids.Contains(p.Id)).ToListAsync();
            foreach (var i in o.Items)
            {
                var p = products.FirstOrDefault(x => x.Id == i.ProductId);
                if (p is not null) p.Stock += i.Quantity;
            }
        }

        public async Task<OpResult> UpdateStatusAsync(string code, string status)
        {
            var o = await Load(code);
            if (o is null) return new(false, "Không tìm thấy đơn hàng.");
            if (!Enum.TryParse<OrderStatus>(status, true, out var s)) return new(false, "Trạng thái không hợp lệ.");
            if (s == OrderStatus.Cancelled) return new(false, "Hãy dùng chức năng Hủy đơn và ghi lý do.");
            if (o.Status is OrderStatus.Delivered or OrderStatus.Cancelled) return new(false, "Đơn đã giao hoặc đã hủy thì không đổi trạng thái được.");
            o.Status = s;
            o.UpdatedAt = DateTime.UtcNow;
            if (s == OrderStatus.Delivered && o.Payment is PaymentMethod.Cod or PaymentMethod.Net30)
                foreach (var pay in o.Payments.Where(x => x.Status == PaymentRecord.Pending)) { pay.Status = PaymentRecord.Paid; pay.PaidAt = DateTime.UtcNow; }
            await _db.SaveChangesAsync();
            return new(true, $"Đơn {code} chuyển sang {s}.");
        }

        public async Task<OpResult> DeleteAsync(string code)
        {
            var o = await Load(code);
            if (o is null) return new(false, "Không tìm thấy đơn hàng.");
            if (o.Status is not (OrderStatus.Cancelled or OrderStatus.Delivered)) await RestoreStock(o);
            _db.RemoveRange(o.Payments);
            _db.RemoveRange(o.CancelRequests);
            _db.RemoveRange(o.Items);
            _db.Orders.Remove(o);
            await _db.SaveChangesAsync();
            return new(true, $"Đã xóa đơn {code}.");
        }

        public async Task<OpResult> RequestCancelAsync(string code, int userId, string reason)
        {
            var o = await Load(code);
            if (o is null || o.UserId != userId) return new(false, "Không tìm thấy đơn hàng.");
            if (!o.Status.CustomerCanCancel()) return new(false, "Chỉ hủy được đơn đang Chờ xử lý hoặc Đang xử lý.");
            if (o.CancelRequests.Any(c => c.Status == CancelRequestStatus.Pending)) return new(false, "Đơn này đã có yêu cầu hủy đang chờ duyệt.");
            if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5) return new(false, "Hãy nhập lý do hủy (ít nhất 5 ký tự).");
            o.CancelRequests.Add(new CancelRequest { Reason = Trunc(reason.Trim(), 500), RequestedBy = userId, RequesterRole = "customer" });
            await _db.SaveChangesAsync();
            return new(true, $"Đã gửi yêu cầu hủy đơn {code}. Admin sẽ duyệt sớm.");
        }

        public async Task<OpResult> CancelAsync(string code, string? reason, int? adminId = null)
        {
            var o = await Load(code);
            if (o is null) return new(false, "Không tìm thấy đơn hàng.");
            if (!o.Status.AdminCanCancel()) return new(false, "Đơn đã giao hoặc đã hủy thì không hủy được.");
            if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5) return new(false, "Hãy nhập lý do hủy (ít nhất 5 ký tự).");
            var actor = adminId ?? await _db.Users.Where(u => u.Role == UserRoles.Admin).Select(u => u.Id).FirstOrDefaultAsync();
            await DoCancel(o, reason.Trim(), "Admin", actor);
            await _db.SaveChangesAsync();
            return new(true, $"Đã hủy đơn {code}." + (o.NeedsRefund ? " Đơn đã thanh toán: chờ hoàn tiền." : ""));
        }

        public async Task<OpResult> ApproveCancelAsync(string code)
        {
            var o = await Load(code);
            var req = o?.CancelRequests.FirstOrDefault(c => c.Status == CancelRequestStatus.Pending);
            if (o is null) return new(false, "Không tìm thấy đơn hàng.");
            if (req is null) return new(false, "Đơn này không có yêu cầu hủy đang chờ.");
            if (!o.Status.AdminCanCancel()) return new(false, "Đơn đã giao hoặc đã hủy thì không hủy được.");
            req.Status = CancelRequestStatus.Approved;
            req.ResolvedAt = DateTime.UtcNow;
            await DoCancel(o, req.Reason, "Customer", req.RequestedBy);
            await _db.SaveChangesAsync();
            return new(true, $"Đã duyệt hủy đơn {code}." + (o.NeedsRefund ? " Chờ hoàn tiền." : ""));
        }

        public async Task<OpResult> RejectCancelAsync(string code, string? reason)
        {
            var o = await Load(code);
            var req = o?.CancelRequests.FirstOrDefault(c => c.Status == CancelRequestStatus.Pending);
            if (o is null) return new(false, "Không tìm thấy đơn hàng.");
            if (req is null) return new(false, "Đơn này không có yêu cầu hủy đang chờ.");
            if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5) return new(false, "Từ chối yêu cầu phải ghi lý do (ít nhất 5 ký tự).");
            req.Status = CancelRequestStatus.Rejected;
            req.RejectReason = Trunc(reason.Trim(), 500);
            req.ResolvedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            return new(true, $"Đã từ chối yêu cầu hủy đơn {code}.");
        }

        /// <summary>
        /// Hủy đơn: đổi trạng thái, hoàn kho, cập nhật thanh toán (đã trả thì chờ hoàn tiền, chưa trả thì hủy giao dịch)
        /// và ghi lý do hủy vào db_OrderCancellations (admin hủy thẳng ghi một dòng "direct").
        /// </summary>
        private async Task DoCancel(Order o, string reason, string by, int actorId)
        {
            o.Status = OrderStatus.Cancelled;
            o.UpdatedAt = DateTime.UtcNow;
            var pending = o.CancelRequests.Where(c => c.Status == CancelRequestStatus.Pending).ToList();
            foreach (var c in pending) { c.Status = CancelRequestStatus.Approved; c.ResolvedAt = DateTime.UtcNow; }
            if (pending.Count == 0 && by == "Admin")
                o.CancelRequests.Add(new CancelRequest
                {
                    Reason = Trunc(reason, 500),
                    Status = CancelRequestStatus.Direct,
                    RequestedBy = actorId,
                    RequesterRole = "admin",
                    ResolvedAt = DateTime.UtcNow
                });
            foreach (var pay in o.Payments.Where(x => x.Status is PaymentRecord.Pending or PaymentRecord.Paid))
                pay.Status = pay.Status == PaymentRecord.Paid ? PaymentRecord.RefundPending : PaymentRecord.Cancelled;
            await RestoreStock(o);
        }

        private static string Trunc(string s, int n) => s.Length <= n ? s : s[..n];
    }
}
