using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace TDevElectronics.Services
{
    public class ExportService : IExportService
    {
        private static readonly object FontLock = new();
        private static bool _fontsReady;
        private const string PdfFont = "Roboto";

        private readonly IHostEnvironment _env;
        public ExportService(IHostEnvironment env) => _env = env;

        // ---------------- CSV ----------------
        public byte[] ToCsv(IEnumerable<string> headers, IEnumerable<IEnumerable<object?>> rows)
        {
            var sb = new StringBuilder();
            sb.Append(string.Join(",", headers.Select(CsvCell))).Append("\r\n");
            foreach (var r in rows) sb.Append(string.Join(",", r.Select(CsvCell))).Append("\r\n");
            return Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        }

        private static string CsvCell(object? v)
        {
            var s = Text(v);
            // Chống CSV injection: ô bắt đầu bằng = + - @ bị Excel hiểu là công thức
            if (s.Length > 0 && "=+-@".Contains(s[0])) s = "'" + s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }

        // ---------------- Excel ----------------
        public byte[] ToExcel(string sheetName, IEnumerable<string> headers, IEnumerable<IEnumerable<object?>> rows)
        {
            var head = headers.ToList();
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add(SafeSheetName(sheetName));

            for (var c = 0; c < head.Count; c++)
            {
                var cell = ws.Cell(1, c + 1);
                cell.Value = head[c];
                cell.Style.Font.Bold = true;
                cell.Style.Font.FontColor = XLColor.White;
                cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#3B5BFF");
                cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            }

            var r = 2;
            foreach (var row in rows)
            {
                var c = 1;
                foreach (var v in row.Take(head.Count))
                {
                    var cell = ws.Cell(r, c++);
                    switch (v)
                    {
                        case null: break;
                        case DateTime d: cell.Value = d; cell.Style.DateFormat.Format = "yyyy-mm-dd"; break;
                        case bool b: cell.Value = b ? "Yes" : "No"; break;
                        case int or long or short or byte: cell.Value = Convert.ToDouble(v, CultureInfo.InvariantCulture); cell.Style.NumberFormat.Format = "0"; break;
                        case decimal or double or float: cell.Value = Convert.ToDouble(v, CultureInfo.InvariantCulture); cell.Style.NumberFormat.Format = "#,##0.00"; break;
                        default: cell.Value = Text(v); cell.Style.NumberFormat.Format = "@"; break;   // luôn là chữ, không thành công thức
                    }
                }
                r++;
            }

            ws.SheetView.FreezeRows(1);                                  // dòng tiêu đề cố định
            if (head.Count > 0) ws.Range(1, 1, Math.Max(1, r - 1), head.Count).SetAutoFilter();   // bộ lọc
            ws.Columns().AdjustToContents(1, Math.Min(r, 200), 8, 60);

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return ms.ToArray();
        }

        private static string SafeSheetName(string s)
        {
            var clean = new string((s ?? "Sheet").Where(ch => !"[]:*?/\\".Contains(ch)).ToArray()).Trim();
            return clean.Length == 0 ? "Sheet" : clean[..Math.Min(31, clean.Length)];
        }

        // ---------------- PDF ----------------
        public byte[] ToPdf(string title, IEnumerable<string> headers, IEnumerable<IEnumerable<object?>> rows)
        {
            EnsureFonts();
            var head = headers.ToList();
            var data = rows.Select(r => r.Take(head.Count).ToList()).ToList();
            var stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

            return Document.Create(doc => doc.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(24);
                page.DefaultTextStyle(x => x.FontFamily(PdfFont).FontSize(9));

                page.Header().PaddingBottom(8).Row(row =>
                {
                    row.RelativeItem().Text(title).FontSize(16).Bold().FontColor("#3B5BFF");
                    row.ConstantItem(170).AlignRight().Text($"TDev Electronics · {stamp}").FontSize(8).FontColor(Colors.Grey.Darken1);
                });

                page.Content().Table(t =>
                {
                    t.ColumnsDefinition(c => { foreach (var _ in head) c.RelativeColumn(); });
                    // t.Header: QuestPDF lặp dòng này ở đầu mỗi trang
                    t.Header(h =>
                    {
                        foreach (var name in head)
                            h.Cell().Background("#3B5BFF").Padding(4).Text(name).Bold().FontColor(Colors.White);
                    });
                    var i = 0;
                    foreach (var row in data)
                    {
                        string bg = i++ % 2 == 0 ? "#FFFFFF" : "#F3F5FB";
                        for (var c = 0; c < head.Count; c++)
                        {
                            var v = c < row.Count ? row[c] : null;
                            var cell = t.Cell().Background(bg).BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).Padding(4);
                            var txt = Text(v, pdf: true);
                            if (v is decimal or double or float or int or long) cell.AlignRight().Text(txt);
                            else cell.Text(txt);
                        }
                    }
                });

                page.Footer().AlignCenter().Text(x =>
                {
                    x.DefaultTextStyle(s => s.FontSize(8).FontColor(Colors.Grey.Darken1));
                    x.Span("Page "); x.CurrentPageNumber(); x.Span(" / "); x.TotalPages();
                });
            })).GeneratePdf();
        }

        private void EnsureFonts()
        {
            if (_fontsReady) return;
            lock (FontLock)
            {
                if (_fontsReady) return;
                QuestPDF.Settings.License = LicenseType.Community;
                foreach (var file in new[] { "Roboto-Regular.ttf", "Roboto-Bold.ttf" })
                {
                    var path = Path.Combine(AppContext.BaseDirectory, "Fonts", file);
                    if (!File.Exists(path)) path = Path.Combine(_env.ContentRootPath, "Fonts", file);
                    using var fs = File.OpenRead(path);
                    FontManager.RegisterFont(fs);
                }
                _fontsReady = true;
            }
        }

        private static string Text(object? v, bool pdf = false) => v switch
        {
            null => "",
            DateTime d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            bool b => b ? "Yes" : "No",
            decimal m => m.ToString(pdf ? "N2" : null, CultureInfo.InvariantCulture),
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => v.ToString() ?? ""
        };
    }
}
