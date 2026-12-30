using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

// ============================================================================
// clsMailApi  -  send an email over HTTPS (port 443) through a mail service, for the networks that block the SMTP ports (465 / 587).
//
//   Where it runs: the machine that hosts the website sends the mail (an admin's or a member's PC only opens pages in a browser),
//   so only the HOST's network matters. Many networks (offices, ISPs, some servers) block 465 / 587 but never block 443.
//
//   How it is used: clsSendImplicitSslEmail.SendEmail tries SMTP first and, when SMTP fails and an API key is set, sends through this class.
//   Settings (appSettings):
//     Mail_ApiProvider   sendgrid | brevo          (empty = no API, SMTP only)
//     Mail_ApiKey        the API key of that service
//     Mail_Transport     smtp (default: SMTP, API as the fallback) | api (API only, SMTP is not tried)
//   The sender address (SMTP_From) must be a sender / domain that is verified in the mail service.
//   Both services have a free plan (a few hundred mails a day); the account and the verified sender are created on their web sites.
//   This file has no dependency on the rest of KSVJ and can be copied to other applications.
// ============================================================================
public static class clsMailApi
{
    private static string Setting(string key)
    {
        string v = ConfigurationManager.AppSettings[key];
        return string.IsNullOrWhiteSpace(v) ? "" : v.Trim();
    }

    public static string Provider() { return Setting("Mail_ApiProvider").ToLowerInvariant(); }

    public static bool IsConfigured()
    {
        string p = Provider();
        return (p == "sendgrid" || p == "brevo") && Setting("Mail_ApiKey") != "";
    }

    public static bool ApiOnly()
    {
        return Setting("Mail_Transport").ToLowerInvariant() == "api";
    }

    private static List<string> Split(string addresses)
    {
        var l = new List<string>();
        foreach (string a in (addresses ?? "").Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries))
            if (a.Trim() != "") l.Add(a.Trim());
        return l;
    }

    // returns the message id given by the service; throws with a readable message when it refuses
    public static string Send(string fromAddress, string fromDisplay, string toAddress, string ccAddress, string subject, string htmlBody,
                              byte[] attachmentBytes, string attachmentName)
    {
        string provider = Provider(), key = Setting("Mail_ApiKey");
        if (!IsConfigured()) throw new InvalidOperationException("The mail API is not set up (Mail_ApiProvider / Mail_ApiKey).");

        ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol | (SecurityProtocolType)3072;    // TLS 1.2

        string url;
        var headers = new Dictionary<string, string>();
        object payload;

        List<string> to = Split(toAddress), cc = Split(ccAddress);
        bool hasAtt = attachmentBytes != null && attachmentBytes.Length > 0;
        string b64 = hasAtt ? Convert.ToBase64String(attachmentBytes) : null;
        string fileName = string.IsNullOrWhiteSpace(attachmentName) ? "attachment.pdf" : attachmentName;

        if (provider == "sendgrid")
        {
            url = "https://api.sendgrid.com/v3/mail/send";
            headers["Authorization"] = "Bearer " + key;

            var pers = new Dictionary<string, object>();
            pers["to"] = to.ConvertAll(a => (object)new Dictionary<string, object> { { "email", a } });
            if (cc.Count > 0) pers["cc"] = cc.ConvertAll(a => (object)new Dictionary<string, object> { { "email", a } });

            var body = new Dictionary<string, object>
            {
                { "personalizations", new object[] { pers } },
                { "from", new Dictionary<string, object> { { "email", fromAddress }, { "name", fromDisplay ?? "" } } },
                { "subject", subject ?? "" },
                { "content", new object[] { new Dictionary<string, object> { { "type", "text/html" }, { "value", htmlBody ?? "" } } } }
            };
            if (hasAtt)
                body["attachments"] = new object[] { new Dictionary<string, object> { { "content", b64 }, { "filename", fileName }, { "type", "application/pdf" }, { "disposition", "attachment" } } };
            payload = body;
        }
        else    // brevo
        {
            url = "https://api.brevo.com/v3/smtp/email";
            headers["api-key"] = key;

            var body = new Dictionary<string, object>
            {
                { "sender", new Dictionary<string, object> { { "email", fromAddress }, { "name", fromDisplay ?? "" } } },
                { "to", to.ConvertAll(a => (object)new Dictionary<string, object> { { "email", a } }) },
                { "subject", subject ?? "" },
                { "htmlContent", htmlBody ?? "" }
            };
            if (cc.Count > 0) body["cc"] = cc.ConvertAll(a => (object)new Dictionary<string, object> { { "email", a } });
            if (hasAtt)
                body["attachment"] = new object[] { new Dictionary<string, object> { { "name", fileName }, { "content", b64 } } };
            payload = body;
        }

        if (to.Count == 0) throw new ArgumentException("To address is empty.");

        var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
        byte[] bytes = Encoding.UTF8.GetBytes(ser.Serialize(payload));

        var req = (HttpWebRequest)WebRequest.Create(url);
        req.Method = "POST";
        req.ContentType = "application/json";
        req.Accept = "application/json";
        req.Timeout = 60000;
        req.ReadWriteTimeout = 60000;
        foreach (var h in headers) req.Headers.Add(h.Key, h.Value);
        req.ContentLength = bytes.Length;
        using (Stream s = req.GetRequestStream()) s.Write(bytes, 0, bytes.Length);

        try
        {
            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
            {
                string json = sr.ReadToEnd();
                string id = resp.Headers["X-Message-Id"];                       // SendGrid: 202 with the id in a header
                if (string.IsNullOrEmpty(id) && json.Trim().StartsWith("{"))
                {
                    var d = ser.DeserializeObject(json) as Dictionary<string, object>;
                    object v;
                    if (d != null && d.TryGetValue("messageId", out v)) id = Convert.ToString(v);   // Brevo: 201 { messageId }
                }
                return provider + ":" + (string.IsNullOrEmpty(id) ? "accepted" : id);
            }
        }
        catch (WebException wex)
        {
            var r = wex.Response as HttpWebResponse;
            if (r == null) throw new InvalidOperationException("Could not reach the mail service (" + provider + "): " + wex.Message);

            string text = "";
            using (var sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) text = sr.ReadToEnd();
            int status = (int)r.StatusCode;
            string hint = status == 401 || status == 403 ? " (the API key is wrong, or the sender address / domain is not verified in " + provider + ")"
                        : status == 400 ? " (the service rejected the mail: check the sender address and the recipient)" : "";
            throw new InvalidOperationException("The mail service (" + provider + ") refused the email, HTTP " + status + hint + ": " + (text.Length > 250 ? text.Substring(0, 250) : text));
        }
    }
}
