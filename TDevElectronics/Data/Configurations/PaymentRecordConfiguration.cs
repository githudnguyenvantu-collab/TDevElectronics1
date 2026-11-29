using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Data.Configurations
{
    public class PaymentRecordConfiguration : IEntityTypeConfiguration<PaymentRecord>
    {
        public void Configure(EntityTypeBuilder<PaymentRecord> b)
        {
            b.ToTable("db_Payments");
            b.Property(x => x.Id).HasColumnName("PaymentId");
            b.Property(x => x.Method).HasColumnName("MethodCode").HasConversion(DbConverters.LowerEnum<PaymentMethod>()).HasMaxLength(10);
            b.Property(x => x.Amount).HasConversion(DbConverters.UsdAsVnd()).HasPrecision(18, 0);
            b.Property(x => x.CardLast4).HasColumnType("char(4)");
            b.HasIndex(x => x.TxnCode).IsUnique();
        }
    }
}
