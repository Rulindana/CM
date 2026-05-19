using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace SalesDashboard.Avalonia;

internal static class WeeklyPdfExporter
{
    private const float PageWidth = 842;  // A4 landscape points
    private const float PageHeight = 595; // A4 landscape points
    private const float HeaderHeight = 86;

    public static string GetDefaultWeeklyOutputPath(string companyName, string departmentName, DateOnly start, DateOnly end)
    {
        var exportRoot = GetDefaultExportRoot(companyName, departmentName, "Weeks");

        var fileName = $"Week-{start:yyyy-MM-dd}_to_{end:yyyy-MM-dd}.pdf";
        return Path.Combine(exportRoot, fileName);
    }

    public static string GetDefaultMonthlyOutputPath(string companyName, string departmentName, int year, int month)
    {
        var exportRoot = GetDefaultExportRoot(companyName, departmentName, "Months");
        var fileName = $"Month-{year:0000}-{month:00}.pdf";
        return Path.Combine(exportRoot, fileName);
    }

    public static string GetDefaultListOutputPath(string companyName, string departmentName, string listName, string extension)
    {
        var exportRoot = GetDefaultExportRoot(companyName, departmentName, "Lists");
        var safe = string.IsNullOrWhiteSpace(listName) ? "List" : listName.Trim();
        var ext = string.IsNullOrWhiteSpace(extension) ? ".txt" : (extension.StartsWith('.') ? extension : "." + extension);
        var fileName = $"{safe}{ext}";
        return Path.Combine(exportRoot, fileName);
    }

    private static string GetDefaultExportRoot(string companyName, string departmentName, string periodFolder)
    {
        var baseDir = ResolveDocumentsDirectory();

        var companyFolder = SanitizeFolderName(string.IsNullOrWhiteSpace(companyName) ? "LedgrFlow" : companyName.Trim());
        var deptFolder = SanitizeFolderName(string.IsNullOrWhiteSpace(departmentName) ? "Department" : departmentName.Trim());
        var period = SanitizeFolderName(string.IsNullOrWhiteSpace(periodFolder) ? "Exports" : periodFolder.Trim());

        var exportRoot = Path.Combine(baseDir, companyFolder, deptFolder, period);
        Directory.CreateDirectory(exportRoot);
        return exportRoot;
    }

    private static string ResolveDocumentsDirectory()
    {
        var documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        // On some Linux setups, MyDocuments resolves to $HOME instead of $HOME/Documents.
        // Prefer an actual "Documents" folder when it exists.
        if (!string.IsNullOrWhiteSpace(documents) && Directory.Exists(documents))
        {
            if (!string.IsNullOrWhiteSpace(home))
            {
                var fallback = Path.Combine(home, "Documents");
                if (Path.GetFullPath(documents).TrimEnd(Path.DirectorySeparatorChar) ==
                        Path.GetFullPath(home).TrimEnd(Path.DirectorySeparatorChar) &&
                    Directory.Exists(fallback))
                {
                    return fallback;
                }
            }

            return documents;
        }

        if (!string.IsNullOrWhiteSpace(home))
        {
            // Common Linux default.
            var fallback = Path.Combine(home, "Documents");
            if (Directory.Exists(fallback))
            {
                return fallback;
            }

            // XDG user dirs (if configured).
            try
            {
                var xdgDirs = Path.Combine(home, ".config", "user-dirs.dirs");
                if (File.Exists(xdgDirs))
                {
                    foreach (var line in File.ReadAllLines(xdgDirs))
                    {
                        var trimmed = line.Trim();
                        if (!trimmed.StartsWith("XDG_DOCUMENTS_DIR=", StringComparison.Ordinal)) continue;
                        var value = trimmed.Split('=', 2).ElementAtOrDefault(1)?.Trim().Trim('"');
                        if (string.IsNullOrWhiteSpace(value)) break;

                        value = value.Replace("$HOME", home, StringComparison.Ordinal);
                        if (Directory.Exists(value))
                        {
                            return value;
                        }
                        break;
                    }
                }
            }
            catch
            {
                // Ignore and fall back to home.
            }

            return home;
        }

        return Environment.CurrentDirectory;
    }

