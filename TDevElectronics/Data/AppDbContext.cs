using Microsoft.EntityFrameworkCore;
using TDevElectronics.Data.Configurations;
using TDevElectronics.Models.Entities;

namespace TDevElectronics.Data
{
    /// <summary>
    /// Ngữ cảnh CSDL SQL Server, ánh xạ vào database TDev do script SQL tạo (mọi bảng có tiền tố db_, ví dụ dbo.db_Users).
    /// App KHÔNG tạo bảng và không dùng Migration: schema do script SQL quản lý, DbPatch chỉ bổ sung vài cột còn thiếu.
    /// Phần D (báo giá, cài đặt website, banner, sản phẩm trang chủ, chatbot) dùng các bảng db_Quotes, db_QuoteItems, db_SiteSettings,
    /// db_HeroSlides, db_HomepageProducts, db_ChatbotSettings, db_ChatbotFaqs do DbPatch tạo nếu script chưa có.
    /// </summary>
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        // A
        public DbSet<User> Users => Set<User>();
        public DbSet<InviteCode> InviteCodes => Set<InviteCode>();

        // B
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Brand> Brands => Set<Brand>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<ProductImage> ProductImages => Set<ProductImage>();
        public DbSet<ProductSpec> ProductSpecs => Set<ProductSpec>();
        public DbSet<ProductContent> ProductContents => Set<ProductContent>();
        public DbSet<PriceTier> PriceTiers => Set<PriceTier>();
        public DbSet<PageContent> PageContents => Set<PageContent>();

        // C
        public DbSet<Order> Orders => Set<Order>();
        public DbSet<OrderItem> OrderItems => Set<OrderItem>();
        public DbSet<CancelRequest> CancelRequests => Set<CancelRequest>();
        public DbSet<PaymentRecord> Payments => Set<PaymentRecord>();

        // D
        public DbSet<Quote> Quotes => Set<Quote>();
        public DbSet<QuoteItem> QuoteItems => Set<QuoteItem>();
        public DbSet<SiteSetting> SiteSettings => Set<SiteSetting>();
        public DbSet<HeroSlide> HeroSlides => Set<HeroSlide>();
        public DbSet<HomepageProduct> HomepageProducts => Set<HomepageProduct>();
        public DbSet<ChatbotSetting> ChatbotSettings => Set<ChatbotSetting>();
        public DbSet<ChatbotFaq> ChatbotFaqs => Set<ChatbotFaq>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.ApplyConfiguration(new UserConfiguration());
            modelBuilder.ApplyConfiguration(new InviteCodeConfiguration());
            modelBuilder.ApplyConfiguration(new CategoryConfiguration());
            modelBuilder.ApplyConfiguration(new BrandConfiguration());
            modelBuilder.ApplyConfiguration(new ProductConfiguration());
            modelBuilder.ApplyConfiguration(new ProductImageConfiguration());
            modelBuilder.ApplyConfiguration(new ProductSpecConfiguration());
            modelBuilder.ApplyConfiguration(new ProductContentConfiguration());
            modelBuilder.ApplyConfiguration(new PriceTierConfiguration());
            modelBuilder.ApplyConfiguration(new PageContentConfiguration());
            modelBuilder.ApplyConfiguration(new OrderConfiguration());
            modelBuilder.ApplyConfiguration(new OrderItemConfiguration());
            modelBuilder.ApplyConfiguration(new CancelRequestConfiguration());
            modelBuilder.ApplyConfiguration(new PaymentRecordConfiguration());
            modelBuilder.ApplyConfiguration(new QuoteConfiguration());
            modelBuilder.ApplyConfiguration(new QuoteItemConfiguration());
            modelBuilder.ApplyConfiguration(new SiteSettingConfiguration());
            modelBuilder.ApplyConfiguration(new HeroSlideConfiguration());
            modelBuilder.ApplyConfiguration(new HomepageProductConfiguration());
            modelBuilder.ApplyConfiguration(new ChatbotSettingConfiguration());
            modelBuilder.ApplyConfiguration(new ChatbotFaqConfiguration());
        }
    }
}
