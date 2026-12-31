using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

// Loan Register (Member menu): every loan of the Jamat in one list - members, their children (Higher Education), staff and
// other borrowers - with paid / received / balance and status; add / edit a loan with its guarantors; links to the
// Payment / Recovery page (issue and recovery entries) and to the loan detail report.
// Page -> clsLoanRegister -> sp_Loan_Register_* (SQL/loan_register.sql). Staff only.
public partial class Admin_LoanRegister : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private bool IsMember => !string.IsNullOrEmpty(Session["MemberId"]?.ToString()) && Session["MemberId"].ToString() != "0";
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private const string AutoAccount = "AUTO";      // ddlAccount: open / find the borrower's account when saving
    private Dictionary<string, string[]> _accounts; // loan -> account id, title (for the list)

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsMember)
        {
            Response.Redirect("Dashboard.aspx");
            return;
        }

        if (IsPostBack)
            return;

        ddlFilterCategory.Items.Add(new ListItem("All", ""));
        ddlCategory.Items.Add(new ListItem("Select", ""));

        foreach (string c in clsLoanRegister.Categories)
        {
            ddlFilterCategory.Items.Add(new ListItem(c, c));
            ddlCategory.Items.Add(new ListItem(c, c));
        }

        BindLookups();
        BindGrid();

        // opened from the Payment / Recovery page or a report: ?lid=<loan> opens that loan for editing
        string lid = (Request.QueryString["lid"] ?? "").Trim();
        int n;
        if (int.TryParse(lid, out n))
            LoadForEdit(lid);
    }

    private void BindLookups()
    {
        var obj = new clsLoanRegister { CompanyID = CurrentCompanyId };
        var ds = new DataSet();

        if (obj.Lookups("members", ref ds) && ds.Tables.Count > 0)
            modGeneral.PopulateComboBox(ds, ddlMember, "memberId", "Text", "Select Member");

        ds = new DataSet();
        if (obj.Lookups("staff", ref ds) && ds.Tables.Count > 0)
            modGeneral.PopulateComboBox(ds, ddlStaff, "EmpId", "Text", "Not listed (type the name)");

        // what the loan is for: the loan natures (support type 2), same list as the Loan Approval page
        var supportObj = new clsmemberSupportPayments { SupportType = "2", CompanyID = CurrentCompanyId };
        ds = new DataSet();
        if (supportObj.SearchSupportPaymentTypes(ref ds))
            modGeneral.PopulateComboBox(ds, ddlLoanFor, "SupportID", "SupportName", "Select Loan For");
    }

    private void BindChildren(string memberId, string selected)
    {
        ddlChild.Items.Clear();
        ddlChild.Items.Add(new ListItem("Not for a child", "0"));

        if (string.IsNullOrEmpty(memberId) || memberId == "0")
            return;

        var obj = new clsLoanRegister { CompanyID = CurrentCompanyId, MemberID = memberId };
        var ds = new DataSet();

        if (obj.Lookups("children", ref ds) && ds.Tables.Count > 0)
            foreach (DataRow r in ds.Tables[0].Rows)
                ddlChild.Items.Add(new ListItem(Convert.ToString(r["Text"]), Convert.ToString(r["memberChildId"])));

        SetIfExists(ddlChild, selected);
    }

    private void BindGrid()
    {
        var obj = new clsLoanRegister { CompanyID = CurrentCompanyId, Category = ddlFilterCategory.SelectedValue, Status = ddlFilterStatus.SelectedValue };
        var ds = new DataSet();

        if (!obj.List(ref ds) || ds.Tables.Count == 0)
        {
            Toast("error", string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to load the loans." : obj.ErrMessage);
            return;
        }

        DataTable dt = ds.Tables[0];
        string q = txtSearch.Text.Trim();

        if (q.Length > 0)
        {
            var hit = dt.AsEnumerable().Where(r =>
                new[] { "Borrower", "FatherName", "MemberShipNo", "MemberName", "ChildName", "EmpName", "Contact", "Guarantor1Name", "Guarantor2Name", "LoanSerialNo" }
                .Any(c => Convert.ToString(r[c]).IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0)).ToList();

            dt = hit.Count > 0 ? hit.CopyToDataTable() : dt.Clone();
        }

        // the register reads in serial number order (the reports stay grouped by category)
        if (dt.Rows.Count > 1)
            dt = dt.AsEnumerable()
                .OrderBy(r => r["LoanSerialNo"] == DBNull.Value ? int.MaxValue : Convert.ToInt32(r["LoanSerialNo"]))
                .CopyToDataTable();

        decimal paid = 0, rcvd = 0, bal = 0;

        foreach (DataRow r in dt.Rows)
        {
            paid += Convert.ToDecimal(r["Paid"]);
            rcvd += Convert.ToDecimal(r["Received"]);
            bal += Convert.ToDecimal(r["Balance"]);
        }

        litCount.Text = dt.Rows.Count.ToString(Inv);
        litPaid.Text = paid.ToString("N0", Inv);
        litReceived.Text = rcvd.ToString("N0", Inv);
        litBalance.Text = bal.ToString("N0", Inv);

        LoadAccounts();
        gvLoans.DataSource = dt;
        gvLoans.DataBind();
    }

    private void LoadAccounts()
    {
        _accounts = new Dictionary<string, string[]>();
        var ds = new DataSet();

        if (new clsLoanAccount().List(CurrentCompanyId, ref ds))
            foreach (DataRow r in ds.Tables[0].Rows)
                _accounts[S(r, "LoanApprovalID")] = new[] { S(r, "AccountID"), S(r, "AccountTitle") };
    }

    // the receivable account of the loan in the list
    protected string AccountCell(object loanId)
    {
        string[] a;
        if (_accounts == null || !_accounts.TryGetValue(Convert.ToString(loanId), out a))
            return "<span class=\"badge text-bg-light\">Not linked</span>";

        return "<span title=\"" + HttpUtility.HtmlAttributeEncode(a[1]) + "\">" + HttpUtility.HtmlEncode(a[0]) + "</span>";
    }

    // the account box of the form. raw = the loan row, null for a new loan
    private void BindAccountBox(DataRow raw)
    {
        string linked = raw == null ? "" : S(raw, "LoanAccountID");
        bool old = raw != null && (S(raw, "LoanAccountOld") == "True" || S(raw, "LoanAccountOld") == "1");

        ddlAccount.Items.Clear();
        if (old) ddlAccount.Items.Add(new ListItem("Not linked yet - choose the account", ""));
        ddlAccount.Items.Add(new ListItem("Open automatically", AutoAccount));

        var obj = new clsLoanAccount();
        var ds = new DataSet();
        if (obj.List(CurrentCompanyId, ref ds))
            foreach (DataRow r in ds.Tables[1].Rows)
                ddlAccount.Items.Add(new ListItem(S(r, "AccountID") + " - " + S(r, "AccountTitle") + (S(r, "IsActive") == "N" ? " (inactive)" : ""), S(r, "AccountID")));

        litAccountHint.Text = old
            ? "Old loan: if the borrower already has an account, choose it here. Choose \"Open automatically\" only when there is none."
            : "Opened under the loan group of the category when you save. A borrower who already has one keeps it.";

        SetIfExists(ddlAccount, linked);
    }

    // the small line under the borrower: membership no, member (parent of a student), staff
    protected string Who(object item)
    {
        var r = (DataRowView)item;
        string type = Convert.ToString(r["BorrowerType"]);

        if (type == "Member")
        {
            string m = Convert.ToString(r["MemberShipNo"]);
            string parent = Convert.ToString(r["MemberName"]);
            return m + (parent.Length > 0 && !parent.Equals(Convert.ToString(r["Borrower"]), StringComparison.OrdinalIgnoreCase) ? " - " + parent : "");
        }

        return type == "Staff" ? "Staff" + (Convert.ToString(r["EmpCode"]).Length > 0 ? " " + r["EmpCode"] : "") : "Not a member";
    }

    protected string StatusCss(object status)
    {
        switch (Convert.ToString(status))
        {
            case "Running": return "text-bg-warning";
            case "Cleared": return "text-bg-success";
            default: return "text-bg-secondary";
        }
    }

    protected void gvLoans_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType == DataControlRowType.DataRow)
        {
            // a loan with payments / recoveries cannot be deleted (delete them first on the Payment / Recovery page)
            var btn = e.Row.FindControl("btnDelete") as LinkButton;
            if (btn != null)
                btn.Visible = Convert.ToInt32(DataBinder.Eval(e.Row.DataItem, "Entries")) == 0;
        }

        PhoneCards.Row(gvLoans, e, "Borrower");
    }

    protected void Filter_Changed(object sender, EventArgs e)
    {
        BindGrid();
    }

    protected void gvLoans_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string id = Convert.ToString(e.CommandArgument);

        if (e.CommandName == "EditLoan")
        {
            LoadForEdit(id);
        }
        else if (e.CommandName == "DeleteLoan")
        {
            var obj = new clsLoanRegister { LoanApprovalID = id };

            if (obj.Delete())
            {
                Toast("success", "Loan deleted.");
                BindGrid();
            }
            else
            {
                Toast("error", string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to delete the loan." : obj.ErrMessage);
            }
        }
    }

    protected void btnAddNew_Click(object sender, EventArgs e)
    {
        ClearForm();
        litFormTitle.Text = "New Loan";
        ShowForm(true);
    }

    protected void btnFormCancel_Click(object sender, EventArgs e)
    {
        ShowForm(false);
    }

    protected void rblType_SelectedIndexChanged(object sender, EventArgs e)
    {
        ApplyType();
    }

    protected void ddlMember_SelectedIndexChanged(object sender, EventArgs e)
    {
        BindChildren(ddlMember.SelectedValue, "0");
    }

    private void ApplyType()
    {
        string t = rblType.SelectedValue;
        phMember.Visible = t == "Member";
        phStaff.Visible = t == "Staff";
        litNameHint.Text = t == "Member" ? "(optional for a member)" : t == "Staff" ? "(if not in the list)" : "<span class=\"required-mark\">*</span>";

        if (t == "Staff" && ddlCategory.SelectedValue == "")
            ddlCategory.SelectedValue = "Staff";
    }

    private void ShowForm(bool show)
    {
        pnlForm.Visible = show;
        pnlList.Visible = !show;

        if (!show)
            BindGrid();
    }

    private void ClearForm()
    {
        hdnLoanId.Value = "";
        rblType.SelectedValue = "Member";
        ddlCategory.SelectedValue = "";
        txtSerial.Text = "";
        SetIfExists(ddlMember, "0");
        BindChildren("", "0");
        SetIfExists(ddlStaff, "0");
        txtBorrowerName.Text = txtBorrowerFather.Text = txtBorrowerContact.Text = "";
        SetIfExists(ddlLoanFor, "0");
        txtRequestDate.Text = txtRecoveryStart.Text = "";
        txtApprovedOn.Text = DateTime.Today.ToString("yyyy-MM-dd", Inv);
        txtRequestAmount.Text = txtApprovedAmount.Text = txtPrevious.Text = txtInstalmentAmt.Text = "";
        ddlInstalmentPlan.SelectedValue = "";
        txtG1Name.Text = txtG1Contact.Text = txtG1Amount.Text = "";
        txtG2Name.Text = txtG2Contact.Text = txtG2Amount.Text = "";
        txtCurrentStatus.Text = txtRemarks.Text = "";
        ddlBond.SelectedValue = ddlAdvChq.SelectedValue = "";
        BindAccountBox(null);
        ApplyType();
    }

    private void LoadForEdit(string id)
    {
        var obj = new clsLoanRegister { CompanyID = CurrentCompanyId, LoanApprovalID = id };
        var ds = new DataSet();

        if (!obj.List(ref ds) || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            Toast("error", string.IsNullOrEmpty(obj.ErrMessage) ? "Loan not found." : obj.ErrMessage);
            return;
        }

        DataRow r = ds.Tables[0].Rows[0];
        ClearForm();

        hdnLoanId.Value = id;
        litFormTitle.Text = "Edit Loan - S # " + S(r, "LoanSerialNo") + " " + HttpUtility.HtmlEncode(S(r, "Borrower"));

        string memberId = S(r, "MemberID"), empId = S(r, "EmployeeID");
        rblType.SelectedValue = memberId.Length > 0 && memberId != "0" ? "Member" : (empId.Length > 0 && empId != "0") || S(r, "LoanCategory") == "Staff" ? "Staff" : "Other";

        SetIfExists(ddlCategory, S(r, "LoanCategory"));
        txtSerial.Text = S(r, "LoanSerialNo");
        SetIfExists(ddlMember, memberId);
        BindChildren(memberId, S(r, "memberChildID"));
        SetIfExists(ddlStaff, empId);

        // the stored borrower fields (not the names derived from the member / staff)
        DataRow raw = RawLoan(id);
        txtBorrowerName.Text = raw == null ? "" : S(raw, "BorrowerName");
        txtBorrowerFather.Text = raw == null ? "" : S(raw, "BorrowerFatherName");
        txtBorrowerContact.Text = raw == null ? "" : S(raw, "BorrowerContact");
        BindAccountBox(raw);

        SetIfExists(ddlLoanFor, S(r, "LoanFor"));
        txtRequestDate.Text = D(r, "RequestDate");
        txtApprovedOn.Text = D(r, "ApprovedOn");
        txtRecoveryStart.Text = D(r, "RecoveryStartingMonth");
        txtRequestAmount.Text = N(r, "RequestAmount");
        txtApprovedAmount.Text = N(r, "ApprovedAmount");
        txtPrevious.Text = N(r, "PreviousLoanAmount");
        SetIfExists(ddlInstalmentPlan, S(r, "InstalmentPlan"));
        txtInstalmentAmt.Text = S(r, "InstalmentAmt");
        txtG1Name.Text = S(r, "Guarantor1Name");
        txtG1Contact.Text = S(r, "Guarantor1Contact");
        txtG1Amount.Text = N(r, "Guarantor1Amount");
        txtG2Name.Text = S(r, "Guarantor2Name");
        txtG2Contact.Text = S(r, "Guarantor2Contact");
        txtG2Amount.Text = N(r, "Guarantor2Amount");
        txtCurrentStatus.Text = S(r, "CurrentStatus");
        SetIfExists(ddlBond, S(r, "BondPaper"));
        SetIfExists(ddlAdvChq, S(r, "AdvanceCheques"));
        txtRemarks.Text = S(r, "Remarks");

        ApplyType();
        ShowForm(true);
    }

    // the loan row itself (sp_tb_member_loan_det_sel returns a.*), for the borrower fields as typed
    private DataRow RawLoan(string id)
    {
        var obj = new clsmemberLoans { LoanApprovalID = id, CompanyID = CurrentCompanyId };
        var ds = new DataSet();
        return obj.LoadMembersLoan(ref ds) && ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0 ? ds.Tables[0].Rows[0] : null;
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        string type = rblType.SelectedValue;
        string memberId = type == "Member" ? ddlMember.SelectedValue : "";
        string childId = type == "Member" ? ddlChild.SelectedValue : "";
        string empId = type == "Staff" ? ddlStaff.SelectedValue : "";

        if (ddlCategory.SelectedValue == "") { Toast("warning", "Choose the category."); return; }
        if (type == "Member" && (memberId == "" || memberId == "0")) { Toast("warning", "Choose the member."); return; }
        if (type != "Member" && (empId == "" || empId == "0") && txtBorrowerName.Text.Trim() == "") { Toast("warning", "Type the borrower name."); return; }
        if (ddlLoanFor.SelectedValue == "" || ddlLoanFor.SelectedValue == "0") { Toast("warning", "Choose what the loan is for."); return; }

        string approved, requested, previous, g1, g2, serial, inst;
        if (!Amount(txtApprovedAmount, "Approved Amount", true, out approved)) return;
        if (!Amount(txtRequestAmount, "Request Amount", false, out requested)) return;
        if (!Amount(txtPrevious, "Previous loan", false, out previous)) return;
        if (!Amount(txtG1Amount, "1st guarantee amount", false, out g1)) return;
        if (!Amount(txtG2Amount, "2nd guarantee amount", false, out g2)) return;
        if (!Whole(txtSerial, "Serial No", out serial)) return;
        if (!Whole(txtInstalmentAmt, "Instalment Amount", out inst)) return;

        var obj = new clsLoanRegister
        {
            CompanyID = CurrentCompanyId,
            LoanApprovalID = hdnLoanId.Value,
            LoanSerialNo = serial,
            LoanCategory = ddlCategory.SelectedValue,
            MemberID = memberId,
            MemberChildID = childId,
            EmployeeID = empId,
            BorrowerName = txtBorrowerName.Text.Trim(),
            BorrowerFatherName = txtBorrowerFather.Text.Trim(),
            BorrowerContact = txtBorrowerContact.Text.Trim(),
            LoanFor = ddlLoanFor.SelectedValue,
            RequestDate = txtRequestDate.Text.Trim(),
            ApprovedOn = txtApprovedOn.Text.Trim(),
            RequestAmount = requested.Length > 0 ? requested : approved,
            ApprovedAmount = approved,
            RecoveryStartingMonth = txtRecoveryStart.Text.Trim(),
            InstalmentPlan = ddlInstalmentPlan.SelectedValue,
            InstalmentAmt = inst,
            CurrentStatus = txtCurrentStatus.Text.Trim(),
            Guarantor1Name = txtG1Name.Text.Trim(),
            Guarantor1Contact = txtG1Contact.Text.Trim(),
            Guarantor1Amount = g1,
            Guarantor2Name = txtG2Name.Text.Trim(),
            Guarantor2Contact = txtG2Contact.Text.Trim(),
            Guarantor2Amount = g2,
            BondPaper = ddlBond.SelectedValue,
            AdvanceCheques = ddlAdvChq.SelectedValue,
            PreviousLoanAmount = previous,
            Remarks = txtRemarks.Text.Trim()
        };

        DataRow before = string.IsNullOrEmpty(hdnLoanId.Value) ? null : RawLoan(hdnLoanId.Value);

        if (!obj.Save())
        {
            Toast("error", string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to save the loan." : obj.ErrMessage);
            return;
        }

        SaveAccount(obj, before);

        Toast("success", string.IsNullOrEmpty(hdnLoanId.Value) ? "Loan added. Use the Payment / Recovery button to record the amount paid." : "Loan saved.");
        ShowForm(false);
    }

    // the receivable account chosen on the form; the loan is saved already, a problem here is only shown
    private void SaveAccount(clsLoanRegister loan, DataRow before)
    {
        string choice = ddlAccount.SelectedValue, linked = before == null ? "" : S(before, "LoanAccountID"), message = "";
        bool ok = true;

        if (choice == "")
            return;                                             // old loan, left for later

        // an edited loan whose old row could not be read: never open an account on a guess
        if (before == null && !string.IsNullOrEmpty(hdnLoanId.Value))
            return;

        // another borrower was chosen but the account box still shows the account of the first one
        bool otherBorrower = before != null &&
            (Id(S(before, "MemberID")) != Id(loan.MemberID) || Id(S(before, "memberChildID")) != Id(loan.MemberChildID) ||
             Id(S(before, "EmployeeID")) != Id(loan.EmployeeID) ||
             (Id(loan.MemberID) == "" && Id(loan.EmployeeID) == "" && !S(before, "BorrowerName").Equals(loan.BorrowerName, StringComparison.OrdinalIgnoreCase)));

        if (choice == AutoAccount || (choice == linked && otherBorrower))
        {
            ok = clsLoanAccount.Ensure(CurrentCompanyId, loan.LoanApprovalID, true, out message);
        }
        else if (choice != linked)
        {
            var acc = new clsLoanAccount();
            ok = acc.Link(CurrentCompanyId, Convert.ToInt32(loan.LoanApprovalID), choice);
            message = ok ? "Linked to account " + choice + "." : acc.ErrMessage;
        }

        if (!ok) Toast("error", "The loan is saved, but its receivable account is not set: " + message);
        else if (message.Length > 0) Toast("success", message);
    }

    private static string Id(string value)
    {
        return string.IsNullOrEmpty(value) || value == "0" ? "" : value;
    }

    // an amount box (shown as 2,500.00): empty, or a number >= 0 (> 0 when required); out = invariant text
    private bool Amount(TextBox tb, string label, bool required, out string value)
    {
        value = "";
        string t = tb.Text.Trim();

        if (t.Length == 0)
        {
            if (required) { Toast("warning", "Enter the " + label + "."); return false; }
            return true;
        }

        decimal d;
        if (!decimal.TryParse(t, NumberStyles.Number, Inv, out d) || d < 0 || (required && d == 0))
        {
            Toast("warning", label + ": enter a valid amount.");
            return false;
        }

        value = d.ToString(Inv);
        return true;
    }

    private bool Whole(TextBox tb, string label, out string value)
    {
        value = "";
        string t = tb.Text.Trim().Replace(",", "");

        if (t.Length == 0)
            return true;

        int n;
        if (!int.TryParse(t, NumberStyles.Integer, Inv, out n) || n < 0)
        {
            Toast("warning", label + ": enter a whole number.");
            return false;
        }

        value = n.ToString(Inv);
        return true;
    }

    private static string S(DataRow r, string col)
    {
        return r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToString(r[col]).Trim() : "";
    }

    private static string D(DataRow r, string col)
    {
        return r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToDateTime(r[col]).ToString("yyyy-MM-dd", Inv) : "";
    }

    private static string N(DataRow r, string col)
    {
        return r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToDecimal(r[col]).ToString("N2", Inv) : "";
    }

    private static void SetIfExists(DropDownList ddl, string value)
    {
        if (value != null && ddl.Items.FindByValue(value) != null)
            ddl.SelectedValue = value;
    }

    private void Toast(string kind, string message)
    {
        string script = "toastr." + kind + "('" + HttpUtility.JavaScriptStringEncode(message) + "');";
        ScriptManager.RegisterStartupScript(this, GetType(), "toast_" + Guid.NewGuid(), script, true);
    }
}
