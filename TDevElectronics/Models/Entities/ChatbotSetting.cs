using System.ComponentModel.DataAnnotations;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Models.Entities
{
    /// <summary>Cài đặt một chatbot (dbo.db_ChatbotSettings), mỗi Kind một dòng.</summary>
    public class ChatbotSetting
    {
        public int Id { get; set; }
        public ChatbotKind Kind { get; set; }
        public bool Enabled { get; set; } = true;
        [MaxLength(40)] public string Name { get; set; } = string.Empty;
        /// <summary>"right" hoặc "left".</summary>
        [MaxLength(5)] public string Position { get; set; } = "right";
        /// <summary>Hiệu ứng chuyển động (fx3d trong chatbot.js).</summary>
        public bool Animated { get; set; } = true;
        /// <summary>Bong bóng chào.</summary>
        public bool Tip { get; set; } = true;
        /// <summary>Bật đáp án có sẵn của chatbot.</summary>
        public bool BuiltIn { get; set; } = true;
        [MaxLength(600)] public string Welcome { get; set; } = string.Empty;
        [MaxLength(400)] public string Fallback { get; set; } = string.Empty;
        /// <summary>Các nút trả lời nhanh (JSON mảng chuỗi, tối đa 6). Null = dùng nút mặc định.</summary>
        public string? QuickJson { get; set; }
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}
