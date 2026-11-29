using System.ComponentModel.DataAnnotations;

namespace TDevElectronics.Models.Entities
{
    /// <summary>Sản phẩm hiện ở khối "Your next favorites" của trang chủ (dbo.db_HomepageProducts). Bảng rỗng = 12 sản phẩm mặc định. Từ 4 đến 24 dòng.</summary>
    public class HomepageProduct
    {
        public int Id { get; set; }
        public int SortOrder { get; set; }
        /// <summary>Key của sản phẩm (cùng khóa với thẻ sản phẩm trên cửa hàng). Sản phẩm bị ẩn thì tự biến mất khỏi trang chủ.</summary>
        [Required, MaxLength(80)] public string ProductKey { get; set; } = string.Empty;
    }
}
