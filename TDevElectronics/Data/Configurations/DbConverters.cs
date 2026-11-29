using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TDevElectronics.Helpers;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Data.Configurations
{
    /// <summary>Bộ chuyển đổi giữa kiểu trong code và cách lưu trong script SQL (chữ thường, VNĐ...).</summary>
    public static class DbConverters
    {
        /// <summary>Code tính bằng USD, cột DECIMAL(18,0) trong SQL lưu VNĐ.</summary>
        public static ValueConverter<decimal, decimal> UsdAsVnd() => new(usd => Money.ToVnd(usd), vnd => Money.ToUsd(vnd));

        /// <summary>Enum lưu bằng tên chữ thường: pending, processing, card, cod...</summary>
        public static ValueConverter<TEnum, string> LowerEnum<TEnum>() where TEnum : struct, Enum =>
            new(v => v.ToString().ToLowerInvariant(), s => Enum.Parse<TEnum>(s, true));

        /// <summary>User.Role trong code là Customer/Admin, trong SQL là customer/admin (CHECK constraint).</summary>
        public static ValueConverter<string, string> Role() =>
            new(v => v.ToLower(), s => s == "admin" ? UserRoles.Admin : UserRoles.Customer);

        /// <summary>User.IsActive (bool) ↔ db_Users.Status ('active' / 'inactive' / 'invited').</summary>
        public static ValueConverter<bool, string> ActiveStatus() => new(v => v ? "active" : "inactive", s => s == "active");

        /// <summary>CancelRequestStatus ↔ db_OrderCancellations.Status.</summary>
        public static ValueConverter<CancelRequestStatus, string> CancelStatus() => new(
            v => v == CancelRequestStatus.Pending ? "requested" : v == CancelRequestStatus.Approved ? "approved" : v == CancelRequestStatus.Rejected ? "rejected" : "direct",
            s => s == "requested" ? CancelRequestStatus.Pending : s == "approved" ? CancelRequestStatus.Approved : s == "rejected" ? CancelRequestStatus.Rejected : CancelRequestStatus.Direct);
    }
}