    public static void ExportBakery(string outputPath, string departmentName, DateOnly start, DateOnly end, IReadOnlyList<BakeryMonthlyRow> rows, WeeklySummaryViewModel summary)
    {
        var columns = new List<ColumnSpec<BakeryMonthlyRow>>
        {
            Col<BakeryMonthlyRow>("DATE", 64, 0xFF122033, r => r.DateLabel, TextAlign.Left),
            Col<BakeryMonthlyRow>("SALES", 72, 0xFF6B4A1A, r => F(r.DailySales)),
            Col<BakeryMonthlyRow>("PAYOUTS", 72, 0xFF6B4A1A, r => F(r.DailyPayouts)),
            Col<BakeryMonthlyRow>("OVER", 54, 0xFF1A5D4A, r => F(r.Over)),
            Col<BakeryMonthlyRow>("SHORT", 54, 0xFF7A1F2B, r => F(r.Short)),
            Col<BakeryMonthlyRow>("DEP", 54, 0xFF8A6B00, r => F(r.Deposited)),
            Col<BakeryMonthlyRow>("VISA BK", 62, 0xFF123B7A, r => F(r.VisaBk)),
            Col<BakeryMonthlyRow>("VISA EQ", 62, 0xFF123B7A, r => F(r.VisaEquity)),
            Col<BakeryMonthlyRow>("VISA BPR", 68, 0xFF123B7A, r => F(r.VisaBpr)),
            Col<BakeryMonthlyRow>("PARTNERS (NET)", 90, 0xFF123B7A, r => F(r.VubaVubaNetReceived)),
            Col<BakeryMonthlyRow>("EXP", 54, 0xFF4A2A2A, r => F(r.Expenses)),
            Col<BakeryMonthlyRow>("EXTRA", 62, 0xFF4A4A1A, r => F(r.ExtraIncome)),
            Col<BakeryMonthlyRow>("INHOUSE", 68, 0xFF4A4A1A, r => F(r.Inhouse)),
        };

        Export(outputPath, departmentName, start, end, columns, rows, BuildSummaryRows(summary));
    }

    public static void ExportCafe(string outputPath, string departmentName, DateOnly start, DateOnly end, IReadOnlyList<CafeMonthlyRow> rows, WeeklySummaryViewModel summary)
    {
        var columns = new List<ColumnSpec<CafeMonthlyRow>>
        {
            Col<CafeMonthlyRow>("DATE", 64, 0xFF122033, r => r.DateLabel, TextAlign.Left),
            Col<CafeMonthlyRow>("SALES", 72, 0xFF6B4A1A, r => F(r.DailySales)),
            Col<CafeMonthlyRow>("PAYOUTS", 72, 0xFF6B4A1A, r => F(r.DailyPayouts)),
            Col<CafeMonthlyRow>("OVER", 54, 0xFF1A5D4A, r => F(r.Over)),
            Col<CafeMonthlyRow>("SHORT", 54, 0xFF7A1F2B, r => F(r.Short)),
            Col<CafeMonthlyRow>("DEP", 54, 0xFF8A6B00, r => F(r.Deposited)),
            Col<CafeMonthlyRow>("VISA", 62, 0xFF123B7A, r => F(r.VisaBk)),
            Col<CafeMonthlyRow>("PARTNERS (NET)", 90, 0xFF123B7A, r => F(r.VubaVubaNet)),
            Col<CafeMonthlyRow>("DEL", 54, 0xFF123B7A, r => F(r.Delivery)),
            Col<CafeMonthlyRow>("EXP", 54, 0xFF4A2A2A, r => F(r.Expenses)),
            Col<CafeMonthlyRow>("EXTRA", 62, 0xFF4A4A1A, r => F(r.ExtraIncome)),
            Col<CafeMonthlyRow>("INHOUSE", 68, 0xFF4A4A1A, r => F(r.Inhouse)),
        };

        Export(outputPath, departmentName, start, end, columns, rows, BuildSummaryRows(summary));
    }

