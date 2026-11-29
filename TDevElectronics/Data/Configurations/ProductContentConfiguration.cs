using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Data.Configurations
{
    public class ProductContentConfiguration : IEntityTypeConfiguration<ProductContent>
    {
        public void Configure(EntityTypeBuilder<ProductContent> b)
        {
            b.ToTable("db_ProductContents");
            b.Property(x => x.Id).HasColumnName("ContentId");
        }
    }
}
