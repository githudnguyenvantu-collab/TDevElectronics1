using TDevElectronics.Models.ViewModels;

namespace TDevElectronics.Services
{
    /// <summary>Giỏ hàng lưu key và số lượng trong Session; giá, tồn kho đọc thật từ CSDL, sản phẩm đã ẩn hoặc xóa bị loại khỏi giỏ.</summary>
    public interface ICartService
    {
        Task<CartViewModel> GetAsync();
        Task<CartViewModel> AddAsync(string key, int qty = 1);
        Task<CartViewModel> SetQuantityAsync(string key, int qty);   // qty <= 0 thì xóa dòng
        Task<CartViewModel> RemoveAsync(string key);
        Task<CartViewModel> SyncAsync(IDictionary<string, int> items);
        /// <summary>Số lượng đã chọn theo key (đã kiểm tra với CSDL) dùng khi đặt hàng.</summary>
        Task<Dictionary<string, int>> GetItemsAsync();
        void Clear();
    }
}
