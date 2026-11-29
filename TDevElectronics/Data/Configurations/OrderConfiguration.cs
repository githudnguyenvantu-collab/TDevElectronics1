using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Data.Configurations
{
    public class OrderConfiguration : IEntityTypeConfiguration<Order>
    {
        public void Configure(EntityTypeBuilder<Order> b)
        {
            b.ToTable("db_Orders");
            b.Property(x => x.Id).HasColumnName("OrderId");
            b.Property(x => x.Code).HasColumnName("OrderCode");
            b.Property(x => x.CustomerName).HasColumnName("ReceiverName");
            b.Property(x => x.Company).HasColumnName("ReceiverCompany");
            b.Property(x => x.CustomerEmail).HasColumnName("ReceiverEmail");
            b.Property(x => x.Phone).HasColumnName("ReceiverPhone");
            b.Property(x => x.Shipping).HasColumnName("ShippingFee");
            b.Property(x => x.Tax).HasColumnName("VatAmount");
            b.Property(x => x.Fee).HasColumnName("PaymentFee");
            b.Property(x => x.Payment).HasColumnName("PaymentMethodCode").HasConversion(DbConverters.LowerEnum<PaymentMethod>()).HasMaxLength(10);
            b.Property(x => x.Status).HasConversion(DbConverters.LowerEnum<OrderStatus>()).HasMaxLength(12);
            // Tiền: code tính USD, SQL lưu VNĐ DECIMAL(18,0)
            foreach (var p in new[] { nameof(Order.Subtotal), nameof(Order.Shipping), nameof(Order.Tax), nameof(Order.Fee), nameof(Order.Total) })
                b.Property(p).HasConversion(DbConverters.UsdAsVnd()).HasPrecision(18, 0);
            b.Property(x => x.VatRate).HasPrecision(5, 2);
            b.Ignore(x => x.ShippingAddress);
            b.Ignore(x => x.CancelReason);
            b.Ignore(x => x.CancelledBy);
            b.Ignore(x => x.CancelledAt);
            b.Ignore(x => x.PaymentStatus);
            b.Ignore(x => x.NeedsRefund);
            b.HasIndex(x => x.Code).IsUnique();
            b.HasIndex(x => x.Status);
            b.HasIndex(x => x.UserId);
            b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(x => x.Items).WithOne(i => i.Order).HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.CancelRequests).WithOne(c => c.Order).HasForeignKey(c => c.OrderId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Payments).WithOne(p => p.Order).HasForeignKey(p => p.OrderId).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
