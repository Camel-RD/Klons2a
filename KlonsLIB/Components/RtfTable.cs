// RtfTable.cs - build tables in code and append them to a WinForms RichTextBox.
//
// Usage:
//
//     var table = new RtfTable { BorderColor = Color.Gray };
//     table.Format.FontSize = 9;
//     table.Columns.Add(new RtfTableColumn { Width = RtfUnits.FromCm(5) });
//     table.Columns.Add(new RtfTableColumn { Format = { Alignment = RtfAlignment.Right } });
//
//     var header = table.AddRow("Account", "Amount");
//     header.Format.Bold = true;
//     header.Format.BackColor = Color.LightGray;
//     header.Format.Alignment = RtfAlignment.Center;
//
//     var row = table.AddRow("Rent", "-500.00");
//     row.Cells[1].Format.ForeColor = Color.Red;
//
//     // Mixed formatting inside one cell: a cell is a list of runs.
//     var total = table.AddRow();
//     var cell = total.AddCell();
//     cell.AddRun("Total ").Format.Bold = true;
//     cell.AddRun("(incl. VAT)").Format.Italic = true;
//     total.AddCell("-605.00").Format.Padding = new RtfPadding(0, 60, 200, 60);
//
//     richTextBox1.AppendTable(table);
//
// Formatting is inherited: run -> cell -> row -> column -> table -> RichTextBox defaults.
// Every RtfFormat property is nullable; null means "inherit".

#nullable enable

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace KlonsLIB.Components.RtfTables;

public enum RtfAlignment { Left, Center, Right, Justify }

public enum RtfVerticalAlignment { Top, Center, Bottom }

/// <summary>Conversions to twips (1/1440 inch), the unit RTF uses for sizes.</summary>
public static class RtfUnits
{
    public static int FromPoints(double points) => (int)Math.Round(points * 20);
    public static int FromInches(double inches) => (int)Math.Round(inches * 1440);
    public static int FromCm(double cm) => (int)Math.Round(cm * 1440 / 2.54);
    public static int FromPixels(int pixels, int dpi = 96) => (int)Math.Round(pixels * 1440.0 / dpi);
}

/// <summary>
/// Extra space between the cell edges and its content, in twips. It is added on top of
/// RtfTable.CellPadding, which is the table-wide left/right gap.
/// </summary>
public readonly record struct RtfPadding(int Left, int Top, int Right, int Bottom)
{
    public RtfPadding(int all) : this(all, all, all, all) { }
    public RtfPadding(int horizontal, int vertical) : this(horizontal, vertical, horizontal, vertical) { }
}

/// <summary>Formatting that can be set on a table, column, row, cell or run. Null = inherit.</summary>
public class RtfFormat
{
    public string? FontName { get; set; }
    /// <summary>Font size in points.</summary>
    public float? FontSize { get; set; }
    public bool? Bold { get; set; }
    public bool? Italic { get; set; }
    public bool? Underline { get; set; }
    public Color? ForeColor { get; set; }
    /// <summary>
    /// Cell background. Null, Color.Empty or Color.Transparent = no fill.
    /// Set directly on a run, it highlights just that run's text.
    /// </summary>
    public Color? BackColor { get; set; }
    /// <summary>Applies to the whole cell; ignored on runs.</summary>
    public RtfAlignment? Alignment { get; set; }
    /// <summary>Applies to the whole cell; ignored on runs.</summary>
    public RtfVerticalAlignment? VerticalAlignment { get; set; }
    /// <summary>Applies to the whole cell; ignored on runs.</summary>
    public RtfPadding? Padding { get; set; }

    /// <summary>
    /// Merges formats, most specific first. For each property the first non-null value wins.
    /// </summary>
    public static RtfFormat Resolve(params RtfFormat?[] chain)
    {
        var r = new RtfFormat();
        foreach (var f in chain)
        {
            if (f is null) continue;
            r.FontName ??= f.FontName;
            r.FontSize ??= f.FontSize;
            r.Bold ??= f.Bold;
            r.Italic ??= f.Italic;
            r.Underline ??= f.Underline;
            r.ForeColor ??= f.ForeColor;
            r.BackColor ??= f.BackColor;
            r.Alignment ??= f.Alignment;
            r.VerticalAlignment ??= f.VerticalAlignment;
            r.Padding ??= f.Padding;
        }
        return r;
    }
}

