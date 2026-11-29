using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Data.Configurations
{
    public class PriceTierConfiguration : IEntityTypeConfiguration<PriceTier>
    {
        public void Configure(EntityTypeBuilder<PriceTier> b)
        {
            b.ToTable("db_ProductPriceTiers");
            b.Property(x => x.Id).HasColumnName("TierId");
            b.Property(x => x.UnitPrice).HasPrecision(18, 0);
            b.HasIndex(x => new { x.ProductId, x.MinQty }).IsUnique();
        }
    }
}
