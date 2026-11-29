using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Data.Configurations
{
    public class QuoteConfiguration : IEntityTypeConfiguration<Quote>
    {
        public void Configure(EntityTypeBuilder<Quote> b)
        {
            b.ToTable("db_Quotes");
            b.Property(x => x.Id).HasColumnName("QuoteId");
            b.Property(x => x.Code).HasColumnName("QuoteCode");
            b.HasIndex(x => x.Code).IsUnique();
            b.HasIndex(x => x.Status);
            b.Property(x => x.AmountBeforeTax).HasConversion(DbConverters.UsdAsVnd()).HasPrecision(18, 0);
            b.Property(x => x.Status).HasConversion(DbConverters.LowerEnum<QuoteStatus>()).HasMaxLength(20);
            b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);
            b.HasMany(x => x.Items).WithOne(i => i.Quote).HasForeignKey(i => i.QuoteId).OnDelete(DeleteBehavior.Cascade);
        }
    }

    public class QuoteItemConfiguration : IEntityTypeConfiguration<QuoteItem>
    {
        public void Configure(EntityTypeBuilder<QuoteItem> b)
        {
            b.ToTable("db_QuoteItems");
            b.Property(x => x.Id).HasColumnName("QuoteItemId");
            b.Property(x => x.QuotedUnitPrice).HasConversion(DbConverters.UsdAsVnd()).HasPrecision(18, 0);
            b.Ignore(x => x.LineTotal);
        }
    }
}
