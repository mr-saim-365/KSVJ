using System;
using System.Collections;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Web.SessionState;

// Cheque printing. Pages Admin/ChequeLayout.aspx and Admin/ChequePrint.aspx -> this class -> sp_Cheque_* (SQL\cheque_print.sql).
// The PDF itself is made by ChequePdf.cs.
public class clsChequePrint : cls_Database
{
    public string CompanyId { get; set; }
    public string UserName { get; set; }

    // staff whose role has the menu entry (checked on every request, not only in the menu)
    public static bool RoleHas(HttpSessionState session, string page)
    {
        string member = Convert.ToString(session["MemberId"]), user = Convert.ToString(session["UserId"]);
        if (user == "" || user == "0" || (member != "" && member != "0")) return false;

        var role = new clsRoleType { RoleId = Convert.ToString(session["RoleId"]), CompanyID = Convert.ToString(session["CompanyId"]) };
        var ds = new DataSet();
        if (!role.GetRole(ref ds) || ds.Tables.Count == 0) return false;

        foreach (DataRow r in ds.Tables[0].Rows)
            if (string.Equals(Convert.ToString(r["ForMenu"]).Trim(), page, StringComparison.OrdinalIgnoreCase))
                return true;
        return false;
    }

    // ---------------------------------------------------------------- layouts and printers

    // 1 = bank accounts, 2 = the layout of this bank, 3 = printers
    public bool LoadLayout(string bankAccountId, ref DataSet ds)
    {
        return Read("exec sp_Cheque_Layout_Get @CompanyID, @Bank", new Hashtable { { "@Bank", bankAccountId ?? "" } }, 3, ref ds);
    }

    public bool SaveLayout(string bankAccountId, ChequeLayout lay, bool ready)
    {
        return Write("exec sp_Cheque_Layout_Save @CompanyID, @Bank, @W, @H, @Fields, @Ready, @User", new Hashtable
        {
            { "@Bank", bankAccountId }, { "@W", lay.Width }, { "@H", lay.Height }, { "@Fields", lay.ToJson() }, { "@Ready", ready }, { "@User", UserName ?? "" }
        });
    }

    // the picture of the empty cheque (background of the layout page)
    public bool SaveScan(string bankAccountId, byte[] jpeg)
    {
        return Write("exec sp_Cheque_Layout_Image @CompanyID, @Bank, @Scan", new Hashtable { { "@Bank", bankAccountId }, { "@Scan", jpeg } });
    }

    public bool SavePrinter(ref int printerId, string name, ChequePrinter p)
    {
        var ds = new DataSet();
        if (!Read("exec sp_Cheque_Printer_Save @CompanyID, @Id, @Name, @Mode, @Turn, @X, @Y", new Hashtable
            { { "@Id", printerId }, { "@Name", name }, { "@Mode", p.PageMode }, { "@Turn", p.Turn }, { "@X", p.ShiftX }, { "@Y", p.ShiftY } }, 1, ref ds))
            return false;
        printerId = Convert.ToInt32(ds.Tables[0].Rows[0][0]);
        return true;
    }

    public bool DeletePrinter(int printerId)
    {
        return Write("exec sp_Cheque_Printer_Delete @CompanyID, @Id", new Hashtable { { "@Id", printerId } });
    }

    public static ChequePrinter PrinterFrom(DataRow r)
    {
        return new ChequePrinter
        {
            PageMode = Convert.ToString(r["PageMode"]), Turn = Convert.ToInt32(r["Turn"]),
            ShiftX = Convert.ToDecimal(r["ShiftX"]), ShiftY = Convert.ToDecimal(r["ShiftY"])
        };
    }

    // checks that the upload is a picture and saves it again as a JPEG of a reasonable size; dpi = the scan resolution in the file
    public static byte[] ReadScan(Stream upload, out string size)
    {
        size = "";
        try
        {
            using (Image img = Image.FromStream(upload))
            {
                if (img.Width > 12000 || img.Height > 12000) throw new ArgumentException("The picture is too large.");
                if (img.HorizontalResolution >= 150 && img.VerticalResolution >= 150)
                    size = Math.Round(img.Width / img.HorizontalResolution * 25.4, 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + " x "
                         + Math.Round(img.Height / img.VerticalResolution * 25.4, 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + " mm";

                int w = Math.Min(img.Width, 1800), h = Math.Max(1, (int)Math.Round(img.Height * (double)w / img.Width));
                using (var bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb))
                using (Graphics g = Graphics.FromImage(bmp))
                using (var ms = new MemoryStream())
                {
                    g.Clear(Color.White);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(img, 0, 0, w, h);
                    bmp.Save(ms, ImageFormat.Jpeg);
                    return ms.ToArray();
                }
            }
        }
        catch (ArgumentException ex)
        {
            throw new ArgumentException(ex.Message == "The picture is too large." ? ex.Message : "Choose a picture file (JPG or PNG).");
        }
        catch (OutOfMemoryException) { throw new ArgumentException("Choose a picture file (JPG or PNG)."); }
    }

    // ---------------------------------------------------------------- printing

    // 1 = voucher, 2 = its cheques, 3 = earlier prints, 4 = payee names used before
    public bool LoadCheques(long voucherId, ref DataSet ds)
    {
        return Read("exec sp_Cheque_List @CompanyID, @Id", new Hashtable { { "@Id", voucherId } }, 4, ref ds);
    }

    // last check in the database, and the history row. Answers OK / PRINTED / CHANGED / NOTREADY / BUSY, or "" with ErrMessage
    public string Start(long voucherId, string chequeNo, ChequeText t, string reason)
    {
        var ds = new DataSet();
        return Read("exec sp_Cheque_Print_Start @CompanyID, @Id, @No, @Date, @Amount, @Payee, @Crossed, @Reason, @User", new Hashtable
        {
            { "@Id", voucherId }, { "@No", chequeNo }, { "@Date", t.Date }, { "@Amount", t.Amount }, { "@Payee", t.Payee }, { "@Crossed", t.Crossed },
            { "@Reason", reason ?? "" }, { "@User", UserName ?? "" }
        }, 1, ref ds) ? Convert.ToString(ds.Tables[0].Rows[0][0]) : "";
    }

    // the finished PDF waits in the session of this user until the page shows it (Admin/ChequeFile.ashx); only the last one is kept
    public static string Keep(HttpSessionState session, byte[] pdf)
    {
        string token = Guid.NewGuid().ToString("N");
        session["ChequePdfToken"] = token;
        session["ChequePdfBytes"] = pdf;
        return token;
    }

    // ----------------------------------------------------------------

    private bool Read(string sql, Hashtable p, int tables, ref DataSet ds)
    {
        p["@CompanyID"] = CompanyId ?? "";
        try
        {
            if (!GetDataSet(ref ds, sql, p)) return false;
            if (ds.Tables.Count >= tables) return true;
            ErrMessage = "No answer from the database.";
            return false;
        }
        finally { CloseDatabase(); }
    }

    private bool Write(string sql, Hashtable p)
    {
        p["@CompanyID"] = CompanyId ?? "";
        try { return Execute(sql, p); }
        finally { CloseDatabase(); }
    }
}
