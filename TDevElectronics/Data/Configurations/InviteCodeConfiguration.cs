using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Data.Configurations
{
    public class InviteCodeConfiguration : IEntityTypeConfiguration<InviteCode>
    {
        public void Configure(EntityTypeBuilder<InviteCode> b)
        {
            b.ToTable("db_AdminInvites");
            b.Property(x => x.Id).HasColumnName("InviteId");
            b.Property(x => x.LastFour).HasColumnName("Hint").HasColumnType("char(4)");
            b.Property(x => x.CodeHash).HasColumnType("char(64)");
            b.Property(x => x.CreatedByUserId).HasColumnName("CreatedBy");
            b.HasIndex(x => x.CodeHash).IsUnique();
        }
    }
}
