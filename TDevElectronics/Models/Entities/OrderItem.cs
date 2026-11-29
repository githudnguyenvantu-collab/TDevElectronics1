using System.ComponentModel.DataAnnotations;

namespace TDevElectronics.Models.Entities
{
    /// <summary>Một dòng sản phẩm trong đơn (dbo.db_OrderItems). Lưu SKU, tên và đơn giá tại thời điểm đặt (USD trong code, VNĐ trong SQL).</summary>
    public class OrderItem
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public Order? Order { get; set; }
        /// <summary>SQL bắt buộc có sản phẩm (FK không cho null); sản phẩm đã từng bán chỉ được ẩn, không xóa.</summary>
        public int? ProductId { get; set; }
        [Required, MaxLength(40)] public string Sku { get; set; } = string.Empty;
        [Required, MaxLength(150)] public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        /// <summary>Cột LineTotal trong SQL là cột tính toán (PERSISTED), nên chỉ tính lại ở code.</summary>
        public decimal LineTotal => UnitPrice * Quantity;
    }
}
