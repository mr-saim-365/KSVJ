using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Net;
using System.Text;
using System.Web.Script.Serialization;

// ============================================================================
// clsWhatsApp  -  send WhatsApp messages with Meta's WhatsApp Business Cloud API (https://developers.facebook.com/docs/whatsapp)
//
//   SELF-CONTAINED: this one file has no dependency on the rest of KSVJ, so it can be copied into any other application
//   (C# / .NET Framework 4.5+; from VB use it as it is). Only the history logging is optional: assign clsWhatsApp.Logger.
//
//   USAGE
//       // a template message (business-started conversation; the template must be approved in WhatsApp Manager)
//       WaResult r = clsWhatsApp.SendTemplate("0333-1234567", "donation_receipt", "en", new[] { "Ahmed", "Rs. 1,000" });
//       // a free text (only delivered while the customer wrote to you in the last 24 hours)
//       WaResult t = clsWhatsApp.SendText("923331234567", "Thank you.");
//       if (!r.Ok) Log(r.Error);
//
//   SETTINGS (appSettings in Web.config / App.config)
//       WA_AccessToken          required   permanent token of a System User (a temporary token expires after 24 hours)
//       WA_PhoneNumberId        required   "Phone number ID" of the WhatsApp Business number (not the phone number itself)
//       WA_ApiVersion           default v21.0   Graph API version; change it when Meta retires the old one
//       WA_DefaultCountryCode   default 92      added to numbers written without a country code (0333... or 333...)
//       WA_TestMode             default false   true = nothing is sent, the call succeeds and is logged as "Test mode"
//       WA_TimeoutSeconds       default 30
//
//   PHONE NUMBERS: any common way of writing is accepted ("0333-1234567", "+92 333 1234567", "00923331234567") and turned into
//   digits with the country code (923331234567). Numbers that cannot be a phone number are refused before anything is sent.
//
//   LOGGING (optional): assign   clsWhatsApp.Logger = entry => { ... save entry ... };   once at application start (or in a small partial
//   class file, see clsWhatsApp.Ksvj.cs - the class is partial for that). It is called
//   for every message (Sent / Failed / Test mode) and its errors are ignored. KSVJ saves them in tb_whatsapp_history.
// ============================================================================

public class WaResult
{
    public bool Ok;
    public string Status = "Failed";    // Sent / Failed / Test mode
    public string MessageId = "";       // id given by WhatsApp when it accepted the message
    public string Error = "";
    public int HttpStatus;
    public string Phone = "";           // the number used (digits with country code)
}

public class WaLogEntry
{
    public string Tag;
    public string Phone;
    public string MessageType;          // text / template
    public string TemplateName;
    public string Body;                 // the text, or the template parameters
    public string Status;
    public string Error;
    public string MessageId;
    public string MemberId;
    public int HttpStatus;
    public long DurationMs;
}

public static partial class clsWhatsApp
{
    public static Action<WaLogEntry> Logger;

    private static string Setting(string key, string dflt)
    {
        string v = ConfigurationManager.AppSettings[key];
        return string.IsNullOrWhiteSpace(v) ? dflt : v.Trim();
    }

    public static bool IsConfigured()
    {
        return Setting("WA_AccessToken", "") != "" && Setting("WA_PhoneNumberId", "") != "";
    }

    public static bool IsTestMode()
    {
        bool b;
        return bool.TryParse(Setting("WA_TestMode", "false"), out b) && b;
    }

    // "0333-1234567" / "+92 333 1234567" / "00923331234567" -> "923331234567"; "" when it cannot be a phone number
    public static string NormalizePhone(string raw, string defaultCountryCode = null)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        var sb = new StringBuilder();
        foreach (char c in raw) if (c >= '0' && c <= '9') sb.Append(c);
        string d = sb.ToString();
        if (d.Length == 0) return "";

        string cc = string.IsNullOrWhiteSpace(defaultCountryCode) ? Setting("WA_DefaultCountryCode", "92") : defaultCountryCode.Trim();

