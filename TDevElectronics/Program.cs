using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.EntityFrameworkCore;
using TDevElectronics.Data;
using TDevElectronics.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddMemoryCache();
builder.Services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromHours(24);
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;
});
// JS gửi mã CSRF bằng header (avatar, Edit pages, tải ảnh)
builder.Services.AddAntiforgery(o => o.HeaderName = "RequestVerificationToken");
builder.Services.Configure<FormOptions>(o => o.MultipartBodyLengthLimit = 12 * 1024 * 1024);
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 40 * 1024 * 1024);   // banner có thể mang ảnh nền (data URL), tối đa 10 slide

// Tỷ giá USD→VNĐ dùng khi lưu tiền vào SQL (code tính USD, SQL lưu VNĐ). Mặc định 25.000 như script database.
var fxRate = builder.Configuration.GetValue<decimal?>("ExchangeRate:UsdToVnd") ?? 25000m;
TDevElectronics.Helpers.Money.UsdToVnd = fxRate > 0 ? fxRate : 25000m;

builder.Services.AddDbContext<AppDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddHttpContextAccessor();

// A
builder.Services.AddScoped<IAuthService, AuthService>();
// B
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<IImageService, ImageService>();
builder.Services.AddScoped<IPageContentService, PageContentService>();
// C
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
// D
builder.Services.AddScoped<IQuoteService, QuoteService>();
builder.Services.AddScoped<ISettingService, SettingService>();
builder.Services.AddScoped<IChatbotService, ChatbotService>();
builder.Services.AddSingleton<ICurrencyService, CurrencyService>();
builder.Services.AddSingleton<IExportService, ExportService>();

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Account/Login";
        o.AccessDeniedPath = "/Home/NotFound";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Strict;
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        o.SlidingExpiration = true;                         // admin 30 phút, khách 24 giờ: đặt ExpiresUtc lúc đăng nhập
        o.ExpireTimeSpan = TimeSpan.FromHours(24);
        // Khu /Admin chuyển về trang đăng nhập quản trị riêng
        o.Events.OnRedirectToLogin = ctx =>
        {
            var target = ctx.Request.Path.StartsWithSegments("/Admin") ? "/Admin/Auth/Login" : "/Account/Login";
            ctx.Response.Redirect($"{target}?returnUrl={Uri.EscapeDataString(ctx.Request.Path + ctx.Request.QueryString)}");
            return Task.CompletedTask;
        };
        o.Events.OnRedirectToAccessDenied = ctx =>
        {
            // Khách đăng nhập mà vào /Admin: không lộ trang quản trị, trả 404
            ctx.Response.Redirect("/Home/NotFound");
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

// Số thập phân luôn theo en-US (1099.50) để form giá hoạt động trên máy đặt ngôn ngữ vi-VN
var enUs = new System.Globalization.CultureInfo("en-US");
app.UseRequestLocalization(new Microsoft.AspNetCore.Builder.RequestLocalizationOptions
{
    DefaultRequestCulture = new Microsoft.AspNetCore.Localization.RequestCulture(enUs),
    SupportedCultures = new[] { enUs }, SupportedUICultures = new[] { enUs }
});

using (var scope = app.Services.CreateScope())
{
    var sp = scope.ServiceProvider;
    await DbSeeder.SeedAsync(sp.GetRequiredService<AppDbContext>(), app.Environment,
        sp.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder"));
    await sp.GetRequiredService<ICurrencyService>().RefreshAsync();   // đọc tỷ giá đã lưu (Admin → Settings)
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseStatusCodePagesWithReExecute("/Home/NotFound");
app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute("category", "Shop/Category/{slug}", new { controller = "Shop", action = "Category" });
app.MapControllerRoute("product", "Product/Detail/{sku}", new { controller = "Product", action = "Detail" });
app.MapControllerRoute("areas", "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");

app.Run();
