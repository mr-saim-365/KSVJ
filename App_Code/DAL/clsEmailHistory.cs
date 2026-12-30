using System;
using System.Data;
using System.Globalization;
using System.Web;

// Email History: every email the website sends is written to tb_email_history (clsSendImplicitSslEmail.SendEmail calls Add);
// Admin\EmailHistory.aspx reads it. Class -> stored procedures tb_email_history_ins / _sel / _lists / _body (SQL\email_history.sql).
public class clsEmailHistory : cls_Database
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

    // Writes one history row. Never throws: a logging problem must never stop an email (or the page that sent it).
    public static void Add(string tag, string toAddress, string ccAddress, string subject, string bodyHtml, string status, string error,
                           string memberId, bool hasAttachment, int attempts, long durationMs, string messageId)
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
            string memberSql = int.TryParse(memberId, out mid) && mid > 0 ? mid.ToString(CultureInfo.InvariantCulture) : "NULL";

            var db = new clsEmailHistory();
            db.Execute("exec tb_email_history_ins"
                + " @CompanyId=" + modGeneral.gFixQuotes(company)
                + ",@Tag=" + Sql(string.IsNullOrWhiteSpace(tag) ? "Email" : Trunc(tag, 60))
                + ",@ToAddress=" + Sql(Trunc(toAddress, 300))
                + ",@CcAddress=" + Sql(Trunc(ccAddress, 300))
                + ",@Subject=" + Sql(Trunc(subject, 300))
                + ",@BodyHtml=" + Sql(bodyHtml)
                + ",@Status=" + modGeneral.gFixQuotes(status)
                + ",@ErrorMessage=" + Sql(Trunc(error, 1000))
                + ",@MemberId=" + memberSql
                + ",@SentByUser=" + Sql(Trunc(user, 100))
                + ",@ClientIP=" + modGeneral.gFixQuotes(ip)
                + ",@Attempts=" + attempts
                + ",@DurationMs=" + (int)Math.Min(durationMs, int.MaxValue)
                + ",@HasAttachment=" + (hasAttachment ? "1" : "0")
                + ",@MessageId=" + Sql(Trunc(messageId, 200)));
            db.CloseDatabase();
        }
        catch
        {
            // ignored on purpose
        }
    }

    // an email that was never handed to the mail server (no address, switched off, ...): logged with the reason
    public static void NotSent(string tag, string toAddress, string subject, string reason, string memberId)
    {
        Add(tag, toAddress ?? "", "", subject, "", "Not sent", reason, memberId, false, 0, 0, "");
    }

    private static string Trunc(string s, int n)
    {
        if (s == null) return null;
        return s.Length <= n ? s : s.Substring(0, n);
    }

    // the emails of the filter (newest first)
    public bool Load(ref DataSet ds)
    {
        try
        {
            return GetDataSet(ref ds, "exec tb_email_history_sel"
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
            return GetDataSet(ref ds, "exec tb_email_history_lists"
                + " @CompanyId=" + modGeneral.gFixQuotes(CompanyId)
                + ",@DateFrom=" + D(DateFrom)
                + ",@DateTo=" + D(DateTo));
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool LoadBody(int emailId, ref DataSet ds)
    {
        try
        {
            return GetDataSet(ref ds, "exec tb_email_history_body @EmailId=" + emailId);
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }
}
