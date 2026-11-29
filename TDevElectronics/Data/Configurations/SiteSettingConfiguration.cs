using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TDevElectronics.Models.Entities;

namespace TDevElectronics.Data.Configurations
{
    public class SiteSettingConfiguration : IEntityTypeConfiguration<SiteSetting>
    {
        public void Configure(EntityTypeBuilder<SiteSetting> b)
        {
            // Khớp bảng dbo.db_SiteSettings của script SQL: SettingKey varchar(60), SettingValue nvarchar(1000), Description nvarchar(200) null, UpdatedAt
            b.ToTable("db_SiteSettings");
            b.HasKey(x => x.Key);
            b.Property(x => x.Key).HasColumnName("SettingKey").HasColumnType("varchar(60)");
            b.Property(x => x.Value).HasColumnName("SettingValue").HasMaxLength(1000);
            b.Property(x => x.Description).HasMaxLength(200);
        }
    }

    public class HeroSlideConfiguration : IEntityTypeConfiguration<HeroSlide>
    {
        public void Configure(EntityTypeBuilder<HeroSlide> b)
        {
            b.ToTable("db_HeroSlides");
            b.Property(x => x.Id).HasColumnName("SlideId");
            b.HasIndex(x => x.SortOrder);
        }
    }

    public class HomepageProductConfiguration : IEntityTypeConfiguration<HomepageProduct>
    {
        public void Configure(EntityTypeBuilder<HomepageProduct> b)
        {
            b.ToTable("db_HomepageProducts");
            b.HasIndex(x => x.ProductKey).IsUnique();
        }
    }
}