    public static void ExportCustom(string outputPath, string departmentName, DateOnly start, DateOnly end, IReadOnlyList<CustomTableRow> rows)
    {
        var columns = new List<ColumnSpec<CustomTableRow>>
        {
            Col<CustomTableRow>("DATE", 78, 0xFF122033, r => r.Date, TextAlign.Left),
            Col<CustomTableRow>("SALES", 78, 0xFF6B4A1A, r => F(r.Sales)),
            Col<CustomTableRow>("PAYOUTS", 78, 0xFF6B4A1A, r => F(r.Payouts)),
            Col<CustomTableRow>("OVER", 56, 0xFF1A5D4A, r => F(r.Over)),
            Col<CustomTableRow>("SHORT", 56, 0xFF7A1F2B, r => F(r.Short)),
            Col<CustomTableRow>("DEP", 62, 0xFF8A6B00, r => F(r.Deposits)),
            Col<CustomTableRow>("VISA", 62, 0xFF123B7A, r => F(r.Visa)),
            Col<CustomTableRow>("IM", 56, 0xFF123B7A, r => F(r.ImBank)),
            Col<CustomTableRow>("EXP", 56, 0xFF4A2A2A, r => F(r.Expenses)),
            Col<CustomTableRow>("EXTRA", 62, 0xFF4A4A1A, r => F(r.ExtraIncome)),
            Col<CustomTableRow>("INHOUSE", 68, 0xFF4A4A1A, r => F(r.Inhouse)),
        };

        var summary = BuildCustomSummary(rows);
        Export(outputPath, departmentName, start, end, columns, rows, BuildSummaryRows(summary));
    }

    private static WeeklySummaryViewModel BuildCustomSummary(IReadOnlyList<CustomTableRow> rows)
    {
        decimal Sum(Func<CustomTableRow, decimal> f) => rows.Sum(f);

        var dailySales = Sum(r => r.Sales);
        var payouts = Sum(r => r.Payouts);
        var over = Sum(r => r.Over);
        var shorts = Sum(r => r.Short);
        var deposited = Sum(r => r.Deposits);
        var expenses = Sum(r => r.Expenses);
        var extra = Sum(r => r.ExtraIncome);
        var inhouse = Sum(r => r.Inhouse);
        var coffee = 0m;
        var visa = Sum(r => r.Visa) + Sum(r => r.ImBank) + Sum(r => r.BprBank);
        var equity = Sum(r => r.Equity);

        var momo = 0m;
        var totalSales = dailySales + over + inhouse + extra - coffee;
        var totalPayouts = payouts + shorts + momo;
        var gross = totalSales - totalPayouts;
        var savings = deposited + extra - expenses - momo;
        var net = savings;
        var missing = gross - net - equity - visa - expenses;

        static int CountNonZeroDays(IEnumerable<CustomTableRow> weekRows, Func<CustomTableRow, decimal> selector)
            => Math.Max(1, weekRows.Count(r => selector(r) != 0m));

        var salesDays = CountNonZeroDays(rows, r => r.Sales);
        var payoutDays = CountNonZeroDays(rows, r => r.Payouts);
        var grossDays = payoutDays;

        return new WeeklySummaryViewModel
        {
            Title = "WEEK SUMMARY",
            TotalSales = totalSales,
            AvgSalesPerDay = totalSales / salesDays,
            TotalPayouts = totalPayouts,
            AvgPayoutsPerDay = totalPayouts / payoutDays,
            GrossProfits = gross,
            AvgGrossPerDay = gross / grossDays,
            Shorts = shorts,
            MomoCharges = momo,
            TotalShortsAndMomo = shorts + momo,
            MoneyDepositedPhone = deposited,
            ExpensesWeekly = expenses,
            Savings = savings,
            NetProfits = net,
            Missing = missing,
        };
    }

