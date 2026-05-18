using System.Text;

namespace SalesDashboard.Core.Services;

public static class SimplePdf
{
    public static void WriteReport(string filePath, string title, IReadOnlyList<string> lines)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

        // Very small PDF writer: text-only, single page, Helvetica.
        // Suitable for internal offline exports without extra dependencies.
        var content = BuildContentStream(title, lines);
        var contentBytes = Encoding.ASCII.GetBytes(content);

        var objects = new List<byte[]>();

        // 1: Catalog
        objects.Add(Ascii("<< /Type /Catalog /Pages 2 0 R >>"));
        // 2: Pages
        objects.Add(Ascii("<< /Type /Pages /Kids [3 0 R] /Count 1 >>"));
        // 3: Page
        objects.Add(Ascii("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >>"));
        // 4: Font
        objects.Add(Ascii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>"));
        // 5: Content stream
        objects.Add(Ascii($"<< /Length {contentBytes.Length} >>\nstream\n{content}\nendstream"));

        using var fs = File.Create(filePath);
        using var bw = new BinaryWriter(fs, Encoding.ASCII, leaveOpen: true);

        bw.Write(Ascii("%PDF-1.4\n"));

        var xref = new List<long> { 0 };
        for (var i = 0; i < objects.Count; i++)
        {
            xref.Add(fs.Position);
            bw.Write(Ascii($"{i + 1} 0 obj\n"));
            bw.Write(objects[i]);
            bw.Write(Ascii("\nendobj\n"));
        }

        var xrefStart = fs.Position;
        bw.Write(Ascii($"xref\n0 {objects.Count + 1}\n"));
        bw.Write(Ascii("0000000000 65535 f \n"));
        for (var i = 1; i < xref.Count; i++)
        {
            bw.Write(Ascii($"{xref[i]:D10} 00000 n \n"));
        }

        bw.Write(Ascii($"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xrefStart}\n%%EOF\n"));
    }

    private static string BuildContentStream(string title, IReadOnlyList<string> lines)
    {
        var sb = new StringBuilder();
        sb.Append("BT\n/F1 14 Tf\n");
        sb.Append("50 800 Td\n");
        sb.Append('(').Append(Escape(title)).Append(") Tj\n");
        sb.Append("/F1 10 Tf\n");
        sb.Append("0 -20 Td\n");

        var maxLines = 65; // fits on A4 with this spacing
        var count = Math.Min(lines.Count, maxLines);
        for (var i = 0; i < count; i++)
        {
            sb.Append('(').Append(Escape(lines[i])).Append(") Tj\n");
            sb.Append("0 -12 Td\n");
        }

        if (lines.Count > maxLines)
        {
            sb.Append("(...) Tj\n");
        }

        sb.Append("ET");
        return sb.ToString();
    }

    private static string Escape(string s) =>
        (s ?? "").Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");

    private static byte[] Ascii(string s) => Encoding.ASCII.GetBytes(s);
}

