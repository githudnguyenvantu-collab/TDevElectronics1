using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Data.Configurations
{
    public class UserConfiguration : IEntityTypeConfiguration<User>
    {
        public void Configure(EntityTypeBuilder<User> b)
        {
            // Bảng có trigger (trg_Users_KeepAdmin) nên không dùng mệnh đề OUTPUT khi ghi
            b.ToTable("db_Users", t => t.UseSqlOutputClause(false));
            b.Property(x => x.Id).HasColumnName("UserId");
            b.Property(x => x.Role).HasColumnName("Role").HasConversion(DbConverters.Role()).HasMaxLength(10);
            b.Property(x => x.IsActive).HasColumnName("Status").HasConversion(DbConverters.ActiveStatus()).HasMaxLength(10);
            b.HasIndex(x => x.Email).IsUnique();
        }
    }
}
