using Microsoft.EntityFrameworkCore;
using TDevElectronics.Helpers;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Data
{
    /// <summary>
    /// Khởi động với database TDev do script SQL (SSMS) tạo sẵn: bảng, danh mục, 48 sản phẩm, người dùng và đơn mẫu đều nằm trong script.
    /// App không tạo bảng, không Migration. Lúc khởi động chỉ: (1) kiểm tra đã có bảng db_*, (2) bổ sung vài cột còn thiếu
    /// (DbPatch, chạy lại nhiều lần vẫn an toàn), (3) ở môi trường Development, nếu chưa có admin nào thì tạo một admin dự phòng.
    /// </summary>
    public static class DbSeeder
    {
        public const string DevAdminEmail = "admin@tdevelectronics.local";
        public const string DevAdminPassword = "Admin@12345678";

        public static async Task SeedAsync(AppDbContext db, IHostEnvironment env, ILogger logger)
        {
            if (!await db.Database.CanConnectAsync())
            {
                logger.LogError("Không kết nối được SQL Server. Kiểm tra ConnectionStrings:DefaultConnection trong appsettings.json (database TDev).");
                return;
            }
            var hasTables = await db.Database
                .SqlQueryRaw<int>("SELECT CASE WHEN OBJECT_ID(N'dbo.db_Users', N'U') IS NULL THEN 0 ELSE 1 END AS [Value]")
                .SingleAsync() == 1;
            if (!hasTables)
            {
                logger.LogError("Database '{Db}' chưa có bảng db_*. Hãy mở file script SQL của nhóm trong SSMS và chạy (F5) để tạo database TDev trước.",
                    db.Database.GetDbConnection().Database);
                return;
            }

            await DbPatch.ApplyAsync(db, logger);
            if (env.IsDevelopment()) await DemoQuotes.SeedAsync(db);   // 4 báo giá mẫu như template

            if (env.IsDevelopment() && !await db.Users.AnyAsync(u => u.Role == UserRoles.Admin))
            {
                var (h, s) = PasswordHelper.HashPassword(DevAdminPassword);
                db.Users.Add(new User { FullName = "Quản trị viên hệ thống", Email = DevAdminEmail, PasswordHash = h, PasswordSalt = s, Role = UserRoles.Admin });
                await db.SaveChangesAsync();
                logger.LogWarning("Chưa có admin nào: đã tạo admin dự phòng {Email}.", DevAdminEmail);
            }
        }
    }
}
