using TDevElectronics.Models.ViewModels;

namespace TDevElectronics.Services
{
    /// <summary>Bộ lọc danh sách sản phẩm (cùng ý nghĩa tham số của /Shop).</summary>
    public sealed record CatalogQuery(string? Term = null, IReadOnlyCollection<string>? Categories = null,
        IReadOnlyCollection<string>? Brands = null, decimal? MinPrice = null, decimal? MaxPrice = null,
        bool InStockOnly = false, bool BulkOnly = false, string? Sort = null);

    /// <summary>Sản phẩm, danh mục, lọc, tìm kiếm cho khu khách hàng (chỉ sản phẩm đang bán, danh mục đang hiện). Đọc từ AppDbContext.</summary>
    public interface ICatalogService
    {
        Task<IReadOnlyList<CategoryItem>> GetCategoriesAsync();
        Task<CategoryItem?> FindCategoryAsync(string? slugOrName);
        Task<IReadOnlyList<ProductItem>> GetAllAsync();
        Task<ProductItem?> FindProductAsync(string? skuOrKey);
        Task<IReadOnlyList<ProductItem>> GetByCategoryAsync(string slug);
        Task<IReadOnlyList<ProductItem>> SearchAsync(CatalogQuery query);
        Task<IReadOnlyList<ProductItem>> RelatedAsync(ProductItem product, int take = 4);
        Task<IReadOnlyList<string>> GetBrandsAsync();
        /// <summary>Tìm nhiều sản phẩm theo key hoặc SKU trong một lần truy vấn (giỏ hàng, đặt hàng).</summary>
        Task<Dictionary<string, ProductItem>> FindManyAsync(IEnumerable<string> keysOrSkus);
    }
}
