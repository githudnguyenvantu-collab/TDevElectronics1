using System.Text.Json.Serialization;
using TDevElectronics.Models.Entities;

namespace TDevElectronics.Services
{
    /// <summary>Một dòng sản phẩm khách chọn trong form RFQ. Giá luôn tính lại ở server theo bảng giá, không tin giá từ trình duyệt.</summary>
    public sealed class RfqLineInput
    {
        [JsonPropertyName("sku")] public string Sku { get; set; } = "";
        [JsonPropertyName("name")] public string Name { get; set; } = "";
        [JsonPropertyName("qty")] public int Qty { get; set; }
    }

    /// <summary>Yêu cầu báo giá gửi từ form RFQ của template (quotes.js gửi JSON này).</summary>
    public sealed class RfqRequest
    {
        [JsonPropertyName("code")] public string? Code { get; set; }
        [JsonPropertyName("company")] public string Company { get; set; } = "";
        [JsonPropertyName("project")] public string Project { get; set; } = "";
        [JsonPropertyName("contact")] public string Contact { get; set; } = "";
        [JsonPropertyName("email")] public string Email { get; set; } = "";
        [JsonPropertyName("phone")] public string? Phone { get; set; }
        [JsonPropertyName("tax")] public string? Tax { get; set; }
        [JsonPropertyName("date")] public string? Date { get; set; }
        [JsonPropertyName("budget")] public string? Budget { get; set; }
        [JsonPropertyName("addr")] public string? Addr { get; set; }
        [JsonPropertyName("notes")] public string? Notes { get; set; }
        [JsonPropertyName("lines")] public List<RfqLineInput> Lines { get; set; } = new();
    }

    public sealed record SubmitQuoteResult(bool Ok, string Message, string? Code);

    public sealed class AdminQuoteNew
    {
        [JsonPropertyName("id")] public string Id { get; set; } = "";
        [JsonPropertyName("co")] public string Co { get; set; } = "";
        [JsonPropertyName("proj")] public string Proj { get; set; } = "";
        [JsonPropertyName("amt")] public decimal Amt { get; set; }
        [JsonPropertyName("status")] public string Status { get; set; } = "";
    }

    public sealed class AdminQuoteOverride
    {
        [JsonPropertyName("amt")] public decimal? Amt { get; set; }
        [JsonPropertyName("status")] public string? Status { get; set; }
        [JsonPropertyName("note")] public string? Note { get; set; }
    }

    /// <summary>Thay đổi admin làm trên trang Quote Requests (tạo mới, sửa số tiền, trạng thái, ghi chú, xóa) gửi lên cùng lúc.</summary>
    public sealed class AdminQuoteSync
    {
        [JsonPropertyName("aq")] public List<AdminQuoteNew> Aq { get; set; } = new();
        [JsonPropertyName("qov")] public Dictionary<string, AdminQuoteOverride> Qov { get; set; } = new();
        [JsonPropertyName("qdel")] public List<string> Qdel { get; set; } = new();
    }

    public interface IQuoteService
    {
        /// <summary>Tất cả báo giá (admin), mới nhất trước, kèm dòng sản phẩm.</summary>
        Task<IReadOnlyList<Quote>> GetAllAsync();
        Task<Quote?> GetAsync(string code);
        /// <summary>Khách chỉ xem báo giá của chính mình.</summary>
        Task<IReadOnlyList<Quote>> GetForUserAsync(int userId);
        Task<Quote?> GetForUserAsync(int userId, string code);
        Task<SubmitQuoteResult> SubmitAsync(RfqRequest req, int? userId);
        Task<OpResult> UpdateStatusAsync(string code, string status);
        Task<OpResult> SyncAdminAsync(AdminQuoteSync sync);
        /// <summary>Số báo giá đang chờ xử lý (Pending + Under review), dùng cho chuông và Dashboard.</summary>
        Task<int> CountWaitingAsync();
    }
}
