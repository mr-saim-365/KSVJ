// ════════════════════════════════════════════════════════════════
//  clsEmailHelper.cs  —  App_Code/clsEmailHelper.cs
//  C# conversion of clsEmailHelper.vb.
//
//  ⚠ DEPENDENCY: this class reads shared state from
//     clsSendImplicitSslEmail (LastPort, LastAttempts, LastServerIp,
//     LastMessageId, LastDurationMs, LastLog, BuildLogHtml).
//     That class was NOT in the uploaded batch — a PLACEHOLDER is
//     provided in clsSendImplicitSslEmail.cs so App_Code compiles.
//     REPLACE the placeholder with your real converted sender.
// ════════════════════════════════════════════════════════════════
using System;
using System.Configuration;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

public class clsEmailHelper
{
    // ── SMTP settings container ──────────────────────────────────
    public class SmtpSettings
    {
        public string Host = "";
        public int    Port = 465;
        public string Username = "";
        public string Password = "";
        public string FromAddress = "";
        public bool   IgnoreInvalidCert = false;
        public int    MaxRetries = 3;
    }

    public static SmtpSettings ReadSmtpSettings()
    {
        var cfg = new SmtpSettings();

        cfg.Host        = ConfigurationManager.AppSettings["SMTP_Host"] ?? "";
        cfg.Username    = ConfigurationManager.AppSettings["SMTP_Username"] ?? "";
        cfg.Password    = ConfigurationManager.AppSettings["SMTP_Password"] ?? "";
        cfg.FromAddress = ConfigurationManager.AppSettings["SMTP_From"] ?? cfg.Username;

        string portStr = ConfigurationManager.AppSettings["SMTP_Port"] ?? "465";
        if (!int.TryParse(portStr, out cfg.Port)) cfg.Port = 465;

        string ignoreCert = ConfigurationManager.AppSettings["SMTP_IgnoreInvalidCert"] ?? "false";
        bool.TryParse(ignoreCert, out cfg.IgnoreInvalidCert);

        string maxRetries = ConfigurationManager.AppSettings["SMTP_MaxRetries"] ?? "3";
        if (!int.TryParse(maxRetries, out cfg.MaxRetries)) cfg.MaxRetries = 3;

        if (string.IsNullOrWhiteSpace(cfg.Host))
            throw new InvalidOperationException("SMTP_Host is not set in Web.config appSettings.");
        if (string.IsNullOrWhiteSpace(cfg.Username))
            throw new InvalidOperationException("SMTP_Username is not set in Web.config appSettings.");

        return cfg;
    }

    public static string BuildSuccessHtml(string sentTo)
        => "<div class=\"alert alert-success\">" +
           "Email sent successfully to " + HttpUtility.HtmlEncode(sentTo) + "." +
           "</div>";

    public static string BuildErrorHtml(string errorMessage)
        => "<div class=\"alert alert-danger\">" +
           "<strong>Error:</strong> " + HttpUtility.HtmlEncode(errorMessage) +
           clsSendImplicitSslEmail.BuildLogHtml() +
           "</div>";

    // ── WriteEmailLog — call after every send attempt ────────────
    public static void WriteEmailLog(Page context, string reportName, string sentTo,
        string subject, string status, string errorMessage, string sendingFrequency = "Manual")
    {
        try
        {
            var objLog = new clsEmailLog();
            var session = context.Session;

            objLog.CompanyId  = session["CompanyID"]   != null ? session["CompanyID"].ToString()   : "";
            objLog.BranchId   = session["BranchID"]    != null ? session["BranchID"].ToString()    : "0";
            objLog.SentByUser = session["UserName"]    != null ? session["UserName"].ToString()    : "";
            objLog.SentFrom   = session["UserEmailId"] != null ? session["UserEmailId"].ToString() : "";

            objLog.ReportName       = reportName;
            objLog.SendingFrequency = sendingFrequency;
            objLog.Status           = status;
            objLog.PageName         = System.IO.Path.GetFileName(context.Request.FilePath);
            objLog.SentTo           = sentTo;
            objLog.Subject          = subject;
            objLog.ErrorMessage     = string.IsNullOrWhiteSpace(errorMessage) ? "" : errorMessage;

            objLog.SmtpHost      = ExtractFromLog("Host=([^,]+)");
            objLog.SmtpPort      = clsSendImplicitSslEmail.LastPort.ToString();
            objLog.SslProtocol   = ExtractFromLog("Protocol=([^,]+)");
            objLog.AttemptCount  = clsSendImplicitSslEmail.LastAttempts.ToString();
            objLog.ServerIP      = clsSendImplicitSslEmail.LastServerIp;
            objLog.SmtpMessageID = clsSendImplicitSslEmail.LastMessageId;
            objLog.DurationMs    = clsSendImplicitSslEmail.LastDurationMs.ToString();

            string clientIp = context.Request.ServerVariables["HTTP_X_FORWARDED_FOR"];
            if (string.IsNullOrWhiteSpace(clientIp))
                clientIp = context.Request.ServerVariables["REMOTE_ADDR"];
            else
                clientIp = clientIp.Split(',')[0].Trim();
            objLog.ClientIP = clientIp;

            if (objLog.Add() == false)
            {
                AppendFileLog(context, "[DBLOG-ERROR] " + objLog.ErrMessage);
                AppendPageWarning(context,
                    "Email was sent but activity log could not be saved to database: " +
                    HttpUtility.HtmlEncode(objLog.ErrMessage));
            }
        }
        catch (Exception ex)
        {
            AppendFileLog(context, "[DBLOG-EXCEPTION] " + ex.Message);
            AppendPageWarning(context,
                "Email was sent but activity log threw an exception: " +
                HttpUtility.HtmlEncode(ex.Message));
        }
    }

    // ── Private helpers ──────────────────────────────────────────
    private static string ExtractFromLog(string pattern)
    {
        if (clsSendImplicitSslEmail.LastLog == null) return "";
        foreach (var entry in clsSendImplicitSslEmail.LastLog)
        {
            var m = Regex.Match(entry, pattern);
            if (m.Success) return m.Groups[1].Value;
        }
        return "";
    }

    private static void AppendFileLog(Page context, string message)
    {
        try
        {
            string logPath = context.Server.MapPath("~/App_Data/smtp_log.txt");
            System.IO.File.AppendAllText(logPath,
                DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss") + " " + message + "\r\n",
                System.Text.Encoding.UTF8);
        }
        catch { }
    }

    private static void AppendPageWarning(Page context, string message)
    {
        try
        {
            var lbl = FindControlRecursive(context, "lblMessage") as Label;
            if (lbl != null)
                lbl.Text += "<div class=\"alert alert-warning\" style='margin-top:6px;'>" +
                            "<strong>Warning:</strong> " + message + "</div>";
        }
        catch { }
    }

    private static Control FindControlRecursive(Control root, string id)
    {
        if (root.ID == id) return root;
        foreach (Control child in root.Controls)
        {
            var found = FindControlRecursive(child, id);
            if (found != null) return found;
        }
        return null;
    }
}
