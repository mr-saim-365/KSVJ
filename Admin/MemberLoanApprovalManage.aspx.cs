using System;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class MemberLoanApprovalManage : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string MemberId => Request.QueryString["id"];

    protected void Page_Load(object sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(MemberId))
        {
            Response.Redirect("~/Admin/MemberList.aspx");
            return;
        }

        if (!IsPostBack)
        {
            LoadMemberContext();
            BindLoanForDropdown();
            BindMemberPickerDropdowns();
            BindChildDropdown();
            BindGrid();
        }
    }

    private void LoadMemberContext()
    {
        var memberObj = new clsmembers { MemberID = MemberId, CompanyID = CurrentCompanyId };

        if (!memberObj.LoadMemberMst())
        {
            toastrError(memberObj.ErrMessage);
            return;
        }

        litMembershipNo.Text = memberObj.MemberShipNo;
        litMemberName.Text = memberObj.MemberName;
        litFamilyName.Text = ResolveFamilyName(memberObj.FamilyID);
    }

    private string ResolveFamilyName(string familyId)
    {
        var memberObj = new clsmembers { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (memberObj.SearchFamilyName(ref ds) && ds.Tables.Count > 0)
        {
            foreach (DataRow row in ds.Tables[0].Rows)
            {
                if (row["FamilyID"].ToString() == familyId)
                    return row["FamilyName"].ToString();
            }
        }
        return "";
    }

    private void BindLoanForDropdown()
    {
        var supportObj = new clsmemberSupportPayments { SupportType = "2", CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (supportObj.SearchSupportPaymentTypes(ref ds))
            modGeneral.PopulateComboBox(ds, ddlLoanFor, "SupportID", "SupportName", "Select Payment For");
    }

    private void BindMemberPickerDropdowns()
    {
        // Loan Approved By / 1st & 2nd Guarantor all pick from the full member
        // list - reusing clsmembers.LoadMemberIDDataSet (already reviewed)
        // instead of the original's unreviewed sp_tb_memberwithfamilyName_Sel.
        var memberObj = new clsmembers { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (memberObj.LoadMemberIDDataSet(ref ds) && ds.Tables.Count > 0)
        {
            modGeneral.PopulateComboBox(ds, ddlLoanApprovedBy, "MemberID", "MemberWithFamilyName", "Select Member Name");
            modGeneral.PopulateComboBox(ds, ddlFirstGuarantor, "MemberID", "MemberWithFamilyName", "Select Guarantor");
            modGeneral.PopulateComboBox(ds, ddlSecondGuarantor, "MemberID", "MemberWithFamilyName", "Select Guarantor");
        }
    }

    private void BindChildDropdown()
    {
        var memberObj = new clsmembers { MemberID = MemberId, CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (memberObj.SearchFamilyChildDetNotMember(ref ds) && ds.Tables.Count > 0)
            modGeneral.PopulateComboBox(ds, ddlChild, "MemberChildID", "ChildName", "Select Child Name");
    }

    private void BindGrid()
    {
        var loanObj = new clsmemberLoans { MemberID = MemberId, CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (!loanObj.LoadMembersLoan(ref ds))
        {
            toastrError(loanObj.ErrMessage);
            return;
        }

        gvLoanDetail.DataSource = (ds.Tables.Count > 0) ? ds.Tables[0] : null;
        gvLoanDetail.DataBind();
    }

    /// <summary>
    /// Matches original behavior: once a loan is Locked (which happens on
    /// every save - this page has no separate "unlock" action), it can no
    /// longer be edited. Payment/Recovery stays available until the loan is
    /// fully paid and recovered, regardless of lock status.
    /// </summary>
    protected void gvLoanDetail_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow) return;

        string locked = DataBinder.Eval(e.Row.DataItem, "Locked")?.ToString();
        decimal approved = ToDecimalSafe(DataBinder.Eval(e.Row.DataItem, "ApprovedAmount"));
        decimal paid = ToDecimalSafe(DataBinder.Eval(e.Row.DataItem, "AmtPaid"));
        decimal received = ToDecimalSafe(DataBinder.Eval(e.Row.DataItem, "AmtReceived"));

        var btnEdit = e.Row.FindControl("btnEdit") as LinkButton;
        var btnPayment = e.Row.FindControl("btnPayment") as LinkButton;

        if (btnEdit != null) btnEdit.Visible = locked != "1";
        if (btnPayment != null) btnPayment.Visible = !((approved - paid == 0) && (paid - received == 0));
    }

    private static decimal ToDecimalSafe(object val)
    {
        return decimal.TryParse(val?.ToString(), out decimal d) ? d : 0m;
    }

    protected void gvLoanDetail_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string loanId = e.CommandArgument.ToString();

        switch (e.CommandName)
        {
            case "EditLoan":
                LoadLoanForEdit(loanId);
                break;

            case "OpenPayment":
                // Payment/Recovery page - client-side redirect since this
                // button lives inside the GridView/UpdatePanel.
                string paymentUrl = ResolveUrl("~/Admin/MemberLoanPaymentManage.aspx?id=" + Server.UrlEncode(MemberId) + "&lid=" + Server.UrlEncode(loanId));
                System.Web.UI.ScriptManager.RegisterStartupScript(
                    this, GetType(), "goToPayment_" + Guid.NewGuid(), $"window.location.href='{paymentUrl}';", true);
                break;
        }
    }

    private void ClearForm()
    {
        hdnLoanId.Value = "";
        txtRequestDate.Text = "";
        txtApprovalDate.Text = "";
        txtRequestAmount.Text = "";
        txtLoanAmount.Text = "";
        txtSDate.Text = "";
        txtInstalmentAmt.Text = "";
        ddlLoanFor.SelectedValue = "0";
        ddlLoanApprovedBy.SelectedValue = "0";
        ddlFirstGuarantor.SelectedValue = "0";
        ddlSecondGuarantor.SelectedValue = "0";
        ddlChild.SelectedValue = "0";
        ddlInstalmentPlan.SelectedValue = "";
        litFormTitle.Text = "Add Loan Approval";
    }

    protected void btnAddNew_Click(object sender, EventArgs e)
    {
        ClearForm();
        pnlLoanForm.Visible = true;
    }

    protected void btnFormCancel_Click(object sender, EventArgs e)
    {
        ClearForm();
        pnlLoanForm.Visible = false;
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

    private void LoadLoanForEdit(string loanId)
    {
        var loanObj = new clsmembersLoan { LoanApprovalID = loanId, CompanyID = CurrentCompanyId };

        if (!loanObj.LoadMemberLoan())
        {
            toastrError(loanObj.ErrMessage);
            return;
        }

        ClearForm();

        hdnLoanId.Value = loanObj.LoanApprovalID;
        litFormTitle.Text = "Edit Loan Approval";

        txtRequestDate.Text = ToHtmlDateValue(loanObj.RequestDate);
        txtApprovalDate.Text = ToHtmlDateValue(loanObj.ApprovedOn);
        txtRequestAmount.Text = loanObj.RequestAmount;
        txtLoanAmount.Text = loanObj.ApprovedAmount;
        txtSDate.Text = ToHtmlDateValue(loanObj.RecoveryStartingMonth);
        txtInstalmentAmt.Text = loanObj.InstalmentAmt;

        SetDropdownIfExists(ddlLoanApprovedBy, loanObj.LoanApprovedBy);
        SetDropdownIfExists(ddlChild, loanObj.MemberChildID);
        SetDropdownIfExists(ddlLoanFor, loanObj.LoanFor);
        SetDropdownIfExists(ddlInstalmentPlan, loanObj.InstalmentPlan);
        SetDropdownIfExists(ddlFirstGuarantor, loanObj.FirstRecomendation);
        SetDropdownIfExists(ddlSecondGuarantor, loanObj.SecondRecomendation);

        pnlLoanForm.Visible = true;
    }

    private static void SetDropdownIfExists(DropDownList ddl, string value)
    {
        if (string.IsNullOrEmpty(value)) return;
        var item = ddl.Items.FindByValue(value);
        if (item != null) ddl.SelectedValue = value;
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        if (ddlLoanApprovedBy.SelectedValue == "0")
        {
            toastrError("Please select Loan Approved By.");
            return;
        }
        if (ddlFirstGuarantor.SelectedValue == ddlSecondGuarantor.SelectedValue && ddlFirstGuarantor.SelectedValue != "0")
        {
            toastrError("Both Guarantors cannot be the same.");
            return;
        }
        if (ddlLoanFor.SelectedValue == "0")
        {
            toastrError("Please select Loan For.");
            return;
        }
        if (string.IsNullOrEmpty(txtLoanAmount.Text) || txtLoanAmount.Text.Trim() == "0")
        {
            toastrError("Please enter the Approved Amount.");
            return;
        }
        if (string.IsNullOrEmpty(txtRequestAmount.Text) || txtRequestAmount.Text.Trim() == "0")
        {
            toastrError("Please enter the Request Amount.");
            return;
        }

        // FIX: the original set an error message here but had no Exit
        // Function/early-return, unlike every other validation check in the
        // same method - meaning this rule never actually blocked a save.
        // Fixed to genuinely stop, matching the pattern used everywhere else.
        if (decimal.TryParse(txtLoanAmount.Text, out decimal loanAmt) &&
            decimal.TryParse(txtRequestAmount.Text, out decimal reqAmt) &&
            loanAmt > reqAmt)
        {
            toastrError("Loan Amount cannot be greater than Request Amount.");
            return;
        }

        if (string.IsNullOrEmpty(ddlInstalmentPlan.SelectedValue))
        {
            toastrError("Please select the Instalment Plan.");
            return;
        }
        if (string.IsNullOrEmpty(txtSDate.Text))
        {
            toastrError("Please enter the Recovery Start Date.");
            return;
        }
        if (string.IsNullOrEmpty(txtInstalmentAmt.Text) || txtInstalmentAmt.Text.Trim() == "0")
        {
            toastrError("Please enter the Instalment Amount.");
            return;
        }
        if (decimal.TryParse(txtInstalmentAmt.Text, out decimal instAmt) && decimal.TryParse(txtLoanAmount.Text, out decimal loanAmt2) &&
            instAmt > loanAmt2)
        {
            toastrError("Instalment Amount cannot be greater than the Approved Amount.");
            return;
        }

        var loanObj = new clsmembersLoan
        {
            CompanyID = CurrentCompanyId,
            MemberID = MemberId,
            RequestDate = ToShortDateDisplay(txtRequestDate.Text),
            ApprovedOn = ToShortDateDisplay(txtApprovalDate.Text),
            LoanApprovedBy = ddlLoanApprovedBy.SelectedValue,
            FirstRecomendation = ddlFirstGuarantor.SelectedValue,
            SecondRecomendation = ddlSecondGuarantor.SelectedValue,
            MemberChildID = ddlChild.SelectedValue == "0" ? "" : ddlChild.SelectedValue,
            LoanFor = ddlLoanFor.SelectedValue,
            ApprovedAmount = txtLoanAmount.Text.Trim(),
            RecoveryStartingMonth = ToShortDateDisplay(txtSDate.Text),
            InstalmentPlan = ddlInstalmentPlan.SelectedValue,
            RequestAmount = txtRequestAmount.Text.Trim(),
            InstalmentAmt = txtInstalmentAmt.Text.Trim(),
            Locked = "1"
        };

        bool success;
        bool isEdit = !string.IsNullOrEmpty(hdnLoanId.Value);

        if (isEdit)
        {
            loanObj.LoanApprovalID = hdnLoanId.Value;
            success = loanObj.UpdateLoanDet();
        }
        else
        {
            success = loanObj.InsertLoanDet();
        }

        if (!success)
        {
            toastrError(string.IsNullOrEmpty(loanObj.ErrMessage) ? "Failed to save record." : loanObj.ErrMessage);
            return;
        }

        toastrSuccess(isEdit ? "Loan updated successfully." : "Loan approved successfully.");

        // the borrower's receivable account (Chart of Account); the loan is saved whatever happens here
        string accountMsg;
        if (!clsLoanAccount.Ensure(CurrentCompanyId, loanObj.LoanApprovalID, false, out accountMsg))
            toastrError("The loan is saved, but its receivable account was not opened: " + accountMsg);
        else if (accountMsg.Length > 0)
            toastrSuccess(accountMsg);

        ClearForm();
        pnlLoanForm.Visible = false;
        BindGrid();
    }

    protected void btnBack_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/MemberManage.aspx?id=" + Server.UrlEncode(MemberId));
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
