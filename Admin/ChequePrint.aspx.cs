using System;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI.WebControls;

// Print Cheque: ChequePrint.aspx?id=<payment voucher>. Opens from the voucher (Admin/VoucherEntry.aspx).
// Number, date and amount always come from the posted voucher; the user gives only the payee, the crossing and the printer.
// Page -> clsChequePrint -> sp_Cheque_List / sp_Cheque_Print_Start (SQL\cheque_print.sql); the PDF is made by ChequePdf.
public partial class Admin_ChequePrint : System.Web.UI.Page
{
    protected string PdfToken = "";

    private DataSet _ds;
    private long _voucher;

    private clsChequePrint NewService()
    {
        return new clsChequePrint { CompanyId = Convert.ToString(Session["CompanyId"]), UserName = Convert.ToString(Session["UserName"]) };
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!clsChequePrint.RoleHas(Session, "VouchersList.aspx"))
        {
            Session["AccessDeniedMsg"] = "You do not have access to that page.";
            Response.Redirect("Dashboard.aspx", true);
            return;
        }

        if (!long.TryParse(Request.QueryString["id"], out _voucher)) { Response.Redirect("VouchersList.aspx?keep=1", true); return; }

        lnkBack.HRef = "VoucherEntry.aspx?id=" + _voucher;
        pnlForm.Visible = LoadVoucher();
        if (!pnlForm.Visible || IsPostBack) return;

        foreach (DataRow r in _ds.Tables[1].Rows)
            ddlCheque.Items.Add(new ListItem(Convert.ToString(r["ChequeNo"]), Convert.ToString(r["ChequeNo"])));
        if (ddlCheque.Items.FindByValue(Request.QueryString["no"] ?? "") != null) ddlCheque.SelectedValue = Request.QueryString["no"];

        FillPrinters();
        ShowCheque();

