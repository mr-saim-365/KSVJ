using System;
using System.Collections;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

// Loans to people who are not members or daughters of the Jamat. Saved as ordinary loans (no member, no employee), so they
// show in the Loan Register and the reports; CNIC, email and address are kept with them (SQL/outside_borrower.sql).
// Payments and recoveries are entered on the Payment / Recovery page. Staff only.
public partial class Admin_OutsideLoan : System.Web.UI.Page
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private string CompanyId { get { return Convert.ToString(Session["CompanyId"]); } }

    protected void Page_Load(object sender, EventArgs e)
    {
        string member = Convert.ToString(Session["MemberId"]);
        if (member.Length > 0 && member != "0") { Response.Redirect("Dashboard.aspx"); return; }
        if (IsPostBack) return;

        ddlCategory.Items.Add(new ListItem("Select", ""));
        foreach (string c in clsLoanRegister.Categories.Where(c => c != "Staff"))
            ddlCategory.Items.Add(new ListItem(c, c));

        var ds = new DataSet();
        if (new clsmemberSupportPayments { SupportType = "2", CompanyID = CompanyId }.SearchSupportPaymentTypes(ref ds))
            modGeneral.PopulateComboBox(ds, ddlLoanFor, "SupportID", "SupportName", "Select");

        BindGrid();
    }

    // loans without a member and without an employee
    private DataTable Loans(string loanId)
    {
        var obj = new clsLoanRegister { CompanyID = CompanyId, LoanApprovalID = loanId };
        var ds = new DataSet();

        if (!obj.List(ref ds) || ds.Tables.Count == 0)
        {
            Toast("error", string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to load the loans." : obj.ErrMessage);
            return null;
        }

        var rows = ds.Tables[0].AsEnumerable()
            .Where(r => Empty(r["MemberID"]) && Empty(r["EmployeeID"]) && Convert.ToString(r["LoanCategory"]) != "Staff")
            .OrderBy(r => r["LoanSerialNo"] == DBNull.Value ? int.MaxValue : Convert.ToInt32(r["LoanSerialNo"]))
            .ToList();

        return rows.Count > 0 ? rows.CopyToDataTable() : ds.Tables[0].Clone();
    }

    private static bool Empty(object v) { string s = Convert.ToString(v); return s.Length == 0 || s == "0"; }

    private void BindGrid()
    {
        gvLoans.DataSource = Loans(null);
        gvLoans.DataBind();
    }

    private void ShowForm(bool show)
    {
        pnlForm.Visible = show;
        pnlList.Visible = btnNew.Visible = !show;
        if (!show) BindGrid();
    }

    private TextBox[] Boxes()
    {
        return new[] { txtName, txtFather, txtCnic, txtContact, txtEmail, txtAddress, txtApprovedOn, txtAmount, txtRecovery,
                       txtInstalment, txtRemarks, txtG1Name, txtG1Contact, txtG1Amount, txtG2Name, txtG2Contact, txtG2Amount };
    }

    private void Clear()
    {
        hdnId.Value = "";
        foreach (TextBox t in Boxes()) t.Text = "";
        foreach (DropDownList d in new[] { ddlCategory, ddlLoanFor, ddlPlan, ddlBond, ddlCheques }) d.ClearSelection();
        txtApprovedOn.Text = DateTime.Today.ToString("yyyy-MM-dd", Inv);
    }

    protected void btnNew_Click(object sender, EventArgs e)
    {
        Clear();
        litTitle.Text = "New Borrower Loan";
        ShowForm(true);
    }

    protected void btnCancel_Click(object sender, EventArgs e) { ShowForm(false); }

    protected void gvLoans_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        if (e.CommandName != "EditLoan") return;

        string id = Convert.ToString(e.CommandArgument);
        DataTable list = Loans(id);
        if (list == null || list.Rows.Count == 0) { Toast("error", "Loan not found."); return; }

        var db = new cls_Database();
        var ds = new DataSet();
        bool ok = db.GetDataSet(ref ds, "SELECT * FROM tb_member_loan_det WHERE LoanApprovalID = @L AND CompanyID = @C",
            new Hashtable { { "@L", id }, { "@C", CompanyId } });
        db.CloseDatabase();
        if (!ok || ds.Tables[0].Rows.Count == 0) { Toast("error", "Loan not found."); return; }

        DataRow r = ds.Tables[0].Rows[0];
        Clear();
        hdnId.Value = id;
        litTitle.Text = "Edit Loan - S # " + HttpUtility.HtmlEncode(S(r, "LoanSerialNo"));

        txtName.Text = S(r, "BorrowerName");
        txtFather.Text = S(r, "BorrowerFatherName");
        txtCnic.Text = S(r, "BorrowerCNIC");
        txtContact.Text = S(r, "BorrowerContact");
        txtEmail.Text = S(r, "BorrowerEmail");
        txtAddress.Text = S(r, "BorrowerAddress");
        Select(ddlCategory, S(r, "LoanCategory"));
        Select(ddlLoanFor, S(r, "LoanFor"));
        txtApprovedOn.Text = D(r, "ApprovedOn");
        txtAmount.Text = N(r, "ApprovedAmount");
        txtRecovery.Text = D(r, "RecoveryStartingMonth");
        Select(ddlPlan, S(r, "InstalmentPlan"));
        txtInstalment.Text = N(r, "InstalmentAmt");
        txtRemarks.Text = S(r, "Remarks");
        txtG1Name.Text = S(r, "Guarantor1Name");
        txtG1Contact.Text = S(r, "Guarantor1Contact");
        txtG1Amount.Text = N(r, "Guarantor1Amount");
        txtG2Name.Text = S(r, "Guarantor2Name");
        txtG2Contact.Text = S(r, "Guarantor2Contact");
        txtG2Amount.Text = N(r, "Guarantor2Amount");
        Select(ddlBond, S(r, "BondPaper"));
        Select(ddlCheques, S(r, "AdvanceCheques"));
        ShowForm(true);
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        string name = txtName.Text.Trim(), contact = txtContact.Text.Trim(), email = txtEmail.Text.Trim();
        string cnic = Regex.Replace(txtCnic.Text, @"[\s-]", "");

        if (name.Length == 0) { Toast("warning", "Enter the borrower's name."); return; }
        if (!Regex.IsMatch(cnic, @"^\d{13}$")) { Toast("warning", "Enter the CNIC (13 digits)."); return; }
        if (contact.Length == 0) { Toast("warning", "Enter the mobile number."); return; }
        if (email.Length > 0 && !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$")) { Toast("warning", "The email address is not valid."); return; }
        if (ddlCategory.SelectedValue == "") { Toast("warning", "Choose the category."); return; }
        if (ddlLoanFor.SelectedValue == "" || ddlLoanFor.SelectedValue == "0") { Toast("warning", "Choose what the loan is for."); return; }
        if (txtG1Name.Text.Trim().Length == 0 || txtG1Contact.Text.Trim().Length == 0) { Toast("warning", "Enter the 1st guarantor and their contact number."); return; }

        string amount, instalment, g1, g2;
        if (!Money(txtAmount, "Approved amount", out amount) || !Money(txtInstalment, "Instalment amount", out instalment) ||
            !Money(txtG1Amount, "1st guarantee amount", out g1) || !Money(txtG2Amount, "2nd guarantee amount", out g2)) return;
        if (amount.Length == 0 || amount == "0") { Toast("warning", "Enter the approved amount."); return; }
        if (instalment.Length > 0) instalment = Math.Round(decimal.Parse(instalment, Inv)).ToString("0", Inv);

        // the serial number and "previous loan" of an existing loan are kept
        DataRow old = null;
        if (hdnId.Value.Length > 0)
        {
            DataTable list = Loans(hdnId.Value);
            if (list == null || list.Rows.Count == 0) { Toast("error", "Loan not found."); return; }
            old = list.Rows[0];
        }

        var obj = new clsLoanRegister
        {
            CompanyID = CompanyId, LoanApprovalID = hdnId.Value, LoanCategory = ddlCategory.SelectedValue,
            BorrowerName = name, BorrowerFatherName = txtFather.Text.Trim(), BorrowerContact = contact,
            LoanFor = ddlLoanFor.SelectedValue, ApprovedOn = txtApprovedOn.Text.Trim(),
            RequestDate = old == null ? "" : D(old, "RequestDate"),
            RequestAmount = old == null || S(old, "RequestAmount").Length == 0 ? amount : N(old, "RequestAmount").Replace(",", ""),
            ApprovedAmount = amount, RecoveryStartingMonth = txtRecovery.Text.Trim(), InstalmentPlan = ddlPlan.SelectedValue,
            InstalmentAmt = instalment, CurrentStatus = old == null ? "" : S(old, "CurrentStatus"),
            Guarantor1Name = txtG1Name.Text.Trim(), Guarantor1Contact = txtG1Contact.Text.Trim(), Guarantor1Amount = g1,
            Guarantor2Name = txtG2Name.Text.Trim(), Guarantor2Contact = txtG2Contact.Text.Trim(), Guarantor2Amount = g2,
            BondPaper = ddlBond.SelectedValue, AdvanceCheques = ddlCheques.SelectedValue,
            PreviousLoanAmount = old == null ? "" : N(old, "PreviousLoanAmount").Replace(",", ""),
            Remarks = txtRemarks.Text.Trim()
        };

        if (!obj.Save()) { Toast("error", string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to save the loan." : obj.ErrMessage); return; }

        var db = new cls_Database();
        bool saved = db.Execute("UPDATE tb_member_loan_det SET BorrowerCNIC=@Cnic, BorrowerEmail=NULLIF(@Email,''), BorrowerAddress=NULLIF(@Address,'') " +
            "WHERE LoanApprovalID=@L AND CompanyID=@C",
            new Hashtable
            {
                { "@Cnic", cnic.Substring(0, 5) + "-" + cnic.Substring(5, 7) + "-" + cnic.Substring(12) },
                { "@Email", email }, { "@Address", txtAddress.Text.Trim() }, { "@L", obj.LoanApprovalID }, { "@C", CompanyId }
            });
        string error = db.ErrMessage;
        db.CloseDatabase();

        // keep the loan on screen as an existing one, so saving again does not add a second loan
        hdnId.Value = obj.LoanApprovalID;
        if (!saved) { Toast("error", "The loan is saved, but CNIC / email / address are not: " + error); return; }

        Toast("success", "Loan saved. Attach the CNIC and bond paper with the paperclip, then record the payment.");
        ShowForm(false);
    }

    private bool Money(TextBox box, string label, out string value)
    {
        value = "";
        string t = box.Text.Trim();
        if (t.Length == 0) return true;

        decimal d;
        if (!decimal.TryParse(t, NumberStyles.Number, Inv, out d) || d < 0) { Toast("warning", label + ": enter a valid amount."); return false; }
        value = d.ToString(Inv);
        return true;
    }

    private static string S(DataRow r, string col) { return r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToString(r[col]).Trim() : ""; }
    private static string D(DataRow r, string col) { return S(r, col).Length > 0 ? Convert.ToDateTime(r[col]).ToString("yyyy-MM-dd", Inv) : ""; }
    private static string N(DataRow r, string col) { return S(r, col).Length > 0 ? Convert.ToDecimal(r[col]).ToString("#,##0.##", Inv) : ""; }

    private static void Select(DropDownList list, string value)
    {
        if (list.Items.FindByValue(value) != null) list.SelectedValue = value;
    }

    private void Toast(string kind, string message)
    {
        ScriptManager.RegisterStartupScript(this, GetType(), "toast_" + Guid.NewGuid(),
            "toastr." + kind + "('" + HttpUtility.JavaScriptStringEncode(message) + "');", true);
    }
}
