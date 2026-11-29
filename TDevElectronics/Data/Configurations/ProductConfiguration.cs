using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Data.Configurations
{
    public class ProductConfiguration : IEntityTypeConfiguration<Product>
    {
        public void Configure(EntityTypeBuilder<Product> b)
        {
            // Bảng có trigger (trg_Products_Touch) nên không dùng mệnh đề OUTPUT khi ghi
            b.ToTable("db_Products", t => t.UseSqlOutputClause(false));
            b.Property(x => x.Id).HasColumnName("ProductId");
            b.Property(x => x.Key).HasColumnName("Slug");
            b.Property(x => x.Spec).HasColumnName("ShortSpec");
            b.Property(x => x.About).HasColumnName("Overview");
            b.Property(x => x.Type).HasColumnName("Tag");
            b.Property(x => x.Reviews).HasColumnName("ReviewCount");
            b.Property(x => x.Tint).HasConversion<byte>();                 // cột TINYINT
            b.Property(x => x.Price).HasPrecision(18, 0);
            b.Property(x => x.Rating).HasPrecision(2, 1);
            // SQL không có cột rowversion: dùng tồn kho làm "chốt" chống bán vượt khi hai đơn đặt cùng lúc
            b.Property(x => x.Stock).IsConcurrencyToken();
            b.HasIndex(x => x.Sku).IsUnique();
            b.HasIndex(x => x.Key).IsUnique();
            // Các thuộc tính tiện lợi ghép từ bảng khác, không phải cột
            b.Ignore(x => x.Currency);
            b.Ignore(x => x.Highlights);
            b.Ignore(x => x.Delivery);
            b.Ignore(x => x.Warranty);
            b.Ignore(x => x.Specs);
            b.Ignore(x => x.AllTiers);
            b.HasOne(x => x.BrandRef).WithMany().HasForeignKey(x => x.BrandId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(x => x.Images).WithOne(i => i.Product).HasForeignKey(i => i.ProductId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.PriceTiers).WithOne(t => t.Product).HasForeignKey(t => t.ProductId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.SpecRows).WithOne(s => s.Product).HasForeignKey(s => s.ProductId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Contents).WithOne(c => c.Product).HasForeignKey(c => c.ProductId).OnDelete(DeleteBehavior.Cascade);
        }
    }
}
