using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web;

public class clsSendImplicitSslEmail
{
    // =========================================================================
    // Public result properties
    // =========================================================================
    public static List<string> LastLog = new List<string>();
    public static int LastPort = 0;
    public static string LastError = "";
    public static int LastAttempts = 0;
    public static long LastDurationMs = 0;
    public static string LastMessageId = "";
    public static string LastServerIp = "";
    public static bool LastTestMode = false;

    // =========================================================================
    // SendEmail - main public entry point
    // =========================================================================
    // Public entry. Same as before, and every email (sent or failed) is written to the email history (tb_email_history) with a tag,
    // the logged-in user and, when the caller knows it, the member. tag / memberId are optional: without a tag it is worked out
    // from the sender name and the subject. A logging problem never changes the result of the email.
    public static void SendEmail(
        string host,
        int port,
        string username,
        string password,
        string fromAddress,
        string fromDisplay,
        string toAddress,
        string ccAddress,
        string subject,
        string htmlBody,
        byte[] attachmentBytes,
        string attachmentName,
        int maxRetries = 3,
        bool ignoreInvalidCert = false,
        string tag = null,
        string memberId = null,
        byte[] inlineImage = null,
        string inlineImageCid = null)
    {
        string status = "Sent", error = "";
        try
        {
            clsUserMail.UseOwnMailbox(ref username, ref password, ref fromAddress, ref fromDisplay);

            string testMode = ConfigurationManager.AppSettings["SMTP_TestMode"] ?? "false";
            bool isTest;
            bool.TryParse(testMode, out isTest);

            if (clsMailApi.ApiOnly() && clsMailApi.IsConfigured() && !isTest)
            {
                // Mail_Transport = api: HTTPS only (for hosts where SMTP is blocked). The API cannot carry the inline image.
                SendViaApi(fromAddress, fromDisplay, toAddress, ccAddress, subject,
                           StripCidImage(htmlBody, inlineImage, inlineImageCid), attachmentBytes, attachmentName);
            }
            else
            {
                try
                {
                    SendEmailRaw(host, port, username, password, fromAddress, fromDisplay, toAddress, ccAddress, subject, htmlBody,
                                 attachmentBytes, attachmentName, maxRetries, ignoreInvalidCert, inlineImage, inlineImageCid);
                    if (LastTestMode) status = "Test mode";
                }
                catch (Exception smtpEx)
                {
                    if (isTest || smtpEx is ArgumentException)
                        throw;

                    // route 2: the same account on port 587 with STARTTLS (many networks block 465 but allow 587)
                    string tlsNote = "";
                    if (port == 465 && (ConfigurationManager.AppSettings["SMTP_Fallback587"] ?? "true").ToLowerInvariant() != "false")
                    {
                        try
                        {
                            SendViaStartTls(host, 587, username, password, fromAddress, fromDisplay, toAddress, ccAddress, subject, htmlBody,
                                            attachmentBytes, attachmentName, ignoreInvalidCert, inlineImage, inlineImageCid);
                            error = "(port 465 failed: " + smtpEx.Message + " - sent on port 587 instead)";
                            return;
                        }
                        catch (Exception tlsEx)
                        {
                            tlsNote = "  |  Port 587 failed: " + tlsEx.Message;
                        }
                    }

                    // route 3: HTTPS mail API (port 443), when one is set up
                    if (!clsMailApi.IsConfigured())
                        throw new InvalidOperationException(smtpEx.Message + tlsNote);

                    try
                    {
                        SendViaApi(fromAddress, fromDisplay, toAddress, ccAddress, subject,
                                   StripCidImage(htmlBody, inlineImage, inlineImageCid), attachmentBytes, attachmentName);
                        error = "(SMTP failed: " + smtpEx.Message + tlsNote + " - sent by the mail API instead)";
                    }
                    catch (Exception apiEx)
                    {
                        throw new InvalidOperationException("SMTP failed: " + smtpEx.Message + tlsNote + "  |  Mail API failed: " + apiEx.Message);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            status = "Failed";
            error = ex.Message;
            throw;
        }
        finally
        {
            clsEmailHistory.Add(string.IsNullOrWhiteSpace(tag) ? GuessTag(fromDisplay, subject) : tag,
                                toAddress, ccAddress, subject, htmlBody, status, error, memberId,
                                attachmentBytes != null && attachmentBytes.Length > 0,
                                LastAttempts, LastDurationMs, LastMessageId);
        }
    }

    // the mail API route cannot send an inline image: remove the <img> that points to it (the legend below it stays)
    private static string StripCidImage(string htmlBody, byte[] inlineImage, string cid)
    {
        if (inlineImage == null || inlineImage.Length == 0 || string.IsNullOrWhiteSpace(cid) || string.IsNullOrEmpty(htmlBody))
            return htmlBody;
        return Regex.Replace(htmlBody, "<img[^>]*src=\"cid:" + Regex.Escape(cid) + "\"[^>]*>", "", RegexOptions.IgnoreCase);
    }

    // port 587 with STARTTLS (System.Net.Mail): the second route when 465 is blocked; fills the same "Last..." fields as the other routes
    private static void SendViaStartTls(string host, int port, string username, string password, string fromAddress, string fromDisplay,
                                        string toAddress, string ccAddress, string subject, string htmlBody,
                                        byte[] attachmentBytes, string attachmentName, bool ignoreInvalidCert,
                                        byte[] inlineImage = null, string inlineImageCid = null)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        LastLog = new List<string>();
        LastError = ""; LastAttempts = 1; LastPort = port; LastTestMode = false;

        // fail fast when the port is blocked (SmtpClient alone can wait a long time)
        using (var probe = new TcpClient())
        {
            var ar = probe.BeginConnect(host, port, null, null);
            if (!ar.AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(8)) || !probe.Connected)
            {
                LastError = "TCP connect to " + host + ":" + port + " timed out after 8 s.";
                throw new InvalidOperationException(LastError);
            }
            probe.EndConnect(ar);
        }

        System.Net.ServicePointManager.SecurityProtocol = System.Net.ServicePointManager.SecurityProtocol | (System.Net.SecurityProtocolType)3072;
        System.Net.Security.RemoteCertificateValidationCallback previous = System.Net.ServicePointManager.ServerCertificateValidationCallback;
        if (ignoreInvalidCert) System.Net.ServicePointManager.ServerCertificateValidationCallback = (s, c, ch, e) => true;

        try
        {
            using (var msg = new System.Net.Mail.MailMessage())
            {
                msg.From = new System.Net.Mail.MailAddress(fromAddress, fromDisplay ?? "");
                foreach (string a in (toAddress ?? "").Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries)) if (a.Trim() != "") msg.To.Add(a.Trim());
                foreach (string a in (ccAddress ?? "").Split(new[] { ';', ',' }, StringSplitOptions.RemoveEmptyEntries)) if (a.Trim() != "") msg.CC.Add(a.Trim());
                msg.Subject = subject ?? "";
                msg.SubjectEncoding = Encoding.UTF8;
                msg.BodyEncoding = Encoding.UTF8;

                bool hasImage = inlineImage != null && inlineImage.Length > 0 && !string.IsNullOrWhiteSpace(inlineImageCid);
                if (hasImage)
                {
                    // HTML as an alternate view, with the image linked to it by Content-ID
                    var view = System.Net.Mail.AlternateView.CreateAlternateViewFromString(htmlBody ?? "", Encoding.UTF8, "text/html");
                    var lr = new System.Net.Mail.LinkedResource(new MemoryStream(inlineImage), "image/png")
                    {
                        ContentId = inlineImageCid,
                        TransferEncoding = System.Net.Mime.TransferEncoding.Base64
                    };
                    view.LinkedResources.Add(lr);
                    msg.AlternateViews.Add(view);
                }
                else
                {
                    msg.IsBodyHtml = true;
                    msg.Body = htmlBody ?? "";
                }

                if (attachmentBytes != null && attachmentBytes.Length > 0)
                    msg.Attachments.Add(new System.Net.Mail.Attachment(new MemoryStream(attachmentBytes), string.IsNullOrWhiteSpace(attachmentName) ? "attachment.pdf" : attachmentName));

                using (var client = new System.Net.Mail.SmtpClient(host, port))
                {
                    client.EnableSsl = true;                         // STARTTLS on 587
                    client.Timeout = 30000;
                    client.Credentials = new System.Net.NetworkCredential(username, password);
                    client.Send(msg);
                }
            }
            LastMessageId = "starttls-" + port + "-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss");
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            throw;
        }
        finally
        {
            System.Net.ServicePointManager.ServerCertificateValidationCallback = previous;
            sw.Stop();
            LastDurationMs = sw.ElapsedMilliseconds;
        }
    }

    // HTTPS mail service (clsMailApi): fills the same "Last..." fields as an SMTP send so the callers and the email history see no difference
    private static void SendViaApi(string fromAddress, string fromDisplay, string toAddress, string ccAddress, string subject, string htmlBody,
                                   byte[] attachmentBytes, string attachmentName)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        LastLog = new List<string>();
        LastError = ""; LastAttempts = 1; LastPort = 443; LastTestMode = false;
        try
        {
            LastMessageId = clsMailApi.Send(fromAddress, fromDisplay, toAddress, ccAddress, subject, htmlBody, attachmentBytes, attachmentName);
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            throw;
        }
        finally
        {
            sw.Stop();
            LastDurationMs = sw.ElapsedMilliseconds;
        }
    }

    // the kind of email, from the sender name and the subject (used when the caller gives no tag)
    private static string GuessTag(string fromDisplay, string subject)
    {
        string s = ((subject ?? "") + " " + (fromDisplay ?? "")).ToLowerInvariant();
        if (s.Contains("password reset")) return "Password Reset";
        if (s.Contains("password changed")) return "Password Changed";
        if (s.Contains("registration received")) return "Registration Received";
        if (s.Contains("registration update")) return "Registration Update";
        if (s.Contains("registration") && s.Contains("approv")) return "Registration Approved";
        if (s.Contains("receipt")) return "Donation Receipt";
        if (s.Contains("transaction received")) return "Transaction Received";
        if (s.Contains("transaction approved")) return "Transaction Approved";
        if (s.Contains("update") && s.Contains("information")) return "Profile Update";
        return string.IsNullOrWhiteSpace(fromDisplay) ? "Email" : fromDisplay.Trim();
    }

    private static void SendEmailRaw(
        string host,
        int port,
        string username,
        string password,
        string fromAddress,
        string fromDisplay,
        string toAddress,
        string ccAddress,
        string subject,
        string htmlBody,
        byte[] attachmentBytes,
        string attachmentName,
        int maxRetries,
        bool ignoreInvalidCert,
        byte[] inlineImage = null,
        string inlineImageCid = null)
    {
        // Reset shared state
        LastLog = new List<string>();
        LastError = "";
        LastAttempts = 0;
        LastDurationMs = 0;
        LastMessageId = "";
        LastServerIp = "";
        LastPort = 0;
        LastTestMode = false;

        var sw = System.Diagnostics.Stopwatch.StartNew();

        // ------------------------------------------------------------------
        // Validate inputs
        // ------------------------------------------------------------------
        Log("VALIDATE", "Checking inputs...");
        if (string.IsNullOrWhiteSpace(host)) throw new ArgumentException("SMTP host is empty. Check Company Email settings.");
        if (port <= 0 || port > 65535) throw new ArgumentException("SMTP port is invalid: " + port + ". Must be between 1 and 65535.");
        if (string.IsNullOrWhiteSpace(username)) throw new ArgumentException("SMTP username (EmailId) is empty.");
        if (string.IsNullOrWhiteSpace(password)) throw new ArgumentException("SMTP password is empty.");
        if (string.IsNullOrWhiteSpace(fromAddress)) throw new ArgumentException("From address is empty.");
        if (string.IsNullOrWhiteSpace(toAddress)) throw new ArgumentException("To address is empty.");

        LastPort = port;
        Log("VALIDATE", string.Format(
            "OK. Host={0}, Port={1}, From={2}, To={3}, CC={4}, HasAttachment={5}, InlineImage={6}",
            host, port, fromAddress, toAddress,
            string.IsNullOrWhiteSpace(ccAddress) ? "(none)" : ccAddress,
            (attachmentBytes != null && attachmentBytes.Length > 0)
                ? "Yes (" + attachmentBytes.Length + " bytes)"
                : "No",
            (inlineImage != null && inlineImage.Length > 0) ? "Yes (" + inlineImage.Length + " bytes)" : "No"));

        // ------------------------------------------------------------------
        // Test mode check - reads Web.config SMTP_TestMode
        // ------------------------------------------------------------------
        string testModeStr = ConfigurationManager.AppSettings["SMTP_TestMode"] ?? "false";
        bool isTestMode = false;
        bool.TryParse(testModeStr, out isTestMode);
        LastTestMode = isTestMode;

        if (isTestMode)
        {
            Log("TESTMODE", "SMTP_TestMode=true. Saving email to file instead of sending...");
            SaveEmailToFile(toAddress, ccAddress, subject, htmlBody, attachmentBytes, attachmentName, inlineImage, inlineImageCid);
            sw.Stop();
            LastDurationMs = sw.ElapsedMilliseconds;
            LastMessageId = "TESTMODE_" + DateTime.UtcNow.ToString("yyyyMMddHHmmss");
            LastAttempts = 1;
            Log("TESTMODE", "Email saved to ~/App_Data/email_test/ OK. Duration=" + LastDurationMs + " ms");
            return;
        }

        // ------------------------------------------------------------------
        // Force TLS 1.2
        // ------------------------------------------------------------------
        Log("TLS", "Setting SecurityProtocol to Tls | Tls11 | Tls12...");
        System.Net.ServicePointManager.SecurityProtocol =
            System.Net.SecurityProtocolType.Tls |
            (System.Net.SecurityProtocolType)3072;  // Tls12
        Log("TLS", "SecurityProtocol set OK.");

        // ------------------------------------------------------------------
        // Retry loop
        // ------------------------------------------------------------------
        int attempt = 0;
        while (true)
        {
            attempt++;
            LastAttempts = attempt;
            Log("RETRY", "Attempt " + attempt + " of " + maxRetries + "...");
            try
            {
                SendCore(host, port, username, password, fromAddress, fromDisplay,
                         toAddress, ccAddress, subject, htmlBody,
                         attachmentBytes, attachmentName, ignoreInvalidCert,
                         inlineImage, inlineImageCid);
                sw.Stop();
                LastDurationMs = sw.ElapsedMilliseconds;
                Log("RETRY", "Attempt " + attempt + " succeeded. Duration=" + LastDurationMs + " ms");
                return;
            }
            catch (Exception ex)
            {
                Log("RETRY", "Attempt " + attempt + " failed: " + ex.Message);
                // a blocked port stays blocked: do not wait for more retries (3 x 15 s), fail now so the next route can be tried
                bool blocked = ex.Message.StartsWith("TCP connect", StringComparison.OrdinalIgnoreCase);
                if (attempt >= maxRetries || blocked)
                {
                    sw.Stop();
                    LastDurationMs = sw.ElapsedMilliseconds;
                    Log("RETRY", "All " + maxRetries + " attempts exhausted.");
                    LastError = ex.Message;
                    throw;
                }
                Log("RETRY", "Waiting 2 seconds before next attempt...");
                Thread.Sleep(2000);
            }
        }
    }

    // =========================================================================
    // SendCore - one actual SMTP attempt
    // =========================================================================
    private static void SendCore(
        string host,
        int port,
        string username,
        string password,
        string fromAddress,
        string fromDisplay,
        string toAddress,
        string ccAddress,
        string subject,
        string htmlBody,
        byte[] attachmentBytes,
        string attachmentName,
        bool ignoreInvalidCert,
        byte[] inlineImage = null,
        string inlineImageCid = null)
    {
        Log("TCP", "Connecting to " + host + ":" + port + "...");
        using (var tcp = new TcpClient())
        {
            tcp.SendTimeout = 30000;
            tcp.ReceiveTimeout = 30000;

            var ar = tcp.BeginConnect(host, port, null, null);
            bool connected = ar.AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(15));
            if (!connected || !tcp.Connected)
                throw new InvalidOperationException(
                    "TCP connect to " + host + ":" + port + " timed out after 15 s. " +
                    "Outbound port " + port + " may be blocked by the server firewall.");

            tcp.EndConnect(ar);
            Log("TCP", "TCP connected OK.");

            string sslCertError = null;

            RemoteCertificateValidationCallback certCallback = (sender, certificate, chain, errors) =>
            {
                if (errors != SslPolicyErrors.None)
                {
                    var cert2 = certificate as X509Certificate2;
                    sslCertError = "SSL errors: " + errors +
                        (cert2 != null
                            ? " | Subject: " + cert2.Subject + " | Expires: " + cert2.GetExpirationDateString()
                            : "");
                    Log("SSL", "Certificate problem: " + sslCertError);
                }
                else
                {
                    Log("SSL", "Certificate OK.");
                }
                return ignoreInvalidCert || errors == SslPolicyErrors.None;
            };

            Log("SSL", "Starting SSL handshake...");
            using (var ssl = new SslStream(tcp.GetStream(), false, certCallback))
            {
                ssl.AuthenticateAsClient(
                    host,
                    null,
                    System.Security.Authentication.SslProtocols.Tls |
                    (System.Security.Authentication.SslProtocols)3072,
                    false);

                if (sslCertError != null && !ignoreInvalidCert)
                    throw new InvalidOperationException("SSL certificate rejected. " + sslCertError);

                Log("SSL", "SSL handshake complete. Protocol=" + ssl.SslProtocol +
                           ", Cipher=" + ssl.CipherAlgorithm);

                var reader = new StreamReader(ssl, Encoding.ASCII);
                var writer = new StreamWriter(ssl, Encoding.ASCII)
                {
                    NewLine = "\r\n",
                    AutoFlush = true
                };

                Log("SMTP", "Waiting for 220 greeting...");
                SmtpRead(reader, "GREETING", 220);

                Log("SMTP", "Sending EHLO...");
                writer.WriteLine("EHLO localhost");
                string ehloResp = SmtpReadRaw(reader, "EHLO", 250);
                var ipMatch = Regex.Match(ehloResp, @"\[(\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3})\]");
                if (ipMatch.Success) LastServerIp = ipMatch.Groups[1].Value;

                Log("SMTP", "Sending AUTH LOGIN...");
                writer.WriteLine("AUTH LOGIN");
                SmtpRead(reader, "AUTH LOGIN", 334);

                Log("SMTP", "Sending username (base64)...");
                writer.WriteLine(Convert.ToBase64String(Encoding.ASCII.GetBytes(username)));
                SmtpRead(reader, "AUTH username", 334);

                Log("SMTP", "Sending password (base64)...");
                writer.WriteLine(Convert.ToBase64String(Encoding.ASCII.GetBytes(password)));
                SmtpRead(reader, "AUTH password", 235);
                Log("SMTP", "Authentication OK.");

                Log("SMTP", "MAIL FROM: <" + fromAddress + ">...");
                writer.WriteLine("MAIL FROM:<" + fromAddress + ">");
                SmtpRead(reader, "MAIL FROM", 250);

                Log("SMTP", "RCPT TO: <" + toAddress + ">...");
                writer.WriteLine("RCPT TO:<" + toAddress + ">");
                SmtpRead(reader, "RCPT TO", 250, 251);

                if (!string.IsNullOrWhiteSpace(ccAddress))
                {
                    Log("SMTP", "RCPT TO (CC): <" + ccAddress + ">...");
                    writer.WriteLine("RCPT TO:<" + ccAddress + ">");
                    SmtpRead(reader, "RCPT TO CC", 250, 251);
                }

                Log("SMTP", "Sending DATA...");
                writer.WriteLine("DATA");
                SmtpRead(reader, "DATA", 354);

                Log("SMTP", "Writing MIME message...");

                var bodyWriter = new StreamWriter(ssl, new UTF8Encoding(false))
                {
                    NewLine = "\r\n",
                    AutoFlush = true
                };

                string boundary = "BOUNDARY_" + Guid.NewGuid().ToString("N");
                string msgId = "<" + Guid.NewGuid().ToString("N") + "@local>";
                bool hasImage = inlineImage != null && inlineImage.Length > 0 && !string.IsNullOrWhiteSpace(inlineImageCid);

                bodyWriter.WriteLine("From: " + fromDisplay + " <" + fromAddress + ">");
                bodyWriter.WriteLine("To: " + toAddress);
                if (!string.IsNullOrWhiteSpace(ccAddress))
                    bodyWriter.WriteLine("Cc: " + ccAddress);
                bodyWriter.WriteLine("Subject: " + subject);
                bodyWriter.WriteLine("Message-ID: " + msgId);
                bodyWriter.WriteLine("Date: " + DateTime.UtcNow.ToString("r"));
                bodyWriter.WriteLine("MIME-Version: 1.0");
                bodyWriter.WriteLine("Content-Type: multipart/mixed; boundary=\"" + boundary + "\"");
                bodyWriter.WriteLine("X-Mailer: ASP.NET ImplicitSSL Sender");
                bodyWriter.WriteLine();

                string htmlB64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(htmlBody));

                if (hasImage)
                {
                    // multipart/mixed
                    //   multipart/related  -> HTML + inline image (Content-ID)
                    //   attachment (pdf)   -> optional
                    string relBoundary = "RELATED_" + Guid.NewGuid().ToString("N");

                    bodyWriter.WriteLine("--" + boundary);
                    bodyWriter.WriteLine("Content-Type: multipart/related; type=\"text/html\"; boundary=\"" + relBoundary + "\"");
                    bodyWriter.WriteLine();

                    bodyWriter.WriteLine("--" + relBoundary);
                    bodyWriter.WriteLine("Content-Type: text/html; charset=utf-8");
                    bodyWriter.WriteLine("Content-Transfer-Encoding: base64");
                    bodyWriter.WriteLine();
                    for (int i = 0; i < htmlB64.Length; i += 76)
                        bodyWriter.WriteLine(htmlB64.Substring(i, Math.Min(76, htmlB64.Length - i)));
                    Log("SMTP", "HTML part written (" + htmlB64.Length + " base64 chars).");

                    bodyWriter.WriteLine("--" + relBoundary);
                    bodyWriter.WriteLine("Content-Type: image/png; name=\"" + inlineImageCid + ".png\"");
                    bodyWriter.WriteLine("Content-Transfer-Encoding: base64");
                    bodyWriter.WriteLine("Content-ID: <" + inlineImageCid + ">");
                    bodyWriter.WriteLine("Content-Disposition: inline; filename=\"" + inlineImageCid + ".png\"");
                    bodyWriter.WriteLine();
                    string imgB64 = Convert.ToBase64String(inlineImage);
                    for (int i = 0; i < imgB64.Length; i += 76)
                        bodyWriter.WriteLine(imgB64.Substring(i, Math.Min(76, imgB64.Length - i)));
                    Log("SMTP", "Inline image written (" + imgB64.Length + " base64 chars), cid=" + inlineImageCid);

                    bodyWriter.WriteLine("--" + relBoundary + "--");
                }
                else
                {
                    bodyWriter.WriteLine("--" + boundary);
                    bodyWriter.WriteLine("Content-Type: text/html; charset=utf-8");
                    bodyWriter.WriteLine("Content-Transfer-Encoding: base64");
                    bodyWriter.WriteLine();
                    for (int i = 0; i < htmlB64.Length; i += 76)
                        bodyWriter.WriteLine(htmlB64.Substring(i, Math.Min(76, htmlB64.Length - i)));
                    Log("SMTP", "HTML part written (" + htmlB64.Length + " base64 chars).");
                }

                if (attachmentBytes != null && attachmentBytes.Length > 0)
                {
                    Log("SMTP", "Writing attachment: " + attachmentName +
                                " (" + attachmentBytes.Length + " bytes)...");
                    bodyWriter.WriteLine("--" + boundary);
                    bodyWriter.WriteLine("Content-Type: application/pdf");
                    bodyWriter.WriteLine("Content-Transfer-Encoding: base64");
                    bodyWriter.WriteLine("Content-Disposition: attachment; filename=\"" + attachmentName + "\"");
                    bodyWriter.WriteLine();

                    string pdfB64 = Convert.ToBase64String(attachmentBytes);
                    for (int i = 0; i < pdfB64.Length; i += 76)
                        bodyWriter.WriteLine(pdfB64.Substring(i, Math.Min(76, pdfB64.Length - i)));
                    Log("SMTP", "Attachment written (" + pdfB64.Length + " base64 chars).");
                }
                else
                {
                    Log("SMTP", "No attachment.");
                }

                bodyWriter.WriteLine("--" + boundary + "--");

                writer.WriteLine(".");
                string dataResp = SmtpReadRaw(reader, "END DATA", 250);
                string[] parts = dataResp.Split(' ');
                if (parts.Length > 1) LastMessageId = parts[1];
                Log("SMTP", "Message accepted by server. ServerMsgId=" + LastMessageId);

                Log("SMTP", "Sending QUIT...");
                writer.WriteLine("QUIT");
                SmtpRead(reader, "QUIT", 221);
                Log("SMTP", "QUIT acknowledged. Done.");
            }
        }
    }

    // =========================================================================
    // SaveEmailToFile - TestMode only
    // Saves email preview + attachment to ~/App_Data/email_test/
    // =========================================================================
    private static void SaveEmailToFile(
     string toAddress,
     string ccAddress,
     string subject,
     string htmlBody,
     byte[] attachmentBytes,
     string attachmentName,
     byte[] inlineImage = null,
     string inlineImageCid = null)
    {
        try
        {
            string appData = HttpContext.Current.Server.MapPath("~/App_Data/email_test");
            if (!Directory.Exists(appData)) Directory.CreateDirectory(appData);

            string timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            string baseName = Path.Combine(appData, timestamp);

            // the inline image is saved beside the preview and the cid: link is pointed at that file, so the preview shows the chart
            string previewBody = htmlBody;
            if (inlineImage != null && inlineImage.Length > 0 && !string.IsNullOrWhiteSpace(inlineImageCid))
            {
                string imgFile = timestamp + "_" + inlineImageCid + ".png";
                File.WriteAllBytes(Path.Combine(appData, imgFile), inlineImage);
                previewBody = (htmlBody ?? "").Replace("cid:" + inlineImageCid, imgFile);
                Log("TESTMODE", "Inline image saved: " + imgFile);
            }

            var summary = new StringBuilder();
            summary.AppendLine("<html><body style='font-family:Arial;padding:20px;'>");
            summary.AppendLine("<h2 style='color:#c00;'>[TEST MODE - Not actually sent]</h2>");
            summary.AppendLine("<table cellpadding='6' border='1' style='border-collapse:collapse;'>");
            summary.AppendLine("<tr><td><b>To</b></td><td>" + HttpUtility.HtmlEncode(toAddress) + "</td></tr>");
            summary.AppendLine("<tr><td><b>CC</b></td><td>" + HttpUtility.HtmlEncode(ccAddress ?? "") + "</td></tr>");
            summary.AppendLine("<tr><td><b>Subject</b></td><td>" + HttpUtility.HtmlEncode(subject) + "</td></tr>");
            summary.AppendLine("<tr><td><b>Timestamp (UTC)</b></td><td>" + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss") + "</td></tr>");
            if (attachmentBytes != null && attachmentBytes.Length > 0)
                summary.AppendLine("<tr><td><b>Attachment</b></td><td>" +
                    HttpUtility.HtmlEncode(attachmentName) + " (" + attachmentBytes.Length + " bytes)</td></tr>");
            summary.AppendLine("</table>");
            summary.AppendLine("<hr/><h3>Email Body Preview:</h3>");
            summary.AppendLine(previewBody);
            summary.AppendLine("</body></html>");

            File.WriteAllText(baseName + "_email.html", summary.ToString(), Encoding.UTF8);
            Log("TESTMODE", "Email preview saved: " + Path.GetFileName(baseName + "_email.html"));

            if (attachmentBytes != null && attachmentBytes.Length > 0)
            {
                File.WriteAllBytes(baseName + "_" + attachmentName, attachmentBytes);
                Log("TESTMODE", "Attachment saved: " + Path.GetFileName(baseName + "_" + attachmentName));
            }
        }
        catch (Exception ex)
        {
            Log("TESTMODE", "WARNING: Could not save test email to file: " + ex.Message);
        }
    }

    // =========================================================================
    // SMTP read helpers
    // =========================================================================
    private static void SmtpRead(StreamReader reader, string stage, params int[] expected)
    {
        SmtpReadRaw(reader, stage, expected);
    }

    private static string SmtpReadRaw(StreamReader reader, string stage, params int[] expected)
    {
        string line = null;
        int code = -1;

        do
        {
            line = reader.ReadLine();
            if (line == null)
                throw new InvalidOperationException(
                    "[" + stage + "] SMTP server closed connection unexpectedly.");
            Log("RSP", "< " + line);
            if (line.Length >= 3) int.TryParse(line.Substring(0, 3), out code);
        }
        while (line.Length >= 4 && line[3] == '-');

        if (expected != null && expected.Length > 0)
        {
            if (Array.IndexOf(expected, code) < 0)
                throw new InvalidOperationException(
                    "[" + stage + "] Unexpected SMTP response: " + line +
                    " (expected: " + string.Join("/", Array.ConvertAll(expected, c => c.ToString())) + ")");
        }

        return line;
    }

    // =========================================================================
    // Internal logger
    // =========================================================================
    private static void Log(string stage, string message)
    {
        LastLog.Add("[" + stage + "] " + message);
    }

    // =========================================================================
    // BuildLogHtml
    // =========================================================================
    public static string BuildLogHtml()
    {
        if (LastLog.Count == 0) return "";
        var sb = new StringBuilder("<br/><small><b>Diagnostic log:</b><br/>");
        foreach (var entry in LastLog)
            sb.Append(HttpUtility.HtmlEncode(entry)).Append("<br/>");
        sb.Append("</small>");
        return sb.ToString();
    }
}