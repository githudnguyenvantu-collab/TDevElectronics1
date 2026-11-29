using System.ComponentModel.DataAnnotations;
using TDevElectronics.Models.Entities;
using TDevElectronics.Services;

namespace TDevElectronics.Models.ViewModels
{
    public class PagedList<T>
    {
        public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
        public int Page { get; init; } = 1;
        public int PageSize { get; init; } = 10;
        public int Total { get; init; }
        public int TotalPages => Math.Max(1, (int)Math.Ceiling(Total / (double)PageSize));
    }

    // ---------- Users ----------
    public class UserListViewModel
    {
        public PagedList<User> Users { get; init; } = new();
        public string? Keyword { get; init; }
        public string? Role { get; init; }
        public string? Status { get; init; }
        public int AdminCount { get; init; }
        public int CustomerCount { get; init; }
        public int InactiveCount { get; init; }
        public IReadOnlyList<InviteRow> Invites { get; init; } = Array.Empty<InviteRow>();
    }

    public sealed record InviteRow(InviteCode Code, string Status, string? CreatedByName);

    public class InviteListViewModel
    {
        public IReadOnlyList<InviteRow> Items { get; init; } = Array.Empty<InviteRow>();
        /// <summary>Mã vừa tạo, chỉ hiện một lần (lấy từ TempData).</summary>
        public string? NewCode { get; init; }
        public string? NewCodeLink { get; init; }
    }

    public class UserEditViewModel
    {
        public int Id { get; set; }
        [Display(Name = "Email")] public string Email { get; set; } = string.Empty;
        [Required(ErrorMessage = "Nhập họ tên."), StringLength(100)] public string FullName { get; set; } = string.Empty;
        [Required, RegularExpression("^(Customer|Admin)$", ErrorMessage = "Vai trò không hợp lệ.")] public string Role { get; set; } = "Customer";
        [StringLength(120)] public string? Company { get; set; }
        public bool IsActive { get; set; } = true;
    }

    // ---------- Dashboard ----------
    public sealed record LowStockRow(string Sku, string Name, int Stock);

    public class DashboardViewModel
    {
        public decimal RevenueUsd { get; set; }
        public decimal RevenueVnd { get; set; }
        public int PendingOrders { get; set; }
        public int CancelRequests { get; set; }
        public int NewQuotes { get; set; }
        public int LowStockProducts { get; set; }
        public List<OrderRow> RecentOrders { get; set; } = new();
        public List<LowStockRow> LowStock { get; set; } = new();

        // Các thẻ số liệu và biểu đồ của trang Dashboard (giống template)
        public decimal MonthRevenue { get; set; }
        public decimal PrevMonthRevenue { get; set; }
        public int MonthOrders { get; set; }
        public int PrevMonthOrders { get; set; }
        public int CustomerCount { get; set; }
        public int NewCustomersMonth { get; set; }
        public decimal RetailRevenue { get; set; }
        public decimal BusinessRevenue { get; set; }
        public List<decimal> RetailDaily { get; set; } = new();
        public List<decimal> BusinessDaily { get; set; } = new();
        public List<(string Name, int Units)> TopProducts { get; set; } = new();
    }

    // ---------- Products ----------
    public sealed record ProductRow(int Id, string Name, string Sku, string Key, string Category, string Currency, decimal Price,
        int Stock, bool IsActive, string? ImageUrl);

    public class ProductListViewModel
    {
        public PagedList<ProductRow> Products { get; init; } = new();
        public string Status { get; init; } = "all";   // all, active, hidden, low
        public string? Keyword { get; init; }
        public int? CategoryId { get; init; }
        public IReadOnlyDictionary<string, int> Counts { get; init; } = new Dictionary<string, int>();
        public IReadOnlyList<(int Id, string Name)> Categories { get; init; } = Array.Empty<(int, string)>();
    }

    public class TierInput
    {
        [Range(1, 100000, ErrorMessage = "Số lượng tối thiểu từ 1.")] public int MinQty { get; set; }
        [Range(0, 1_000_000_000, ErrorMessage = "Giá không hợp lệ.")] public decimal UnitPrice { get; set; }
    }

    /// <summary>Form thêm / sửa sản phẩm ở Admin (Products/_ProductForm).</summary>
    public class AdminProductFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Nhập tên sản phẩm."), StringLength(150)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Nhập mã SKU."), StringLength(40)]
        [RegularExpression(@"^[A-Za-z0-9\-_]+$", ErrorMessage = "SKU chỉ gồm chữ, số, dấu - và _.")]
        public string Sku { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Chọn danh mục.")]
        public int CategoryId { get; set; }

        [StringLength(60)] public string? Brand { get; set; }
        [StringLength(200)] public string? Spec { get; set; }
        [StringLength(40)] public string? Type { get; set; }
        [StringLength(600)] public string? Description { get; set; }
        [StringLength(120)] public string? Warranty { get; set; }

        /// <summary>Giá bán lẻ (bậc MinQty = 1).</summary>
        [Range(0.01, 1_000_000_000, ErrorMessage = "Giá phải lớn hơn 0.")]
        public decimal Price { get; set; }
        public string Currency { get; set; } = "USD";

        [Range(0, 100000, ErrorMessage = "Tồn kho từ 0 đến 100000.")]
        public int Stock { get; set; }
        public bool IsActive { get; set; } = true;

        public string? About { get; set; }
        public string? Highlights { get; set; }
        public string? Specs { get; set; }
        public string? Delivery { get; set; }

        /// <summary>Bảng giá theo số lượng (bậc MinQty > 1).</summary>
        public List<TierInput> Tiers { get; set; } = new();

        public string? MainImageUrl { get; set; }
        public List<string> GalleryUrls { get; set; } = new();
        public IFormFile? MainImage { get; set; }
        public List<IFormFile> GalleryFiles { get; set; } = new();
        public bool RemoveMain { get; set; }
        public List<string> RemoveGallery { get; set; } = new();

        public List<(int Id, string Name)> Categories { get; set; } = new();
        public bool IsEdit => Id > 0;
    }

    // ---------- Categories ----------
    public sealed record CategoryRow(int Id, string Name, string Slug, int DisplayOrder, bool IsActive, int ProductCount, string? ImageUrl, bool HasOwnPage);

    /// <summary>Form thêm / sửa danh mục. Số thứ tự được dồn lại 1..N khi lưu.</summary>
    public class CategoryFormViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Nhập tên danh mục."), StringLength(80)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Nhập slug."), StringLength(80)]
        [RegularExpression(@"^[a-z0-9]+(-[a-z0-9]+)*$", ErrorMessage = "Slug chỉ gồm chữ thường, số và dấu gạch ngang.")]
        public string Slug { get; set; } = string.Empty;

        [Range(1, 99, ErrorMessage = "Thứ tự từ 1 đến 99.")]
        public int DisplayOrder { get; set; } = 1;
        public bool IsActive { get; set; } = true;

        public string? ImageUrl { get; set; }
        public string? BannerUrl { get; set; }
        public IFormFile? ImageFile { get; set; }
        public IFormFile? BannerFile { get; set; }
        public bool RemoveImage { get; set; }
        public bool RemoveBanner { get; set; }

        /// <summary>6 danh mục gốc có trang dựng sẵn: không đổi slug.</summary>
        public bool SlugLocked { get; set; }
        public bool IsEdit => Id > 0;
    }

    // ---------- Orders ----------
    public class OrderDetailViewModel
    {
        public required Order Order { get; init; }
        public Order O => Order;
    }
}
