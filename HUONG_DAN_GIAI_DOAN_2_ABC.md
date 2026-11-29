# Giai đoạn 2 – Phần A, B, C đã áp dụng vào TDev-GROUP3

Phần D (báo giá, Settings, tỷ giá, chatbot, ExportService xlsx/pdf) **chưa làm**, để nhóm D hoàn thành sau.

## 1. Chạy lần đầu (Visual Studio)
1. Sửa chuỗi kết nối trong `appsettings.json` nếu SQL Server của bạn khác `localhost\SQLEXPRESS`.
2. Package Manager Console (Default project = TDevElectronics):
   ```
   Add-Migration Init
   Update-Database
   ```
   Thư mục `Data/Migrations` cũ đã bị xóa vì lỗi thời (chỉ có User, AdminInvite). **Chỉ A tạo Migration**; khi D thêm
   Quote/QuoteItem/SiteSetting thì D gửi entity cho A để chạy `Add-Migration AddQuotes`.
   (Nếu quên bước này, `DbSeeder` vẫn tự tạo bảng bằng EnsureCreated. Khi đó phải `Drop-Database` trước khi chạy Add-Migration.)
3. F5. Lần đầu `DbSeeder` nạp 6 danh mục và 49 sản phẩm từ `Data/Seed/catalog.json`.
4. Môi trường Development tự tạo thêm:
   - Admin: `admin@tdevelectronics.local` / `Admin@12345678`
   - Khách: `customer@tdevelectronics.local` / `Customer@12345` (kèm 4 đơn mẫu TD-1045…TD-1048, một đơn có yêu cầu hủy)
   - Ngoài Development **không** có tài khoản mặc định: tạo admin đầu tiên bằng mã mời chèn tay hoặc seed riêng.

## 2. Phần A (người 1)
- `AppDbContext`, cấu hình EF cho mọi entity A/B/C, `DbSeeder`.
- Đăng nhập cookie: khóa 15 phút sau 8 lần sai trong 15 phút; admin hết phiên sau 30 phút không thao tác, khách 24 giờ.
- Mã mời admin `XXXX-XXXX-XXXX-XXXX-XXXX` (`InviteCode`): chỉ lưu SHA-256 + 4 ký tự cuối, hiện đúng một lần
  (Copy code / Copy sign-up link), hạn 24h/48h/7d/30d, email tùy chọn, trạng thái Active/Used/Expired/Revoked, Revoke/Remove.
  Đăng ký admin: tối đa 5 lần thử/IP/15 phút, mật khẩu ≥ 12 ký tự.
- Admin: `_AdminLayout` (chuông thông báo, avatar), `_Pagination` (giữ tham số lọc), Dashboard số liệu thật
  (doanh thu loại đơn đã hủy), Users (tìm kiếm, lọc, sửa vai trò, Active/Inactive, không xóa mình / admin cuối / tài khoản đã có đơn).
- Ảnh đại diện lưu ở `User.AvatarJson` (`/Account/SaveAvatar`, `/Admin/Auth/SaveAvatar`), `avatar.js` đã nối server.

## 3. Phần B (người 2)
- Entity `Category`, `Product`, `ProductImage`, `PriceTier`, `PageContent`; `ICatalogService`/`CatalogService` (lọc, tìm kiếm, sắp xếp, sản phẩm liên quan).
  **`SampleData.cs` đã xóa**; Shop, Product, Category, Chatbot đọc từ CSDL.
- Admin Products (tab All/Active/Hidden/Low stock, tìm kiếm, phân trang, form chung Create/Edit, bảng giá theo số lượng,
  ảnh chính + tối đa 3 ảnh phụ, xác nhận xóa) và Categories (2 ảnh riêng, thứ tự luôn dồn 1..N, không xóa khi còn sản phẩm).
- `IImageService` (ImageSharp): chỉ jpg/png/webp ≤ 5 MB, tự thu nhỏ, tên file ngẫu nhiên trong `wwwroot/uploads`.
- Edit pages: `PagesController` (Load/Save/Reset/UploadImage) + `PageContentService` + `HtmlSanitizerHelper`;
  `page-edit.js` và `admin-pages.js` đã chuyển từ localStorage sang server. Chế độ sửa chỉ bật khi server xác nhận Admin.
- Cầu nối `ProductSourceViewComponent`: ghi dữ liệu CSDL vào các khóa localStorage mà `app.js` của template đọc
  (`cprods`, `pov`, `catov`, `ccats`, `cdel`) trước khi `app.js` chạy, nên giao diện template giữ nguyên.

## 4. Phần C (người 3)
- Entity `Order`, `OrderItem`, `CancelRequest`, `Address`; `CartService` (Session, giá và tồn kho đọc từ CSDL).
- `OrderService.PlaceOrderAsync`: transaction, đọc lại giá/kho từ CSDL (không tin giá từ trình duyệt), trừ kho, sinh mã `TD-xxxx`;
  `Product.RowVersion` chống hai đơn cùng trừ một lượng kho.
- Admin Orders: tab trạng thái + Cancel requests, tìm kiếm, phân trang, chi tiết, đổi trạng thái, hủy có lý do,
  duyệt/từ chối yêu cầu hủy (từ chối phải có lý do, khách nhìn thấy), cộng lại tồn kho khi hủy, nhãn "chờ hoàn tiền" với đơn đã trả trước.
- `NotificationService` cho chuông thông báo; `Account/Orders` và `Account/CancelRequest` dùng đơn thật.

## 5. Việc còn lại / cần D nối
- `IExportService`: các nút Export hiện xuất **CSV** (`ToCsv`). Khi D xong `ToExcel`/`ToPdf`, đổi trong
  `ProductsController.Export`, `CategoriesController.Export`, `OrdersController.Export`.
- Báo giá (`IQuoteService`) vẫn dùng dữ liệu mẫu trong Session; chuông và Dashboard đếm báo giá từ đó.
- `Settings/Index.cshtml` (của D) đã có khung Edit pages; chỉ cần giữ `#edit-pages`, `#ep-tabs`, `#ep-fr`.
- Giỏ hàng phía trình duyệt vẫn lưu localStorage (template); server chỉ tin key và số lượng.

## 6. Lưu ý kiểm thử
Môi trường soạn code không có SQL Server và NuGet nên **chưa chạy thật với EF Core**. Đã biên dịch toàn bộ (cả Razor) với bản
giả lập EF/ImageSharp và kiểm thử riêng bộ lọc HTML, sinh/băm mã mời. Hãy chạy `Add-Migration`, F5 và đi qua:
đăng nhập admin → Products (thêm/sửa/ảnh) → Categories → khách đặt hàng → Admin Orders (hủy/duyệt hủy) → Users/Invites → Settings → Edit pages.
