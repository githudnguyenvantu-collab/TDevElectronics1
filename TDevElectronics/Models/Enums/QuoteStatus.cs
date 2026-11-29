namespace TDevElectronics.Models.Enums
{
    /// <summary>Trạng thái báo giá. Admin dùng Pending, Under review, Quoted, Accepted, Archived; khách còn thấy Expired.</summary>
    public enum QuoteStatus { Pending, UnderReview, Quoted, Accepted, Expired, Archived }

    public static class QuoteStatusInfo
    {
        public static string DisplayName(this QuoteStatus s) => s switch
        {
            QuoteStatus.UnderReview => "Under review",
            _ => s.ToString()
        };

        /// <summary>Chuyển chữ hiển thị của template ("Under review") về enum.</summary>
        public static bool TryParseDisplay(string? text, out QuoteStatus status)
        {
            var t = (text ?? "").Replace(" ", "");
            return Enum.TryParse(t, true, out status) && Enum.IsDefined(status);
        }

        /// <summary>Lớp màu nhãn .tg của template: a (vàng), b (xanh dương), n (xám), rỗng (xanh lá).</summary>
        public static string TagClass(this QuoteStatus s) => s switch
        {
            QuoteStatus.Pending or QuoteStatus.UnderReview => "a",
            QuoteStatus.Quoted => "b",
            QuoteStatus.Archived or QuoteStatus.Expired => "n",
            _ => ""
        };

        /// <summary>Danh sách trạng thái admin chọn được (như QSTAT của template).</summary>
        public static readonly QuoteStatus[] AdminChoices =
            { QuoteStatus.Pending, QuoteStatus.UnderReview, QuoteStatus.Quoted, QuoteStatus.Accepted, QuoteStatus.Archived };
    }
}