        if (d.StartsWith("00")) d = d.Substring(2);                                  // 0092333...
        else if (raw.TrimStart().StartsWith("+")) { }                                 // +92333...: already international
        else if (d.StartsWith("0")) d = cc + d.TrimStart('0');                        // 0333...  -> 92333...
        else if (d.Length <= 10 && !d.StartsWith(cc)) d = cc + d;                     // 333...   -> 92333...

        return d.Length >= 10 && d.Length <= 15 ? d : "";
    }

    // ---------------------------------------------------------------- public sends
    public static WaResult SendText(string toPhone, string text, string tag = null, string memberId = null)
    {
        var body = new Dictionary<string, object>();
        body["type"] = "text";
        body["text"] = new Dictionary<string, object> { { "preview_url", false }, { "body", text ?? "" } };
        return Send(toPhone, body, "text", "", text, tag, memberId);
    }

    // templateName: the exact name of an approved template; languageCode: e.g. "en", "en_US", "ur"; bodyParams: {{1}}, {{2}} ... in order
    public static WaResult SendTemplate(string toPhone, string templateName, string languageCode, IList<string> bodyParams = null,
                                        string tag = null, string memberId = null)
    {
        var template = new Dictionary<string, object>();
        template["name"] = (templateName ?? "").Trim();
        template["language"] = new Dictionary<string, object> { { "code", string.IsNullOrWhiteSpace(languageCode) ? "en" : languageCode.Trim() } };

        if (bodyParams != null && bodyParams.Count > 0)
        {
            var ps = new List<object>();
            foreach (string p in bodyParams)
                ps.Add(new Dictionary<string, object> { { "type", "text" }, { "text", p ?? "" } });
            template["components"] = new object[]
            {
                new Dictionary<string, object> { { "type", "body" }, { "parameters", ps } }
            };
        }

        var body = new Dictionary<string, object>();
        body["type"] = "template";
        body["template"] = template;
        return Send(toPhone, body, "template", (templateName ?? "").Trim(), bodyParams == null ? "" : string.Join(" | ", bodyParams), tag, memberId);
    }

    // ---------------------------------------------------------------- core
    private static WaResult Send(string toPhone, Dictionary<string, object> payload, string type, string templateName, string logBody,
                                 string tag, string memberId)
    {
        var res = new WaResult();
        var sw = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            res.Phone = NormalizePhone(toPhone);
            if (res.Phone == "")
            {
                res.Error = "The phone number is not valid: " + (toPhone ?? "(empty)");
                return res;
            }

            if (type == "template" && string.IsNullOrWhiteSpace(templateName))
            {
                res.Error = "The template name is empty.";
                return res;
            }

            if (IsTestMode())
            {
                res.Ok = true; res.Status = "Test mode"; res.MessageId = "TESTMODE_" + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
                return res;
            }

            string token = Setting("WA_AccessToken", ""), phoneId = Setting("WA_PhoneNumberId", "");
            if (token == "" || phoneId == "")
            {
                res.Error = "WhatsApp is not set up: WA_AccessToken and WA_PhoneNumberId are missing in the settings.";
                return res;
            }

            payload["messaging_product"] = "whatsapp";
            payload["recipient_type"] = "individual";
            payload["to"] = res.Phone;

            ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol | (SecurityProtocolType)3072;    // TLS 1.2

            var ser = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
            byte[] bytes = Encoding.UTF8.GetBytes(ser.Serialize(payload));

            string url = "https://graph.facebook.com/" + Setting("WA_ApiVersion", "v21.0") + "/" + phoneId + "/messages";
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "POST";
            req.ContentType = "application/json";
            int to;
            req.Timeout = int.TryParse(Setting("WA_TimeoutSeconds", "30"), out to) && to > 0 ? to * 1000 : 30000;
            req.Headers.Add("Authorization", "Bearer " + token);
            req.ContentLength = bytes.Length;
            using (Stream s = req.GetRequestStream()) s.Write(bytes, 0, bytes.Length);

            string json;
            try
            {
                using (var resp = (HttpWebResponse)req.GetResponse())
                {
                    res.HttpStatus = (int)resp.StatusCode;
                    using (var sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) json = sr.ReadToEnd();
                }
            }
            catch (WebException wex)
            {
                var r = wex.Response as HttpWebResponse;
                if (r == null) { res.Error = "Could not reach WhatsApp: " + wex.Message; return res; }
                res.HttpStatus = (int)r.StatusCode;
                using (var sr = new StreamReader(r.GetResponseStream(), Encoding.UTF8)) json = sr.ReadToEnd();
                res.Error = FriendlyError(json, res.HttpStatus);
                return res;
            }

            // success: { "messages": [ { "id": "wamid...." } ] }
            var root = ser.DeserializeObject(json) as Dictionary<string, object>;
            object msgs;
            if (root != null && root.TryGetValue("messages", out msgs) && msgs is System.Collections.IEnumerable)
            {
                foreach (object m in (System.Collections.IEnumerable)msgs)
                {
                    var d = m as Dictionary<string, object>;
                    object id;
                    if (d != null && d.TryGetValue("id", out id)) { res.MessageId = Convert.ToString(id); break; }
                }
            }

            if (res.MessageId == "") { res.Error = "WhatsApp answered without a message id: " + Cut(json, 300); return res; }
            res.Ok = true; res.Status = "Sent";
            return res;
        }
        catch (Exception ex)
        {
            res.Error = "WhatsApp send failed: " + ex.Message;
            return res;
        }
        finally
        {
            sw.Stop();
            if (res.Status == "Failed" && res.Error == "") res.Error = "Unknown error.";
            try
            {
                var log = Logger;
                if (log != null)
                    log(new WaLogEntry
                    {
                        Tag = tag, Phone = string.IsNullOrEmpty(res.Phone) ? toPhone : res.Phone, MessageType = type, TemplateName = templateName,
                        Body = logBody, Status = res.Status, Error = res.Error, MessageId = res.MessageId, MemberId = memberId,
                        HttpStatus = res.HttpStatus, DurationMs = sw.ElapsedMilliseconds
                    });
            }
            catch { /* a logging problem never changes the result */ }
        }
    }

    // { "error": { "message": "...", "code": 131047, ... } } -> a short readable text with the common causes
    private static string FriendlyError(string json, int status)
    {
        string msg = "", code = "";
        try
        {
            var root = new JavaScriptSerializer().DeserializeObject(json) as Dictionary<string, object>;
            object e;
            if (root != null && root.TryGetValue("error", out e))
            {
                var d = e as Dictionary<string, object>;
                object m, c;
                if (d != null)
                {
                    if (d.TryGetValue("message", out m)) msg = Convert.ToString(m);
                    if (d.TryGetValue("code", out c)) code = Convert.ToString(c);
                }
            }
        }
        catch { }

        string hint = "";
        switch (code)
        {
            case "190": hint = " (the access token is wrong or expired: use a System User permanent token)"; break;
            case "131030": hint = " (the number is not in the list of allowed test recipients)"; break;
            case "131047": hint = " (more than 24 hours since the customer wrote: send an approved template instead)"; break;
            case "131026": hint = " (the number is not on WhatsApp or cannot receive the message)"; break;
            case "132000": case "132001": case "132005": case "132012": hint = " (template problem: check its name, language and parameter count in WhatsApp Manager)"; break;
            case "133010": hint = " (the WhatsApp number is not registered / verified yet)"; break;
        }
        if (msg == "") msg = Cut(json, 300);
        return "WhatsApp refused the message (HTTP " + status + (code != "" ? ", code " + code : "") + "): " + msg + hint;
    }

    private static string Cut(string s, int n)
    {
        s = s ?? "";
        return s.Length <= n ? s : s.Substring(0, n);
    }
}
