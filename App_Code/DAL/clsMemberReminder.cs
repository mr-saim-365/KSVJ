using System;
using System.Collections;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.Hosting;

// Dues Reminders: members with unpaid monthly fee and the reminder email to them.
// Admin\DuesReminders.aspx -> this class -> sp_tb_member_reminder_sel / _start / _finish / _log (SQL\dues_reminder.sql).
// Every mail also goes into the Email History (tag "Dues Reminder" or "Dues Reminder Test").
// Web.config DuesReminder_Live: only "true" sends to members; anything else = test mode (mail goes to the typed address only).
public class clsMemberReminder : cls_Database
{
    public const int DaysBetween = 15;      // a member is not reminded again within this many days

    public string CompanyId { get; set; }

    public static bool IsLive
    {
        get { return string.Equals((ConfigurationManager.AppSettings["DuesReminder_Live"] ?? "").Trim(), "true", StringComparison.OrdinalIgnoreCase); }
    }

    // one address only: a list ("a@x.com, b@x.com") is refused, the mail class would send it to all of them
    public static bool ValidEmail(string mail)
    {
        return Regex.IsMatch((mail ?? "").Trim(), "^[^@\\s,;<>\"]+@[^@\\s,;<>\"]+\\.[^@\\s,;<>\".]+$");
    }

    // members with dues; memberId > 0 = that member only
    public bool LoadMembers(int memberId, ref DataSet ds)
    {
        try
        {
            return GetDataSet(ref ds, "exec sp_tb_member_reminder_sel @CompanyID=@C, @MemberID=@M",
                new Hashtable { { "@C", CompanyId ?? "" }, { "@M", memberId > 0 ? (object)memberId : DBNull.Value } });
        }
        finally { CloseDatabase(); }
    }

    public bool LoadLog(ref DataSet ds)
    {
        try
        {
            return GetDataSet(ref ds, "exec sp_tb_member_reminder_log @CompanyID=@C", new Hashtable { { "@C", CompanyId ?? "" } });
        }
        finally { CloseDatabase(); }
    }

    // members with an online payment (Pay Now) that the office has not approved yet; null = could not be checked (see ErrMessage)
    public HashSet<string> WaitingPayments()
    {
        var ids = new HashSet<string>();
        int read = 0;

        for (int page = 1; page <= 200; page++)
        {
            var obj = new clsMemberOnlinePayment();
            var ds = new DataSet();

            if (!obj.LoadPage("Waiting", "", page, 50, ref ds) || ds.Tables.Count == 0)
            {
                ErrMessage = "The waiting online payments could not be checked. " + obj.ErrMessage;
                return null;
            }

            DataTable dt = ds.Tables[0];
            if (dt.Rows.Count == 0) return ids;

            foreach (DataRow r in dt.Rows) ids.Add(Convert.ToString(r["MemberID"]));

            read += dt.Rows.Count;
            if (read >= Convert.ToInt32(dt.Rows[0]["TotalCount"])) return ids;
        }

        ErrMessage = "The waiting online payments could not be checked: there are too many.";
        return null;
    }

