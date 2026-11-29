using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Data.Configurations
{
    public class PageContentConfiguration : IEntityTypeConfiguration<PageContent>
    {
        public void Configure(EntityTypeBuilder<PageContent> b)
        {
            b.ToTable("db_PageEdits");
            b.Property(x => x.Id).HasColumnName("EditId");
            b.Property(x => x.DataJson).HasColumnName("Value");
            b.Property(x => x.PageKey).HasColumnType("varchar(40)");
            b.Property(x => x.ElementKey).HasColumnType("varchar(60)");
            b.Property(x => x.Lang).HasColumnType("varchar(3)");   // vi | en | all
            b.Property(x => x.ContentType).HasColumnType("varchar(10)");
            b.HasIndex(x => new { x.PageKey, x.ElementKey, x.Lang }).IsUnique();
        }
    }
}
