using Microsoft.EntityFrameworkCore;

namespace TDevElectronics.Data
{
    /// <summary>
    /// Các thay đổi nhỏ, chỉ THÊM, để schema của script SQL chạy đủ tính năng của website. Mỗi câu kiểm tra trước nên chạy lại bao nhiêu lần cũng được.
    /// Không xóa hay đổi tên bảng/cột nào của script gốc.
    /// </summary>
    public static class DbPatch
    {
        private static readonly string[] Statements =
        {
            // Ảnh đại diện (JSON gồm data URL và thông số kéo, phóng, xoay)
            "IF COL_LENGTH('dbo.db_Users','AvatarJson') IS NULL ALTER TABLE dbo.db_Users ADD AvatarJson NVARCHAR(MAX) NULL",

            // Địa chỉ giao hàng mặc định của khách (thanh toán tự điền, như Shopee)
            "IF COL_LENGTH('dbo.db_Users','AddressJson') IS NULL ALTER TABLE dbo.db_Users ADD AddressJson NVARCHAR(MAX) NULL",

            // Khách vãng lai đặt hàng không cần đăng nhập: UserId của đơn được phép NULL
            // (cột nằm trong khóa ngoại và index nên phải gỡ ra, đổi, rồi tạo lại; script TDev.sql mới đã để UserId NULL sẵn)
            @"IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID('dbo.db_Orders') AND name = 'UserId' AND is_nullable = 0)
              BEGIN
                IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Orders_User' AND object_id = OBJECT_ID('dbo.db_Orders')) DROP INDEX IX_Orders_User ON dbo.db_Orders;
                IF EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Orders_User' AND parent_object_id = OBJECT_ID('dbo.db_Orders')) ALTER TABLE dbo.db_Orders DROP CONSTRAINT FK_Orders_User;
                ALTER TABLE dbo.db_Orders ALTER COLUMN UserId INT NULL;
                ALTER TABLE dbo.db_Orders ADD CONSTRAINT FK_Orders_User FOREIGN KEY (UserId) REFERENCES dbo.db_Users(UserId);
                CREATE INDEX IX_Orders_User ON dbo.db_Orders(UserId, CreatedAt DESC);
              END",

            // Nội dung trang danh mục do admin chỉnh
            "IF COL_LENGTH('dbo.db_Categories','Icon') IS NULL ALTER TABLE dbo.db_Categories ADD Icon NVARCHAR(30) NULL",
            "IF COL_LENGTH('dbo.db_Categories','Pill') IS NULL ALTER TABLE dbo.db_Categories ADD Pill NVARCHAR(60) NULL",
            "IF COL_LENGTH('dbo.db_Categories','Title') IS NULL ALTER TABLE dbo.db_Categories ADD Title NVARCHAR(150) NULL",
            "IF COL_LENGTH('dbo.db_Categories','Lead') IS NULL ALTER TABLE dbo.db_Categories ADD Lead NVARCHAR(400) NULL",
            "IF COL_LENGTH('dbo.db_Categories','Chips') IS NULL ALTER TABLE dbo.db_Categories ADD Chips NVARCHAR(300) NULL",
            "IF COL_LENGTH('dbo.db_Categories','Low') IS NULL ALTER TABLE dbo.db_Categories ADD Low DECIMAL(18,2) NULL",
            "IF COL_LENGTH('dbo.db_Categories','High') IS NULL ALTER TABLE dbo.db_Categories ADD High DECIMAL(18,2) NULL",
            "IF COL_LENGTH('dbo.db_Categories','BandNotes') IS NULL ALTER TABLE dbo.db_Categories ADD BandNotes NVARCHAR(600) NULL",
            "IF COL_LENGTH('dbo.db_Categories','HeroKey') IS NULL ALTER TABLE dbo.db_Categories ADD HeroKey NVARCHAR(60) NULL",

            // Thông tin sản phẩm mà script chưa có chỗ lưu
            "IF COL_LENGTH('dbo.db_Products','Description') IS NULL ALTER TABLE dbo.db_Products ADD Description NVARCHAR(600) NULL",
            "IF COL_LENGTH('dbo.db_Products','OverviewTitle') IS NULL ALTER TABLE dbo.db_Products ADD OverviewTitle NVARCHAR(120) NULL",
            "IF COL_LENGTH('dbo.db_Products','Icon') IS NULL ALTER TABLE dbo.db_Products ADD Icon NVARCHAR(30) NULL",
            "IF COL_LENGTH('dbo.db_Products','Colors') IS NULL ALTER TABLE dbo.db_Products ADD Colors NVARCHAR(600) NULL",
            "IF COL_LENGTH('dbo.db_Products','Options') IS NULL ALTER TABLE dbo.db_Products ADD Options NVARCHAR(600) NULL",

            // ---- Phần D: bảng báo giá, cài đặt website, banner, sản phẩm trang chủ, chatbot (chỉ tạo khi chưa có) ----
            @"IF OBJECT_ID(N'dbo.db_Quotes', N'U') IS NULL CREATE TABLE dbo.db_Quotes (
                QuoteId INT IDENTITY(1,1) PRIMARY KEY,
                QuoteCode NVARCHAR(20) NOT NULL,
                UserId INT NULL,
                Company NVARCHAR(150) NOT NULL,
                ContactName NVARCHAR(100) NOT NULL DEFAULT N'',
                Email NVARCHAR(150) NOT NULL DEFAULT N'',
                Phone NVARCHAR(30) NULL,
                TaxId NVARCHAR(40) NULL,
                ProjectName NVARCHAR(150) NOT NULL,
                TargetDeliveryDate NVARCHAR(40) NULL,
                Budget NVARCHAR(40) NULL,
                DeliveryAddress NVARCHAR(300) NULL,
                Notes NVARCHAR(1000) NULL,
                InternalNote NVARCHAR(500) NULL,
                Status NVARCHAR(20) NOT NULL DEFAULT N'underreview',
                AmountBeforeTax DECIMAL(18,0) NOT NULL DEFAULT 0,
                CreatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
                UpdatedAt DATETIME2 NULL,
                CONSTRAINT UQ_db_Quotes_Code UNIQUE (QuoteCode),
                CONSTRAINT FK_db_Quotes_User FOREIGN KEY (UserId) REFERENCES dbo.db_Users(UserId) ON DELETE SET NULL)",
            @"IF OBJECT_ID(N'dbo.db_QuoteItems', N'U') IS NULL CREATE TABLE dbo.db_QuoteItems (
                QuoteItemId INT IDENTITY(1,1) PRIMARY KEY,
                QuoteId INT NOT NULL,
                Sku NVARCHAR(40) NOT NULL,
                ProductName NVARCHAR(150) NOT NULL,
                Quantity INT NOT NULL,
                QuotedUnitPrice DECIMAL(18,0) NOT NULL DEFAULT 0,
                CONSTRAINT FK_db_QuoteItems_Quote FOREIGN KEY (QuoteId) REFERENCES dbo.db_Quotes(QuoteId) ON DELETE CASCADE)",
            @"IF OBJECT_ID(N'dbo.db_SiteSettings', N'U') IS NULL CREATE TABLE dbo.db_SiteSettings (
                SettingKey VARCHAR(60) NOT NULL PRIMARY KEY,
                SettingValue NVARCHAR(1000) NOT NULL DEFAULT N'',
                Description NVARCHAR(200) NULL,
                UpdatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME())",
            @"IF OBJECT_ID(N'dbo.db_HeroSlides', N'U') IS NULL CREATE TABLE dbo.db_HeroSlides (
                SlideId INT IDENTITY(1,1) PRIMARY KEY,
                SortOrder INT NOT NULL,
                Pill NVARCHAR(80) NOT NULL DEFAULT N'',
                Title NVARCHAR(120) NOT NULL DEFAULT N'',
                [Text] NVARCHAR(300) NOT NULL DEFAULT N'',
                Button1Text NVARCHAR(40) NOT NULL DEFAULT N'',
                Button1Link NVARCHAR(300) NOT NULL DEFAULT N'',
                Button2Text NVARCHAR(40) NOT NULL DEFAULT N'',
                Button2Link NVARCHAR(300) NOT NULL DEFAULT N'',
                Note NVARCHAR(120) NOT NULL DEFAULT N'',
                Background NVARCHAR(MAX) NOT NULL DEFAULT N'',
                Image1 NVARCHAR(MAX) NOT NULL DEFAULT N'',
                Image2 NVARCHAR(MAX) NOT NULL DEFAULT N'',
                CaptionTitle NVARCHAR(60) NOT NULL DEFAULT N'',
                CaptionSub NVARCHAR(80) NOT NULL DEFAULT N'',
                Theme INT NOT NULL DEFAULT 1)",
            @"IF OBJECT_ID(N'dbo.db_HomepageProducts', N'U') IS NULL CREATE TABLE dbo.db_HomepageProducts (
                Id INT IDENTITY(1,1) PRIMARY KEY,
                SortOrder INT NOT NULL,
                ProductKey NVARCHAR(80) NOT NULL,
                CONSTRAINT UQ_db_HomepageProducts_Key UNIQUE (ProductKey))",
            @"IF OBJECT_ID(N'dbo.db_ChatbotSettings', N'U') IS NULL CREATE TABLE dbo.db_ChatbotSettings (
                Id INT IDENTITY(1,1) PRIMARY KEY,
                Kind NVARCHAR(10) NOT NULL,
                Enabled BIT NOT NULL DEFAULT 1,
                Name NVARCHAR(40) NOT NULL DEFAULT N'',
                Position NVARCHAR(5) NOT NULL DEFAULT N'right',
                Animated BIT NOT NULL DEFAULT 1,
                Tip BIT NOT NULL DEFAULT 1,
                BuiltIn BIT NOT NULL DEFAULT 1,
                Welcome NVARCHAR(600) NOT NULL DEFAULT N'',
                Fallback NVARCHAR(400) NOT NULL DEFAULT N'',
                QuickJson NVARCHAR(MAX) NULL,
                UpdatedAt DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
                CONSTRAINT UQ_db_ChatbotSettings_Kind UNIQUE (Kind))",
            @"IF OBJECT_ID(N'dbo.db_ChatbotFaqs', N'U') IS NULL CREATE TABLE dbo.db_ChatbotFaqs (
                Id INT IDENTITY(1,1) PRIMARY KEY,
                Kind NVARCHAR(10) NOT NULL,
                SortOrder INT NOT NULL,
                Keywords NVARCHAR(200) NOT NULL,
                Answer NVARCHAR(800) NOT NULL)",
        };

        public static async Task ApplyAsync(AppDbContext db, ILogger logger)
        {
            foreach (var sql in Statements)
            {
                try { await db.Database.ExecuteSqlRawAsync(sql); }
                catch (Exception ex) { logger.LogError(ex, "DbPatch lỗi ở câu: {Sql}", sql); }
            }
        }
    }
}
