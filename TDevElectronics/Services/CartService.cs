using TDevElectronics.Models.ViewModels;

namespace TDevElectronics.Services
{
    public class CartService : ICartService
    {
        private readonly IHttpContextAccessor _http;
        private readonly ICatalogService _catalog;

        public CartService(IHttpContextAccessor http, ICatalogService catalog)
        {
            _http = http;
            _catalog = catalog;
        }

        private ISession Session => _http.HttpContext!.Session;

        /// <summary>Đọc giỏ, loại sản phẩm không còn bán, giới hạn theo tồn kho rồi ghi lại Session.</summary>
        private async Task<(CartViewModel Cart, Dictionary<string, int> Items)> LoadAsync(Dictionary<string, int>? source = null)
        {
            var raw = source ?? CartViewModel.Load(Session);
            var found = await _catalog.FindManyAsync(raw.Keys);
            var clean = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var lines = new List<(ProductItem, int)>();
            foreach (var (k, q) in raw)
            {
                if (!found.TryGetValue(k, out var p) || !p.InStock) continue;
                var qty = Math.Clamp(q, 1, Math.Min(CartViewModel.MaxQuantity, p.Stock));
                clean[p.Key] = clean.GetValueOrDefault(p.Key) + qty;
            }
            foreach (var (k, q) in clean) lines.Add((found[k], Math.Min(q, found[k].Stock)));
            CartViewModel.Save(Session, clean);
            return (CartViewModel.From(lines), clean);
        }

        public async Task<CartViewModel> GetAsync() => (await LoadAsync()).Cart;
        public async Task<Dictionary<string, int>> GetItemsAsync() => (await LoadAsync()).Items;

        public async Task<CartViewModel> AddAsync(string key, int qty = 1)
        {
            var items = CartViewModel.Load(Session);
            var p = (await _catalog.FindManyAsync(new[] { key })).GetValueOrDefault(key);
            if (p is not null) items[p.Key] = items.GetValueOrDefault(p.Key) + Math.Max(1, qty);
            return (await LoadAsync(items)).Cart;
        }

        public async Task<CartViewModel> SetQuantityAsync(string key, int qty)
        {
            var items = CartViewModel.Load(Session);
            var p = (await _catalog.FindManyAsync(new[] { key })).GetValueOrDefault(key);
            if (p is not null) { if (qty <= 0) items.Remove(p.Key); else items[p.Key] = qty; }
            return (await LoadAsync(items)).Cart;
        }

        public Task<CartViewModel> RemoveAsync(string key) => SetQuantityAsync(key, 0);

        public async Task<CartViewModel> SyncAsync(IDictionary<string, int> items) =>
            (await LoadAsync(items.ToDictionary(kv => kv.Key, kv => kv.Value))).Cart;

        public void Clear() => CartViewModel.Save(Session, new Dictionary<string, int>());
    }
}