/// <summary>A piece of cell text with its own character formatting.</summary>
public class RtfRun
{
    public RtfRun() { }
    public RtfRun(string? text) => Text = text ?? "";

    /// <summary>Plain text. "\n" becomes a line break inside the cell.</summary>
    public string Text { get; set; } = "";
    /// <summary>Font, style and colors for this run; anything left null comes from the cell.</summary>
    public RtfFormat Format { get; } = new();
}

public class RtfTableCell
{
    public RtfTableCell() { }
    public RtfTableCell(string? text) => Text = text ?? "";

    /// <summary>The cell content, in order. Each run can be formatted differently.</summary>
    public List<RtfRun> Runs { get; } = new();
    public RtfFormat Format { get; } = new();

    /// <summary>
    /// Shortcut for single-run cells. Getting joins all runs; setting replaces them with one run.
    /// </summary>
    public string Text
    {
        get => string.Concat(Runs.Select(r => r.Text));
        set
        {
            Runs.Clear();
            if (!string.IsNullOrEmpty(value)) Runs.Add(new RtfRun(value));
        }
    }

    public RtfRun AddRun(string? text)
    {
        var run = new RtfRun(text);
        Runs.Add(run);
        return run;
    }

    public static implicit operator RtfTableCell(string? text) => new(text);
}

public class RtfTableRow
{
    public List<RtfTableCell> Cells { get; } = new();
    public RtfFormat Format { get; } = new();
    /// <summary>Minimum row height in twips. Null = fit content.</summary>
    public int? Height { get; set; }

    public RtfTableCell AddCell(string? text = "")
    {
        var cell = new RtfTableCell(text);
        Cells.Add(cell);
        return cell;
    }
}

public class RtfTableColumn
{
    /// <summary>Width in twips. Null = share the remaining width equally.</summary>
    public int? Width { get; set; }
    public RtfFormat Format { get; } = new();
}

public class RtfTable
{
    public List<RtfTableColumn> Columns { get; } = new();
    public List<RtfTableRow> Rows { get; } = new();
    public RtfFormat Format { get; } = new();

    /// <summary>Border line width in twips. 0 = no borders.</summary>
    public int BorderWidth { get; set; } = 10;
    /// <summary>Null = default text color.</summary>
    public Color? BorderColor { get; set; }
    /// <summary>Left/right padding inside each cell, in twips.</summary>
    public int CellPadding { get; set; } = 80;
    /// <summary>Left indent of the whole table, in twips.</summary>
    public int Indent { get; set; }

    public RtfTableRow AddRow(params string?[] cellTexts)
    {
        var row = new RtfTableRow();
        foreach (var text in cellTexts) row.AddCell(text);
        Rows.Add(row);
        return row;
    }

