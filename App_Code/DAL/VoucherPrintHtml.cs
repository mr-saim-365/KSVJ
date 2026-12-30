using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Hosting;

// The printed voucher (Payment / Receipt / Journal) on one A4 page: letterhead with the logo, voucher band, details,
// lines with totals, amount in words, signatures. Built with tables only, so the PDF converter renders it like the screen.
// Data = Account_Voucher_Get (result set 1 = header, 2 = lines). Used by Admin/VoucherPrint.ashx (screen / print and PDF).
public static class VoucherPrintHtml
{
    private static string E(object s) { return HttpUtility.HtmlEncode(Convert.ToString(s) ?? ""); }
    private static string N(decimal d) { return d.ToString("#,##0.00", CultureInfo.InvariantCulture); }
    private static string D(object d) { return Convert.ToDateTime(d).ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture); }

    private static string _logo;

    private static string Logo()
    {
        if (_logo == null)
        {
            string path = HostingEnvironment.MapPath("~/Images/Jamaat-Logo.jpeg");
            _logo = path != null && File.Exists(path) ? "data:image/jpeg;base64," + Convert.ToBase64String(File.ReadAllBytes(path)) : "";
        }
        return _logo;
    }

    public static string Build(DataSet ds, string companyName, string address, string printedBy, bool autoPrint)
    {
        DataRow h = ds.Tables[0].Rows[0];
        List<DataRow> lines = ds.Tables[1].Rows.Cast<DataRow>().ToList();

        string type = Convert.ToString(h["VoucherType"]);
        bool isJV = type == "JV", isPV = type == "PV", isRV = type == "RV";
        bool posted = Convert.ToString(h["IsPost"]) == "True";

        string title = isPV ? "PAYMENT VOUCHER" : isRV ? "RECEIPT VOUCHER" : isJV ? "JOURNAL VOUCHER" : "VOUCHER (" + type + ")";
        decimal totD = lines.Sum(r => Convert.ToDecimal(r["Debit"]));
        decimal totC = lines.Sum(r => Convert.ToDecimal(r["Credit"]));
        decimal amount = isPV ? totD : isRV ? totC : totD;
        bool cheques = !isJV && lines.Any(r => Convert.ToString(r["ChequeNo"]).Trim().Length > 0);

        string createdBy = h.Table.Columns.Contains("CreatedByName") ? Convert.ToString(h["CreatedByName"]) : "";
        string reference = Convert.ToString(h["Reference"]).Trim();
        if (reference == "0") reference = "";

        var sb = new StringBuilder();
        sb.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\" /><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\" /><title>")
          .Append(E(title)).Append(" ").Append(E(h["VoucherId"])).Append("</title><style>")
          .Append("@page{size:A4 portrait;margin:10mm}")
          .Append("*{box-sizing:border-box;-webkit-print-color-adjust:exact;print-color-adjust:exact}")
          .Append("body{margin:0;font-family:'Segoe UI',Arial,Helvetica,sans-serif;font-size:12px;color:#000;background:#e9ebf1}")
          .Append("table{border-collapse:collapse;width:100%}")
          .Append(".sheet{width:190mm;margin:16px auto;background:#fff;padding:10mm 9mm;box-shadow:0 2px 14px rgba(0,0,0,.14)}")
          .Append(".head td{vertical-align:middle;padding:0}.head img{width:78px;height:78px;-webkit-filter:grayscale(100%);filter:grayscale(100%)}")
          .Append(".co{font-size:23px;font-weight:700;line-height:1.15}.ad{font-size:10.5px;margin-top:3px}")
          .Append(".no{text-align:right;white-space:nowrap}.no small{display:block;font-size:9.5px;letter-spacing:.12em}")
          .Append(".no b{display:block;font-size:22px}.no span{font-size:12px;font-weight:600}")
          .Append(".band{margin-top:10px;border-top:2px solid #000;border-bottom:2px solid #000;text-align:center;font-size:15px;font-weight:700;letter-spacing:.22em;padding:5px}")
          .Append(".info{margin-top:10px;border:1px solid #000}.info td{padding:7px 10px;vertical-align:top;border-bottom:1px solid #000}")
          .Append(".info td.l{width:21%;font-size:9.5px;letter-spacing:.08em;text-transform:uppercase;padding-top:9px}.info td.v{font-weight:600}")
          .Append(".lines{margin-top:12px}.lines th{border:1px solid #000;border-bottom:2px solid #000;font-size:10px;letter-spacing:.07em;text-transform:uppercase;padding:7px 8px;text-align:left}")
          .Append(".lines td{border:1px solid #000;padding:7px 8px;vertical-align:top}.lines th.r,.lines td.r{text-align:right;white-space:nowrap}")
          .Append(".lines th.c,.lines td.c{text-align:center}")
          .Append(".acc{font-weight:700}.code{font-weight:600;margin-right:6px}.note{margin-top:2px}")
          .Append(".lines tr.total td{border-top:2px solid #000;border-bottom:2px solid #000;font-weight:700;font-size:13.5px}")
          .Append(".words{margin-top:12px;border:1px solid #000;padding:8px 12px;font-weight:600}")
          .Append(".words small{display:block;font-size:9.5px;letter-spacing:.08em;font-weight:400}")
          .Append(".nar{margin-top:10px;padding:0 2px}")
          .Append(".sign{table-layout:fixed;margin-top:58px}.sign td{padding:0 7px;text-align:center}.sign span{display:block;border-top:1.5px solid #000;padding-top:5px;font-weight:600;font-size:11.5px}")
          .Append(".foot{margin-top:18px;border-top:1px solid #000;padding-top:6px;font-size:10px}.foot td{padding:0}")
          .Append(".draft{margin-top:10px;text-align:center;font-weight:700;letter-spacing:.14em;border:2px dashed #000;padding:4px}")
          .Append(".bar{text-align:center;margin:12px 0 0}.bar button,.bar a{font:600 13px 'Segoe UI',Arial,sans-serif;border:1px solid #1d2440;border-radius:6px;padding:7px 18px;margin:0 4px;cursor:pointer;text-decoration:none;display:inline-block}")
          .Append(".bar button{background:#1d2440;color:#fff}.bar a{background:#fff;color:#1d2440}")
          .Append("@media print{body{background:#fff}.sheet{width:auto;margin:0;padding:0;box-shadow:none}.bar{display:none}}")
          .Append("</style></head><body>");

        if (autoPrint)
            sb.Append("<div class=\"bar\"><button onclick=\"window.print()\">Print</button><a href=\"VoucherPrint.ashx?id=").Append(E(h["VoucherId"])).Append("&amp;pdf=1\">Download PDF</a></div>");

        // letterhead: logo, company, voucher number and date
        sb.Append("<div class=\"sheet\"><table class=\"head\"><tr>");
        if (Logo().Length > 0)
            sb.Append("<td style=\"width:92px\"><img src=\"").Append(Logo()).Append("\" alt=\"\" /></td>");
        sb.Append("<td><div class=\"co\">").Append(E(companyName)).Append("</div>");
        if (!string.IsNullOrEmpty(address))
            sb.Append("<div class=\"ad\">").Append(E(address)).Append("</div>");
        sb.Append("</td><td class=\"no\"><small>VOUCHER NO</small><b>").Append(E(h["VoucherId"])).Append("</b><span>").Append(D(h["VoucherDate"])).Append("</span></td></tr></table>");

        sb.Append("<div class=\"band\">").Append(E(title)).Append("</div>");
        if (!posted)
            sb.Append("<div class=\"draft\">DRAFT - NOT POSTED</div>");

        var info = new List<string[]>();
        if (!isJV)
            info.Add(new[] { isPV ? "Paid from" : "Received in", E(h["BankAccountId"]) + " - " + E(h["BankAccountTitle"]) });
        if (reference.Length > 0)
            info.Add(new[] { "Reference", E(reference) });
        if (info.Count > 0)
        {
            sb.Append("<table class=\"info\">");
            foreach (string[] row in info)
                sb.Append("<tr><td class=\"l\">").Append(row[0]).Append("</td><td class=\"v\">").Append(row[1]).Append("</td></tr>");
            sb.Append("</table>");
        }

        // lines; the total is a normal last row, so it prints once at the end and not on every page
        sb.Append("<table class=\"lines\"><thead><tr><th class=\"c\" style=\"width:34px\">#</th><th>Account and narration</th>");
        if (cheques)
            sb.Append("<th class=\"c\" style=\"width:86px\">Cheque #</th><th class=\"c\" style=\"width:86px\">Cheque date</th>");
        if (isJV)
            sb.Append("<th class=\"r\" style=\"width:100px\">Debit</th><th class=\"r\" style=\"width:100px\">Credit</th>");
        else
            sb.Append("<th class=\"r\" style=\"width:110px\">Amount</th>");
        sb.Append("</tr></thead><tbody>");

        int i = 0;
        foreach (DataRow r in lines)
        {
            decimal d = Convert.ToDecimal(r["Debit"]), c = Convert.ToDecimal(r["Credit"]);
            sb.Append("<tr><td class=\"c\">").Append(++i).Append("</td><td><div class=\"acc\"><span class=\"code\">").Append(E(r["AccountId"])).Append("</span>").Append(E(r["AccountTitle"])).Append("</div>");
            if (!string.IsNullOrWhiteSpace(Convert.ToString(r["Narration"])))
                sb.Append("<div class=\"note\">").Append(E(r["Narration"])).Append("</div>");
            sb.Append("</td>");

            if (cheques)
            {
                // no cheque date is stored as 01-Jan-1900 (or empty): print nothing
                string cd = r["ChequeDate"] == DBNull.Value || Convert.ToDateTime(r["ChequeDate"]).Year <= 1900 ? "" : D(r["ChequeDate"]);
                sb.Append("<td class=\"c\">").Append(E(r["ChequeNo"])).Append("</td><td class=\"c\">").Append(cd).Append("</td>");
            }

            if (isJV)
                sb.Append("<td class=\"r\">").Append(d != 0 ? N(d) : "").Append("</td><td class=\"r\">").Append(c != 0 ? N(c) : "").Append("</td>");
            else
                sb.Append("<td class=\"r\">").Append(N(isPV ? d : c)).Append("</td>");
            sb.Append("</tr>");
        }

        sb.Append("<tr class=\"total\"><td class=\"r\" colspan=\"").Append(cheques ? 4 : 2).Append("\">TOTAL (PKR)</td>");
        if (isJV)
            sb.Append("<td class=\"r\">").Append(N(totD)).Append("</td><td class=\"r\">").Append(N(totC)).Append("</td>");
        else
            sb.Append("<td class=\"r\">").Append(N(amount)).Append("</td>");
        sb.Append("</tr></tbody></table>");

        sb.Append("<div class=\"words\"><small>AMOUNT IN WORDS</small>").Append(E(InWords(amount))).Append("</div>");

        // the header narration is left out when a line already says the same
        string narration = Convert.ToString(h["Narration"]).Trim();
        if (narration.Length > 0 && !lines.Any(r => string.Equals(Convert.ToString(r["Narration"]).Trim(), narration, StringComparison.OrdinalIgnoreCase)))
            sb.Append("<div class=\"nar\"><b>Narration:</b> ").Append(E(h["Narration"])).Append("</div>");

        sb.Append("<table class=\"sign\"><tr><td><span>Accountant</span></td><td><span>Treasurer</span></td><td><span>Secretary</span></td><td><span>Int. Auditor</span></td>");
        if (!isJV)
            sb.Append("<td><span>").Append(isPV ? "Received By" : "Paid By").Append("</span></td>");
        sb.Append("</tr></table>");

        sb.Append("<table class=\"foot\"><tr><td>Created by: ").Append(E(string.IsNullOrEmpty(createdBy) ? "-" : createdBy))
          .Append(" &nbsp;|&nbsp; Printed by: ").Append(E(printedBy)).Append("</td><td style=\"text-align:right\">")
          .Append(DateTime.Now.ToString("dd-MMM-yyyy h:mm tt", CultureInfo.InvariantCulture)).Append("</td></tr></table></div>");

        if (autoPrint)
            sb.Append("<script>window.onload=function(){setTimeout(function(){window.print();},500);};</script>");

        sb.Append("</body></html>");
        return sb.ToString();
    }

    private static readonly string[] Ones =
    {
        "", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine", "Ten", "Eleven", "Twelve", "Thirteen",
        "Fourteen", "Fifteen", "Sixteen", "Seventeen", "Eighteen", "Nineteen"
    };
    private static readonly string[] Tens = { "", "", "Twenty", "Thirty", "Forty", "Fifty", "Sixty", "Seventy", "Eighty", "Ninety" };

    // South Asian grouping: crore, lakh, thousand
    private static string Words(long n)
    {
        if (n >= 10000000) return (Words(n / 10000000) + " Crore " + Words(n % 10000000)).Trim();
        if (n >= 100000) return (Words(n / 100000) + " Lakh " + Words(n % 100000)).Trim();
        if (n >= 1000) return (Words(n / 1000) + " Thousand " + Words(n % 1000)).Trim();
        if (n >= 100) return (Ones[n / 100] + " Hundred " + Words(n % 100)).Trim();
        return n < 20 ? Ones[n] : (Tens[n / 10] + " " + Ones[n % 10]).Trim();
    }

    public static string InWords(decimal amount)
    {
        amount = Math.Round(Math.Abs(amount), 2);
        long rupees = (long)Math.Truncate(amount);
        int paisa = (int)((amount - rupees) * 100);
        return "Rupees " + (rupees == 0 ? "Zero" : Words(rupees)) + (paisa > 0 ? " and " + Words(paisa) + " Paisa" : "") + " Only";
    }
}