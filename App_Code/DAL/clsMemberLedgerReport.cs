using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Globalization;
using System.Text;
using System.Web;
using SelectPdf;

// Member ledger of ONE member (monthly fee charges and receipts / donations, with a running balance): the same figures as the
// Member Ledger page. Used by the Donation History page (show, print, email) and the Member Ledger page (email).
//   Build   -> MemberLedgerData (lines, opening / total / closing balance)
//   ToHtml  -> the ledger as styled HTML (screen, print, PDF)
//   ToPdf   -> PDF bytes (SelectPdf, A4)
//   Email   -> sends it to the member: a short summary in the mail and the full ledger as a PDF attachment; the mail is in Email History.
// Balance: Dr = charged and not yet paid (due from the member), Cr = paid in advance.

public class MemberLedgerLine
{
    public DateTime Date;
    public string Voucher = "";
    public string Nature = "";
    public string Particulars = "";
    public decimal Debit, Credit, Balance;
    public long FeeId;
}

public class MemberLedgerData
{
    public string MemberId = "", MemberName = "", MembershipNo = "", Father = "", Family = "", Email = "", Cell = "";
    public string FromText = "Beginning", ToText = "Date", NatureText = "";
    public decimal Opening, TotalDebit, TotalCredit, Closing;
    public List<MemberLedgerLine> Lines = new List<MemberLedgerLine>();
    public DateTime GeneratedOn = DateTime.Now;
}

