using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using TDevElectronics.Data;
using TDevElectronics.Models.Entities;
using TDevElectronics.Models.Enums;
using TDevElectronics.Models.ViewModels;

namespace TDevElectronics.Services
{
    public class ChatbotService : IChatbotService
    {
        public const int MaxFaq = 20, MaxQuick = 6;
        // Giống okHref của chatbot.js: https hoặc trang nội bộ dạng ten-trang.html
        private static readonly Regex HrefRe = new(@"^(https:\/\/[^\s""'<>]+|[\w-]+\.html(#[\w-]+)?(\?[\w=&%.-]*)?)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private static readonly Regex MdLinkRe = new(@"\[[^\]]*\]\(([^)]*)\)", RegexOptions.Compiled);

        private readonly AppDbContext _db;
        private readonly IMemoryCache _cache;
        public ChatbotService(AppDbContext db, IMemoryCache cache) { _db = db; _cache = cache; }

        private static string DefaultName(ChatbotKind k) => k == ChatbotKind.Admin ? "TDev Admin Assistant" : "TDev Assistant";

        public async Task<ChatbotSettingsViewModel> GetAsync()
        {
            var rows = await _db.ChatbotSettings.AsNoTracking().ToListAsync();
            var faqs = await _db.ChatbotFaqs.AsNoTracking().OrderBy(f => f.SortOrder).ToListAsync();
            ChatbotBotDto Build(ChatbotKind k)
            {
                var r = rows.FirstOrDefault(x => x.Kind == k);
                var dto = new ChatbotBotDto { Name = DefaultName(k) };
                if (r != null)
                {
                    dto.On = r.Enabled; dto.Name = string.IsNullOrWhiteSpace(r.Name) ? DefaultName(k) : r.Name;
                    dto.Pos = r.Position == "left" ? "left" : "right"; dto.Fx3d = r.Animated; dto.Tip = r.Tip; dto.Builtin = r.BuiltIn;
                    dto.Welcome = r.Welcome; dto.Fallback = r.Fallback;
                    if (!string.IsNullOrEmpty(r.QuickJson))
                        try { dto.Quick = JsonSerializer.Deserialize<List<string>>(r.QuickJson); } catch { dto.Quick = null; }
                }
                dto.Faq = faqs.Where(f => f.Kind == k).Select(f => new ChatbotFaqDto { K = f.Keywords, A = f.Answer }).ToList();
                return dto;
            }
            return new ChatbotSettingsViewModel { Cust = Build(ChatbotKind.Customer), Adm = Build(ChatbotKind.Admin) };
        }

        public async Task<OpResult> SaveAsync(ChatbotSettingsViewModel doc)
        {
            var (c, ec) = Clean(doc.Cust, ChatbotKind.Customer);
            if (ec != null) return new(false, "Customer chatbot: " + ec);
            var (a, ea) = Clean(doc.Adm, ChatbotKind.Admin);
            if (ea != null) return new(false, "Admin chatbot: " + ea);

            await using var tx = await _db.Database.BeginTransactionAsync();
            _db.ChatbotSettings.RemoveRange(_db.ChatbotSettings);
            _db.ChatbotFaqs.RemoveRange(_db.ChatbotFaqs);
            await _db.SaveChangesAsync();
            foreach (var (k, d) in new[] { (ChatbotKind.Customer, c!), (ChatbotKind.Admin, a!) })
            {
                _db.ChatbotSettings.Add(new ChatbotSetting
                {
                    Kind = k, Enabled = d.On, Name = d.Name, Position = d.Pos, Animated = d.Fx3d, Tip = d.Tip, BuiltIn = d.Builtin,
                    Welcome = d.Welcome, Fallback = d.Fallback, QuickJson = d.Quick is null ? null : JsonSerializer.Serialize(d.Quick)
                });
                var n = 0;
                _db.ChatbotFaqs.AddRange(d.Faq.Select(f => new ChatbotFaq { Kind = k, SortOrder = ++n, Keywords = f.K, Answer = f.A }));
            }
            await _db.SaveChangesAsync();
            await tx.CommitAsync();
            _cache.Remove(SettingService.BridgeCacheKey); _cache.Remove(SettingService.BridgeCacheKey + ":hero");
            return new(true, "Chatbot settings saved.");
        }

        public async Task<OpResult> ResetAsync(ChatbotKind? kind = null)
        {
            _db.ChatbotSettings.RemoveRange(_db.ChatbotSettings.Where(s => kind == null || s.Kind == kind));
            _db.ChatbotFaqs.RemoveRange(_db.ChatbotFaqs.Where(f => kind == null || f.Kind == kind));
            await _db.SaveChangesAsync();
            _cache.Remove(SettingService.BridgeCacheKey); _cache.Remove(SettingService.BridgeCacheKey + ":hero");
            return new(true, "Default chatbot settings restored.");
        }

        // ---------- kiểm tra giới hạn ở server (không chỉ ở JS) ----------
        private static (ChatbotBotDto?, string?) Clean(ChatbotBotDto? d, ChatbotKind kind)
        {
            d ??= new ChatbotBotDto();
            var name = Cut(d.Name, 40);
            if (name.Length == 0) name = DefaultName(kind);
            if ((d.Welcome ?? "").Length > 600) return (null, "the greeting is longer than 600 characters.");
            if ((d.Fallback ?? "").Length > 400) return (null, "the “I don’t know” reply is longer than 400 characters.");
            List<string>? quick = null;
            if (d.Quick != null)
            {
                quick = d.Quick.Select(q => Cut(q, 60)).Where(q => q.Length > 0).ToList();
                if (quick.Count > MaxQuick) return (null, $"at most {MaxQuick} quick-reply buttons.");
            }
            var faq = new List<ChatbotFaqDto>();
            foreach (var f in d.Faq ?? new())
            {
                var k = Cut(f.K, 200); var a = Cut(f.A, 800);
                if (k.Length == 0 || a.Length == 0) continue;
                foreach (Match m in MdLinkRe.Matches(a))
                    if (!HrefRe.IsMatch(m.Groups[1].Value.Trim()) || m.Groups[1].Value.Length >= 300)
                        return (null, "links in answers must be an internal page or an https address.");
                faq.Add(new ChatbotFaqDto { K = k, A = a });
            }
            if (faq.Count > MaxFaq) return (null, $"at most {MaxFaq} custom Q&A pairs.");
            return (new ChatbotBotDto
            {
                On = d.On, Name = name, Pos = d.Pos == "left" ? "left" : "right", Fx3d = d.Fx3d, Tip = d.Tip, Builtin = d.Builtin,
                Welcome = (d.Welcome ?? "").Trim(), Fallback = (d.Fallback ?? "").Trim(), Quick = quick, Faq = faq
            }, null);
        }

        private static string Cut(string? s, int n) { s = (s ?? "").Trim(); return s.Length > n ? s[..n] : s; }
    }
}
