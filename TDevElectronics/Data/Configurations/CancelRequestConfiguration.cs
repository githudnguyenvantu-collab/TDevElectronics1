using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Data.Configurations
{
    public class CancelRequestConfiguration : IEntityTypeConfiguration<CancelRequest>
    {
        public void Configure(EntityTypeBuilder<CancelRequest> b)
        {
            b.ToTable("db_OrderCancellations");
            b.Property(x => x.Id).HasColumnName("CancelId");
            b.Property(x => x.CreatedAt).HasColumnName("RequestedAt");
            b.Property(x => x.ResolvedAt).HasColumnName("ReviewedAt");
            b.Property(x => x.Status).HasConversion(DbConverters.CancelStatus()).HasMaxLength(10);
            b.Property(x => x.RequesterRole).HasColumnType("varchar(10)");
            b.HasIndex(x => new { x.OrderId, x.Status });
        }
    }
}