    /// <summary>Builds a complete RTF document containing only this table.</summary>
    /// <param name="defaults">Lowest-priority formatting (typically taken from the control).</param>
    /// <param name="availableWidth">Width in twips shared by columns that have no explicit Width.</param>
    public string ToRtf(RtfFormat? defaults = null, int availableWidth = 9000)
    {
        var fonts = new List<string>();
        var colors = new List<int>();

        int FontIndex(string name)
        {
            int i = fonts.FindIndex(f => string.Equals(f, name, StringComparison.OrdinalIgnoreCase));
            if (i < 0) { fonts.Add(name); i = fonts.Count - 1; }
            return i;
        }

        // Color table index 0 is "auto", so real colors start at 1.
        int ColorIndex(Color c)
        {
            int rgb = c.ToArgb() & 0xFFFFFF;
            int i = colors.IndexOf(rgb);
            if (i < 0) { colors.Add(rgb); i = colors.Count - 1; }
            return i + 1;
        }

        var fallback = new RtfFormat
        {
            FontName = "Segoe UI",
            FontSize = 9f,
            Bold = false,
            Italic = false,
            Underline = false,
            Alignment = RtfAlignment.Left,
            VerticalAlignment = RtfVerticalAlignment.Top,
        };

        // Register the default font first so it becomes \f0 (referenced by \deff0).
        FontIndex(defaults?.FontName ?? Format.FontName ?? fallback.FontName!);

        int columnCount = Math.Max(Columns.Count, Rows.Count == 0 ? 0 : Rows.Max(r => r.Cells.Count));
        int[] rightEdges = ComputeRightEdges(columnCount, availableWidth);

        var body = new StringBuilder();
        var inv = CultureInfo.InvariantCulture;

        foreach (var row in Rows)
        {
            // Resolve formats for every column; short rows are padded with empty cells.
            var cells = new RtfTableCell[columnCount];
            var formats = new RtfFormat[columnCount];
            for (int c = 0; c < columnCount; c++)
            {
                cells[c] = c < row.Cells.Count ? row.Cells[c] : new RtfTableCell();
                var column = c < Columns.Count ? Columns[c] : null;
                formats[c] = RtfFormat.Resolve(cells[c].Format, row.Format, column?.Format, Format, defaults, fallback);
            }

            // Row definition.
            body.Append(@"\trowd\trgaph").Append(CellPadding.ToString(inv));
            body.Append(@"\trleft").Append(Indent.ToString(inv));
            if (row.Height is int h) body.Append(@"\trrh").Append(h.ToString(inv));

            // Cell definitions.
            for (int c = 0; c < columnCount; c++)
            {
                var f = formats[c];

                body.Append(f.VerticalAlignment switch
                {
                    RtfVerticalAlignment.Center => @"\clvertalc",
                    RtfVerticalAlignment.Bottom => @"\clvertalb",
                    _ => @"\clvertalt",
                });

                if (BorderWidth > 0)
                {
                    foreach (char side in "tlbr")
                    {
                        body.Append(@"\clbrdr").Append(side).Append(@"\brdrs\brdrw").Append(BorderWidth.ToString(inv));
                        if (BorderColor is Color bc) body.Append(@"\brdrcf").Append(ColorIndex(bc).ToString(inv));
                    }
                }

                if (f.BackColor is Color back && back.A != 0)
                    body.Append(@"\clcbpat").Append(ColorIndex(back).ToString(inv));

                body.Append(@"\cellx").Append(rightEdges[c].ToString(inv));
            }
            body.AppendLine();

            // Cell contents.
            for (int c = 0; c < columnCount; c++)
            {
                var f = formats[c];

                body.Append(@"\pard\intbl").Append(f.Alignment switch
                {
                    RtfAlignment.Center => @"\qc",
                    RtfAlignment.Right => @"\qr",
                    RtfAlignment.Justify => @"\qj",
                    _ => @"\ql",
                });

                // Padding is written as paragraph indents (left/right) and spacing (top/bottom).
                if (f.Padding is RtfPadding pad)
                {
                    if (pad.Left > 0) body.Append(@"\li").Append(pad.Left.ToString(inv));
                    if (pad.Right > 0) body.Append(@"\ri").Append(pad.Right.ToString(inv));
                    if (pad.Top > 0) body.Append(@"\sb").Append(pad.Top.ToString(inv));
                    if (pad.Bottom > 0) body.Append(@"\sa").Append(pad.Bottom.ToString(inv));
                }

                // An empty cell still gets one empty run so its height follows the cell font.
                IEnumerable<RtfRun> runs = cells[c].Runs.Count > 0 ? cells[c].Runs : new[] { new RtfRun() };
                foreach (var run in runs)
                {
                    var rf = RtfFormat.Resolve(run.Format, f);

                    body.Append(@"{\plain\f").Append(FontIndex(rf.FontName!).ToString(inv));
                    body.Append(@"\fs").Append(((int)Math.Round(rf.FontSize!.Value * 2)).ToString(inv));
                    if (rf.ForeColor is Color fore && fore.A != 0)
                        body.Append(@"\cf").Append(ColorIndex(fore).ToString(inv));
                    // Only a back color set on the run itself highlights; the inherited one is the cell fill.
                    if (run.Format.BackColor is Color hl && hl.A != 0)
                        body.Append(@"\highlight").Append(ColorIndex(hl).ToString(inv));
                    if (rf.Bold == true) body.Append(@"\b");
                    if (rf.Italic == true) body.Append(@"\i");
                    if (rf.Underline == true) body.Append(@"\ul");
                    body.Append(' ');
                    AppendEscaped(body, run.Text);
                    body.Append('}');
                }
                body.Append(@"\cell");
            }
            body.AppendLine(@"\row");
        }

        // Leave the table: an ordinary empty paragraph after the last row.
        body.Append(@"\pard\par");

        var rtf = new StringBuilder();
        rtf.Append(@"{\rtf1\ansi\ansicpg1252\deff0\uc1");
        rtf.Append(@"{\fonttbl");
        for (int i = 0; i < fonts.Count; i++)
        {
            rtf.Append(@"{\f").Append(i.ToString(inv)).Append(@"\fnil ");
            AppendEscaped(rtf, fonts[i]);
            rtf.Append(";}");
        }
        rtf.Append('}');
        rtf.Append(@"{\colortbl ;");
        foreach (int rgb in colors)
        {
            rtf.Append(@"\red").Append(((rgb >> 16) & 0xFF).ToString(inv));
            rtf.Append(@"\green").Append(((rgb >> 8) & 0xFF).ToString(inv));
            rtf.Append(@"\blue").Append((rgb & 0xFF).ToString(inv));
            rtf.Append(';');
        }
        rtf.AppendLine("}");
        rtf.Append(body);
        rtf.Append('}');
        return rtf.ToString();
    }

