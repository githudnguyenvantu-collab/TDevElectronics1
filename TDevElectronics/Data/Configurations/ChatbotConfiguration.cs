using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Data.Configurations
{
    public class ChatbotSettingConfiguration : IEntityTypeConfiguration<ChatbotSetting>
    {
        public void Configure(EntityTypeBuilder<ChatbotSetting> b)
        {
            b.ToTable("db_ChatbotSettings");
            b.Property(x => x.Kind).HasConversion(DbConverters.LowerEnum<ChatbotKind>()).HasMaxLength(10);
            b.HasIndex(x => x.Kind).IsUnique();
        }
    }

    public class ChatbotFaqConfiguration : IEntityTypeConfiguration<ChatbotFaq>
    {
        public void Configure(EntityTypeBuilder<ChatbotFaq> b)
        {
            b.ToTable("db_ChatbotFaqs", t => t.UseSqlOutputClause(false));   // bảng có trigger trg_ChatbotFaqs_Max
            b.Property(x => x.Kind).HasConversion(DbConverters.LowerEnum<ChatbotKind>()).HasMaxLength(10);
            b.HasIndex(x => new { x.Kind, x.SortOrder });
        }
    }
}
