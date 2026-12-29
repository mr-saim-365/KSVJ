using System;
using System.Data;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

// Payment Type Accounts (Setup -> Member -> Payment Type Accounts): the accounts each payment type
// of tb_member_support_mst is linked to. R Account = the income account a receipt of the type credits
// (Donation History Save & Lock and acknowledged online payments post to it).
// Page -> clsSupportAccount -> sp_SupportAccount_*  (SQL\support_account_setup.sql)
public partial class Admin_SupportAccountSetup : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private bool IsMember => !string.IsNullOrEmpty(Session["MemberId"]?.ToString()) && Session["MemberId"].ToString() != "0";

    // the SupportType group shown, and the payment type being edited: kept across postbacks
    private string SupportType
    {
        get { return (string)(ViewState["SupportType"] ?? "3"); }
        set { ViewState["SupportType"] = value; }
    }

    private string EditId
    {
        get { return (string)(ViewState["EditId"] ?? ""); }
        set { ViewState["EditId"] = value; }
    }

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
            BindTypes();
            BindGrid();
        }
    }


    // ---- load ----

    private static string TypeLabel(string supportType)
    {
        // the only group whose meaning is certain: the receipt types ("Payment For" on receipts and Pay Now)
        return supportType == "3"
            ? "Type 3 - Receipts (Payment For)"
            : "Type " + supportType;
    }

    private void BindTypes()
    {
        var obj = new clsSupportAccount { CompanyID = CurrentCompanyId };

        DataSet ds = new DataSet();

        if (!obj.LoadTypes(ref ds) || ds.Tables.Count == 0)
        {
            toastrError(string.IsNullOrEmpty(obj.ErrMessage) ? "Failed to load the payment types." : obj.ErrMessage);
            return;
        }

        ddlType.Items.Clear();

        foreach (DataRow row in ds.Tables[0].Rows)
        {
            string type = Convert.ToString(row["SupportType"]);

            ddlType.Items.Add(new ListItem(TypeLabel(type) + " (" + row["Cnt"] + ")", type));
        }

        var selected = ddlType.Items.FindByValue(SupportType);

        if (selected != null)
            ddlType.SelectedValue = SupportType;
        else if (ddlType.Items.Count > 0)
            SupportType = ddlType.Items[0].Value;
    }

    private DataTable LoadSupportRows()
    {
        var obj = new clsSupportAccount { CompanyID = CurrentCompanyId };

        DataSet ds = new DataSet();

        if (!obj.LoadList(SupportType, ref ds) || ds.Tables.Count == 0)
        {
            toastrError(string.IsNullOrEmpty(obj.ErrMessage) ? "Failed to load the payment types." : obj.ErrMessage);
            return null;
        }

        return ds.Tables[0];
    }

    private void BindGrid()
    {
        DataTable dt = LoadSupportRows();

        rptSupport.DataSource = dt;
        rptSupport.DataBind();

        lblEmpty.Text = dt == null || dt.Rows.Count == 0 ? "No payment types in this group." : "";
    }


    // ---- display ----

    protected static string Enc(object value)
    {
        return HttpUtility.HtmlEncode(Convert.ToString(value));
    }

    // "4618 - MEMBERSHIP FEE". An account missing from the chart is flagged; a receipt type with
    // no R Account is flagged too, since it cannot be posted to the ledger.
    protected string AccountCell(object accountId, object title, bool isIncomeAccount)
    {
        string id = Convert.ToString(accountId);
        string name = Convert.ToString(title);

        if (string.IsNullOrEmpty(id))
        {
            return isIncomeAccount && SupportType == "3"
                ? "<span class='sas-bad'><i class='fa-solid fa-triangle-exclamation me-1'></i>Not set: cannot be posted</span>"
                : "<span class='sas-none'>-</span>";
        }

        if (string.IsNullOrEmpty(name))
            return "<span class='sas-bad'>" + Enc(id) + " - not in the chart of accounts</span>";

        return Enc(id) + " - " + Enc(name);
    }


    // ---- group, edit, save ----

    protected void ddlType_SelectedIndexChanged(object sender, EventArgs e)
    {
        SupportType = ddlType.SelectedValue;

        CloseEdit();
        BindGrid();
    }

    protected void rptSupport_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        if (e.CommandName != "EditRow")
            return;

        OpenEdit(e.CommandArgument.ToString());
    }

    // Fills the four account lists (transaction accounts of the chart, plus "(none)") and
    // selects what the payment type has now.
    private void OpenEdit(string supportId)
    {
        DataTable rows = LoadSupportRows();

        DataRow current = null;

        if (rows != null)
        {
            foreach (DataRow row in rows.Rows)
            {
                if (Convert.ToString(row["SupportId"]) == supportId)
                {
                    current = row;
                    break;
                }
            }
        }

        if (current == null)
        {
            toastrError("This payment type was not found.");
            return;
        }

        var obj = new clsSupportAccount { CompanyID = CurrentCompanyId };

        DataSet accounts = new DataSet();

        if (!obj.LoadAccounts(ref accounts) || accounts.Tables.Count == 0)
        {
            toastrError(string.IsNullOrEmpty(obj.ErrMessage) ? "Failed to load the accounts." : obj.ErrMessage);
            return;
        }

        FillAccounts(ddlR, accounts.Tables[0], Convert.ToString(current["RAccount"]));
        FillAccounts(ddlP, accounts.Tables[0], Convert.ToString(current["PAccount"]));
        FillAccounts(ddlE, accounts.Tables[0], Convert.ToString(current["EAccount"]));
        FillAccounts(ddlRv, accounts.Tables[0], Convert.ToString(current["RvAccount"]));

        EditId = supportId;

        litEditTitle.Text = "Edit: " + Enc(current["SupportName"]) + " <span class='sas-none'>(id " + Enc(supportId) + ")</span>";
        pnlEdit.Visible = true;
    }

    private static void FillAccounts(DropDownList list, DataTable accounts, string selectedId)
    {
        list.Items.Clear();
        list.Items.Add(new ListItem("(none)", ""));

        foreach (DataRow row in accounts.Rows)
        {
            string id = Convert.ToString(row["AccountID"]);

            list.Items.Add(new ListItem(id + " - " + Convert.ToString(row["AccountTitle"]), id));
        }

        if (string.IsNullOrEmpty(selectedId))
            return;

        // the saved account is not a transaction account of the chart: keep it visible so it can be replaced
        if (list.Items.FindByValue(selectedId) == null)
            list.Items.Add(new ListItem(selectedId + " - (not a transaction account of the chart)", selectedId));

        list.SelectedValue = selectedId;
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(EditId))
            return;

        var obj = new clsSupportAccount { CompanyID = CurrentCompanyId };

        if (!obj.Save(EditId, SupportType, ddlR.SelectedValue, ddlP.SelectedValue, ddlE.SelectedValue,
                ddlRv.SelectedValue, Session["UserId"]?.ToString()))
        {
            toastrError(string.IsNullOrEmpty(obj.ErrMessage) ? "Failed to save." : obj.ErrMessage);
            return;
        }

        toastrSuccess("Saved.");

        CloseEdit();
        BindGrid();
    }

    protected void btnCancel_Click(object sender, EventArgs e)
    {
        CloseEdit();
    }

    private void CloseEdit()
    {
        EditId = "";
        pnlEdit.Visible = false;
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
