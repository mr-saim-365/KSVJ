using System;
using System.Collections.Generic;
using System.Text;
using System.Web;

// One layout for the emails KSVJ sends to members (receipts, transaction received / approved): a coloured header with the
// jamat name and the title of the mail, greeting, short message, a table of details, an optional highlighted amount, a closing
// line and a small footer. Table based with inline styles so mail programs show it the same way. Everything is HTML-encoded here.
//
//   string body = clsEmailTemplate.Build("Donation Receipt", memberName,
//                     "We have received your donation. Details are below:",
//                     new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("Membership #", no) },
//                     "Amount received", "Rs. 1,000", "May Allah accept it and reward you.");
public static class clsEmailTemplate
{
    private const string Org = "Kathiawar Sunni Vohra Jamat";
    private const string Brand = "#2c3e50";       // header colour (same as the website)
    private const string Accent = "#198754";

    private static string E(string s) { return HttpUtility.HtmlEncode(s ?? ""); }

    public static string Build(string title, string memberName, string intro,
                               IList<KeyValuePair<string, string>> details = null,
                               string highlightLabel = null, string highlightValue = null,
                               string closing = null, string rawHtml = null)
    {
        var sb = new StringBuilder();

        sb.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"></head>");
        sb.Append("<body style=\"margin:0;padding:0;background:#f3f5f8;font-family:Segoe UI,Arial,Helvetica,sans-serif;color:#1f2a44;\">");
        sb.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"background:#f3f5f8;padding:24px 0;\"><tr><td align=\"center\">");
        sb.Append("<table role=\"presentation\" width=\"600\" cellpadding=\"0\" cellspacing=\"0\" style=\"width:100%;max-width:600px;background:#ffffff;border:1px solid #e3e8ef;border-radius:10px;overflow:hidden;\">");

        // header
        sb.Append("<tr><td style=\"background:").Append(Brand).Append(";padding:20px 28px;\">");
        sb.Append("<div style=\"color:#ffffff;font-size:13px;letter-spacing:.06em;text-transform:uppercase;opacity:.85;\">").Append(E(Org)).Append("</div>");
        sb.Append("<div style=\"color:#ffffff;font-size:22px;font-weight:700;margin-top:4px;\">").Append(E(title)).Append("</div>");
        sb.Append("</td></tr>");

        // body
        sb.Append("<tr><td style=\"padding:26px 28px 8px 28px;font-size:15px;line-height:1.55;\">");
        sb.Append("<p style=\"margin:0 0 12px 0;\">Dear <b>").Append(E(memberName)).Append("</b>,</p>");
        if (!string.IsNullOrWhiteSpace(intro))
            sb.Append("<p style=\"margin:0 0 16px 0;\">").Append(E(intro)).Append("</p>");
        sb.Append("</td></tr>");

        // highlighted amount
        if (!string.IsNullOrWhiteSpace(highlightValue))
        {
            sb.Append("<tr><td style=\"padding:0 28px 8px 28px;\">");
            sb.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"background:#eef7f1;border:1px solid #cfe8d8;border-radius:8px;\"><tr><td style=\"padding:14px 18px;\">");
            if (!string.IsNullOrWhiteSpace(highlightLabel))
                sb.Append("<div style=\"font-size:12px;color:#52667d;text-transform:uppercase;letter-spacing:.05em;\">").Append(E(highlightLabel)).Append("</div>");
            sb.Append("<div style=\"font-size:26px;font-weight:700;color:").Append(Accent).Append(";margin-top:2px;\">").Append(E(highlightValue)).Append("</div>");
            sb.Append("</td></tr></table></td></tr>");
        }

        // details
        if (details != null && details.Count > 0)
        {
            sb.Append("<tr><td style=\"padding:8px 28px 8px 28px;\">");
            sb.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"border-collapse:collapse;font-size:14px;\">");
            bool alt = false;
            foreach (var kv in details)
            {
                if (string.IsNullOrWhiteSpace(kv.Value)) continue;
                sb.Append("<tr style=\"background:").Append(alt ? "#f7f9fb" : "#ffffff").Append(";\">");
                sb.Append("<td style=\"padding:9px 12px;border-bottom:1px solid #e8ecf1;color:#52667d;width:38%;\">").Append(E(kv.Key)).Append("</td>");
                sb.Append("<td style=\"padding:9px 12px;border-bottom:1px solid #e8ecf1;font-weight:600;\">").Append(E(kv.Value)).Append("</td>");
                sb.Append("</tr>");
                alt = !alt;
            }
            sb.Append("</table></td></tr>");
        }

        // a block of HTML built by the caller (for example a table); the caller is responsible for encoding its content
        if (!string.IsNullOrEmpty(rawHtml))
            sb.Append("<tr><td style=\"padding:8px 28px;\">").Append(rawHtml).Append("</td></tr>");

        // closing
        sb.Append("<tr><td style=\"padding:14px 28px 26px 28px;font-size:15px;line-height:1.55;\">");
        if (!string.IsNullOrWhiteSpace(closing))
            sb.Append("<p style=\"margin:0 0 14px 0;\">").Append(E(closing)).Append("</p>");
        sb.Append("<p style=\"margin:0;\">Regards,<br/><b>").Append(E(Org)).Append("</b></p>");
        sb.Append("</td></tr>");

        // footer
        sb.Append("<tr><td style=\"background:#f7f9fb;border-top:1px solid #e3e8ef;padding:14px 28px;font-size:12px;color:#7a8794;line-height:1.5;\">");
        sb.Append("This is an automatic message from the ").Append(E(Org)).Append(" website, sent on ")
          .Append(DateTime.Now.ToString("dd-MMM-yyyy")).Append(". Please keep it as your record. If a detail above looks wrong, contact the jamat office.");
        sb.Append("</td></tr>");

        sb.Append("</table></td></tr></table></body></html>");
        return sb.ToString();
    }
}