public static class clsMemberLedgerReport
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private static string Str(DataRow r, string col)
    {
        return r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToString(r[col]) : "";
    }

    private static decimal Dec(DataRow r, string col)
    {
        decimal v;
        return decimal.TryParse(Str(r, col), NumberStyles.Any, Inv, out v) ? v : 0m;
    }

    public static string FormatBalance(decimal v)
    {
        return Math.Abs(v).ToString("N2", Inv) + (v > 0 ? " Dr" : v < 0 ? " Cr" : "");
    }

    // natureId / natureText: only the rows of this nature of payment ("" or "0" = all)
    public static bool Build(string memberId, string companyId, DateTime? from, DateTime? to, string natureText, out MemberLedgerData data, out string error)
    {
        data = null;
        error = "";

        var m = new clsmembers { MemberID = memberId, CompanyID = companyId };
        if (!m.LoadMemberMst())
        {
            error = string.IsNullOrEmpty(m.ErrMessage) ? "Member record not found." : m.ErrMessage;
            return false;
        }

        var fee = new clsmemberContribution { MemberID = memberId, CompanyID = companyId };
        var ds = new DataSet();
        if (!fee.LoadMemberFeeDataSet(ref ds))
        {
            error = string.IsNullOrEmpty(fee.ErrMessage) ? "Unable to load the ledger." : fee.ErrMessage;
            return false;
        }

        var all = new List<MemberLedgerLine>();
        for (int t = 0; t < 2 && t < ds.Tables.Count; t++)
            foreach (DataRow r in ds.Tables[t].Rows)
            {
                string month = Str(r, "MonthName"), type = Str(r, "TransTypeName");
                string part = !string.IsNullOrWhiteSpace(month) ? (string.IsNullOrWhiteSpace(type) ? "Monthly Fee" : type) + " - " + month : type;
                string narr = Str(r, "Narration").Trim();
                if (narr.Length > 0) part += (part.Length > 0 ? " (" : "(") + narr + ")";

                DateTime d;
                long id;
                long.TryParse(Str(r, "MemberFeeID"), out id);
                string v = Str(r, "VoucherID").Trim();

                all.Add(new MemberLedgerLine
                {
                    Date = DateTime.TryParse(Str(r, "TransDate"), out d) ? d.Date : DateTime.MinValue,
                    FeeId = id,
                    Voucher = v == "0" ? "" : v,
                    Nature = type,
                    Particulars = part,
                    Debit = Dec(r, "Debit"),
                    Credit = Dec(r, "Credit")
                });
            }

        all.Sort((a, b) => { int c = a.Date.CompareTo(b.Date); return c != 0 ? c : a.FeeId.CompareTo(b.FeeId); });

        bool filterNature = !string.IsNullOrWhiteSpace(natureText) && natureText != "All Natures" && natureText != "All natures";
        if (filterNature)
            all.RemoveAll(x => !string.Equals((x.Nature ?? "").Trim(), natureText.Trim(), StringComparison.OrdinalIgnoreCase));

        data = new MemberLedgerData
        {
            MemberId = memberId,
            MemberName = ((m.Title ?? "") + " " + (m.MemberName ?? "")).Trim(),
            MembershipNo = m.MemberShipNo ?? "",
            Father = m.MemberFatherName ?? "",
            Email = (m.EmailID ?? "").Trim(),
            Cell = m.CellNo ?? "",
            FromText = from.HasValue ? from.Value.ToString("dd-MMM-yyyy", Inv) : "Beginning",
            ToText = to.HasValue ? to.Value.ToString("dd-MMM-yyyy", Inv) : "Date",
            NatureText = filterNature ? natureText : ""
        };

        // family name
        try
        {
            var fo = new clsmembers { CompanyID = companyId };
            var fds = new DataSet();
            if (fo.SearchFamilyName(ref fds) && fds.Tables.Count > 0)
                foreach (DataRow r in fds.Tables[0].Rows)
                    if (Convert.ToString(r["FamilyID"]) == m.FamilyID) { data.Family = Convert.ToString(r["FamilyName"]); break; }
        }
        catch { }

        // everything before From rolls into the opening balance
        decimal running = 0;
        foreach (var l in all)
        {
            if (from.HasValue && l.Date < from.Value.Date) { running += l.Debit - l.Credit; continue; }
            if (to.HasValue && l.Date > to.Value.Date) continue;

            running += l.Debit - l.Credit;
            l.Balance = running;
            data.TotalDebit += l.Debit;
            data.TotalCredit += l.Credit;
            data.Lines.Add(l);
        }

        data.Opening = running - (data.TotalDebit - data.TotalCredit);
        data.Closing = running;
        return true;
    }

    // ---------------------------------------------------------------- HTML (screen, print, PDF, email)
    private static string E(string s) { return HttpUtility.HtmlEncode(s ?? ""); }

    public static string ToHtml(MemberLedgerData d)
    {
        const string th = "background:#2c3e50;color:#ffffff;padding:6px 8px;font-size:11px;text-align:left;text-transform:uppercase;letter-spacing:.03em;";
        const string td = "padding:5px 8px;border-bottom:1px solid #e3e8ef;font-size:12px;vertical-align:top;";

        var sb = new StringBuilder();
        sb.Append("<div style=\"font-family:Segoe UI,Arial,Helvetica,sans-serif;color:#1f2a44;\">");
        sb.Append("<div style=\"font-size:20px;font-weight:700;\">Member Ledger</div>");
        sb.Append("<div style=\"font-size:13px;font-weight:600;color:#344054;margin-top:2px;\">Kathiawar Sunni Vohra Jamat</div>");
        sb.Append("<div style=\"font-size:12px;color:#52667d;margin:6px 0 2px 0;\"><b>").Append(E(d.MemberName)).Append("</b>  |  Membership # ").Append(E(d.MembershipNo))
          .Append("  |  Father: ").Append(E(d.Father)).Append("  |  Family: ").Append(E(d.Family)).Append("</div>");
        sb.Append("<div style=\"font-size:12px;color:#52667d;margin-bottom:8px;\">Period: ").Append(E(d.FromText)).Append(" to ").Append(E(d.ToText))
          .Append(d.NatureText != "" ? "  |  Nature: " + E(d.NatureText) : "").Append("  |  Printed ").Append(d.GeneratedOn.ToString("dd-MMM-yyyy HH:mm", Inv)).Append("</div>");

        sb.Append("<table style=\"border-collapse:collapse;width:100%;\"><thead><tr>");
        foreach (string h in new[] { "Date", "Voucher", "Nature", "Particulars" }) sb.Append("<th style=\"").Append(th).Append("\">").Append(h).Append("</th>");
        foreach (string h in new[] { "Debit", "Credit", "Balance" }) sb.Append("<th style=\"").Append(th).Append("text-align:right;\">").Append(h).Append("</th>");
        sb.Append("</tr></thead><tbody>");

        sb.Append("<tr style=\"background:#eef0f4;font-weight:700;\"><td style=\"").Append(td).Append("\" colspan=\"4\">Opening Balance</td><td style=\"").Append(td)
          .Append("\"></td><td style=\"").Append(td).Append("\"></td><td style=\"").Append(td).Append("text-align:right;\">").Append(FormatBalance(d.Opening)).Append("</td></tr>");

        bool alt = false;
        foreach (var l in d.Lines)
        {
            sb.Append("<tr style=\"background:").Append(alt ? "#f7f9fb" : "#ffffff").Append(";\">");
            sb.Append("<td style=\"").Append(td).Append("white-space:nowrap;\">").Append(l.Date == DateTime.MinValue ? "" : l.Date.ToString("dd-MMM-yy", Inv)).Append("</td>");
            sb.Append("<td style=\"").Append(td).Append("\">").Append(E(l.Voucher)).Append("</td>");
            sb.Append("<td style=\"").Append(td).Append("\">").Append(E(l.Nature)).Append("</td>");
            sb.Append("<td style=\"").Append(td).Append("\">").Append(E(l.Particulars)).Append("</td>");
            sb.Append("<td style=\"").Append(td).Append("text-align:right;\">").Append(l.Debit != 0 ? l.Debit.ToString("N2", Inv) : "").Append("</td>");
            sb.Append("<td style=\"").Append(td).Append("text-align:right;\">").Append(l.Credit != 0 ? l.Credit.ToString("N2", Inv) : "").Append("</td>");
            sb.Append("<td style=\"").Append(td).Append("text-align:right;white-space:nowrap;\">").Append(FormatBalance(l.Balance)).Append("</td>");
            sb.Append("</tr>");
            alt = !alt;
        }

        sb.Append("<tr style=\"background:#eef0f4;font-weight:700;\"><td style=\"").Append(td).Append("text-align:right;\" colspan=\"4\">Total / Closing Balance</td><td style=\"").Append(td)
          .Append("text-align:right;\">").Append(d.TotalDebit.ToString("N2", Inv)).Append("</td><td style=\"").Append(td).Append("text-align:right;\">")
          .Append(d.TotalCredit.ToString("N2", Inv)).Append("</td><td style=\"").Append(td).Append("text-align:right;white-space:nowrap;\">").Append(FormatBalance(d.Closing)).Append("</td></tr>");
        sb.Append("</tbody></table>");
        sb.Append("<div style=\"font-size:11px;color:#6b7a90;margin-top:6px;\">Dr = charged and not yet paid (due from the member). Cr = paid in advance.</div>");
        sb.Append("</div>");
        return sb.ToString();
    }

    // ---------------------------------------------------------------- PDF
    public static byte[] ToPdf(MemberLedgerData d)
    {
        string html = "<html><head><meta charset=\"utf-8\"></head><body style=\"margin:0\">" + ToHtml(d) + "</body></html>";

        var converter = new HtmlToPdf();
        converter.Options.PdfPageSize = PdfPageSize.A4;
        converter.Options.PdfPageOrientation = PdfPageOrientation.Portrait;
        converter.Options.MarginTop = 15;
        converter.Options.MarginBottom = 15;
        converter.Options.MarginLeft = 15;
        converter.Options.MarginRight = 15;

        PdfDocument doc = converter.ConvertHtmlString(html);
        byte[] bytes = doc.Save();
        doc.Close();
        return bytes;
    }

    // OnClientClick of the "Email to member" buttons: the confirm popup shows the address the ledger will be sent to
    // (the ShowConfirm helper of the layout shows its text as plain text, so nothing here is interpreted as HTML)
    public static string EmailConfirmScript(string emailAddress)
    {
        string email = (emailAddress ?? "").Trim();
        string text = email == ""
            ? "This member has no email address on file, so the email cannot be sent. Add it in Member Manage first."
            : "The ledger of the chosen period is sent as a PDF to:  " + email;

        return "return ShowConfirm(this,'Email the ledger to the member?','" + HttpUtility.JavaScriptStringEncode(text) + "','" +
               (email == "" ? "warning" : "question") + "','Send','#198754');";
    }

    // true when the last Email() only saved the mail to App_Data\email_test (SMTP_TestMode): nothing was really sent
    public static bool LastWasTestMode { get { return clsSendImplicitSslEmail.LastTestMode; } }

    // ---------------------------------------------------------------- email to the member
    // true = accepted for sending. error = a readable reason (no email address, SMTP problem ...)
    public static bool Email(MemberLedgerData d, out string error)
    {
        error = "";

        if (string.IsNullOrWhiteSpace(d.Email))
        {
            error = "This member has no email address.";
            return false;
        }

        try
        {
            byte[] pdf = null;
            try { pdf = ToPdf(d); } catch { pdf = null; }       // without the PDF library the full ledger goes inside the mail

            var details = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("Membership #", d.MembershipNo),
                new KeyValuePair<string, string>("Period", d.FromText + " to " + d.ToText + (d.NatureText != "" ? "  (" + d.NatureText + ")" : "")),
                new KeyValuePair<string, string>("Opening balance", FormatBalance(d.Opening)),
                new KeyValuePair<string, string>("Charged (Debit)", "Rs. " + d.TotalDebit.ToString("N2", Inv)),
                new KeyValuePair<string, string>("Paid (Credit)", "Rs. " + d.TotalCredit.ToString("N2", Inv)),
                new KeyValuePair<string, string>("Closing balance", FormatBalance(d.Closing))
            };

            string intro = pdf != null
                ? "Your ledger of monthly fee and donations is attached as a PDF. A summary is below."
                : "Your ledger of monthly fee and donations is below.";

            string closing = d.Closing > 0
                ? "Dr means an amount is due from you. Please settle it with the jamat office. JazakAllah Khair."
                : d.Closing < 0 ? "Cr means you have paid in advance. JazakAllah Khair for your support." : "Your account is settled. JazakAllah Khair.";

            string body = clsEmailTemplate.Build("Member Ledger", d.MemberName, intro, details, null, null, closing, pdf != null ? null : ToHtml(d));

            clsSendImplicitSslEmail.SendEmail(
                ConfigurationManager.AppSettings["SMTP_Host"],
                int.Parse(ConfigurationManager.AppSettings["SMTP_Port"]),
                ConfigurationManager.AppSettings["SMTP_Username"],
                ConfigurationManager.AppSettings["SMTP_Password"],
                ConfigurationManager.AppSettings["SMTP_From"],
                "KSVJ Ledger",
                d.Email, "", "Member Ledger - Kathiawar Sunni Vohra Jamat",
                body, pdf, pdf == null ? null : "MemberLedger-" + d.MembershipNo + "-" + DateTime.Today.ToString("yyyyMMdd", Inv) + ".pdf",
                1,      // a person is waiting on the button: one attempt (15 s at most) instead of the 3 retries (about 50 s) used for background mails
                bool.Parse(ConfigurationManager.AppSettings["SMTP_IgnoreInvalidCert"] ?? "false"),
                "Member Ledger", d.MemberId);

            return true;
        }
        catch (Exception ex)
        {
            error = "The email could not be sent: " + ex.Message;
            return false;
        }
    }
}
