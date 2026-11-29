namespace TDevElectronics.Services
{
    public enum ImageKind { Main, Gallery, Banner, Avatar }

    /// <summary>Tải và xử lý ảnh: chỉ jpg, png, webp; tối đa 5 MB; thu nhỏ ảnh chính ≤900px, ảnh phụ ≤640px, banner ≤1600px; lưu wwwroot/uploads với tên ngẫu nhiên.</summary>
    public interface IImageService
    {
        public const long MaxBytes = 5 * 1024 * 1024;
        /// <summary>Lưu ảnh, trả về đường dẫn dạng /uploads/xxxx.jpg. Ném ArgumentException (thông báo tiếng Việt) nếu ảnh không hợp lệ.</summary>
        Task<string> SaveAsync(IFormFile file, ImageKind kind);
        /// <summary>Xóa file ảnh trong uploads (bỏ qua nếu không phải ảnh do admin tải lên).</summary>
        void Delete(string? url);
    }
}
