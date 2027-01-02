using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

// Cheque printing: writes the cheque text on a PDF page at exact positions.
// Every position is in millimetres from the top-left corner of the cheque; Y is the line the writing sits on.
// The PDF is written here directly (one page, one standard font), so no PDF library is needed.
// Only the text is printed (the bank's paper has the rest). Used by Admin/ChequeLayout.aspx (test) and Admin/ChequePrint.aspx.

public class ChequeField
{
    public bool on { get; set; }
    public decimal x { get; set; }
    public decimal y { get; set; }
    public decimal w { get; set; }          // the room on the cheque: longer text is made smaller
    public decimal size { get; set; }       // points
    public decimal pitch { get; set; }      // date only: from one box to the next (0 = no boxes, printed as dd-MM-yyyy)
    public decimal gap { get; set; }        // date only: extra space after the day and after the month
}

public class ChequeLayout
{
    public static readonly string[] Names = { "date", "payee", "words1", "words2", "figures", "crossing" };

    public decimal Width { get; set; }
    public decimal Height { get; set; }
    public Dictionary<string, ChequeField> Fields { get; set; }

    // example numbers to start from; every bank is different, so they must be set from the real cheque
    public static ChequeLayout Example()
    {
        return new ChequeLayout
        {
            Width = 180, Height = 80,
            Fields = new Dictionary<string, ChequeField>
            {
                { "date", new ChequeField { on = true, x = 130, y = 15, size = 11, pitch = 5 } },
                { "payee", new ChequeField { on = true, x = 25, y = 28, w = 140, size = 11 } },
                { "words1", new ChequeField { on = true, x = 30, y = 40, w = 95, size = 11 } },
                { "words2", new ChequeField { on = true, x = 10, y = 50, w = 115, size = 11 } },
                { "figures", new ChequeField { on = true, x = 135, y = 46, w = 38, size = 12 } },
                { "crossing", new ChequeField { on = true, x = 8, y = 12, w = 40, size = 9 } }
            }
        };
    }

    // reads and checks the layout; a problem is an ArgumentException with a message for the screen
    public static ChequeLayout Parse(decimal width, decimal height, string json)
    {
        if (width < 100 || width > 297) throw new ArgumentException("The cheque width must be between 100 and 297 mm.");
        if (height < 50 || height > 210) throw new ArgumentException("The cheque height must be between 50 and 210 mm.");

        Dictionary<string, ChequeField> f = null;
        try { f = new JavaScriptSerializer().Deserialize<Dictionary<string, ChequeField>>(json ?? ""); }
        catch (Exception) { }
        if (f == null) throw new ArgumentException("The positions could not be read. Check that every box has a number.");

        foreach (string n in Names)
        {
            ChequeField p;
            if (!f.TryGetValue(n, out p) || p == null) throw new ArgumentException("The position of \"" + n + "\" is missing.");
            if (!p.on)
            {
                if (n == "words2" || n == "crossing") continue;
                throw new ArgumentException("\"" + n + "\" must be printed on the cheque.");
            }
            if (p.x < 0 || p.x > width || p.y < 0 || p.y > height) throw new ArgumentException("\"" + n + "\" is outside the cheque.");
            if (p.size < 6 || p.size > 20) throw new ArgumentException("The text size of \"" + n + "\" must be between 6 and 20.");
            if (n == "date")
            {
                if (p.pitch < 0 || p.pitch > 15 || p.gap < 0 || p.gap > 15) throw new ArgumentException("The date box step and gap must be between 0 and 15 mm.");
                if (p.x + 8 * p.pitch + 2 * p.gap > width) throw new ArgumentException("The date boxes go outside the cheque.");
            }
            else if (p.w < 10 || p.x + p.w > width) throw new ArgumentException("The width of \"" + n + "\" must be at least 10 mm and stay inside the cheque.");
        }

        return new ChequeLayout { Width = width, Height = height, Fields = f };
    }

    public string ToJson() { return new JavaScriptSerializer().Serialize(Fields); }
}

