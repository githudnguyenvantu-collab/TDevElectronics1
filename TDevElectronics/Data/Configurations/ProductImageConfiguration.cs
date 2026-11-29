using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Data.Configurations
{
    public class ProductImageConfiguration : IEntityTypeConfiguration<ProductImage>
    {
        public void Configure(EntityTypeBuilder<ProductImage> b)
        {
            b.ToTable("db_ProductImages");
            b.Property(x => x.Id).HasColumnName("ImageId");
            b.Property(x => x.Url).HasColumnName("ImageUrl").HasMaxLength(500);
            b.Property(x => x.SortOrder).HasConversion<byte>();            // TINYINT, 1..3
            b.HasIndex(x => new { x.ProductId, x.SortOrder }).IsUnique();
        }
    }
}
