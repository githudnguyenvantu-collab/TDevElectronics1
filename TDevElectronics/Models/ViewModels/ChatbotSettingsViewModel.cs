using System.Text.Json.Serialization;

namespace TDevElectronics.Models.ViewModels
{
    public sealed class ChatbotFaqDto
    {
        [JsonPropertyName("k")] public string K { get; set; } = "";
        [JsonPropertyName("a")] public string A { get; set; } = "";
    }

    /// <summary>Cài đặt một chatbot; khóa JSON giống chatbot.js (on, name, pos, fx3d, tip, builtin, welcome, fallback, quick, faq).</summary>
    public sealed class ChatbotBotDto
    {
        [JsonPropertyName("on")] public bool On { get; set; } = true;
        [JsonPropertyName("name")] public string Name { get; set; } = "";
        [JsonPropertyName("pos")] public string Pos { get; set; } = "right";
        [JsonPropertyName("fx3d")] public bool Fx3d { get; set; } = true;
        [JsonPropertyName("tip")] public bool Tip { get; set; } = true;
        [JsonPropertyName("builtin")] public bool Builtin { get; set; } = true;
        [JsonPropertyName("welcome")] public string Welcome { get; set; } = "";
        [JsonPropertyName("fallback")] public string Fallback { get; set; } = "";
        [JsonPropertyName("quick")] public List<string>? Quick { get; set; }
        [JsonPropertyName("faq")] public List<ChatbotFaqDto> Faq { get; set; } = new();
    }

    /// <summary>Cả hai chatbot: cust (khách) và adm (admin).</summary>
    public sealed class ChatbotSettingsViewModel
    {
        [JsonPropertyName("cust")] public ChatbotBotDto Cust { get; set; } = new();
        [JsonPropertyName("adm")] public ChatbotBotDto Adm { get; set; } = new();
    }
}
