using System;
using System.Data;
using System.Globalization;
using System.Web;

// WhatsApp History: every message sent through clsWhatsApp is written to tb_whatsapp_history (Global.asax sets
// clsWhatsApp.Logger = clsWhatsAppHistory.Add); Admin\WhatsAppHistory.aspx reads it.
// Class -> stored procedures tb_whatsapp_history_ins / _sel / _lists (SQL\whatsapp_history.sql).
public class clsWhatsAppHistory : cls_Database
{
    public string CompanyId { get; set; }
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public string Tag { get; set; }
    public string Status { get; set; }
    public string User { get; set; }
    public string Search { get; set; }
    public int Top { get; set; } = 500;

    private static string Sql(string s)
    {
        return s == null ? "NULL" : "N'" + s.Replace("'", "''") + "'";
    }

    private static string D(DateTime? d)
    {
        return d.HasValue ? modGeneral.gFixQuotes(d.Value.ToString("yyyy-MM-dd")) : "NULL";
    }

    private static string Trunc(string s, int n)
    {
        if (s == null) return null;
        return s.Length <= n ? s : s.Substring(0, n);
    }

    // the logger of clsWhatsApp; never throws
    public static void Add(WaLogEntry e)
    {
        try
        {
            var ctx = HttpContext.Current;
            string user = "", ip = "", company = "";
            if (ctx != null && ctx.Session != null)
            {
                user = Convert.ToString(ctx.Session["UserName"]);
                company = Convert.ToString(ctx.Session["CompanyId"]);
            }
            if (ctx != null && ctx.Request != null)
            {
                try { ip = ctx.Request.UserHostAddress; } catch { }
            }

            int mid;
            string memberSql = int.TryParse(e.MemberId, out mid) && mid > 0 ? mid.ToString(CultureInfo.InvariantCulture) : "NULL";

            var db = new clsWhatsAppHistory();
            db.Execute("exec tb_whatsapp_history_ins"
                + " @CompanyId=" + modGeneral.gFixQuotes(company)
                + ",@Tag=" + Sql(string.IsNullOrWhiteSpace(e.Tag) ? "WhatsApp" : Trunc(e.Tag, 60))
                + ",@ToPhone=" + Sql(Trunc(e.Phone, 40))
                + ",@MessageType=" + Sql(Trunc(e.MessageType, 20))
                + ",@TemplateName=" + Sql(Trunc(e.TemplateName, 120))
                + ",@BodyText=" + Sql(e.Body)
                + ",@Status=" + modGeneral.gFixQuotes(e.Status)
                + ",@ErrorMessage=" + Sql(Trunc(e.Error, 1000))
                + ",@ApiMessageId=" + Sql(Trunc(e.MessageId, 200))
                + ",@MemberId=" + memberSql
                + ",@SentByUser=" + Sql(Trunc(user, 100))
                + ",@ClientIP=" + modGeneral.gFixQuotes(ip)
                + ",@HttpStatus=" + e.HttpStatus
                + ",@DurationMs=" + (int)Math.Min(e.DurationMs, int.MaxValue));
            db.CloseDatabase();
        }
        catch
        {
            // ignored on purpose
        }
    }

    public bool Load(ref DataSet ds)
    {
        try
        {
            return GetDataSet(ref ds, "exec tb_whatsapp_history_sel"
                + " @CompanyId=" + modGeneral.gFixQuotes(CompanyId)
                + ",@DateFrom=" + D(DateFrom)
                + ",@DateTo=" + D(DateTo)
                + ",@Tag=" + modGeneral.gFixQuotes(Tag)
                + ",@Status=" + modGeneral.gFixQuotes(Status)
                + ",@User=" + Sql(string.IsNullOrWhiteSpace(User) ? null : User)
                + ",@Search=" + Sql(string.IsNullOrWhiteSpace(Search) ? null : Search.Trim())
                + ",@Top=" + Top);
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }

    // table 0: tags with counts, table 1: users with counts (for the period)
    public bool LoadLists(ref DataSet ds)
    {
        try
        {
            return GetDataSet(ref ds, "exec tb_whatsapp_history_lists"
                + " @CompanyId=" + modGeneral.gFixQuotes(CompanyId)
                + ",@DateFrom=" + D(DateFrom)
                + ",@DateTo=" + D(DateTo));
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }
}
