using System.Globalization;
using Microsoft.EntityFrameworkCore;
using TDevElectronics.Data;
using TDevElectronics.Helpers;
using TDevElectronics.Models.Entities;

namespace TDevElectronics.Services
{
    /// <summary>Singleton: giữ tỷ giá trong bộ nhớ, đọc/ghi bảng SiteSetting qua scope riêng. Tỷ giá đổi thì Money.UsdToVnd cũng đổi theo.</summary>
    public class CurrencyService : ICurrencyService
    {
        public const decimal Min = 1_000m, Max = 1_000_000m, Default = 25_000m;
        private readonly IServiceScopeFactory _scopes;
        private volatile Holder _h;

        private sealed record Holder(decimal Rate);

        public CurrencyService(IServiceScopeFactory scopes, IConfiguration config)
        {
            _scopes = scopes;
            var r = config.GetValue<decimal?>("ExchangeRate:UsdToVnd") ?? Default;
            _h = new Holder(r is >= Min and <= Max ? r : Default);
        }

        public decimal UsdToVndRate => _h.Rate;
        public decimal ToVnd(decimal usd) => Math.Round(usd * UsdToVndRate, 0, MidpointRounding.AwayFromZero);
        public decimal ToUsd(decimal vnd) => Math.Round(vnd / UsdToVndRate, 2, MidpointRounding.AwayFromZero);
        public string FormatVnd(decimal usd) => ToVnd(usd).ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " ₫";
        public string FormatUsd(decimal usd) => usd.ToString("C2", CultureInfo.GetCultureInfo("en-US"));

        public async Task RefreshAsync()
        {
            using var scope = _scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var s = await db.SiteSettings.AsNoTracking().FirstOrDefaultAsync(x => x.Key == SiteSetting.ExchangeRateKey);
            if (s != null && decimal.TryParse(s.Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var r) && r is >= Min and <= Max)
                Apply(r);
            else Apply(_h.Rate);
        }

        public async Task<OpResult> SetUsdToVndAsync(decimal rate)
        {
            if (rate < Min || rate > Max) return new(false, "Enter an exchange rate between 1,000 and 1,000,000 VND per USD.");
            rate = Math.Round(rate, 0);
            using var scope = _scopes.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var row = await db.SiteSettings.FirstOrDefaultAsync(x => x.Key == SiteSetting.ExchangeRateKey);
            if (row is null) db.SiteSettings.Add(new SiteSetting { Key = SiteSetting.ExchangeRateKey, Value = rate.ToString(CultureInfo.InvariantCulture) });
            else { row.Value = rate.ToString(CultureInfo.InvariantCulture); row.UpdatedAt = DateTime.UtcNow; }
            await db.SaveChangesAsync();
            Apply(rate);
            return new(true, "Exchange rate saved.");
        }

        private void Apply(decimal r) { _h = new Holder(r); Money.UsdToVnd = r; }
    }
}
