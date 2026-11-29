# Phần việc D, giai đoạn 2 (TDevElectronics)

Nối CSDL cho báo giá, cài đặt website, banner, sản phẩm trang chủ, chatbot, tỷ giá và xuất Excel/PDF.
**Giao diện giữ nguyên như template**: bảng, bộ lọc, cửa sổ xem/sửa báo giá, trang Settings, banner, chatbot vẫn do app.js, hero.js, home-products.js, chatbot.js dựng.
Chỉ đổi nguồn dữ liệu: CSDL.

## Cách hoạt động (giống cách B đã làm với Products)
1. `SiteBridge` (trong cả hai layout) và `QuoteBridge` (trang Admin Quotes) ghi dữ liệu CSDL vào các khóa localStorage trước khi app.js chạy.
2. `admin-quotes-settings.js` bắt mọi thay đổi của admin và gửi `POST /Admin/Settings/Sync`, `/Admin/Quotes/Sync`.
3. Server kiểm tra lại giới hạn rồi lưu. Sai thì báo lỗi và tải lại để lấy dữ liệu đúng từ CSDL.
4. Khách gửi RFQ: `quotes.js` gửi `POST /Quotes/Submit`. Server tính lại giá theo bảng giá thật, cấp mã Q-xxxx. Khách chỉ xem báo giá của mình.

## Bảng mới (DbPatch tự tạo nếu script SQL chưa có)
db_Quotes, db_QuoteItems, db_SiteSettings, db_HeroSlides, db_HomepageProducts, db_ChatbotSettings, db_ChatbotFaqs.
Nếu script SQL của nhóm đã có các bảng này với cột khác, sửa `Data/Configurations/*` cho khớp.

## File
- Entities: Quote, QuoteItem, SiteSetting, HeroSlide, HomepageProduct, ChatbotSetting, ChatbotFaq. Enums: QuoteStatus (thêm Pending), ChatbotKind.
- Services: IQuoteService/QuoteService, ISettingService/SettingService, IChatbotService/ChatbotService, ICurrencyService/CurrencyService (tỷ giá lưu CSDL), IExportService/ExportService (ToCsv, ToExcel bằng ClosedXML, ToPdf bằng QuestPDF, font Roboto trong `Fonts/`).
- ViewModels: SettingsViewModel, ChatbotSettingsViewModel.
- Controllers: Admin QuotesController (Index, Detail, UpdateStatus, Sync, Export), Admin SettingsController (Index, Sync), QuotesController (Rfq, Submit, Index, Detail), ChatbotController.Config đọc CSDL.
- Views: Admin/Quotes (Index, Detail), Admin/Settings/Index, Quotes (Index, Detail, Rfq), Shared/Components/SiteBridge, QuoteBridge.
- wwwroot: js/admin-quotes-settings.js, js/quotes.js (thêm so với cây).
- Đã xóa: Data/SampleAdminData.cs, Helpers/SessionState.cs (không còn dùng).

## Giới hạn kiểm tra ở server
Banner 1 đến 10 slide, link chỉ nội bộ hoặc http(s), ảnh jpg/png/webp dưới 2,5 MB. Sản phẩm trang chủ 4 đến 24, phải đang bán.
Chatbot: tên tối đa 40, 6 nút nhanh, 20 hỏi-đáp, link trong câu trả lời chỉ trang nội bộ hoặc https. Tỷ giá 1.000 đến 1.000.000.

## Cần làm khi chạy
`dotnet restore` (thêm ClosedXML, QuestPDF). Chạy F5: DbPatch tạo bảng, môi trường Development nạp 4 báo giá mẫu.
