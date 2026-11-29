namespace TDevElectronics.Models.ViewModels
{
    public sealed record TierRow(string Range, string Price, string Savings, bool Highlight);

    public class ProductDetailViewModel
    {
        public required ProductItem Product { get; init; }
        public required CategoryItem Category { get; init; }
        public IReadOnlyList<ProductItem> Related { get; init; } = Array.Empty<ProductItem>();
        public IReadOnlyList<TierRow> TierRows { get; init; } = Array.Empty<TierRow>();
                public string Eta { get; init; } = "";
        public string Stars { get; init; } = "★★★★★";

        /// <summary>Danh sách mốc giá dạng JSON cho shop.js: [[minQty, unit], ...] (tăng dần).</summary>
        public string TiersJson =>
            "[" + string.Join(",", Product.Tiers.OrderBy(t => t.MinQty)
                .Select(t => FormattableString.Invariant($"[{t.MinQty},{t.Unit}]"))) + "]";
    }
}
