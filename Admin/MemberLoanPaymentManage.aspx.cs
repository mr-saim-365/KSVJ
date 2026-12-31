using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class MemberLoanPaymentManage : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string MemberId => Request.QueryString["id"];
    private string LoanApprovalId => Request.QueryString["lid"];

    // opened from the Loan Register (?from=reg) or for a loan without a member (staff / other borrower): back goes to the register
    private bool FromRegister => Request.QueryString["from"] == "reg" || string.IsNullOrEmpty(MemberId) || MemberId == "0";

    // the member of the loan itself (empty for a staff / other borrower), written on every payment
    private string LoanMemberId
    {
        get { return Convert.ToString(ViewState["LoanMemberId"]); }
        set { ViewState["LoanMemberId"] = value; }
    }

    // ---- automatic vouchers (SQL\loan_voucher_posting.sql) ----
    private DateTime? _start;                                   // entries from this day on get a voucher
    private string _accountTitle = "";                          // the loan's receivable account ("" = not set)
    private readonly Dictionary<string, DataRow> _posting = new Dictionary<string, DataRow>();   // entry -> its voucher side

    // changing or deleting an entry changes its posted voucher: Admin only, the same rule as unposting on Voucher Entry
    private bool IsAdmin => Convert.ToString(Session["RoleId"]) == "1";

    protected void Page_Load(object sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(LoanApprovalId))
        {
            Response.Redirect(string.IsNullOrEmpty(MemberId) ? "~/Admin/LoanRegister.aspx" : "~/Admin/MemberList.aspx");
            return;
        }

        if (!IsPostBack)
        {
            LoadContext();
            BindGrid();
        }
    }

    private void LoadContext()
    {
        if (!string.IsNullOrEmpty(MemberId) && MemberId != "0")
        {
            var memberObj = new clsmembers { MemberID = MemberId, CompanyID = CurrentCompanyId };
            if (memberObj.LoadMemberMst())
            {
                litMembershipNo.Text = memberObj.MemberShipNo;
                litMemberName.Text = memberObj.MemberName;
            }
        }

        var loanObj = new clsmembersLoan { LoanApprovalID = LoanApprovalId, CompanyID = CurrentCompanyId };
        if (loanObj.LoadMemberLoan())
        {
            LoanMemberId = loanObj.MemberID;

            // a staff / other borrower has no member: the loan gives the borrower name
            if (string.IsNullOrEmpty(litMemberName.Text))
            {
                litMembershipNo.Text = string.IsNullOrEmpty(loanObj.MemberShipNo) ? "-" : loanObj.MemberShipNo;
                litMemberName.Text = System.Web.HttpUtility.HtmlEncode(loanObj.MemberName);
            }

            litLoanFor.Text = loanObj.SupportName;
            litApprovedAmount.Text = loanObj.ApprovedAmount;
            litInstalmentPlan.Text = loanObj.InstalmentPlan;
            litInstalmentAmt.Text = loanObj.InstalmentAmt;
            litTotalPaid.Text = loanObj.AmtPaid;
            litTotalReceived.Text = loanObj.AmtReceived;
        }
        else
        {
            toastrError(loanObj.ErrMessage);
        }
    }

    private void BindGrid()
    {
        var loanObj = new clsmemberLoans { LoanApprovalID = LoanApprovalId, MemberID = MemberId, CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (!loanObj.LoadMembersLoanPaymentRunningBalance(ref ds))
        {
            toastrError(loanObj.ErrMessage);
            return;
        }

        LoadPosting();
        gvPaymentDetail.DataSource = (ds.Tables.Count > 0) ? ds.Tables[0] : null;
        gvPaymentDetail.DataBind();
    }

    private bool LoadPosting()
    {
        _posting.Clear();
        var obj = new clsmemberLoans { LoanApprovalID = LoanApprovalId, CompanyID = CurrentCompanyId };
        var ds = new DataSet();

        if (!obj.LoadPostingInfo(ref ds) || ds.Tables[0].Rows.Count == 0)
        {
            litPosting.Text = Note("danger", "The voucher information could not be loaded. " + obj.ErrMessage);
            return false;
        }

        DataRow r = ds.Tables[0].Rows[0];
        _start = r["StartDate"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["StartDate"]);
        _accountTitle = Convert.ToString(r["AccountTitle"]);

        foreach (DataRow p in ds.Tables[1].Rows)
            _posting[Convert.ToString(p["LoanPaymentID"])] = p;

        string from = _start.HasValue ? _start.Value.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture) : "";

        if (!_start.HasValue)
            litPosting.Text = "";
        else if (_accountTitle.Length == 0)
            litPosting.Text = Note("warning", "This loan has no receivable account, so entries dated " + from +
                " or later cannot be saved. Set it on Loan Register, Edit, Receivable account.");
        else
            litPosting.Text = Note("light", "Account: " + Convert.ToString(r["AccountID"]) + " - " + _accountTitle +
                ". Entries dated " + from + " or later make their voucher automatically.");
        return true;
    }

    private static string Note(string kind, string text)
    {
        return "<div class=\"alert alert-" + kind + " py-2 small\">" + HttpUtility.HtmlEncode(text) + "</div>";
    }

    private bool HasVoucher(string paymentId)
    {
        DataRow p;
        return _posting.TryGetValue(paymentId ?? "", out p) && p["VoucherId"] != DBNull.Value;
    }

    protected string VoucherCell(object paymentId)
    {
        DataRow p;
        if (!_posting.TryGetValue(Convert.ToString(paymentId), out p)) return "";

        if (p["VoucherId"] != DBNull.Value)
        {
            string id = Convert.ToString(p["VoucherId"]);
            return "<a href=\"VoucherEntry.aspx?id=" + HttpUtility.UrlEncode(id) + "\">" + HttpUtility.HtmlEncode(p["VoucherType"] + " " + id) + "</a>";
        }

        return _start.HasValue && p["TransDate"] != DBNull.Value && Convert.ToDateTime(p["TransDate"]) >= _start.Value
            ? "<span class=\"badge text-bg-danger\" title=\"Edit and save the entry to post it\">Not posted</span>" : "";
    }

    // the account on the other side: cash / bank accounts, or for an adjustment every other transaction account
    private void BindContra(string selected)
    {
        bool adjustment = ddlKind.SelectedValue == "1";
        litContraLabel.Text = adjustment ? "Adjust against account" : hdnIsReceipt.Value == "true" ? "Received in (cash / bank)" : "Paid from (cash / bank)";

        ddlContra.Items.Clear();
        ddlContra.Items.Add(new ListItem("Select account", ""));

        var ds = new DataSet();
        if (new clsVoucherEntry { CompanyId = CurrentCompanyId }.LoadAccounts(ref ds) && ds.Tables.Count > 0)
            foreach (DataRow r in ds.Tables[0].Rows)
                if ((Convert.ToString(r["IsCashBank"]) == "1") != adjustment)
                    ddlContra.Items.Add(new ListItem(Convert.ToString(r["AccountID"]) + " - " + Convert.ToString(r["AccountTitle"]), Convert.ToString(r["AccountID"])));

        if (!string.IsNullOrEmpty(selected) && ddlContra.Items.FindByValue(selected) != null)
            ddlContra.SelectedValue = selected;
    }

    protected void ddlKind_SelectedIndexChanged(object sender, EventArgs e)
    {
        BindContra("");
    }

    /// <summary>
    /// Matches original behavior: once a payment is Posted (Locked), it can
    /// no longer be deleted. The original also gated this on a session
    /// "AdminType" permission flag I can't verify the meaning of here, so
    /// that part is simplified away (same approach used on the Fee Receipt
    /// and Loan Approval pages).
    /// </summary>
    protected void gvPaymentDetail_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow) return;

        string id = DataBinder.Eval(e.Row.DataItem, "LoanPaymentID")?.ToString();
        bool posted = DataBinder.Eval(e.Row.DataItem, "Post")?.ToString() == "1", voucher = HasVoucher(id);

        // an entry with an automatic voucher: Admin only. An older posted entry cannot be deleted (its voucher was made by hand).
        var btnDelete = e.Row.FindControl("btnDelete") as LinkButton;
        if (btnDelete != null) btnDelete.Visible = voucher ? IsAdmin : !posted;

        var btnEdit = e.Row.FindControl("btnEdit") as LinkButton;
        if (btnEdit != null) btnEdit.Visible = !voucher || IsAdmin;
    }

    protected void gvPaymentDetail_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string paymentId = e.CommandArgument.ToString();

        if (!MayChange(paymentId)) return;

        switch (e.CommandName)
        {
            case "EditPayment":
                LoadPaymentForEdit(paymentId);
                break;

            case "DeletePayment":
                DeletePayment(paymentId);
                break;
        }
    }

    // the entry belongs to this loan, and an entry with a voucher is changed by the Admin only
    private bool MayChange(string paymentId)
    {
        if (!LoadPosting()) { toastrError("The entry could not be checked."); return false; }
        if (!_posting.ContainsKey(paymentId ?? "")) { toastrError("Record not found."); return false; }
        if (HasVoucher(paymentId) && !IsAdmin) { toastrError("Only the Admin can change an entry that has a posted voucher."); return false; }
        return true;
    }

    private void ClearForm()
    {
        hdnPaymentId.Value = "";
        ddlKind.SelectedValue = "0";
        txtPaymentDate.Text = DateTime.Now.ToString(modGeneral.SHORTDATEFORMATDISPLAY);
        txtChequeNo.Text = "";
        txtChequeDate.Text = "";
        txtCredit.Text = "0";
        txtDebit.Text = "0";
        txtNarration.Text = "";

        clsLoanMail.Borrower borrower = clsLoanMail.Load(LoanApprovalId, CurrentCompanyId);
        bool hasEmail = borrower != null && borrower.Email.Length > 0;
        chkEmail.Checked = hasEmail;
        chkEmail.Enabled = hasEmail;
        litEmailTo.Text = hasEmail ? "(" + System.Web.HttpUtility.HtmlEncode(borrower.Email) + ")" : "(no email address on record)";
    }

    protected void btnAddPayment_Click(object sender, EventArgs e)
    {
        ClearForm();
        hdnIsReceipt.Value = "false";
        litFormTitle.Text = "Record Payment (Disbursement)";
        BindContra("");
        txtCredit.Enabled = true;
        txtDebit.Enabled = false;
        pnlPaymentForm.Visible = true;
    }

    protected void btnAddReceipt_Click(object sender, EventArgs e)
    {
        ClearForm();
        hdnIsReceipt.Value = "true";
        litFormTitle.Text = "Record Receipt (Repayment)";
        BindContra("");
        txtCredit.Enabled = false;
        txtDebit.Enabled = true;
        pnlPaymentForm.Visible = true;
    }

    protected void btnFormCancel_Click(object sender, EventArgs e)
    {
        ClearForm();
        pnlPaymentForm.Visible = false;
    }

    // the date boxes use the calendar (dd-MM-yyyy); yyyy-MM-dd is read as well
    private static DateTime? ParseDate(string text)
    {
        DateTime d;
        return DateTime.TryParseExact((text ?? "").Trim(), new[] { modGeneral.SHORTDATEFORMATDISPLAY, "yyyy-MM-dd" },
            CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : (DateTime?)null;
    }

    private static string DateBox(object value)
    {
        return value == null || value == DBNull.Value ? "" : Convert.ToDateTime(value).ToString(modGeneral.SHORTDATEFORMATDISPLAY);
    }

    private void LoadPaymentForEdit(string paymentId)
    {
        // LoadMembersLoanPaymentRunningBalance already gives us everything we
        // need per-row; re-query scoped to this one payment rather than
        // adding yet another single-record load method.
        var loanObj = new clsmemberLoans { LoanPaymentID = paymentId, LoanApprovalID = LoanApprovalId, MemberID = MemberId, CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (!loanObj.LoadMembersLoanPaymentRunningBalance(ref ds) || ds.Tables.Count == 0)
        {
            toastrError(loanObj.ErrMessage);
            return;
        }

        DataRow row = null;
        foreach (DataRow r in ds.Tables[0].Rows)
        {
            if (r["LoanPaymentID"].ToString() == paymentId) { row = r; break; }
        }

        if (row == null)
        {
            toastrError("Record not found.");
            return;
        }

        ClearForm();
        hdnPaymentId.Value = paymentId;
        litFormTitle.Text = "Edit Payment / Recovery";

        decimal credit = 0, debit = 0;
        decimal.TryParse(row["Credit"]?.ToString(), out credit);
        decimal.TryParse(row["Debit"]?.ToString(), out debit);

        bool isReceipt = debit > 0;
        hdnIsReceipt.Value = isReceipt ? "true" : "false";
        txtCredit.Enabled = !isReceipt;
        txtDebit.Enabled = isReceipt;

        txtPaymentDate.Text = DateBox(row["TransDate"]);
        txtChequeNo.Text = row["ChequeNo"]?.ToString();
        // the list shows the entry date when there is no cheque date: keep the box empty without a cheque
        txtChequeDate.Text = txtChequeNo.Text.Trim().Length == 0 ? "" : DateBox(row["ChequeDate"]);

        DataRow p;
        if (_posting.TryGetValue(paymentId, out p))
        {
            ddlKind.SelectedValue = Convert.ToBoolean(p["IsAdjustment"]) ? "1" : "0";
            BindContra(Convert.ToString(p["ContraAccountID"]));
        }
        else BindContra("");

        txtCredit.Text = credit.ToString();
        txtDebit.Text = debit.ToString();
        txtNarration.Text = row["Remarks"]?.ToString();

        pnlPaymentForm.Visible = true;
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        bool isReceipt = hdnIsReceipt.Value == "true";

        DateTime? date = ParseDate(txtPaymentDate.Text), chequeDate = ParseDate(txtChequeDate.Text);

        if (!date.HasValue)
        {
            toastrError("Please enter the Date as dd-MM-yyyy.");
            return;
        }
        if (txtChequeDate.Text.Trim().Length > 0 && !chequeDate.HasValue)
        {
            toastrError("Please enter the Cheque Date as dd-MM-yyyy.");
            return;
        }

        decimal.TryParse(txtCredit.Text, out decimal creditAmt);
        decimal.TryParse(txtDebit.Text, out decimal debitAmt);

        if (!isReceipt && creditAmt <= 0)
        {
            toastrError("Please enter the amount being paid.");
            return;
        }
        if (isReceipt && debitAmt <= 0)
        {
            toastrError("Please enter the amount being received.");
            return;
        }

        bool isEdit = !string.IsNullOrEmpty(hdnPaymentId.Value);
        if (isEdit && !MayChange(hdnPaymentId.Value)) return;

        // the borrower's receivable account, if it could not be opened when the loan was saved: the voucher below needs it
        string accountMsg;
        if (clsLoanAccount.Ensure(CurrentCompanyId, LoanApprovalId, false, out accountMsg) && accountMsg.Length > 0)
            toastrSuccess(accountMsg);

        // the entry and its voucher are saved together; the amounts are checked against the loan in the database
        var loanObj = new clsmemberLoans
        {
            CompanyID = CurrentCompanyId,
            LoanApprovalID = LoanApprovalId,
            LoanPaymentID = hdnPaymentId.Value,
            ChequeNo = txtChequeNo.Text.Trim(),
            Narration = txtNarration.Text.Trim()
        };

        if (!loanObj.SaveEntry(date.Value, isReceipt, ddlKind.SelectedValue == "1", isReceipt ? debitAmt : creditAmt, ddlContra.SelectedValue,
                               chequeDate, Convert.ToString(Session["UserId"]), Convert.ToString(Session["CountryId"])))
        {
            toastrError(loanObj.ResultMessage);
            return;
        }

        toastrSuccess(loanObj.ResultMessage);

        // the transaction is saved whatever happens to the email
        if (chkEmail.Checked)
        {
            string problem = clsLoanMail.Send(LoanApprovalId, CurrentCompanyId, isReceipt, isEdit, isReceipt ? debitAmt : creditAmt,
                date.Value.ToString(modGeneral.SHORTDATEFORMATDISPLAY), txtChequeNo.Text.Trim(), txtNarration.Text.Trim());

            if (problem.Length == 0) toastrSuccess("Email sent to the borrower.");
            else toastrError("Saved, but the email was not sent: " + problem);
        }
        else
        {
            clsLoanMail.Borrower b = clsLoanMail.Load(LoanApprovalId, CurrentCompanyId);
            if (b != null)
                clsLoanMail.Skipped(b, (isReceipt ? "Loan repayment received" : "Loan amount paid") + " - Rs. " + (isReceipt ? debitAmt : creditAmt).ToString("N0"),
                    b.Email.Length == 0 ? "The borrower has no email address on record." : "Email was switched off for this entry.");
        }

        ClearForm();
        pnlPaymentForm.Visible = false;
        LoadContext();
        BindGrid();
    }

    private void DeletePayment(string paymentId)
    {
        var loanObj = new clsmemberLoans { LoanPaymentID = paymentId, CompanyID = CurrentCompanyId };

        if (loanObj.DeleteLoanPayment())
        {
            toastrSuccess("Record deleted successfully.");
            LoadContext();
            BindGrid();
        }
        else
        {
            toastrError(string.IsNullOrEmpty(loanObj.ErrMessage) ? "Failed to delete record." : loanObj.ErrMessage);
        }
    }

    protected void btnBack_Click(object sender, EventArgs e)
    {
        if (FromRegister)
            Response.Redirect("~/Admin/LoanRegister.aspx");
        else
            Response.Redirect("~/Admin/MemberLoanApprovalManage.aspx?id=" + Server.UrlEncode(MemberId));
    }

    private void toastrSuccess(string message)
    {
        string script = $"toastr.success('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        System.Web.UI.ScriptManager.RegisterStartupScript(this, GetType(), "toastrSuccess_" + Guid.NewGuid(), script, true);
    }

    private void toastrError(string message)
    {
        string script = $"toastr.error('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        System.Web.UI.ScriptManager.RegisterStartupScript(this, GetType(), "toastrError_" + Guid.NewGuid(), script, true);
    }
}