    private int[] ComputeRightEdges(int columnCount, int availableWidth)
    {
        const int MinAutoWidth = 400;

        int fixedTotal = 0, autoCount = 0;
        for (int c = 0; c < columnCount; c++)
        {
            if (c < Columns.Count && Columns[c].Width is int w) fixedTotal += w;
            else autoCount++;
        }

        int autoWidth = autoCount == 0
            ? 0
            : Math.Max(MinAutoWidth, (availableWidth - Indent - fixedTotal) / autoCount);

        var edges = new int[columnCount];
        int x = Indent;
        for (int c = 0; c < columnCount; c++)
        {
            x += c < Columns.Count && Columns[c].Width is int w ? w : autoWidth;
            edges[c] = x;
        }
        return edges;
    }

    private static void AppendEscaped(StringBuilder sb, string? text)
    {
        if (string.IsNullOrEmpty(text)) return;

        foreach (char ch in text)
        {
            switch (ch)
            {
                case '\\': sb.Append(@"\\"); break;
                case '{': sb.Append(@"\{"); break;
                case '}': sb.Append(@"\}"); break;
                case '\n': sb.Append(@"\line "); break;
                case '\r': break;
                case '\t': sb.Append(@"\tab "); break;
                default:
                    if (ch < 0x20) break;                       // drop other control characters
                    if (ch < 0x80) sb.Append(ch);
                    else                                         // \uN takes a signed 16-bit value; '?' is the ANSI fallback
                        sb.Append(@"\u").Append(((short)ch).ToString(CultureInfo.InvariantCulture)).Append('?');
                    break;
            }
        }
    }
}

public static class RichTextBoxTableExtensions
{
    /// <summary>
    /// Appends the table to the end of the control's content. Font and text color default to
    /// the control's; columns without a Width share the control's visible width.
    /// </summary>
    public static void AppendTable(this RichTextBox rtb, RtfTable table)
    {
        ArgumentNullException.ThrowIfNull(rtb);
        ArgumentNullException.ThrowIfNull(table);

        var defaults = new RtfFormat
        {
            FontName = rtb.Font.Name,
            FontSize = rtb.Font.SizeInPoints,
            Bold = rtb.Font.Bold,
            Italic = rtb.Font.Italic,
            Underline = rtb.Font.Underline,
            ForeColor = rtb.ForeColor,
        };

        // Leave room for the control's inner margin and a vertical scrollbar.
        int marginPx = SystemInformation.VerticalScrollBarWidth + 16;
        int available = RtfUnits.FromPixels(Math.Max(rtb.ClientSize.Width - marginPx, 100), rtb.DeviceDpi);

        string rtf = table.ToRtf(defaults, available);

        // A table has to start on its own paragraph.
        int length = rtb.TextLength;
        if (length > 0)
        {
            rtb.Select(length - 1, 1);
            bool endsWithNewLine = rtb.SelectedText is "\n" or "\r";
            rtb.Select(length, 0);
            if (!endsWithNewLine) rtb.SelectedText = "\n";
        }

        rtb.Select(rtb.TextLength, 0);
        rtb.SelectedRtf = rtf;
        rtb.Select(rtb.TextLength, 0);
    }
}
