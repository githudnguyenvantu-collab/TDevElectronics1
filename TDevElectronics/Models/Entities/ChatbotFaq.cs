using System.ComponentModel.DataAnnotations;
using TDevElectronics.Models.Enums;

namespace TDevElectronics.Models.Entities
{
    /// <summary>Một cặp hỏi đáp tùy chỉnh (dbo.db_ChatbotFaqs). Tối đa 20 cặp mỗi chatbot.</summary>
    public class ChatbotFaq
    {
        public int Id { get; set; }
        public ChatbotKind Kind { get; set; }
        public int SortOrder { get; set; }
        /// <summary>Từ khóa cách nhau bằng dấu phẩy.</summary>
        [Required, MaxLength(200)] public string Keywords { get; set; } = string.Empty;
        /// <summary>Câu trả lời; chèn được [chữ](trang) hoặc [chữ](https://...).</summary>
        [Required, MaxLength(800)] public string Answer { get; set; } = string.Empty;
    }
}