public class ChequePrinter
{
    public string PageMode = "cheque";      // cheque, A4L, A4C, A4R
    public int Turn;                        // 0, 90 (clockwise), 270
    public decimal ShiftX, ShiftY;          // mm, as seen on the cheque: + = right, + = down

    public void Check()
    {
        if (Array.IndexOf(new[] { "cheque", "A4L", "A4C", "A4R" }, PageMode) < 0) throw new ArgumentException("Choose the paper.");
        if (Turn != 0 && Turn != 90 && Turn != 270) throw new ArgumentException("Choose the direction.");
        if (Math.Abs(ShiftX) > 50 || Math.Abs(ShiftY) > 50) throw new ArgumentException("The correction can be at most 50 mm.");
    }
}

public class ChequeText
{
    public DateTime Date;
    public string Payee;
    public decimal Amount;
    public bool Crossed;

    // "Rupees" is already printed on the cheque
    public string Words
    {
        get
        {
            string s = VoucherPrintHtml.InWords(Amount);
            return s.StartsWith("Rupees ") ? s.Substring(7) : s;
        }
    }

    // the stars stop anybody adding a digit in front
    public string Figures
    {
        get
        {
            return "**" + (Amount == Math.Truncate(Amount) ? Amount.ToString("#,##0", CultureInfo.InvariantCulture) + "/-"
                                                            : Amount.ToString("#,##0.00", CultureInfo.InvariantCulture));
        }
    }
}

public static class ChequePdf
{
    private const double SmallestSize = 7;
    private static double Pt(decimal mm) { return (double)(mm * 72m / 25.4m); }
    private static string N(double v) { return v.ToString("0.###", CultureInfo.InvariantCulture) + " "; }

    public static byte[] Build(ChequeLayout lay, ChequePrinter prn, ChequeText text, bool test)
    {
        prn.Check();

        if (text.Amount <= 0) throw new ArgumentException("The amount must be more than zero.");

        string payee = (text.Payee ?? "").Trim();
        if (payee.Length == 0) throw new ArgumentException("Enter the payee name.");
        foreach (char c in payee)
            if (c < 32 || c > 255 || (c > 126 && c < 161)) throw new ArgumentException("Write the payee name in English letters.");

        bool side = prn.Turn != 0;
        decimal boxW = side ? lay.Height : lay.Width, boxH = side ? lay.Width : lay.Height;     // the cheque as it lies on the page
        decimal pageW = boxW, pageH = boxH, left = 0;

        if (prn.PageMode != "cheque")
        {
            pageW = 210; pageH = 297;
            if (boxW > pageW || boxH > pageH) throw new ArgumentException("The cheque does not fit on A4 in this direction. Turn it sideways.");
            left = prn.PageMode == "A4C" ? (pageW - boxW) / 2 : prn.PageMode == "A4R" ? pageW - boxW : 0;
        }

        var cb = new StringBuilder("q\n");

        // from now on the drawing is in cheque coordinates (points, origin bottom-left of the cheque)
        if (prn.Turn == 90) cb.Append("0 -1 1 0 ").Append(N(Pt(left))).Append(N(Pt(pageH)));
        else if (prn.Turn == 270) cb.Append("0 1 -1 0 ").Append(N(Pt(left + lay.Height))).Append(N(Pt(pageH - lay.Width)));
        else cb.Append("1 0 0 1 ").Append(N(Pt(left))).Append(N(Pt(pageH - lay.Height)));

        cb.Append("cm\n1 0 0 1 ").Append(N(Pt(prn.ShiftX))).Append(N(-Pt(prn.ShiftY))).Append("cm\n");

        Date(cb, lay, text.Date);
        Line(cb, lay, "payee", payee);
        Words(cb, lay, text.Words);
        Line(cb, lay, "figures", text.Figures);
        if (text.Crossed) Crossing(cb, lay);
        if (test) TestMarks(cb, lay);

        return Pdf(cb.Append("Q").ToString(), Pt(pageW), Pt(pageH));
    }

    // ---------------------------------------------------------------- what is written on the cheque

