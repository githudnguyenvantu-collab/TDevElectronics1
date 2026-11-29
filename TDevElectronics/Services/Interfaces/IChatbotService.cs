using TDevElectronics.Models.Enums;
using TDevElectronics.Models.ViewModels;

namespace TDevElectronics.Services
{
    /// <summary>Cài đặt và hỏi-đáp tùy chỉnh của hai chatbot (khách, admin).</summary>
    public interface IChatbotService
    {
        Task<ChatbotSettingsViewModel> GetAsync();
        /// <summary>Lưu cả hai chatbot. Kiểm tra ở server: tên ≤ 40, tối đa 6 nút nhanh, tối đa 20 hỏi-đáp, link trong câu trả lời chỉ nhận trang nội bộ hoặc https.</summary>
        Task<OpResult> SaveAsync(ChatbotSettingsViewModel doc);
        /// <summary>Khôi phục mặc định (xóa cài đặt và hỏi-đáp). Bỏ kind để khôi phục cả hai.</summary>
        Task<OpResult> ResetAsync(ChatbotKind? kind = null);
    }
}
