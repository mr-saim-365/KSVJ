using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Web;
using SelectPdf;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

// Shared report engine for the KSVJ reports (Members Dues Detail, Accounts Ledger, Account Summary).
// One data model (RkReport: title lines, columns, rows with group headers / sub-totals / grand total) is shown on the
// screen and printed (HTML), made into a PDF (SelectPdf, like the ID card). The Excel file is written by clsExcelExport (StreamReport).

public class RkColumn
{
    public string Field;            // column of the DataTable
    public string Header;           // title of the column
    public string Kind = "text";    // text | num (2 decimals) | int | date
    public string Width;            // width in characters for Excel (and % hint for html)
    public bool NoWrap;             // keep the value on one line (ids, dates, numbers)
    public bool PhoneHide;          // not shown on a phone card (serial numbers ...)
    public RkColumn(string field, string header, string kind = "text", string width = null, bool noWrap = false)
    {
        Field = field; Header = header; Kind = kind; Width = width; NoWrap = noWrap;
    }
}

public class RkRow
{
    public string Kind;             // group | data | subtotal | total
    public string Label;            // text of a group / subtotal / total row
    public object[] Cells;          // one value per column (data and sub-total rows)
}

// a title over several columns (two header rows): Label "" = no title, those columns keep a single tall header
public class RkBand
{
    public string Label;
    public int Span;
    public RkBand(string label, int span) { Label = label; Span = span; }
}

public class RkReport
{
    public string Title;
    public List<string> Lines = new List<string>();
    public RkColumn[] Columns;
    public List<RkRow> Rows = new List<RkRow>();
    public List<RkBand> Bands;          // null = one header row; else the spans must add up to Columns.Length
    public bool BlankZeros;             // amount 0: empty in a data row, "-" in a sub-total / total row
    public bool Landscape;
    public string SheetName = "Report";
    public bool PhoneCards = true;      // on a phone the screen table shows every row as a small card (Styles/site.css, class mc-cards); false = keep the wide table
}

public static class ReportKit
{
    // ---------------------------------------------------------------- build the model from a DataTable