    // Sends the reminder to the member. Returns "" when sent, otherwise the reason. failed = the mail server refused it
    // (not a member that was skipped). The database checks the dues and the last reminder again before anything is sent.
    public string SendToMember(int memberId, string user, out bool failed)
    {
        failed = false;
        if (!IsLive) return "test mode is on";

        var ds = new DataSet();
        try
        {
            if (!GetDataSet(ref ds, "exec sp_tb_member_reminder_start @CompanyID=@C, @MemberID=@M, @Channel='Email', @Days=@D, @SentByUser=@U",
                    new Hashtable { { "@C", CompanyId ?? "" }, { "@M", memberId }, { "@D", DaysBetween }, { "@U", Cut(user, 100) } })
                || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
            {
                failed = true;
                return "database: " + ErrMessage;
            }
        }
        finally { CloseDatabase(); }

        DataRow r = ds.Tables[0].Rows[0];

        switch (Convert.ToString(r["Result"]))
        {
            case "OK": break;
            case "NODUES": return "no dues any more";
            case "NOEMAIL": return "no email address";
            case "RECENT": return "already reminded in the last " + DaysBetween + " days";
            default: return "another user is sending to this member";
        }

        int id = Convert.ToInt32(r["ReminderId"]);
        string to = Convert.ToString(r["EmailID"]);

        if (!ValidEmail(to))
        {
            Finish(id, "Failed", "The email address is not valid.");
            return "the email address is not valid";
        }

        try
        {
            Mail(to, "KSVJ membership dues reminder", Convert.ToString(r["MemberName"]), Convert.ToString(r["MemberShipNo"]),
                 Convert.ToDecimal(r["Dues"]), "Dues Reminder", memberId.ToString(CultureInfo.InvariantCulture));
        }
        catch (Exception ex)
        {
            failed = true;
            Finish(id, "Failed", ex.Message);
            return ex.Message;
        }

        bool smtpTest;
        bool.TryParse(ConfigurationManager.AppSettings["SMTP_TestMode"] ?? "false", out smtpTest);

        if (!Finish(id, smtpTest ? "Test mode" : "Sent", null))
            return "sent, but the result could not be saved: " + ErrMessage;

        return smtpTest ? "not sent: SMTP_TestMode is on in Web.config" : "";
    }

    // Test: the reminder of this member, sent to testAddress. Not written to tb_member_reminder; the member gets nothing.
    public string SendTest(DataRow member, string testAddress)
    {
        if (!ValidEmail(testAddress)) return "the test address is not valid";

        try
        {
            Mail(testAddress.Trim(), "[TEST] KSVJ membership dues reminder", Convert.ToString(member["MemberName"]),
                 Convert.ToString(member["MemberShipNo"]), Convert.ToDecimal(member["Dues"]), "Dues Reminder Test", null);
            return "";
        }
        catch (Exception ex) { return ex.Message; }
    }

    private static void Mail(string to, string subject, string name, string membershipNo, decimal dues, string tag, string memberId)
    {
        var cfg = clsEmailHelper.ReadSmtpSettings();
        byte[] logo = Logo();

        clsSendImplicitSslEmail.SendEmail(cfg.Host, cfg.Port, cfg.Username, cfg.Password, cfg.FromAddress, "KSVJ",
            to, "", subject, Html(name, membershipNo, dues, logo != null), null, "", 1, cfg.IgnoreInvalidCert,
            tag, memberId, logo, "ksvjlogo");
    }

    private bool Finish(int reminderId, string status, string error)
    {
        try
        {
            return Execute("exec sp_tb_member_reminder_finish @ReminderId=@I, @Status=@S, @ErrorMessage=@E",
                new Hashtable { { "@I", reminderId }, { "@S", status }, { "@E", error == null ? DBNull.Value : (object)Cut(error, 1000) } });
        }
        finally { CloseDatabase(); }
    }

    public static string Html(string name, string membershipNo, decimal dues, bool logo)
    {
        // the fixed public address (QRBaseUrl), not the address of the PC that sends
        string site = (ConfigurationManager.AppSettings["QRBaseUrl"] ?? "").Trim().TrimEnd('/');
        if (site.Length == 0) site = "https://ksvj.org";

        return
            "<div style=\"background:#f2f4f8;padding:24px 12px;font-family:'Segoe UI',Arial,sans-serif;font-size:14px;color:#101828\">" +
            "<div style=\"max-width:560px;margin:0 auto;background:#ffffff;border:1px solid #dfe3ec;border-radius:10px;overflow:hidden\">" +
            "<div style=\"background:#0d1f3c;color:#ffffff;padding:18px 22px\">" +
            (logo ? "<img src=\"cid:ksvjlogo\" width=\"52\" height=\"52\" alt=\"\" style=\"float:left;margin-right:14px;border-radius:6px;background:#ffffff\">" : "") +
            "<div style=\"font-size:18px;font-weight:700\">Kathiawar Sunni Vohra Jamat</div>" +
            "<div style=\"font-size:12px;margin-top:3px\">Membership dues reminder</div><div style=\"clear:both\"></div></div>" +
            "<div style=\"padding:22px\">" +
            "<p style=\"margin:0 0 6px\">Assalam o Alaikum <b>" + HttpUtility.HtmlEncode(name) + "</b>,</p>" +
            "<p style=\"margin:0 0 16px;color:#475467\">This is a kind reminder that your monthly membership fee is pending.</p>" +
            "<div style=\"text-align:center;border:1px solid #dfe3ec;border-radius:8px;padding:14px;margin-bottom:16px\">" +
            "<div style=\"font-size:12px;color:#667085\">Total dues as of " + DateTime.Today.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture) + "</div>" +
            "<div style=\"font-size:30px;font-weight:700;color:#0d1f3c\">Rs. " + dues.ToString("#,##0.##", CultureInfo.InvariantCulture) + "</div>" +
            "<div style=\"font-size:12px;color:#667085\">Membership No. " + HttpUtility.HtmlEncode(membershipNo) + "</div></div>" +
            "<p style=\"margin:0 0 16px;color:#475467\">You can pay online: log in to your account and choose <b>Pay Now</b>. You can also pay at the Jamat office.</p>" +
            "<p style=\"text-align:center;margin:0 0 16px\"><a href=\"" + HttpUtility.HtmlAttributeEncode(site + "/Login") +
            "\" style=\"display:inline-block;background:#0d1f3c;color:#ffffff;text-decoration:none;padding:11px 26px;border-radius:6px;font-weight:600\">Log in</a></p>" +
            "<p style=\"margin:0;color:#475467\">If you have already paid, please ignore this email. If the amount does not match your record, please contact the Jamat office.</p>" +
            "</div>" +
            "<div style=\"border-top:1px solid #e6e9f0;padding:12px 22px;font-size:11px;color:#667085\">" +
            "553/C, Haji Suleman Haji Omer Street, Adamjee Nagar, K.C.H.S. Karachi-75350<br>This is a system generated email.</div>" +
            "</div></div>";
    }

    private static byte[] Logo()
    {
        string path = HostingEnvironment.MapPath("~/Images/Jamaat-Logo.jpeg");
        return path != null && File.Exists(path) ? File.ReadAllBytes(path) : null;
    }

    private static string Cut(string s, int n)
    {
        if (s == null) return "";
        return s.Length <= n ? s : s.Substring(0, n);
    }
}
