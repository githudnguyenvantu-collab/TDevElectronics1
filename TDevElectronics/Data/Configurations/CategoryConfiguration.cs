using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Data.Configurations
{
    public class CategoryConfiguration : IEntityTypeConfiguration<Category>
    {
        public void Configure(EntityTypeBuilder<Category> b)
        {
            b.ToTable("db_Categories");
            b.Property(x => x.Id).HasColumnName("CategoryId");
            b.Property(x => x.ImageUrl).HasColumnName("TileImageUrl");
            b.Property(x => x.BannerUrl).HasColumnName("BannerImageUrl");
            b.Property(x => x.ImageUrl).HasMaxLength(500);
            b.Property(x => x.BannerUrl).HasMaxLength(500);
            b.HasIndex(x => x.Slug).IsUnique();
            b.Property(x => x.Low).HasPrecision(18, 2);
            b.Property(x => x.High).HasPrecision(18, 2);
            // Không cho xóa danh mục khi còn sản phẩm
            b.HasMany(x => x.Products).WithOne(p => p.Category).HasForeignKey(p => p.CategoryId).OnDelete(DeleteBehavior.Restrict);
        }
    }
}
