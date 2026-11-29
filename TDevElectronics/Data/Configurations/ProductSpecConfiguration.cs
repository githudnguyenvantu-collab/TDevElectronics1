using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Data.Configurations
{
    public class ProductSpecConfiguration : IEntityTypeConfiguration<ProductSpec>
    {
        public void Configure(EntityTypeBuilder<ProductSpec> b)
        {
            b.ToTable("db_ProductSpecs");
            b.Property(x => x.Id).HasColumnName("SpecId");
        }
    }
}
