using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Data.Configurations
{
    public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
    {
        public void Configure(EntityTypeBuilder<OrderItem> b)
        {
            b.ToTable("db_OrderItems");
            b.Property(x => x.Id).HasColumnName("OrderItemId");
            b.Property(x => x.UnitPrice).HasConversion(DbConverters.UsdAsVnd()).HasPrecision(18, 0);
            b.Ignore(x => x.LineTotal);
            // SQL không cho xóa sản phẩm đã có trong đơn (FK không cascade): admin chỉ ẩn sản phẩm đó
            b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
