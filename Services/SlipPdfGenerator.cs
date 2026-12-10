using Campusync.Models;
using System.Globalization;
using System.Text;

namespace Campusync.Services;

public static class SlipPdfGenerator
{
    private const double PageWidth = 595;
    private const double Left = 52;
    private const double Right = 543;

    public static string SlipNumber(Reservation reservation) => $"CS-{reservation.StartAt.Year}-{reservation.Id:D4}";

    public static byte[] Create(Reservation reservation, string approvedBy)
    {
        var content = new StringBuilder();

        // Card and header
        content.AppendLine("q 0.506 0.125 0.180 rg 42 648 511 150 re f Q");
        content.AppendLine("q 0.78 0.80 0.84 RG 1 w 42 42 511 756 re S Q");
        AddText(content, "CAMPUSYNC", Left + 22, 759, 21, true, "1 1 1");
        AddText(content, "Room occupancy slip", Left + 22, 718, 27, true, "1 1 1");
        AddText(content, "PUP Santa Rosa Campus", Left + 22, 688, 14, false, "1 1 1");

        AddText(content, reservation.Room?.Name ?? "Campus room", Left + 22, 597, 32, true, "0.125 0.141 0.196");
        var roomDescription = string.Join(" · ", new[]
        {
            reservation.Room?.Category?.Name,
            reservation.Room?.Location
        }.Where(x => !string.IsNullOrWhiteSpace(x)));
        AddText(content, roomDescription, Left + 22, 568, 13, false, "0.40 0.43 0.50");

        var culture = CultureInfo.GetCultureInfo("en-US");
        var schedule = $"{reservation.StartAt.ToString("ddd, MMM d, yyyy", culture)} | {reservation.StartAt.ToString("h:mm tt", culture)} - {reservation.EndAt.ToString("h:mm tt", culture)}";
        AddText(content, schedule, Left + 22, 524, 17, true, "0.125 0.141 0.196");
        AddRule(content, 489);

        AddRow(content, "Activity", reservation.Purpose, 460);
        AddRow(content, "Reserved by", reservation.RequesterName, 414);
        AddRow(content, "Participants", reservation.Participants.ToString(culture), 368);
        AddRow(content, "Status", "Approved", 322);
        AddRow(content, "Approved by", approvedBy, 276);

        // Dashed tear-off divider and validation note
        content.AppendLine("q 0.68 0.70 0.75 RG 1 w [5 4] 0 d 42 228 m 553 228 l S Q");
        AddText(content, SlipNumber(reservation), 193, 190, 22, true, "0.125 0.141 0.196");
        AddText(content, "Show this slip to campus staff while using the room.", 88, 157, 11, false, "0.40 0.43 0.50");
        AddText(content, "Valid only for the date and time shown above.", 126, 139, 11, false, "0.40 0.43 0.50");

        var stream = Encoding.ASCII.GetBytes(content.ToString());
        var objects = new[]
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 4 0 R /F2 5 0 R >> >> /Contents 6 0 R >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>"
        };

        using var pdf = new MemoryStream();
        WriteAscii(pdf, "%PDF-1.4\n% Campusync room slip\n");
        var offsets = new List<long> { 0 };
        for (var i = 0; i < objects.Length; i++)
        {
            offsets.Add(pdf.Position);
            WriteAscii(pdf, $"{i + 1} 0 obj\n{objects[i]}\nendobj\n");
        }
        offsets.Add(pdf.Position);
        WriteAscii(pdf, $"6 0 obj\n<< /Length {stream.Length} >>\nstream\n");
        pdf.Write(stream);
        WriteAscii(pdf, "endstream\nendobj\n");

        var xrefOffset = pdf.Position;
        WriteAscii(pdf, $"xref\n0 7\n0000000000 65535 f \n");
        for (var i = 1; i < offsets.Count; i++)
            WriteAscii(pdf, $"{offsets[i]:D10} 00000 n \n");
        WriteAscii(pdf, $"trailer\n<< /Size 7 /Root 1 0 R >>\nstartxref\n{xrefOffset}\n%%EOF\n");
        return pdf.ToArray();
    }

    private static void AddRow(StringBuilder content, string label, string? value, double y)
    {
        AddText(content, label, Left + 22, y, 14, false, "0.40 0.43 0.50");
        var lines = Wrap(PdfSafe(value), 39);
        var firstLine = lines.Count == 0 ? "" : lines[0];
        AddRightText(content, firstLine, Right - 22, y, 14, true, "0.125 0.141 0.196");
        if (lines.Count > 1)
            AddRightText(content, lines[1], Right - 22, y - 16, 12, false, "0.25 0.27 0.32");
        AddRule(content, y - 28);
    }

    private static void AddRule(StringBuilder content, double y) =>
        content.AppendLine($"q 0.89 0.90 0.92 RG 0.8 w {Left + 22:0.##} {y:0.##} m {Right - 22:0.##} {y:0.##} l S Q");

    private static void AddText(StringBuilder content, string? text, double x, double y, int size, bool bold, string color)
    {
        var safe = PdfSafe(text);
        foreach (var line in Wrap(safe, Math.Max(20, (int)((PageWidth - x - 54) / (size * 0.52))))
                     .Take(2))
        {
            AddTextLine(content, line, x, y, size, bold, color);
            y -= size + 3;
        }
    }

    private static void AddRightText(StringBuilder content, string? text, double right, double y, int size, bool bold, string color)
    {
        var safe = PdfSafe(text);
        var width = safe.Length * size * (bold ? 0.53 : 0.49);
        var x = Math.Max(Left + 158, right - width);
        AddTextLine(content, safe, x, y, size, bold, color);
    }

    private static void AddTextLine(StringBuilder content, string text, double x, double y, int size, bool bold, string color) =>
        content.AppendLine($"BT /{(bold ? "F2" : "F1")} {size} Tf {color} rg 1 0 0 1 {x:0.##} {y:0.##} Tm ({Escape(text)}) Tj ET");

    private static List<string> Wrap(string text, int limit)
    {
        var result = new List<string>();
        var remaining = text.Trim();
        while (remaining.Length > 0 && result.Count < 2)
        {
            if (remaining.Length <= limit) { result.Add(remaining); break; }
            var cut = remaining.LastIndexOf(' ', limit);
            if (cut < limit / 2) cut = limit;
            result.Add(remaining[..cut].Trim());
            remaining = remaining[cut..].Trim();
        }
        if (remaining.Length > 0 && result.Count == 2)
            result[1] = result[1].TrimEnd('.') + "...";
        return result;
    }

    private static string PdfSafe(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "-";
        var normalized = value.Normalize(NormalizationForm.FormD);
        var output = new StringBuilder(normalized.Length);
        foreach (var c in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (c is '·' or '•' or '–' or '—') { output.Append('-'); continue; }
            if (c is '’' or '‘') { output.Append('\''); continue; }
            if (c is '“' or '”') { output.Append('"'); continue; }
            if (c == '\r' || c == '\n' || c == '\t') { output.Append(' '); continue; }
            if (c is >= ' ' and <= '~') output.Append(c);
        }
        return output.ToString().Trim();
    }

    private static string Escape(string text) => text.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");
    private static void WriteAscii(Stream stream, string value) => stream.Write(Encoding.ASCII.GetBytes(value));
}