    private static void Export<TRow>(
        string outputPath,
        string departmentName,
        DateOnly start,
        DateOnly end,
        IReadOnlyList<ColumnSpec<TRow>> columns,
        IReadOnlyList<TRow> rows,
        IReadOnlyList<SummaryRow> summaryRows)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);

        using var stream = File.Open(outputPath, FileMode.Create, FileAccess.Write, FileShare.Read);
        using var doc = SKDocument.CreatePdf(stream);

        var summaryRendered = RenderTableAndMaybeSummaryPage(
            doc,
            $"LedgrFlow • {departmentName} • {start:yyyy-MM-dd} → {end:yyyy-MM-dd}",
            columns,
            rows,
            summaryRows);

        if (!summaryRendered)
        {
            RenderSummaryPage(doc, $"LedgrFlow • {departmentName} • Week Summary", summaryRows);
        }

        doc.Close();
    }

    private static bool RenderTableAndMaybeSummaryPage<TRow>(
        SKDocument doc,
        string title,
        IReadOnlyList<ColumnSpec<TRow>> columns,
        IReadOnlyList<TRow> rows,
        IReadOnlyList<SummaryRow> summaryRows)
    {
        using var canvas = doc.BeginPage(PageWidth, PageHeight);
        // Keep a "paper" background; table colors provide the styling.
        canvas.Clear(SKColors.White);

        using var titlePaint = new SKPaint { Color = SKColors.Black, TextSize = 16, IsAntialias = true, Typeface = SKTypeface.Default };
        DrawHeader(canvas, title, titlePaint);

        var tableWidth = columns.Sum(c => c.Width);
        var rowHeight = 24f;
        var tableHeight = rowHeight * (1 + rows.Count);

        const float margin = 24f;
        var maxTableWidth = PageWidth - (margin * 2);
        var scale = tableWidth > maxTableWidth ? (maxTableWidth / tableWidth) : 1f;

        var scaledTableWidth = tableWidth * scale;
        var scaledTableHeight = tableHeight * scale;
        var x = Math.Max(margin, (PageWidth - scaledTableWidth) / 2f);

        // Place the table near the top to maximize room for the summary below.
        var y = HeaderHeight + 18f;

        using var headerPaint = new SKPaint { Color = new SKColor(0xC5, 0x8B, 0x4A), IsAntialias = true };
        using var headerTextPaint = new SKPaint { Color = SKColors.Black, TextSize = 10, IsAntialias = true, Typeface = SKTypeface.Default, FakeBoldText = true };
        using var cellTextPaint = new SKPaint { Color = SKColors.White, TextSize = 10, IsAntialias = true, Typeface = SKTypeface.Default };
        using var gridPaint = new SKPaint { Color = new SKColor(0x33, 0x00, 0x00, 0x00), StrokeWidth = 1, IsAntialias = true, Style = SKPaintStyle.Stroke };

        canvas.Save();
        canvas.Translate(x, y);
        canvas.Scale(scale);

        // header
        canvas.DrawRect(0, 0, tableWidth, rowHeight, headerPaint);
        var cx = 0f;
        foreach (var col in columns)
        {
            canvas.DrawRect(cx, 0, col.Width, rowHeight, gridPaint);
            DrawCenteredText(canvas, col.Header, headerTextPaint, cx, 0, col.Width, rowHeight);
            cx += col.Width;
        }

        // rows
        var yy = rowHeight;
        foreach (var row in rows)
        {
            cx = 0f;
            foreach (var col in columns)
            {
                using var bg = new SKPaint { Color = new SKColor(col.BgColor), IsAntialias = true };
                canvas.DrawRect(cx, yy, col.Width, rowHeight, bg);
                canvas.DrawRect(cx, yy, col.Width, rowHeight, gridPaint);

                var text = col.GetText(row);
                var trimmed = TrimToFit(text, cellTextPaint, col.Width - 8);
                if (col.Align == TextAlign.Left)
                {
                    canvas.DrawText(trimmed, cx + 4, yy + 16, cellTextPaint);
                }
                else
                {
                    DrawCenteredText(canvas, trimmed, cellTextPaint, cx, yy, col.Width, rowHeight);
                }
                cx += col.Width;
            }
            yy += rowHeight;

            // Stop if we overflow the page (taking scaling into account).
            if (HeaderHeight + ((yy + rowHeight) * scale) > PageHeight - margin)
            {
                canvas.Restore();
                doc.EndPage();
                return false; // didn't fit even the table
            }
        }

        canvas.Restore();

        // If we still have enough space, draw the summary table on this same page.
        var summaryStartY = y + scaledTableHeight + 26f;
        if (CanFitSummary(summaryStartY, summaryRows.Count))
        {
            RenderSummaryTable(canvas, summaryStartY, summaryRows);
            doc.EndPage();
            return true;
        }

        doc.EndPage();
        return false;
    }

    private static void RenderSummaryPage(SKDocument doc, string title, IReadOnlyList<SummaryRow> rows)
    {
        using var canvas = doc.BeginPage(PageWidth, PageHeight);
        canvas.Clear(SKColors.White);

        using var titlePaint = new SKPaint { Color = SKColors.Black, TextSize = 16, IsAntialias = true, Typeface = SKTypeface.Default };
        DrawHeader(canvas, title, titlePaint);

        // Center summary on page (below header).
        var rowH = 26f;
        var summaryHeight = rowH * (1 + rows.Count);
        var availableHeight = (PageHeight - 24) - HeaderHeight;
        var y = HeaderHeight + Math.Max(22f, (availableHeight - summaryHeight) / 2f);
        RenderSummaryTable(canvas, y, rows);

        doc.EndPage();
    }

    private static bool CanFitSummary(float startY, int rowCount)
    {
        const float rowH = 26f;
        var needed = rowH * (1 + Math.Max(0, rowCount)); // header + rows
        return startY + needed <= PageHeight - 24;
    }

    private static void RenderSummaryTable(SKCanvas canvas, float startY, IReadOnlyList<SummaryRow> rows)
    {
        const float labelW = 420f;
        const float valueW = 160f;
        const float avgW = 160f;
        const float rowH = 26f;
        var totalW = labelW + valueW + avgW;
        var x = Math.Max(24f, (PageWidth - totalW) / 2f);
        var y = startY;

        using var headerPaint = new SKPaint { Color = new SKColor(0xC5, 0x8B, 0x4A), IsAntialias = true };
        using var headerTextPaint = new SKPaint { Color = SKColors.Black, TextSize = 11, IsAntialias = true, FakeBoldText = true };
        using var textPaint = new SKPaint { Color = SKColors.White, TextSize = 11, IsAntialias = true };
        using var gridPaint = new SKPaint { Color = new SKColor(0x33, 0x00, 0x00, 0x00), StrokeWidth = 1, IsAntialias = true, Style = SKPaintStyle.Stroke };

        canvas.DrawRect(x, y, totalW, rowH, headerPaint);
        canvas.DrawRect(x, y, totalW, rowH, gridPaint);
        canvas.DrawText("ITEM", x + 6, y + 18, headerTextPaint);
        DrawCenteredText(canvas, "VALUE", headerTextPaint, x + labelW, y, valueW, rowH);
        DrawCenteredText(canvas, "AVERAGE", headerTextPaint, x + labelW + valueW, y, avgW, rowH);
        y += rowH;

        foreach (var r in rows)
        {
            using var bg = new SKPaint { Color = new SKColor(r.BgColor), IsAntialias = true };
            canvas.DrawRect(x, y, totalW, rowH, bg);
            canvas.DrawRect(x, y, totalW, rowH, gridPaint);
            textPaint.Color = PickTextColor(r.BgColor);
            canvas.DrawText(r.Label, x + 6, y + 18, textPaint);
            DrawCenteredText(canvas, r.Value, textPaint, x + labelW, y, valueW, rowH);
            DrawCenteredText(canvas, r.Average, textPaint, x + labelW + valueW, y, avgW, rowH);
            y += rowH;
            if (y + rowH > PageHeight - 24) break;
        }
    }

    private static SKColor PickTextColor(uint bg)
    {
        var r = (byte)((bg >> 16) & 0xFF);
        var g = (byte)((bg >> 8) & 0xFF);
        var b = (byte)(bg & 0xFF);
        // Perceived luminance.
        var luminance = (0.2126 * r) + (0.7152 * g) + (0.0722 * b);
        return luminance > 155 ? SKColors.Black : SKColors.White;
    }

    private static void DrawHeader(SKCanvas canvas, string title, SKPaint titlePaint)
    {
        // Centered logo at top (uses installed app.ico if available).
        using var logo = TryLoadLogoBitmap();
        var titleY = HeaderHeight - 8;
        if (logo is not null)
        {
            const float maxLogoH = 60f;
            var scale = Math.Min(1f, maxLogoH / Math.Max(1f, logo.Height));
            var drawW = logo.Width * scale;
            var drawH = logo.Height * scale;
            var left = (PageWidth - drawW) / 2f;
            var top = 12f;
            var dest = new SKRect(left, top, left + drawW, top + drawH);
            canvas.DrawBitmap(logo, dest);
            titleY = top + drawH + 22f;
        }

        // Title below logo, centered.
        using var paint = new SKPaint
        {
            IsAntialias = titlePaint.IsAntialias,
            Typeface = titlePaint.Typeface,
            Color = SKColors.Black,
            TextSize = Math.Max(titlePaint.TextSize, 18),
            FakeBoldText = true,
        };
        var tw = paint.MeasureText(title);
        canvas.DrawText(title, (PageWidth - tw) / 2f, titleY, paint);
    }

    private static SKBitmap? TryLoadLogoBitmap()
    {
        try
        {
            // Prefer a PNG if present, otherwise use app.ico.
            var baseDir = AppContext.BaseDirectory;
            var png = Path.Combine(baseDir, "logo.png");
            if (File.Exists(png))
            {
                return SKBitmap.Decode(png);
            }

            var assetsPng = Path.Combine(baseDir, "Assets", "logo.png");
            if (File.Exists(assetsPng))
            {
                return SKBitmap.Decode(assetsPng);
            }

            var ico = Path.Combine(baseDir, "app.ico");
            if (File.Exists(ico))
            {
                return SKBitmap.Decode(ico);
            }

            var assetsIco = Path.Combine(baseDir, "Assets", "app.ico");
            if (File.Exists(assetsIco))
            {
                return SKBitmap.Decode(assetsIco);
            }
        }
        catch
        {
            // ignored
        }

        return null;
    }

    private static string TrimToFit(string text, SKPaint paint, float maxWidth)
    {
        if (paint.MeasureText(text) <= maxWidth) return text;
        const string ellipsis = "…";
        var s = text;
        while (s.Length > 0 && paint.MeasureText(s + ellipsis) > maxWidth)
        {
            s = s[..^1];
        }
        return s.Length == 0 ? ellipsis : s + ellipsis;
    }

    private static string F(decimal value) => value.ToString("0", CultureInfo.InvariantCulture);

    private static string SanitizeFolderName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(name.Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(cleaned) ? "LedgrFlow" : cleaned;
    }

    private static ColumnSpec<TRow> Col<TRow>(string header, float width, uint bgColor, Func<TRow, string> getText, TextAlign align = TextAlign.Center)
        => new(header, width, bgColor, getText, align);

    private enum TextAlign
    {
        Left = 1,
        Center = 2,
    }

    private sealed record ColumnSpec<TRow>(string Header, float Width, uint BgColor, Func<TRow, string> GetText, TextAlign Align);

    private static void DrawCenteredText(SKCanvas canvas, string text, SKPaint paint, float x, float y, float w, float h)
    {
        var tw = paint.MeasureText(text);
        var tx = x + Math.Max(4f, (w - tw) / 2f);
        var ty = y + (h * 0.68f);
        canvas.DrawText(text, tx, ty, paint);
    }

    private sealed record SummaryRow(string Label, string Value, string Average, uint BgColor);

    private static IReadOnlyList<SummaryRow> BuildSummaryRows(WeeklySummaryViewModel s)
    {
        // Use the same set/order/colors as the in-app Monthly-style summary.
        return s.Lines.Select(l => new SummaryRow(
            l.Label,
            F(l.Value),
            l.Average is null ? "" : F(l.Average.Value),
            ParseHexColor(l.Background) ?? 0xFF0B1220)).ToList();
    }

    private static uint? ParseHexColor(string hex)
    {
        if (string.IsNullOrWhiteSpace(hex)) return null;
        var s = hex.Trim();
        if (s.StartsWith('#')) s = s[1..];
        if (s.Length != 6 && s.Length != 8) return null;
        if (!uint.TryParse(s, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var v)) return null;
        if (s.Length == 6) v |= 0xFF000000; // assume fully opaque
        return v;
    }
}
