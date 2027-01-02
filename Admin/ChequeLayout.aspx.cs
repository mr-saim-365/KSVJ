using System;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.UI.WebControls;

// Cheque Layout (Accounts -> Cheque Layout, Admin): the place of every detail on the cheque of each bank account, and the printers.
// The drawing is js/cheque-layout.js. Page -> clsChequePrint -> sp_Cheque_Layout_* / sp_Cheque_Printer_* (SQL\cheque_print.sql).
public partial class Admin_ChequeLayout : System.Web.UI.Page
{
    protected string PdfToken = "";

    private clsChequePrint NewService()
    {
        return new clsChequePrint { CompanyId = Convert.ToString(Session["CompanyId"]), UserName = Convert.ToString(Session["UserName"]) };
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!clsChequePrint.RoleHas(Session, "ChequeLayout.aspx"))
        {
            Session["AccessDeniedMsg"] = "You do not have access to that page.";
            Response.Redirect("Dashboard.aspx", true);
            return;
        }

        if (IsPostBack) return;

        FillBanks(Request.QueryString["bank"]);
        FillPrinters("");
        ShowLayout();
        ShowPrinter();
        if (Request.QueryString["m"] == "s") Say("success", "Layout saved." + (Request.QueryString["size"] == null ? "" :
            " By its resolution, the scan is " + Request.QueryString["size"] + ". Compare this with the width and height you measured."));
    }

    // the scan is not in the view state: put it back after every button
    protected void Page_PreRender(object sender, EventArgs e)
    {
        DataSet ds = Data(ddlBank.SelectedValue);
        byte[] scan = ds == null || ds.Tables[1].Rows.Count == 0 ? null : ds.Tables[1].Rows[0]["Scan"] as byte[];
        hdnScan.Value = scan == null ? "" : Convert.ToBase64String(scan);
        btnDeletePrinter.Visible = ddlPrinter.SelectedValue != "0";
    }

    private DataSet Data(string bank)
    {
        var svc = NewService();
        var ds = new DataSet();
        if (svc.LoadLayout(bank, ref ds)) return ds;
        Say("danger", svc.ErrMessage);
        return null;
    }

    // ---------------------------------------------------------------- layout

    private void FillBanks(string select)
    {
        ddlBank.Items.Clear();
        DataSet ds = Data("");
        if (ds != null)
            foreach (DataRow r in ds.Tables[0].Rows)
                ddlBank.Items.Add(new ListItem(r["AccountID"] + " - " + r["AccountTitle"] + " (" + r["State"] + ")", Convert.ToString(r["AccountID"])));
        if (ddlBank.Items.FindByValue(select ?? "") != null) ddlBank.SelectedValue = select;
    }

    private void ShowLayout()
    {
        DataSet ds = Data(ddlBank.SelectedValue);
        ChequeLayout lay = ChequeLayout.Example();
        chkReady.Checked = false;

        if (ds != null && ds.Tables[1].Rows.Count > 0)
        {
            DataRow r = ds.Tables[1].Rows[0];
            lay = ChequeLayout.Parse(Convert.ToDecimal(r["WidthMm"]), Convert.ToDecimal(r["HeightMm"]), Convert.ToString(r["Fields"]));
            chkReady.Checked = (bool)r["IsReady"];
        }
        else if (ds != null && ddlBank.Items.Count > 0)
            Say("info", "This bank has no layout yet. The numbers below are only an example. Measure the real cheque and change them.");

        txtWidth.Text = T(lay.Width);
        txtHeight.Text = T(lay.Height);
        hdnFields.Value = lay.ToJson();
    }

    protected void ddlBank_Changed(object sender, EventArgs e) { ShowLayout(); }

    private ChequeLayout FromScreen()
    {
        return ChequeLayout.Parse(D(txtWidth.Text, "the cheque width"), D(txtHeight.Text, "the cheque height"), hdnFields.Value);
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        string size = "", bank = ddlBank.SelectedValue;
        try
        {
            if (bank == "") throw new ArgumentException("Choose a bank account.");
            ChequeLayout lay = FromScreen();
            byte[] scan = fuScan.HasFile ? clsChequePrint.ReadScan(fuScan.PostedFile.InputStream, out size) : null;

            var svc = NewService();
            if (!svc.SaveLayout(bank, lay, chkReady.Checked) || (scan != null && !svc.SaveScan(bank, scan)))
            {
                Say("danger", "Not saved. " + svc.ErrMessage);
                return;
            }
        }
        catch (ArgumentException ex) { Say("danger", ex.Message); return; }

        Response.Redirect("ChequeLayout.aspx?m=s&bank=" + HttpUtility.UrlEncode(bank) + (size == "" ? "" : "&size=" + HttpUtility.UrlEncode(size)), true);
    }

    // a sample cheque with the positions on the screen, saved or not. Not written in the print history: it always has the TEST marks.
    protected void btnTest_Click(object sender, EventArgs e)
    {
        try
        {
            var text = new ChequeText { Date = DateTime.Today, Payee = "Muhammad Ali", Amount = 123456m };
            ChequeLayout lay = FromScreen();
            text.Crossed = lay.Fields["crossing"].on;
            PdfToken = clsChequePrint.Keep(Session, ChequePdf.Build(lay, PrinterFromScreen(), text, true));
            pnlPdf.Visible = true;
        }
        catch (ArgumentException ex) { Say("danger", ex.Message); }
    }

    // ---------------------------------------------------------------- printers

    private void FillPrinters(string select)
    {
        ddlPrinter.Items.Clear();
        DataSet ds = Data("");
        if (ds != null)
            foreach (DataRow r in ds.Tables[2].Rows)
                ddlPrinter.Items.Add(new ListItem(Convert.ToString(r["PrinterName"]), Convert.ToString(r["PrinterId"])));
        ddlPrinter.Items.Add(new ListItem("+ New printer", "0"));
        if (ddlPrinter.Items.FindByValue(select) != null) ddlPrinter.SelectedValue = select;
    }

    private void ShowPrinter()
    {
        DataSet ds = Data("");
        DataRow r = ds == null ? null : ds.Tables[2].Rows.Cast<DataRow>().FirstOrDefault(x => Convert.ToString(x["PrinterId"]) == ddlPrinter.SelectedValue);
        ChequePrinter p = r == null ? new ChequePrinter() : clsChequePrint.PrinterFrom(r);

        txtPrinter.Text = r == null ? "" : Convert.ToString(r["PrinterName"]);
        ddlMode.SelectedValue = p.PageMode;
        ddlTurn.SelectedValue = p.Turn.ToString();
        txtShiftX.Text = T(p.ShiftX);
        txtShiftY.Text = T(p.ShiftY);
    }

    protected void ddlPrinter_Changed(object sender, EventArgs e) { ShowPrinter(); }

    private ChequePrinter PrinterFromScreen()
    {
        var p = new ChequePrinter
        {
            PageMode = ddlMode.SelectedValue, Turn = int.Parse(ddlTurn.SelectedValue),
            ShiftX = D(txtShiftX.Text, "the correction X"), ShiftY = D(txtShiftY.Text, "the correction Y")
        };
        p.Check();
        return p;
    }

    protected void btnSavePrinter_Click(object sender, EventArgs e)
    {
        try
        {
            ChequePrinter p = PrinterFromScreen();
            string name = txtPrinter.Text.Trim();
            if (name == "") throw new ArgumentException("Enter a name for the printer.");

            int id = int.Parse(ddlPrinter.SelectedValue);
            var svc = NewService();
            if (!svc.SavePrinter(ref id, name, p)) { Say("danger", "Not saved. " + svc.ErrMessage); return; }

            FillPrinters(id.ToString());
            ShowPrinter();
            Say("success", "Printer saved.");
        }
        catch (ArgumentException ex) { Say("danger", ex.Message); }
    }

    protected void btnDeletePrinter_Click(object sender, EventArgs e)
    {
        var svc = NewService();
        if (!svc.DeletePrinter(int.Parse(ddlPrinter.SelectedValue))) { Say("danger", svc.ErrMessage); return; }
        FillPrinters("");
        ShowPrinter();
        Say("success", "Printer deleted.");
    }

    // ----------------------------------------------------------------

    private static string T(decimal d) { return d.ToString("0.##", CultureInfo.InvariantCulture); }

    private static decimal D(string s, string what)
    {
        decimal d;
        if (!decimal.TryParse((s ?? "").Trim(), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out d))
            throw new ArgumentException("Enter " + what + " as a number, for example 2.5.");
        return d;
    }

    private void Say(string kind, string message)
    {
        litMsg.Text = "<div class=\"alert alert-" + kind + " py-2\">" + HttpUtility.HtmlEncode(message) + "</div>";
    }
}