        string token = Request.QueryString["t"] ?? "";
        if (token.Length > 0 && token == Convert.ToString(Session["ChequePdfToken"]))
        {
            PdfToken = token;
            pnlPdf.Visible = true;
            pnlForm.Visible = false;
            litReadyNo.Text = HttpUtility.HtmlEncode(ddlCheque.SelectedValue);
        }
    }

    // loads the voucher and says why it cannot be printed; true = there is a cheque to print
    private bool LoadVoucher()
    {
        var svc = NewService();
        _ds = new DataSet();
        if (!svc.LoadCheques(_voucher, ref _ds)) { Say("danger", svc.ErrMessage); return false; }
        if (_ds.Tables[0].Rows.Count == 0) { Say("danger", "The voucher was not found."); return false; }

        DataRow v = _ds.Tables[0].Rows[0];
        litVoucher.Text = HttpUtility.HtmlEncode("Payment voucher " + _voucher + ", " + Convert.ToDateTime(v["VoucherDate"]).ToString("dd-MM-yyyy") + ", paid from "
                                                 + v["BankAccountId"] + " - " + v["BankAccountTitle"]);

        pnlHistory.Visible = _ds.Tables[2].Rows.Count > 0;
        gvHistory.DataSource = _ds.Tables[2];
        gvHistory.DataBind();

        if (Convert.ToString(v["VoucherType"]) != "PV") { Say("warning", "Cheques are printed only from payment vouchers."); return false; }
        if (!Convert.ToString(v["BankAccountId"]).StartsWith("1307")) { Say("warning", "This voucher is not paid from a bank account."); return false; }
        if (!(bool)v["IsPost"]) { Say("warning", "Post the voucher first. Then the amount on the cheque cannot change any more."); return false; }
        if (_ds.Tables[1].Rows.Count == 0) { Say("warning", "No line of this voucher has a cheque number."); return false; }
        if (!(bool)v["HasLayout"] || !(bool)v["IsReady"])
        {
            Say("warning", (bool)v["HasLayout"] ? "The cheque layout of this bank is not marked as tested yet. The Admin does this in Accounts > Cheque Layout."
                                                : "This bank has no cheque layout yet. The Admin adds it in Accounts > Cheque Layout.");
            return false;
        }
        return true;
    }

    private void FillPrinters()
    {
        var ds = new DataSet();
        if (!NewService().LoadLayout("", ref ds)) return;
        foreach (DataRow r in ds.Tables[2].Rows)
            ddlPrinter.Items.Add(new ListItem(Convert.ToString(r["PrinterName"]), Convert.ToString(r["PrinterId"])));
        if (ddlPrinter.Items.Count == 0) ddlPrinter.Items.Add(new ListItem("Page of the cheque size, no correction", "0"));
    }

    private DataRow Cheque()
    {
        return _ds.Tables[1].Rows.Cast<DataRow>().FirstOrDefault(r => Convert.ToString(r["ChequeNo"]) == ddlCheque.SelectedValue);
    }

    private DataRow LastPrint()
    {
        return _ds.Tables[2].Rows.Cast<DataRow>().FirstOrDefault(r => string.Equals(Convert.ToString(r["ChequeNo"]), ddlCheque.SelectedValue, StringComparison.OrdinalIgnoreCase));
    }

    private void ShowCheque()
    {
        DataRow c = Cheque(), last = LastPrint();
        if (c == null) return;

        decimal amount = Convert.ToDecimal(c["Amount"]);
        litDate.Text = Convert.ToDateTime(c["ChequeDate"]).ToString("dd-MM-yyyy");
        litDateNote.Text = Convert.ToInt32(c["Dates"]) == 0 ? "no cheque date, voucher date used" : Convert.ToInt32(c["Dates"]) > 1 ? "the lines have different dates, the last is used" : "";
        litAmount.Text = amount.ToString("N2", CultureInfo.InvariantCulture);
        litLines.Text = Convert.ToInt32(c["Lines"]) > 1 ? "total of " + c["Lines"] + " lines" : "";
        litWords.Text = HttpUtility.HtmlEncode(new ChequeText { Amount = amount }.Words);

        pnlReason.Visible = last != null;
        txtReason.Text = "";
        txtPayee.Text = last == null ? "" : Convert.ToString(last["Payee"]);

        var sb = new StringBuilder();
        foreach (DataRow r in _ds.Tables[3].Rows)
            sb.Append("<option value=\"").Append(HttpUtility.HtmlAttributeEncode(Convert.ToString(r["Payee"]))).Append("\"></option>");
        litPayees.Text = sb.ToString();
    }

    protected void ddlCheque_Changed(object sender, EventArgs e)
    {
        if (pnlForm.Visible) ShowCheque();
    }

    protected void btnPrint_Click(object sender, EventArgs e)
    {
        if (!pnlForm.Visible) return;

        DataRow c = Cheque();
        if (c == null) { Say("danger", "Choose the cheque."); return; }

        string reason = txtReason.Text.Trim();
        if (LastPrint() != null && reason.Length < 5)
        {
            pnlReason.Visible = true;
            Say("danger", "This cheque was already printed. Write the reason for printing it again.");
            return;
        }

        var svc = NewService();
        var ds = new DataSet();
        if (!svc.LoadLayout(Convert.ToString(_ds.Tables[0].Rows[0]["BankAccountId"]), ref ds)) { Say("danger", svc.ErrMessage); return; }
        if (ds.Tables[1].Rows.Count == 0) { Say("danger", "This bank has no cheque layout."); return; }

        var text = new ChequeText
        {
            Date = Convert.ToDateTime(c["ChequeDate"]), Amount = Convert.ToDecimal(c["Amount"]), Payee = txtPayee.Text.Trim(), Crossed = chkCrossed.Checked
        };
        byte[] pdf;

        try
        {
            DataRow l = ds.Tables[1].Rows[0];
            DataRow p = ds.Tables[2].Rows.Cast<DataRow>().FirstOrDefault(r => Convert.ToString(r["PrinterId"]) == ddlPrinter.SelectedValue);
            if (p == null && ddlPrinter.SelectedValue != "0") { Say("danger", "This printer was deleted. Open the page again."); return; }

            pdf = ChequePdf.Build(ChequeLayout.Parse(Convert.ToDecimal(l["WidthMm"]), Convert.ToDecimal(l["HeightMm"]), Convert.ToString(l["Fields"])),
                                  p == null ? new ChequePrinter() : clsChequePrint.PrinterFrom(p), text, false);
        }
        catch (ArgumentException ex) { Say("danger", ex.Message); return; }

        // the history is written first; the PDF is given only when the database agrees
        switch (svc.Start(_voucher, ddlCheque.SelectedValue, text, reason))
        {
            case "OK":
                Response.Redirect("ChequePrint.aspx?id=" + _voucher + "&no=" + HttpUtility.UrlEncode(ddlCheque.SelectedValue) + "&t=" + clsChequePrint.Keep(Session, pdf), true);
                break;
            case "PRINTED":
                pnlReason.Visible = true;
                Say("danger", "Somebody has just printed this cheque. Write the reason if it must be printed again.");
                break;
            case "CHANGED": Say("danger", "The voucher was changed meanwhile. Open it again and check it."); break;
            case "NOTREADY": Say("danger", "The cheque layout of this bank is not marked as tested."); break;
            case "BUSY": Say("danger", "Another user is printing this cheque. Try again."); break;
            default: Say("danger", "The cheque was not created. " + svc.ErrMessage); break;
        }
    }

    private void Say(string kind, string message)
    {
        litMsg.Text = "<div class=\"alert alert-" + kind + " py-2\">" + HttpUtility.HtmlEncode(message) + "</div>";
    }
}
