using System.Text.RegularExpressions;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace TDevElectronics.Services
{
    public class ImageService : IImageService
    {
        private static readonly Regex UploadName = new(@"^/uploads/[a-f0-9]{32}\.(jpg|png|webp)$", RegexOptions.Compiled);
        private static readonly string[] Allowed = { ".jpg", ".jpeg", ".png", ".webp" };
        private readonly IWebHostEnvironment _env;

        public ImageService(IWebHostEnvironment env) => _env = env;

        private string UploadDir => Path.Combine(_env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot"), "uploads");

        public async Task<string> SaveAsync(IFormFile file, ImageKind kind)
        {
            if (file is null || file.Length == 0) throw new ArgumentException("Chưa chọn ảnh.");
            if (file.Length > IImageService.MaxBytes) throw new ArgumentException("Ảnh quá lớn (tối đa 5 MB).");
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!Allowed.Contains(ext)) throw new ArgumentException("Chỉ nhận ảnh JPG, PNG hoặc WebP.");

            var max = kind switch { ImageKind.Main => 900, ImageKind.Gallery => 640, ImageKind.Banner => 1600, _ => 256 };
            Directory.CreateDirectory(UploadDir);
            var outExt = ext == ".jpeg" ? ".jpg" : ext;
            var name = Guid.NewGuid().ToString("N") + outExt;
            var path = Path.Combine(UploadDir, name);

            try
            {
                await using var input = file.OpenReadStream();
                using var image = await Image.LoadAsync(input);   // đọc theo nội dung thật, không tin phần mở rộng
                image.Mutate(x => x.AutoOrient().Resize(new ResizeOptions { Size = new Size(max, max), Mode = ResizeMode.Max }));
                IImageEncoder enc = outExt switch
                {
                    ".png" => new PngEncoder(),
                    ".webp" => new WebpEncoder { Quality = 82 },
                    _ => new JpegEncoder { Quality = 82 }
                };
                await image.SaveAsync(path, enc);
            }
            catch (Exception ex) when (ex is not ArgumentException)
            {
                if (File.Exists(path)) File.Delete(path);
                throw new ArgumentException("File không phải ảnh hợp lệ.");
            }
            return "/uploads/" + name;
        }

        public void Delete(string? url)
        {
            if (string.IsNullOrEmpty(url) || !UploadName.IsMatch(url)) return;
            var path = Path.Combine(UploadDir, Path.GetFileName(url));
            try { if (File.Exists(path)) File.Delete(path); } catch (IOException) { /* file đang bị khóa: bỏ qua */ }
        }
    }
}
