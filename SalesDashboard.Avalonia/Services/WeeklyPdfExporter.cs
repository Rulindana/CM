using SkiaSharp;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Avalonia.Platform;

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

    public static string GetDefaultDailyOutputPath(string companyName, string departmentName, DateOnly date)
    {
        var exportRoot = GetDefaultExportRoot(companyName, departmentName, "Days");
        var fileName = $"Day-{date:yyyy-MM-dd}.pdf";
        return Path.Combine(exportRoot, fileName);
    }

    public static string GetDefaultMonthlyOutputPath(string companyName, string departmentName, int year, int month)
    {
        var exportRoot = GetDefaultExportRoot(companyName, departmentName, "Months");
        var fileName = $"Month-{year:0000}-{month:00}.pdf";
        return Path.Combine(exportRoot, fileName);
    }

    public static string GetDefaultYearlyOutputPath(string companyName, string departmentName, int year)
    {
        var exportRoot = GetDefaultExportRoot(companyName, departmentName, "Years");
        var fileName = $"Year-{year:0000}.pdf";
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

    public static void ExportBakery(string outputPath, string companyName, string? companyLogoPath, string departmentName, DateOnly start, DateOnly end, IReadOnlyList<BakeryMonthlyRow> rows, WeeklySummaryViewModel summary)
    {
        var columns = new List<ColumnSpec<BakeryMonthlyRow>>
        {
            Col<BakeryMonthlyRow>("DATE", 64, 0xFF122033, r => r.DateLabel, TextAlign.Left),
            Col<BakeryMonthlyRow>("SALES", 72, 0xFF6B4A1A, r => F(r.DailySales)),
            Col<BakeryMonthlyRow>("PAYOUTS", 72, 0xFF6B4A1A, r => F(r.DailyPayouts)),
            Col<BakeryMonthlyRow>("OVER", 54, 0xFF1A5D4A, r => F(r.Over)),
            Col<BakeryMonthlyRow>("SHORT", 54, 0xFF7A1F2B, r => F(r.Short)),
            Col<BakeryMonthlyRow>("DEP", 54, 0xFF8A6B00, r => F(r.Deposited)),
        };

        // Dynamic bank columns (keep each bank separate)
        var bankGroups = rows.SelectMany(r => r.BankCells)
            .GroupBy(c => c.BankId)
            .Where(g => g.Any(c => c.Amount != 0m)) // Only include banks that have transactions
            .OrderBy(g => g.First().BankName)
            .ToList();
        
        foreach (var bankGroup in bankGroups)
        {
            var bankId = bankGroup.Key;
            var bankName = bankGroup.First().BankName?.ToUpperInvariant() ?? "BANK";
            columns.Add(Col<BakeryMonthlyRow>(bankName, 62, 0xFF123B7A, r => F(r.BankCells.FirstOrDefault(x => x.BankId == bankId)?.Amount ?? 0m)));
        }

        columns.AddRange(new[]
        {
            Col<BakeryMonthlyRow>("PARTNERS (NET)", 90, 0xFF123B7A, r => F(r.VubaVubaNetReceived)),
            Col<BakeryMonthlyRow>("EXP", 54, 0xFF4A2A2A, r => F(r.Expenses)),
            Col<BakeryMonthlyRow>("EXTRA", 62, 0xFF4A4A1A, r => F(r.ExtraIncome)),
            Col<BakeryMonthlyRow>("INHOUSE", 68, 0xFF4A4A1A, r => F(r.Inhouse)),
        });

        Export(outputPath, companyName, companyLogoPath, departmentName, start, end, columns, rows, BuildSummaryRows(summary));
    }

    public static void ExportDaily(string outputPath, string companyName, string? companyLogoPath, string departmentName, DateOnly date, BakeryMonthlyRow row)
    {
        var columns = new List<ColumnSpec<BakeryMonthlyRow>>
        {
            Col<BakeryMonthlyRow>("DATE", 64, 0xFF122033, r => r.DateLabel, TextAlign.Left),
            Col<BakeryMonthlyRow>("SALES", 72, 0xFF6B4A1A, r => F(r.DailySales)),
            Col<BakeryMonthlyRow>("PAYOUTS", 72, 0xFF6B4A1A, r => F(r.DailyPayouts)),
            Col<BakeryMonthlyRow>("OVER", 54, 0xFF1A5D4A, r => F(r.Over)),
            Col<BakeryMonthlyRow>("SHORT", 54, 0xFF7A1F2B, r => F(r.Short)),
            Col<BakeryMonthlyRow>("DEP", 54, 0xFF8A6B00, r => F(r.Deposited)),
        };

        // Dynamic bank columns (same order as in the daily table UI)
        foreach (var bank in row.BankCells)
        {
            var id = bank.BankId;
            var header = string.IsNullOrWhiteSpace(bank.BankName) ? "BANK" : bank.BankName;
            columns.Add(Col<BakeryMonthlyRow>(header, 62, 0xFF123B7A, r => F(r.BankCells.FirstOrDefault(x => x.BankId == id)?.Amount ?? 0m)));
        }

        columns.Add(Col<BakeryMonthlyRow>("PARTNERS (NET)", 90, 0xFF123B7A, r => F(r.VubaVubaNetReceived)));
        columns.Add(Col<BakeryMonthlyRow>("EXP", 54, 0xFF4A2A2A, r => F(r.Expenses)));
        columns.Add(Col<BakeryMonthlyRow>("EXTRA", 62, 0xFF4A4A1A, r => F(r.ExtraIncome)));
        columns.Add(Col<BakeryMonthlyRow>("INHOUSE", 68, 0xFF4A4A1A, r => F(r.Inhouse)));

        Export(outputPath, companyName, companyLogoPath, departmentName, date, date, columns, new[] { row }, Array.Empty<SummaryRow>());
    }

    public static void ExportSummaryBlocks(string outputPath, string? companyLogoPath, string title, IReadOnlyList<BakeryWeekBlockRow> rows)
    {
        if (string.IsNullOrWhiteSpace(outputPath)) throw new ArgumentException("Output path is required.", nameof(outputPath));
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);

        // Convert the view-model rows into the same render model used by the weekly summary table.
        var summaryRows = rows.Select(r => new SummaryRow(
            r.Label,
            F(r.Value),
            r.Average is null ? "" : F(r.Average.Value),
            ParseHexColor(r.Background ?? "") ?? 0xFF0B1220)).ToList();

        using var stream = File.Open(outputPath, FileMode.Create, FileAccess.Write, FileShare.Read);
        using var doc = SKDocument.CreatePdf(stream);
        RenderSummaryPage(doc, title, companyLogoPath, summaryRows);
        doc.Close();
    }

    public static void ExportListTable(string outputPath, string? companyLogoPath, string title, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        if (string.IsNullOrWhiteSpace(outputPath)) throw new ArgumentException("Output path is required.", nameof(outputPath));
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);

        using var stream = File.Open(outputPath, FileMode.Create, FileAccess.Write, FileShare.Read);
        using var doc = SKDocument.CreatePdf(stream);
        using var canvas = doc.BeginPage(PageWidth, PageHeight);
        canvas.Clear(SKColors.White);

        using var titlePaint = new SKPaint { Color = SKColors.Black, TextSize = 16, IsAntialias = true, Typeface = SKTypeface.Default };
        DrawHeader(canvas, title, companyLogoPath, titlePaint);

        var startY = HeaderHeight + 24f;
        RenderListTable(canvas, startY, headers, rows);
        DrawFooter(canvas);

        doc.EndPage();
        doc.Close();
    }

    public static void ExportSimpleList(string outputPath, string? companyLogoPath, string title, IReadOnlyList<(string Left, string Right)> rows)
    {
        var tableRows = rows.Select(r => (IReadOnlyList<string>)new[] { r.Left, r.Right }).ToList();
        ExportListTable(outputPath, companyLogoPath, title, new[] { "Name", "Details" }, tableRows);
    }

    private static void RenderListTable(SKCanvas canvas, float startY, IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        var cols = Math.Max(1, headers.Count);
        var usableW = PageWidth - 48f;
        var x = 24f;
        var y = startY;
        var rowH = 26f;
        var colW = usableW / cols;

        using var headerPaint = new SKPaint { Color = new SKColor(0xC5, 0x8B, 0x4A), IsAntialias = true };
        using var headerTextPaint = new SKPaint { Color = SKColors.Black, TextSize = 11, IsAntialias = true, FakeBoldText = true };
        using var textPaint = new SKPaint { Color = SKColors.White, TextSize = 11, IsAntialias = true };
        using var gridPaint = new SKPaint { Color = new SKColor(0x33, 0x00, 0x00, 0x00), StrokeWidth = 1, IsAntialias = true, Style = SKPaintStyle.Stroke };

        // Header
        canvas.DrawRect(x, y, usableW, rowH, headerPaint);
        canvas.DrawRect(x, y, usableW, rowH, gridPaint);
        for (var c = 0; c < cols; c++)
        {
            var hx = x + (c * colW);
            if (c > 0) canvas.DrawLine(hx, y, hx, y + rowH, gridPaint);
            var h = c < headers.Count ? headers[c] : "";
            DrawCenteredText(canvas, TrimToFit(h, headerTextPaint, colW - 12f), headerTextPaint, hx, y, colW, rowH);
        }
        y += rowH;

        // Rows (alternate)
        for (var r = 0; r < rows.Count; r++)
        {
            var bgColor = (r % 2 == 0) ? 0xFF0F1722u : 0xFF0B1220u;
            using var bg = new SKPaint { Color = new SKColor(bgColor), IsAntialias = true };
            canvas.DrawRect(x, y, usableW, rowH, bg);
            canvas.DrawRect(x, y, usableW, rowH, gridPaint);
            textPaint.Color = PickTextColor(bgColor);

            var row = rows[r];
            for (var c = 0; c < cols; c++)
            {
                var cx = x + (c * colW);
                if (c > 0) canvas.DrawLine(cx, y, cx, y + rowH, gridPaint);
                var value = c < row.Count ? (row[c] ?? "") : "";
                var text = TrimToFit(value, textPaint, colW - 12f);
                // Left align first column, center others.
                if (c == 0)
                {
                    canvas.DrawText(text, cx + 6f, y + 18f, textPaint);
                }
                else
                {
                    DrawCenteredText(canvas, text, textPaint, cx, y, colW, rowH);
                }
            }

            y += rowH;
            if (y + rowH > PageHeight - 24f) break;
        }
    }

    public static void ExportCafe(string outputPath, string companyName, string? companyLogoPath, string departmentName, DateOnly start, DateOnly end, IReadOnlyList<CafeMonthlyRow> rows, WeeklySummaryViewModel summary)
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

        Export(outputPath, companyName, companyLogoPath, departmentName, start, end, columns, rows, BuildSummaryRows(summary));
    }

    public static void ExportCustom(string outputPath, string companyName, string? companyLogoPath, string departmentName, DateOnly start, DateOnly end, IReadOnlyList<CustomTableRow> rows)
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
        Export(outputPath, companyName, companyLogoPath, departmentName, start, end, columns, rows, BuildSummaryRows(summary));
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
        var totalPayouts = payouts + shorts;
        var gross = totalSales - totalPayouts;
        var totalExpenses = expenses + momo;
        var savings = deposited + extra - totalExpenses;
        var net = savings;
        var missing = gross - net - equity - visa - totalExpenses;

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
            ExpensesWeekly = totalExpenses,
            Savings = savings,
            NetProfits = net,
            Missing = missing,
        };
    }

    private static void Export<TRow>(
        string outputPath,
        string companyName,
        string? companyLogoPath,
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

        if (summaryRows.Count > 0)
        {
            RenderSummaryPage(doc, $"{NormalizeCompanyName(companyName)} • {departmentName} • Week Summary", companyLogoPath, summaryRows);
        }

        RenderTablePages(
            doc,
            $"{NormalizeCompanyName(companyName)} • {departmentName} • {start:yyyy-MM-dd} → {end:yyyy-MM-dd}",
            companyLogoPath,
            columns,
            rows);

        doc.Close();
    }

    private static void RenderTablePages<TRow>(
        SKDocument doc,
        string title,
        string? companyLogoPath,
        IReadOnlyList<ColumnSpec<TRow>> columns,
        IReadOnlyList<TRow> rows)
    {
        var tableWidth = columns.Sum(c => c.Width);
        var rowHeight = 24f;

        const float margin = 24f;
        var maxTableWidth = PageWidth - (margin * 2);
        var scale = tableWidth > maxTableWidth ? (maxTableWidth / tableWidth) : 1f;

        var scaledTableWidth = tableWidth * scale;
        var x = Math.Max(margin, (PageWidth - scaledTableWidth) / 2f);
        var y = HeaderHeight + 18f;

        // How many data rows fit on one page (header row is always present).
        var availableHeight = (PageHeight - margin) - y;
        var rowsPerPage = Math.Max(1, (int)Math.Floor((availableHeight / scale - rowHeight) / rowHeight));

        using var headerPaint = new SKPaint { Color = new SKColor(0xC5, 0x8B, 0x4A), IsAntialias = true };
        using var headerTextPaint = new SKPaint { Color = SKColors.Black, TextSize = 10, IsAntialias = true, Typeface = SKTypeface.Default, FakeBoldText = true };
        using var cellTextPaint = new SKPaint { Color = SKColors.White, TextSize = 10, IsAntialias = true, Typeface = SKTypeface.Default };
        using var gridPaint = new SKPaint { Color = new SKColor(0x33, 0x00, 0x00, 0x00), StrokeWidth = 1, IsAntialias = true, Style = SKPaintStyle.Stroke };
        using var titlePaint = new SKPaint { Color = SKColors.Black, TextSize = 16, IsAntialias = true, Typeface = SKTypeface.Default };

        var startIndex = 0;
        while (startIndex < rows.Count)
        {
            using var canvas = doc.BeginPage(PageWidth, PageHeight);
            canvas.Clear(SKColors.White);
            DrawHeader(canvas, title, companyLogoPath, titlePaint);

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

            // page rows
            var endIndex = Math.Min(rows.Count, startIndex + rowsPerPage);
            var yy = rowHeight;
            for (var i = startIndex; i < endIndex; i++)
            {
                var row = rows[i];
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
            }

            canvas.Restore();
            DrawFooter(canvas);
            doc.EndPage();

            startIndex = endIndex;
        }
    }

    private static void RenderSummaryPage(SKDocument doc, string title, string? companyLogoPath, IReadOnlyList<SummaryRow> rows)
    {
        const float portraitWidth = 595f;   // A4 portrait width
        const float portraitHeight = 842f;  // A4 portrait height
        const float rowH = 26f;
        const float topPad = 22f;
        var startY = HeaderHeight + topPad;
        var available = (portraitHeight - 24f) - startY;
        // Rows that fit *below* the header row.
        var rowsPerPage = Math.Max(1, (int)Math.Floor((available - rowH) / rowH));

        // If everything fits, keep the old centered layout.
        var totalHeight = rowH * (1 + rows.Count);
        if (startY + totalHeight <= portraitHeight - 24f)
        {
            using var canvasFit = doc.BeginPage(portraitWidth, portraitHeight);
            canvasFit.Clear(SKColors.White);
            using var titlePaintFit = new SKPaint { Color = SKColors.Black, TextSize = 16, IsAntialias = true, Typeface = SKTypeface.Default };
            DrawHeader(canvasFit, title, companyLogoPath, titlePaintFit, portraitWidth);

            var availableHeight = (portraitHeight - 24f) - HeaderHeight;
            var yCentered = HeaderHeight + Math.Max(topPad, (availableHeight - totalHeight) / 2f);
            RenderSummaryTable(canvasFit, yCentered, rows, portraitWidth);
            DrawFooter(canvasFit, portraitWidth, portraitHeight);
            doc.EndPage();
            return;
        }

        // Paginate: repeat header + table header on each page.
        for (var i = 0; i < rows.Count; i += rowsPerPage)
        {
            var pageRows = rows.Skip(i).Take(rowsPerPage).ToList();

            using var canvas = doc.BeginPage(portraitWidth, portraitHeight);
            canvas.Clear(SKColors.White);
            using var titlePaint = new SKPaint { Color = SKColors.Black, TextSize = 16, IsAntialias = true, Typeface = SKTypeface.Default };
            DrawHeader(canvas, title, companyLogoPath, titlePaint, portraitWidth);

            RenderSummaryTable(canvas, startY, pageRows, portraitWidth);
            DrawFooter(canvas, portraitWidth, portraitHeight);
            doc.EndPage();
        }
    }

    private static bool CanFitSummary(float startY, int rowCount)
    {
        const float rowH = 26f;
        var needed = rowH * (1 + Math.Max(0, rowCount)); // header + rows
        return startY + needed <= PageHeight - 24;
    }

    private static void RenderSummaryTable(SKCanvas canvas, float startY, IReadOnlyList<SummaryRow> rows, float pageWidth = PageWidth)
    {
        const float labelW = 300f;
        const float valueW = 140f;
        const float rowH = 26f;
        var totalW = labelW + valueW;
        var x = Math.Max(24f, (pageWidth - totalW) / 2f);
        var y = startY;

        using var headerPaint = new SKPaint { Color = new SKColor(0xC5, 0x8B, 0x4A), IsAntialias = true };
        using var headerTextPaint = new SKPaint { Color = SKColors.Black, TextSize = 11, IsAntialias = true, FakeBoldText = true };
        using var textPaint = new SKPaint { Color = SKColors.White, TextSize = 11, IsAntialias = true };
        using var gridPaint = new SKPaint { Color = new SKColor(0x33, 0x00, 0x00, 0x00), StrokeWidth = 1, IsAntialias = true, Style = SKPaintStyle.Stroke };

        canvas.DrawRect(x, y, totalW, rowH, headerPaint);
        canvas.DrawRect(x, y, totalW, rowH, gridPaint);
        canvas.DrawText("ITEM", x + 6, y + 18, headerTextPaint);
        DrawCenteredText(canvas, "VALUE", headerTextPaint, x + labelW, y, valueW, rowH);
        y += rowH;

        foreach (var r in rows)
        {
            using var bg = new SKPaint { Color = new SKColor(r.BgColor), IsAntialias = true };
            canvas.DrawRect(x, y, totalW, rowH, bg);
            canvas.DrawRect(x, y, totalW, rowH, gridPaint);
            textPaint.Color = PickTextColor(r.BgColor);
            canvas.DrawText(r.Label, x + 6, y + 18, textPaint);
            DrawCenteredText(canvas, r.Value, textPaint, x + labelW, y, valueW, rowH);
            y += rowH;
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

    private static void DrawHeader(SKCanvas canvas, string title, string? companyLogoPath, SKPaint titlePaint, float pageWidth = PageWidth)
    {
        // Centered company logo at the top. Fall back to the bundled app logo if the custom one is missing.
        using var logo = TryLoadCompanyLogoBitmap(companyLogoPath) ?? TryLoadBundledLogoBitmap();
        var titleY = HeaderHeight - 8;
        if (logo is not null)
        {
            const float maxLogoH = 60f;
            var scale = Math.Min(1f, maxLogoH / Math.Max(1f, logo.Height));
            var drawW = logo.Width * scale;
            var drawH = logo.Height * scale;
            var left = (pageWidth - drawW) / 2f;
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
        canvas.DrawText(title, (pageWidth - tw) / 2f, titleY, paint);
    }

    private static void DrawFooter(SKCanvas canvas, float pageWidth = PageWidth, float pageHeight = PageHeight)
    {
        using var logo = TryLoadBundledLogoBitmap();
        if (logo is null) return;

        const float maxLogoH = 40f;
        const float bottom = 10f;
        var scale = Math.Min(1f, maxLogoH / Math.Max(1f, logo.Height));
        var drawW = logo.Width * scale;
        var drawH = logo.Height * scale;
        var left = 24f;
        var top = pageHeight - bottom - drawH;
        var dest = new SKRect(left, top, left + drawW, top + drawH);
        canvas.DrawBitmap(logo, dest);
    }

    private static SKBitmap? TryLoadCompanyLogoBitmap(string? companyLogoPath)
    {
        try
        {
            var cleaned = companyLogoPath?.Trim();
            if (!string.IsNullOrWhiteSpace(cleaned) && File.Exists(cleaned))
            {
                return SKBitmap.Decode(cleaned);
            }
        }
        catch
        {
            // ignored
        }

        return null;
    }

    private static SKBitmap? TryLoadBundledLogoBitmap()
    {
        try
        {
            using var stream = AssetLoader.Open(new Uri("avares://LedgrFlow/Assets/logo.png"));
            var bitmap = SKBitmap.Decode(stream);
            if (bitmap is not null)
            {
                return bitmap;
            }
        }
        catch
        {
            // Fall back to file-based lookups below.
        }

        try
        {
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

    private static string F(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    private static string NormalizeCompanyName(string? value)
        => string.IsNullOrWhiteSpace(value) ? "LedgrFlow" : value.Trim();

    private static string SanitizeFolderName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(name.Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray()).Trim();
        return string.IsNullOrWhiteSpace(cleaned) ? "LedgrFlow" : cleaned;
    }

    private static ColumnSpec<TRow> Col<TRow>(string header, float width, uint bgColor, Func<TRow, string> getText, TextAlign align = TextAlign.Center)
    {
        // Ensure the column is wide enough for the header text (textSize 10, bold, + 16px padding).
        using var p = new SKPaint { TextSize = 10, IsAntialias = true, FakeBoldText = true };
        var minWidth = p.MeasureText(header) + 16f;
        return new(header, Math.Max(width, minWidth), bgColor, getText, align);
    }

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