    // groupField: rows are grouped on this column (they must already be in that order); sumFields: columns that get a
    // sub-total per group and a grand total
    public static RkReport Build(string title, IList<string> lines, DataTable dt, RkColumn[] cols,
                                 string groupField = null, string[] sumFields = null, string groupLabelPrefix = "",
                                 string totalLabel = "Total", bool landscape = false, string subtotalLabel = null)
    {
        var rep = new RkReport { Title = title, Columns = cols, Landscape = landscape };

        if (lines != null)
            rep.Lines.AddRange(lines);

        var sums = new decimal[cols.Length];
        var grand = new decimal[cols.Length];
        string current = null;
        bool open = false;
        int groupCount = 0;

        var sumIdx = new HashSet<int>();
        if (sumFields != null)
            for (int i = 0; i < cols.Length; i++)
                foreach (string f in sumFields)
                    if (string.Equals(cols[i].Field, f, StringComparison.OrdinalIgnoreCase)) sumIdx.Add(i);

        Action closeGroup = () =>
        {
            if (open && sumIdx.Count > 0)
            {
                var cells = new object[cols.Length];
                foreach (int i in sumIdx) cells[i] = sums[i];
                string label = subtotalLabel == null ? "Total " + current
                             : subtotalLabel.Contains("{0}") ? subtotalLabel.Replace("{0}", current) : subtotalLabel;
                rep.Rows.Add(new RkRow { Kind = "subtotal", Label = label, Cells = cells });
            }
            Array.Clear(sums, 0, sums.Length);
        };

        if (dt != null)
        {
            foreach (DataRow r in dt.Rows)
            {
                if (groupField != null)
                {
                    string g = Convert.ToString(r[groupField]) ?? "";

                    if (!open || g != current)
                    {
                        closeGroup();
                        current = g;
                        open = true;
                        groupCount++;
                        rep.Rows.Add(new RkRow { Kind = "group", Label = groupLabelPrefix + g });
                    }
                }

                var cells = new object[cols.Length];

                for (int i = 0; i < cols.Length; i++)
                {
                    object v = dt.Columns.Contains(cols[i].Field) ? r[cols[i].Field] : null;
                    cells[i] = v == DBNull.Value ? null : v;

                    if (sumIdx.Contains(i) && cells[i] != null)
                    {
                        decimal d;
                        if (decimal.TryParse(Convert.ToString(cells[i], CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out d))
                        {
                            sums[i] += d;
                            grand[i] += d;
                        }
                    }
                }

                rep.Rows.Add(new RkRow { Kind = "data", Cells = cells });
            }

            if (groupField != null)
                closeGroup();
        }

        if (sumIdx.Count > 0)
        {
            var cells = new object[cols.Length];
            foreach (int i in sumIdx) cells[i] = grand[i];
            rep.Rows.Add(new RkRow { Kind = "total", Label = totalLabel, Cells = cells });
        }

        return rep;
    }

    // ---------------------------------------------------------------- formatting

    public static string Fmt(object v, RkColumn c)
    {
        if (v == null || v == DBNull.Value)
            return "";

        try
        {
            switch (c.Kind)
            {
                case "img":
                    return "";

                // TryParse, not an exception per cell: a text value in a number column (an exception costs milliseconds, and
                // ~40 ms under a debugger, so a few thousand rows took a minute) is shown as it is
                case "num":
                    decimal n;
                    return TryDecimal(v, out n) ? n.ToString("#,##0.00;-#,##0.00", CultureInfo.InvariantCulture) : Convert.ToString(v);
                case "int":
                    decimal i;
                    return TryDecimal(v, out i) ? i.ToString("#,##0", CultureInfo.InvariantCulture) : Convert.ToString(v);
                case "date":
                    DateTime dt;
                    if (v is DateTime) return ((DateTime)v).ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture);
                    return DateTime.TryParse(Convert.ToString(v), CultureInfo.InvariantCulture, DateTimeStyles.None, out dt)
                        ? dt.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture) : Convert.ToString(v);
                default:
                    return Convert.ToString(v);
            }
        }
        catch
        {
            return Convert.ToString(v);
        }
    }

    private static bool TryDecimal(object v, out decimal d)
    {
        if (v is decimal) { d = (decimal)v; return true; }
        if (v is int) { d = (int)v; return true; }
        if (v is long) { d = (long)v; return true; }
        if (v is double) { d = (decimal)(double)v; return true; }
        return decimal.TryParse(Convert.ToString(v, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out d);
    }

    // true when the report has a valid two-row header (the band spans cover every column)
    public static bool HasBands(RkReport rep)
    {
        if (rep.Bands == null || rep.Bands.Count == 0 || rep.Columns == null) return false;
        int total = 0;
        foreach (RkBand b in rep.Bands) { if (b.Span < 1) return false; total += b.Span; }
        return total == rep.Columns.Length;
    }

    // the text of a cell, with BlankZeros: 0 -> "" in a data row, "-" in a sub-total / total row
    public static string CellText(RkReport rep, RkRow r, int i)
    {
        RkColumn c = rep.Columns[i];
        object v = r.Cells[i];
        decimal d;

        if (rep.BlankZeros && (c.Kind == "num" || c.Kind == "int") && v != null && v != DBNull.Value && TryDecimal(v, out d) && d == 0)
            return r.Kind == "data" ? "" : "-";

        return Fmt(v, c);
    }

    private static string E(string s)
    {
        return HttpUtility.HtmlEncode(s ?? "");
    }

    // ---------------------------------------------------------------- HTML (screen, print, PDF)

    public static string Css()
    {
        return @"
.rk-report{font-family:Arial,Helvetica,sans-serif;color:#1d2733;font-size:11px}
.rk-title{font-size:17px;font-weight:700;margin:0 0 2px}
.rk-line{font-size:11px;color:#455364;margin:0 0 1px}
.rk-table{width:100%;border-collapse:collapse;margin-top:8px}
.rk-table th{background:#0d1f3c;color:#fff;font-weight:700;text-align:left;padding:4px 5px;border:1px solid #0d1f3c;font-size:10.5px}
.rk-table td{padding:3px 5px;border:1px solid #d5dce5;vertical-align:top}
.rk-table .rk-n{text-align:right;white-space:nowrap}
.rk-table .rk-nw{white-space:nowrap}
.rk-table tr.rk-group td{background:#e9eef5;font-weight:700;border-color:#c5cfdb}
.rk-table tr.rk-sub td{background:#f6f8fb;font-weight:700}
.rk-table tr.rk-total td{background:#dfe7f1;font-weight:700;border-top:2px solid #0d1f3c}
.rk-table tr{page-break-inside:avoid}
.rk-table thead{display:table-header-group}
.rk-foot{margin-top:8px;font-size:9.5px;color:#6b7785}
";
    }


    private const string DefaultAvatar = "~/Images/avatar.jpg";

    private static string ToVirtual(string path)
    {
        path = path.Trim().Replace("\\", "/");

        if (path.StartsWith("~"))
            return path;

        path = path.TrimStart('/');

        // "Admin/Documents/MemberImages/..." already has the Admin folder
        if (path.StartsWith("Admin/", StringComparison.OrdinalIgnoreCase))
            return "~/" + path;

        // a few rows may be stored as "MemberImages/31/31.JPG" without "Documents/"
        if (path.StartsWith("MemberImages/", StringComparison.OrdinalIgnoreCase))
            path = "Documents/" + path;

        // normal case: "Documents/MemberImages/22/22.JPG" is relative to the Admin folder
        return "~/Admin/" + path;
    }

    private static bool FileExists(string virtualPath)
    {
        try { return File.Exists(HttpContext.Current.Server.MapPath(virtualPath)); }
        catch { return false; }
    }

    // src for a photo cell: url for the screen, embedded thumbnail for the PDF. Empty / missing photo -> default avatar.
    private static string ImgSrc(string path, bool embed)
    {
        if (!string.IsNullOrWhiteSpace(path) &&
            (path.Trim().StartsWith("http://", StringComparison.OrdinalIgnoreCase) || path.Trim().StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
            return path.Trim();

        if (!embed)
        {
            string v = string.IsNullOrWhiteSpace(path) ? DefaultAvatar : ToVirtual(path);
            if (!FileExists(v)) v = DefaultAvatar;
            return VirtualPathUtility.ToAbsolute(v);
        }

        byte[] b = ThumbBytes(path);
        return b == null ? null : "data:image/jpeg;base64," + Convert.ToBase64String(b);
    }

    // 80x80 square jpeg of the member photo, or of the default avatar when the photo is empty / missing / unreadable
    public static byte[] ThumbBytes(string path)
    {
        var candidates = new List<string>();

        if (!string.IsNullOrWhiteSpace(path) && !path.Trim().StartsWith("http", StringComparison.OrdinalIgnoreCase))
            candidates.Add(ToVirtual(path));

        candidates.Add(DefaultAvatar);

        foreach (string v in candidates)
        {
            try
            {
                string phys = HttpContext.Current.Server.MapPath(v);

                if (!File.Exists(phys))
                    continue;

                using (var ms = new MemoryStream(File.ReadAllBytes(phys)))
                using (var src = System.Drawing.Image.FromStream(ms))
                using (var bmp = new Bitmap(80, 80))
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.White);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;

                    float s = Math.Max(80f / src.Width, 80f / src.Height);
                    float w = src.Width * s, h = src.Height * s;
                    g.DrawImage(src, (80 - w) / 2, (80 - h) / 2, w, h);

                    using (var outMs = new MemoryStream())
                    {
                        bmp.Save(outMs, ImageFormat.Jpeg);
                        return outMs.ToArray();
                    }
                }
            }
            catch { /* try the next candidate */ }
        }

        return null;
    }

    // the report as an html block (no <html> tag): for the page and for print
    public static string ToHtml(RkReport rep, bool withStyle, bool embedImages = false)
    {
        var sb = new StringBuilder();

        if (withStyle)
            sb.Append("<style>").Append(Css()).Append("</style>");

        sb.Append("<div class=\"rk-report\">");
        sb.Append("<div class=\"rk-title\">").Append(E(rep.Title)).Append("</div>");

        foreach (string l in rep.Lines)
            sb.Append("<div class=\"rk-line\">").Append(E(l)).Append("</div>");

        bool cards = withStyle && rep.PhoneCards;     // screen only: the PDF and the print keep the normal table
        string headTr = cards ? "<tr class=\"mc-head\">" : "<tr>";
        sb.Append(cards ? "<table class=\"rk-table mc-cards\"><thead>" : "<table class=\"rk-table\"><thead>");

        if (HasBands(rep))
        {
            // row 1: band titles; columns without a band get one header two rows high
            sb.Append(headTr);
            int col = 0;

            foreach (RkBand b in rep.Bands)
            {
                if (string.IsNullOrEmpty(b.Label))
                    for (int k = 0; k < b.Span; k++, col++)
                        sb.Append("<th rowspan=\"2\" style=\"vertical-align:middle;text-align:center\">").Append(E(rep.Columns[col].Header)).Append("</th>");
                else
                {
                    sb.Append("<th colspan=\"").Append(b.Span).Append("\" style=\"text-align:center;border-bottom:1px solid #4a5d7a\">").Append(E(b.Label)).Append("</th>");
                    col += b.Span;
                }
            }

            sb.Append("</tr>").Append(headTr);
            col = 0;

            foreach (RkBand b in rep.Bands)
                for (int k = 0; k < b.Span; k++, col++)
                    if (!string.IsNullOrEmpty(b.Label))
                        sb.Append("<th style=\"text-align:center\">").Append(E(rep.Columns[col].Header)).Append("</th>");

            sb.Append("</tr>");
        }
        else
        {
            sb.Append(headTr);

            foreach (RkColumn c in rep.Columns)
            {
                bool right = c.Kind == "num" || c.Kind == "int";
                sb.Append("<th").Append(right ? " style=\"text-align:right\"" : "").Append(">").Append(E(c.Header)).Append("</th>");
            }

            sb.Append("</tr>");
        }

        sb.Append("</thead><tbody>");

        int n = rep.Columns.Length;

        foreach (RkRow r in rep.Rows)
        {
            if (r.Kind == "group")
            {
                sb.Append(cards ? "<tr class=\"rk-group mc-skip\"><td colspan=\"" : "<tr class=\"rk-group\"><td colspan=\"").Append(n).Append("\">").Append(E(r.Label)).Append("</td></tr>");
                continue;
            }

            string css = r.Kind == "subtotal" ? "rk-sub" : r.Kind == "total" ? "rk-total" : "";
            sb.Append("<tr class=\"").Append(css).Append("\">");

            if (r.Kind == "subtotal" || r.Kind == "total")
            {
                // the label sits in the first column that has no sum, right aligned in the last text column before the sums
                int first = n;
                for (int i = 0; i < n; i++) if (r.Cells[i] != null) { first = i; break; }
                if (first == 0) first = 1;

                // "Subtotal\tSummary for X": the first part in the first column, the rest beside it
                string[] lp = (r.Label ?? "").Split(new[] { '\t' }, 2);

                if (lp.Length == 2 && first >= 2)
                    sb.Append("<td>").Append(E(lp[0])).Append("</td><td colspan=\"").Append(first - 1)
                      .Append(r.Kind == "subtotal" ? "\" style=\"font-style:italic;font-weight:400;font-size:10px\">" : "\">").Append(E(lp[1])).Append("</td>");
                else
                    sb.Append("<td colspan=\"").Append(first).Append("\" class=\"rk-n\">").Append(E((r.Label ?? "").Replace('\t', ' '))).Append("</td>");

                for (int i = first; i < n; i++)
                {
                    string sv = CellText(rep, r, i);
                    sb.Append("<td class=\"rk-n").Append(cards && sv.Trim().Length == 0 ? " mc-empty" : "").Append("\"").Append(cards ? " data-label=\"" + E(rep.Columns[i].Header) + "\"" : "").Append(">").Append(E(sv)).Append("</td>");
                }
            }
            else
            {
                for (int i = 0; i < n; i++)
                {
                    RkColumn c = rep.Columns[i];

                    if (c.Kind == "img")
                    {
                        string src = ImgSrc(Convert.ToString(r.Cells[i]), embedImages);

                        if (src == null)
                            sb.Append(cards ? "<td class=\"mc-empty\"></td>" : "<td></td>");
                        else
                            sb.Append(cards ? "<td class=\"mc-img\" style=\"text-align:center\"><img src=\"" : "<td style=\"text-align:center\"><img src=\"").Append(HttpUtility.HtmlAttributeEncode(src))
                             .Append("\" style=\"width:40px;height:40px;border-radius:50%;object-fit:cover\" /></td>");

                        continue;
                    }

                    bool right = c.Kind == "num" || c.Kind == "int";
                    string cls = right ? "rk-n" : (c.NoWrap || c.Kind == "date") ? "rk-nw" : "";
                    string txt = CellText(rep, r, i);

                    if (cards)
                    {
                        double w;
                        if (c.Kind == "text" && double.TryParse(c.Width, NumberStyles.Any, CultureInfo.InvariantCulture, out w) && w >= 24) cls += " mc-full";     // wide text column (narration, names): label above
                        if (txt.Trim().Length == 0) cls += " mc-empty";
                        if (c.PhoneHide) cls += " mc-empty";
                    }

                    cls = cls.Trim();
                    sb.Append("<td").Append(cls.Length > 0 ? " class=\"" + cls + "\"" : "").Append(cards ? " data-label=\"" + E(c.Header) + "\"" : "").Append(">").Append(E(txt)).Append("</td>");
                }
            }

            sb.Append("</tr>");
        }

        sb.Append("</tbody></table>");
        sb.Append("<div class=\"rk-foot\">Printed on ").Append(DateTime.Now.ToString("dd-MMM-yyyy HH:mm", CultureInfo.InvariantCulture)).Append("</div>");
        sb.Append("</div>");

        return sb.ToString();
    }

    // ---------------------------------------------------------------- PDF

    public static byte[] ToPdf(RkReport rep)
    {
        string html = "<!DOCTYPE html><html><head><meta charset=\"utf-8\" /><style>body{margin:0;padding:0;background:#fff}" + Css() +
                     "</style></head><body>" + ToHtml(rep, false, true) + "</body></html>";

        var converter = new HtmlToPdf();
        converter.Options.PdfPageSize = PdfPageSize.A4;
        converter.Options.PdfPageOrientation = rep.Landscape ? PdfPageOrientation.Landscape : PdfPageOrientation.Portrait;
        converter.Options.MarginTop = 20;
        converter.Options.MarginBottom = 10;
        converter.Options.MarginLeft = 20;
        converter.Options.MarginRight = 20;
        converter.Options.WebPageWidth = rep.Landscape ? 1120 : 780;
        converter.Options.AutoFitWidth = HtmlToPdfPageFitMode.ShrinkOnly;

        // "Page 1 of 5" centred at the bottom of every page
        converter.Options.DisplayFooter = true;
        converter.Footer.Height = 26;
        var pageNo = new PdfTextSection(0, 6, "Page {page_number} of {total_pages}", new System.Drawing.Font("Arial", 11, System.Drawing.FontStyle.Bold));
        pageNo.HorizontalAlign = PdfTextHorizontalAlign.Center;
        converter.Footer.Add(pageNo);

        PdfDocument doc = converter.ConvertHtmlString(html);

        try
        {
            return doc.Save();
        }
        finally
        {
            doc.Close();
        }
    }

    // ---------------------------------------------------------------- send a file to the browser

    public static void Send(HttpResponse response, byte[] data, string contentType, string fileName)
    {
        response.Clear();
        response.ContentType = contentType;
        response.AddHeader("Content-Disposition", "attachment; filename=\"" + HttpUtility.UrlPathEncode(fileName.Replace("\"", "")) + "\"");
        response.BinaryWrite(data);
        response.End();
    }

}
