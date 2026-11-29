using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace TDevElectronics.Helpers
{
    /// <summary>
    /// Lọc nội dung Edit pages ở server: chỉ giữ chữ và các thẻ b, i, em, strong, br, u, mark (không thuộc tính).
    /// Mọi thẻ khác bị gỡ, ký tự đặc biệt được mã hóa. Ảnh chỉ nhận https:// hoặc đường dẫn trong assets / uploads.
    /// </summary>
    public static class HtmlSanitizerHelper
    {
        private static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase) { "b", "i", "em", "strong", "br", "u", "mark" };
        private static readonly Regex Tag = new(@"<\s*(/?)\s*([a-zA-Z][a-zA-Z0-9]*)\b[^>]*?(/?)\s*>", RegexOptions.Compiled);
        private static readonly Regex DangerBlock = new(@"<\s*(script|style|iframe|object|embed|svg|math)\b.*?<\s*/\s*\1\s*>", RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.Singleline);
        private static readonly Regex SafeLocalImage = new(@"^(?:/?(?:assets|uploads)/[A-Za-z0-9_./\-]+)$", RegexOptions.Compiled);

        public static string Clean(string? html, int maxLength = 4000)
        {
            if (string.IsNullOrEmpty(html)) return "";
            if (html.Length > maxLength) html = html[..maxLength];
            html = DangerBlock.Replace(html, "");
            var sb = new StringBuilder();
            var pos = 0;
            foreach (Match m in Tag.Matches(html))
            {
                sb.Append(WebUtility.HtmlEncode(WebUtility.HtmlDecode(html[pos..m.Index])));
                pos = m.Index + m.Length;
                var name = m.Groups[2].Value.ToLowerInvariant();
                if (!Allowed.Contains(name)) continue;
                if (name == "br") sb.Append("<br>");
                else sb.Append(m.Groups[1].Value == "/" ? $"</{name}>" : $"<{name}>");
            }
            sb.Append(WebUtility.HtmlEncode(WebUtility.HtmlDecode(html[pos..].Replace("<", "").Replace(">", ""))));
            return Balance(sb.ToString());
        }

        /// <summary>Đóng các thẻ còn mở và bỏ thẻ đóng thừa để HTML luôn hợp lệ.</summary>
        private static string Balance(string html)
        {
            var open = new Stack<string>();
            var sb = new StringBuilder();
            foreach (var part in Regex.Split(html, @"(<[^>]+>)"))
            {
                var m = Regex.Match(part, @"^<(/?)(b|i|em|strong|u|mark)>$");
                if (!m.Success) { sb.Append(part); continue; }
                var name = m.Groups[2].Value;
                if (m.Groups[1].Value == "")
                { open.Push(name); sb.Append(part); }
                else if (open.Count > 0 && open.Peek() == name)
                { open.Pop(); sb.Append(part); }
            }
            while (open.Count > 0) sb.Append($"</{open.Pop()}>");
            return sb.ToString();
        }

        /// <summary>Địa chỉ ảnh hợp lệ: https:// hoặc đường dẫn nội bộ assets/uploads. Trả null nếu không hợp lệ.</summary>
        public static string? CleanImageUrl(string? url)
        {
            url = url?.Trim();
            if (string.IsNullOrEmpty(url) || url.Length > 500) return null;
            if (url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) && Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps)
                return u.AbsoluteUri;
            return SafeLocalImage.IsMatch(url) && !url.Contains("..") ? url : null;
        }

        /// <summary>Liên kết hợp lệ: https://, http:// hoặc đường dẫn nội bộ bắt đầu bằng /. Chặn javascript: và data:.</summary>
        public static string? CleanLink(string? url)
        {
            url = url?.Trim();
            if (string.IsNullOrEmpty(url) || url.Length > 500) return null;
            if (url.StartsWith("/") && !url.StartsWith("//")) return url;
            return Uri.TryCreate(url, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp) ? u.AbsoluteUri : null;
        }
    }
}
