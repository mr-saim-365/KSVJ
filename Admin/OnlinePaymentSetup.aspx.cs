using System;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;

// Online Payment Setup (Setup -> Member -> Online Payment Setup): the bank account the
// members pay into from Pay Now. Acknowledging an online payment on Transaction History
// debits this account (and credits the income account of the payment's nature).
// Page -> clsOnlinePaymentSetting -> sp_OnlinePaymentSetting_*  (SQL\member_online_payment.sql)
public partial class Admin_OnlinePaymentSetup : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private bool IsMember => !string.IsNullOrEmpty(Session["MemberId"]?.ToString()) && Session["MemberId"].ToString() != "0";

    protected void Page_Load(object sender, EventArgs e)
    {
        // staff only
        if (IsMember)
        {
            Response.Redirect("Dashboard.aspx");
            return;
        }

        if (!IsPostBack)
        {
            BindAccounts();
            ShowCurrent();
        }
    }

    // The same list as the Debit Account on Donation History
    private void BindAccounts()
    {
        var accountObj = new clsAccountMaster { IsHeadAccount = "N", CompanyId = CurrentCompanyId };

        if (CurrentCompanyId != "10")
        {
            accountObj.IsChildOF = "1306";
            accountObj.IsChildOF1 = "1307";
        }
        else
        {
            accountObj.IsChildOF1 = "13";
        }

        DataSet ds = new DataSet();

        if (accountObj.LoadType(ref ds))
            modGeneral.PopulateComboBox(ds, ddlDebitAccount, "AccountId", "AccountTitle", "Select Debit Account");
        else
            toastrError(string.IsNullOrEmpty(accountObj.ErrMessage) ? "Failed to load the accounts." : accountObj.ErrMessage);
    }

    // Selects the saved account and says what is set
    private void ShowCurrent()
    {
        var setting = new clsOnlinePaymentSetting { CompanyID = CurrentCompanyId };

        if (!setting.Load())
        {
            toastrError(string.IsNullOrEmpty(setting.ErrMessage) ? "Failed to load the setting." : setting.ErrMessage);
            return;
        }

        if (string.IsNullOrEmpty(setting.DebitAccountID))
        {
            pnlCurrent.CssClass = "ops-current ops-current-none";
            litCurrent.Text = "<i class='fa-solid fa-triangle-exclamation me-1'></i>" +
                "Not set yet: online payments cannot be acknowledged until an account is chosen and saved.";
            return;
        }

        var item = ddlDebitAccount.Items.FindByValue(setting.DebitAccountID);

        if (item != null)
            ddlDebitAccount.SelectedValue = setting.DebitAccountID;

        pnlCurrent.CssClass = "ops-current ops-current-ok";
        litCurrent.Text = "<i class='fa-solid fa-circle-check me-1'></i>Saved: <b>" +
            Server.HtmlEncode(item != null ? item.Text : "Account " + setting.DebitAccountID) + "</b>" +
            (string.IsNullOrEmpty(setting.UpdatedOn) ? "" : " &middot; " + Server.HtmlEncode(setting.UpdatedOn));
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(ddlDebitAccount.SelectedValue) || ddlDebitAccount.SelectedValue == "0")
        {
            toastrError("Please select the Debit Account.");
            return;
        }

        var setting = new clsOnlinePaymentSetting
        {
            CompanyID = CurrentCompanyId,
            DebitAccountID = ddlDebitAccount.SelectedValue
        };

        if (!setting.Save(Session["UserId"]?.ToString()))
        {
            toastrError(string.IsNullOrEmpty(setting.ErrMessage) ? "Failed to save the setting." : setting.ErrMessage);
            return;
        }

        toastrSuccess("Saved.");

        ShowCurrent();
    }

    private void toastrSuccess(string message)
    {
        string script = $"toastr.success('{System.Web.HttpUtility.JavaScriptStringEncode(message)}', 'Success');";
        ScriptManager.RegisterStartupScript(this, GetType(), "toastrSuccess_" + Guid.NewGuid(), script, true);
    }

    private void toastrError(string message)
    {
        string script = $"toastr.error('{System.Web.HttpUtility.JavaScriptStringEncode(message)}', 'Error');";
        ScriptManager.RegisterStartupScript(this, GetType(), "toastrError_" + Guid.NewGuid(), script, true);
    }
}
