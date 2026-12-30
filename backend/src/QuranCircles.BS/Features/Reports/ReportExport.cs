using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using QuranCircles.BS.Features.Reports.Models;

namespace QuranCircles.BS.Features.Reports;

public static class ReportExport
{
    private const string Green = "#174C3C";
    private const string Light = "#EDF5F1";
    private static string Period(ReportPage page) => $"{page.From:yyyy-MM-dd} — {page.To:yyyy-MM-dd}";

    public static byte[] Excel(ReportPage report, CancellationToken ct)
    {
        using var book = new XLWorkbook();
        var sheet = book.AddWorksheet("التقرير");
        sheet.RightToLeft = true;
        sheet.Style.Font.FontName = "Arial";
        sheet.Style.Font.FontSize = 12;
        int width = report.Columns.Length;
        void Banner(int row, string text)
        {
            var block = sheet.Range(row, 1, row, width).Merge();
            block.FirstCell().Value = text;
            block.Style.Fill.BackgroundColor = XLColor.FromHtml(Light);
            block.Style.Font.Bold = true;
            block.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            sheet.Row(row).Height = 24;
        }
        Banner(1, report.Mosque + " · " + report.Title);
        Banner(2, Period(report));
        int header = 3;
        if (report.FilterSummary != null) Banner(header++, report.FilterSummary);
        if (report.Metrics.Length > 0)
            Banner(header++, string.Join("    |    ", report.Metrics.Select(m => $"{m.Label}  {m.Value ?? "—"}")));
        if (report.Note != null) Banner(header++, report.Note);
        for (int i = 0; i < width; i++)
        {
            sheet.Cell(header, i + 1).Value = report.Columns[i];
            sheet.Column(i + 1).Width = i == 0 || i == width - 1 ? 38 : 26;
        }
        var titles = sheet.Range(header, 1, header, width);
        titles.Style.Font.FontColor = XLColor.White;
        titles.Style.Font.Bold = true;
        titles.Style.Fill.BackgroundColor = XLColor.FromHtml(Green);
        sheet.Row(header).Height = 25;
        sheet.SheetView.FreezeRows(header);
        var index = header;
        foreach (var line in report.Items)
        {
            ct.ThrowIfCancellationRequested();
            index++;
            for (int i = 0; i < line.Cells.Length; i++)
            {
                var cell = sheet.Cell(index, i + 1);
                // User-supplied names and titles are always text, never formulas.
                switch (line.Cells[i])
                {
                    case decimal percent:
                        cell.Value = (double)percent / 100;
                        cell.Style.NumberFormat.Format = "0.0%";
                        break;
                    case int count: cell.Value = count; break;
                    case long total: cell.Value = total; break;
                    default: cell.Value = line.Cells[i]?.ToString() ?? "—"; break;
                }
            }
            if ((index - header) % 2 == 0)
                sheet.Range(index, 1, index, width).Style.Fill.BackgroundColor = XLColor.FromHtml(Light);
        }
        sheet.Range(header, 1, index, width).SetAutoFilter();
        using var output = new MemoryStream();
        book.SaveAs(output);
        return output.ToArray();
    }

    public static byte[] Pdf(ReportPage report, CancellationToken ct)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        return Document.Create(document => document.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(30);
            page.ContentFromRightToLeft();
            page.DefaultTextStyle(t => t.FontFamily(OperatingSystem.IsWindows() ? "Arial" : "DejaVu Sans").FontSize(11));
            page.Header().PaddingBottom(12).Column(column =>
            {
                column.Item().Text(report.Mosque + "  /  " + report.Title).FontSize(18).Bold().FontColor(Green);
                column.Item().ContentFromLeftToRight().AlignRight().Text(Period(report)).FontSize(10);
                if (report.FilterSummary != null) column.Item().Text(report.FilterSummary);
                if (report.Metrics.Length > 0)
                    column.Item().PaddingTop(6).Text(string.Join("    |    ",
                        report.Metrics.Select(m => $"{m.Label}  {m.Value ?? "—"}"))).Bold();
            });
            page.Content().Column(column =>
            {
                column.Item().Table(table =>
                {
                    table.ColumnsDefinition(c =>
                    {
                        for (var i = 0; i < report.Columns.Length; i++)
                            c.RelativeColumn(i == 0 || report.Columns[i] is "التفاصيل" or "مواعيد فيها تسجيل" ? 1.6f : 1);
                    });
                    table.Header(h =>
                    {
                        foreach (var label in report.Columns)
                            h.Cell().Background(Green).Padding(7).Text(label).Bold().FontColor("#FFFFFF");
                    });
                    int index = 0;
                    foreach (var row in report.Items)
                    {
                        ct.ThrowIfCancellationRequested();
                        var color = index++ % 2 == 0 ? "#FFFFFF" : Light;
                        foreach (var value in row.Cells)
                            table.Cell().Background(color).Padding(7).Text(value is decimal rate ? $"{rate:0.#}%" : value?.ToString() ?? "—");
                    }
                });
                if (report.Items.Length == 0) column.Item().Padding(12).Text("لا توجد سجلات لهذه الفترة.");
                if (report.Note != null) column.Item().PaddingTop(10).Text(report.Note).FontSize(10);
            });
            page.Footer().AlignCenter().Text(t => { t.CurrentPageNumber(); t.Span(" / "); t.TotalPages(); });
        })).GeneratePdf();
    }
}
