namespace TDevElectronics.Services
{
    /// <summary>
    /// Xuất báo cáo cho 5 trang admin (Products, Categories, Orders, Quotes, Users). Controller chỉ cần:
    /// <code>var bytes = _export.ToExcel("Orders", headers, rows); return File(bytes, ExportContentTypes.Xlsx, "orders.xlsx");</code>
    /// hoặc <c>ToPdf("Orders", headers, rows)</c> với <see cref="ExportContentTypes.Pdf"/>. Mỗi dòng là một dãy ô cùng thứ tự với headers.
    /// </summary>
    public interface IExportService
    {
        byte[] ToCsv(IEnumerable<string> headers, IEnumerable<IEnumerable<object?>> rows);
        /// <summary>Excel: dòng tiêu đề cố định, có bộ lọc, cột số/tiền/ngày đúng định dạng, ô chữ không bị hiểu thành công thức.</summary>
        byte[] ToExcel(string sheetName, IEnumerable<string> headers, IEnumerable<IEnumerable<object?>> rows);
        /// <summary>PDF: A4 ngang, lặp dòng tiêu đề ở mỗi trang, số trang ở chân trang, nhúng font Roboto (có tiếng Việt).</summary>
        byte[] ToPdf(string title, IEnumerable<string> headers, IEnumerable<IEnumerable<object?>> rows);
    }

    public static class ExportContentTypes
    {
        public const string Xlsx = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
        public const string Pdf = "application/pdf";
        public const string Csv = "text/csv";
    }
}
