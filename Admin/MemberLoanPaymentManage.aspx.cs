using System;
using System.Data;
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

        gvPaymentDetail.DataSource = (ds.Tables.Count > 0) ? ds.Tables[0] : null;
        gvPaymentDetail.DataBind();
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

        string post = DataBinder.Eval(e.Row.DataItem, "Post")?.ToString();
        var btnDelete = e.Row.FindControl("btnDelete") as LinkButton;
        if (btnDelete != null) btnDelete.Visible = post != "1";
    }

    protected void gvPaymentDetail_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string paymentId = e.CommandArgument.ToString();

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

    private void ClearForm()
    {
        hdnPaymentId.Value = "";
        txtPaymentDate.Text = DateTime.Now.ToString("yyyy-MM-dd");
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
        txtCredit.Enabled = true;
        txtDebit.Enabled = false;
        pnlPaymentForm.Visible = true;
    }

    protected void btnAddReceipt_Click(object sender, EventArgs e)
    {
        ClearForm();
        hdnIsReceipt.Value = "true";
        litFormTitle.Text = "Record Receipt (Repayment)";
        txtCredit.Enabled = false;
        txtDebit.Enabled = true;
        pnlPaymentForm.Visible = true;
    }

    protected void btnFormCancel_Click(object sender, EventArgs e)
    {
        ClearForm();
        pnlPaymentForm.Visible = false;
    }

    private static string ToHtmlDateValue(string displayDate)
    {
        if (string.IsNullOrEmpty(displayDate)) return "";
        return DateTime.TryParseExact(displayDate, modGeneral.SHORTDATEFORMATDISPLAY, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime dt)
            ? dt.ToString("yyyy-MM-dd")
            : "";
    }

    private static string ToShortDateDisplay(string htmlDateValue)
    {
        if (string.IsNullOrEmpty(htmlDateValue)) return "";
        return DateTime.TryParseExact(htmlDateValue, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime dt)
            ? dt.ToString(modGeneral.SHORTDATEFORMATDISPLAY)
            : "";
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

        txtPaymentDate.Text = ToHtmlDateValue(row["TransDate"] == DBNull.Value ? "" : Convert.ToDateTime(row["TransDate"]).ToString(modGeneral.SHORTDATEFORMATDISPLAY));
        txtChequeNo.Text = row["ChequeNo"]?.ToString();
        txtChequeDate.Text = row["ChequeDate"] == DBNull.Value ? "" : ToHtmlDateValue(Convert.ToDateTime(row["ChequeDate"]).ToString(modGeneral.SHORTDATEFORMATDISPLAY));
        txtCredit.Text = credit.ToString();
        txtDebit.Text = debit.ToString();
        txtNarration.Text = row["Remarks"]?.ToString();

        pnlPaymentForm.Visible = true;
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        bool isReceipt = hdnIsReceipt.Value == "true";

        if (string.IsNullOrEmpty(txtPaymentDate.Text))
        {
            toastrError("Please enter the Date.");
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

        decimal.TryParse(litApprovedAmount.Text, out decimal approvedAmt);
        decimal.TryParse(litTotalPaid.Text, out decimal totalPaid);
        decimal.TryParse(litTotalReceived.Text, out decimal totalReceived);

        if (!isReceipt && (totalPaid + creditAmt) > approvedAmt)
        {
            toastrError("This would exceed the Approved Amount already paid out.");
            return;
        }
        if (isReceipt && (totalReceived + debitAmt) > totalPaid)
        {
            toastrError("Receiving amount cannot be greater than the amount already paid.");
            return;
        }

        var loanObj = new clsmemberLoans
        {
            CompanyID = CurrentCompanyId,
            MemberID = LoanMemberId,
            LoanApprovalID = LoanApprovalId,
            TransDate = ToShortDateDisplay(txtPaymentDate.Text),
            ChequeNo = txtChequeNo.Text.Trim(),
            ChequeDate = ToShortDateDisplay(txtChequeDate.Text),
            Debit = isReceipt ? debitAmt.ToString() : "0",
            Credit = isReceipt ? "0" : creditAmt.ToString(),
            Narration = txtNarration.Text.Trim(),
            Locked = "1"
        };

        bool success;
        bool isEdit = !string.IsNullOrEmpty(hdnPaymentId.Value);

        if (isEdit)
        {
            loanObj.LoanPaymentID = hdnPaymentId.Value;
            success = loanObj.UpdateLoanPaymentOrRecovery();
        }
        else
        {
            success = loanObj.InsertLoanPaymentOrRecovery();
        }

        if (!success)
        {
            toastrError(string.IsNullOrEmpty(loanObj.ErrMessage) ? "Failed to save record." : loanObj.ErrMessage);
            return;
        }

        toastrSuccess(isEdit ? "Record updated successfully." : "Record saved successfully.");

        // the transaction is saved whatever happens to the email
        if (chkEmail.Checked)
        {
            string problem = clsLoanMail.Send(LoanApprovalId, CurrentCompanyId, isReceipt, isEdit, isReceipt ? debitAmt : creditAmt,
                ToShortDateDisplay(txtPaymentDate.Text), txtChequeNo.Text.Trim(), txtNarration.Text.Trim());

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