    private static void Line(StringBuilder cb, ChequeLayout lay, string name, string s)
    {
        ChequeField f = lay.Fields[name];
        double size = Fit(s, (double)f.size, f.w);
        if (size == 0) throw new ArgumentException(name == "payee" ? "The payee name is too long for this cheque." : "The amount is too long for its box on this cheque.");
        Put(cb, size, lay, s, false, f.x, f.y);
    }

    private static void Date(StringBuilder cb, ChequeLayout lay, DateTime d)
    {
        ChequeField f = lay.Fields["date"];

        if (f.pitch == 0)
        {
            Put(cb, (double)f.size, lay, d.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture), false, f.x, f.y);
            return;
        }

        string s = d.ToString("ddMMyyyy", CultureInfo.InvariantCulture);
        for (int i = 0; i < 8; i++)
            Put(cb, (double)f.size, lay, s.Substring(i, 1), true, f.x + f.pitch * i + f.pitch / 2 + f.gap * (i >= 4 ? 2 : i >= 2 ? 1 : 0), f.y);
    }

    // the amount in words on one or two lines, both in the same size
    private static void Words(StringBuilder cb, ChequeLayout lay, string s)
    {
        ChequeField a = lay.Fields["words1"], b = lay.Fields["words2"];
        string[] words = s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

        for (double size = (double)a.size; size >= Math.Min(SmallestSize, (double)a.size); size -= 0.25)
        {
            string first = "";
            int i = 0;
            while (i < words.Length && TextWidth((first + " " + words[i]).Trim(), size) <= Pt(a.w))
                first = (first + " " + words[i++]).Trim();

            string second = string.Join(" ", words, i, words.Length - i);
            if (second.Length > 0 && (first.Length == 0 || !b.on || TextWidth(second, size) > Pt(b.w))) continue;

            Put(cb, size, lay, first, false, a.x, a.y);
            if (second.Length > 0) Put(cb, size, lay, second, false, b.x, b.y);
            return;
        }

        throw new ArgumentException("The amount in words does not fit on this cheque. Make its lines wider or the text smaller on the Cheque Layout page.");
    }

    private static void Crossing(StringBuilder cb, ChequeLayout lay)
    {
        ChequeField f = lay.Fields["crossing"];
        if (!f.on) throw new ArgumentException("This bank's layout has no place for \"A/C PAYEE ONLY\". Turn it on, on the Cheque Layout page.");

        const string s = "A/C PAYEE ONLY";
        double size = Fit(s, (double)f.size, f.w);
        if (size == 0) size = Math.Min(SmallestSize, (double)f.size);
        Put(cb, size, lay, s, false, f.x, f.y);

        double x = Pt(f.x), y = Pt(lay.Height - f.y), w = TextWidth(s, size);
        cb.Append("0.8 w\n");
        Rule(cb, x - 2, y + size * 0.95, x + w + 2, y + size * 0.95);
        Rule(cb, x - 2, y - size * 0.35, x + w + 2, y - size * 0.35);
    }

    // plain paper test only: the edge of the cheque, and a line to check the print scale
    private static void TestMarks(StringBuilder cb, ChequeLayout lay)
    {
        cb.Append("0.4 w 0 0 ").Append(N(Pt(lay.Width))).Append(N(Pt(lay.Height))).Append("re S\n");

        decimal x = (lay.Width - 80) / 2;
        Rule(cb, Pt(x), Pt(5), Pt(x + 80), Pt(5));
        Rule(cb, Pt(x), Pt(3.5m), Pt(x), Pt(6.5m));
        Rule(cb, Pt(x + 80), Pt(3.5m), Pt(x + 80), Pt(6.5m));
        Put(cb, 7, lay, "TEST - this line must measure 80 mm", true, lay.Width / 2, lay.Height - 6.5m);
    }

    // ---------------------------------------------------------------- drawing

    private static void Put(StringBuilder cb, double size, ChequeLayout lay, string s, bool centre, decimal x, decimal y)
    {
        cb.Append("BT /F1 ").Append(N(size)).Append("Tf ").Append(N(Pt(x) - (centre ? TextWidth(s, size) / 2 : 0))).Append(N(Pt(lay.Height - y)))
          .Append("Td (").Append(s.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)")).Append(") Tj ET\n");
    }

    private static void Rule(StringBuilder cb, double x1, double y1, double x2, double y2)
    {
        cb.Append(N(x1)).Append(N(y1)).Append("m ").Append(N(x2)).Append(N(y2)).Append("l S\n");
    }

    // the largest size, from the wanted one down to 7, at which the text fits; 0 = it does not fit
    private static double Fit(string s, double size, decimal w)
    {
        if (TextWidth(s, size) <= Pt(w)) return size;
        for (; size >= SmallestSize; size -= 0.25)
            if (TextWidth(s, size) <= Pt(w)) return size;
        return 0;
    }

    private static double TextWidth(string s, double size) { return s.Sum(c => Widths[c - 32]) * size / 1000; }

    // Helvetica Bold: width of the characters 32 to 255, in 1/1000 of the text size
    private static readonly int[] Widths =
    {
        278, 333, 474, 556, 556, 889, 722, 238, 333, 333, 389, 584, 278, 333, 278, 278, 556, 556, 556, 556, 556, 556, 556, 556, 556, 556, 333, 333, 584, 584, 584, 611,
        975, 722, 722, 722, 722, 667, 611, 778, 722, 278, 556, 722, 611, 833, 722, 778, 667, 778, 722, 667, 611, 722, 667, 944, 667, 667, 611, 333, 278, 333, 584, 556,
        333, 556, 611, 556, 611, 556, 333, 611, 611, 278, 278, 556, 278, 889, 611, 611, 611, 611, 389, 556, 333, 611, 556, 778, 556, 556, 500, 389, 280, 389, 584, 0,
        0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
        278, 333, 556, 556, 556, 556, 280, 556, 333, 737, 370, 556, 584, 333, 737, 333, 400, 584, 333, 333, 333, 611, 556, 278, 333, 333, 365, 556, 834, 834, 834, 611,
        722, 722, 722, 722, 722, 722, 1000, 722, 667, 667, 667, 667, 278, 278, 278, 278, 722, 722, 778, 778, 778, 778, 778, 584, 778, 722, 722, 722, 722, 667, 667, 611,
        556, 556, 556, 556, 556, 556, 889, 556, 556, 556, 556, 556, 278, 278, 278, 278, 611, 611, 611, 611, 611, 611, 611, 584, 611, 611, 611, 611, 611, 556, 611, 556
    };

    // the file: catalog (with "print at actual size"), page, font, content
    private static byte[] Pdf(string content, double w, double h)
    {
        string[] objects =
        {
            "<</Type/Catalog/Pages 2 0 R/ViewerPreferences<</PrintScaling/None>>>>",
            "<</Type/Pages/Kids[3 0 R]/Count 1>>",
            "<</Type/Page/Parent 2 0 R/MediaBox[0 0 " + N(w) + N(h) + "]/Resources<</Font<</F1 4 0 R>>>>/Contents 5 0 R>>",
            "<</Type/Font/Subtype/Type1/BaseFont/Helvetica-Bold/Encoding/WinAnsiEncoding>>",
            "<</Length " + content.Length + ">>\nstream\n" + content + "\nendstream"
        };

        var sb = new StringBuilder("%PDF-1.6\n");
        var at = new List<int>();

        for (int i = 0; i < objects.Length; i++)
        {
            at.Add(sb.Length);
            sb.Append(i + 1).Append(" 0 obj\n").Append(objects[i]).Append("\nendobj\n");
        }

        int xref = sb.Length;
        sb.Append("xref\n0 ").Append(objects.Length + 1).Append("\n0000000000 65535 f \n");
        foreach (int p in at) sb.Append(p.ToString("0000000000", CultureInfo.InvariantCulture)).Append(" 00000 n \n");
        sb.Append("trailer\n<</Size ").Append(objects.Length + 1).Append("/Root 1 0 R>>\nstartxref\n").Append(xref).Append("\n%%EOF");

        return Encoding.GetEncoding(28591).GetBytes(sb.ToString());        // one character = one byte
    }
}
