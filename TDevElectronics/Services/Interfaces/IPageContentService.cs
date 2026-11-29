using System.Text.Json.Nodes;

namespace TDevElectronics.Services
{
    /// <summary>Một trang khách có thể chỉnh sửa trong Settings → Edit pages. Key trùng với data-page của view.</summary>
    public sealed record PageInfo(string Key, string Url, string TitleVi, string TitleEn, string Group);

    /// <summary>Nội dung chỉnh sửa của các trang khách (chữ, ảnh, khối mới) lưu trong bảng PageContents. Mọi dữ liệu đều được lọc ở server.</summary>
    public interface IPageContentService
    {
        IReadOnlyList<PageInfo> Pages { get; }
        bool IsKnown(string? key);
        /// <summary>JSON đã lọc { t, i, b } của trang, hoặc null nếu chưa chỉnh sửa.</summary>
        Task<string?> GetJsonAsync(string key);
        Task<OpResult> SaveAsync(string key, JsonNode? data);
        Task ResetAsync(string key);
    }
}
