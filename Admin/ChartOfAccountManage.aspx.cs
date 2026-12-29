using System;
using System.Data;
using System.Web;

// Chart of Account: add an account under a group (?parent=) or change the title / status of an account (?id=).
// The id of a new account is given by dbo.GetNextAccountID (the same numbering as the old application).
// A transaction account cannot be a parent. Page -> clsChartOfAccount -> Account_Master1_Coa_Get / _Save.
public partial class Admin_ChartOfAccountManage : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private bool IsMember => !string.IsNullOrEmpty(Session["MemberId"]?.ToString()) && Session["MemberId"].ToString() != "0";

    private string EditId => (Request.QueryString["id"] ?? "").Trim();
    private string ParentId => (Request.QueryString["parent"] ?? "").Trim();
    private bool IsEdit => EditId.Length > 0;

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsMember)
        {
            Response.Redirect("Dashboard.aspx");
            return;
        }

        if (IsPostBack)
            return;

        if (IsEdit)
            ShowEdit();
        else
            ShowAdd();
    }

    private DataRow LoadAccount(string id)
    {
        var obj = new clsChartOfAccount { CompanyId = CurrentCompanyId, AccountId = id };
        var ds = new DataSet();

        if (!obj.LoadAccount(ref ds) || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
            return null;

        return ds.Tables[0].Rows[0];
    }

    private static string Line(string label, string value)
    {
        return "<div><b>" + label + ":</b> " + HttpUtility.HtmlEncode(value) + "</div>";
    }

    private void ShowEdit()
    {
        DataRow r = LoadAccount(EditId);

        if (r == null)
        {
            Response.Redirect("ChartOfAccount.aspx");
            return;
        }

        bool head = Convert.ToString(r["IsHeadAccount"]) == "Y";

        litTitle.Text = "Edit account " + HttpUtility.HtmlEncode(EditId);
        litInfo.Text = Line("Account id", EditId)
                     + Line("Under", Convert.ToString(r["ParentID"]) + (string.IsNullOrEmpty(Convert.ToString(r["ParentTitle"])) ? "" : " - " + Convert.ToString(r["ParentTitle"])))
                     + Line("Type", head ? "Group account" : "Transaction account")
                     + Line("Nature", Convert.ToString(r["Nature"]))
                     + Line("Accounts under it", Convert.ToString(r["Children"]))
                     + Line("Transactions", Convert.ToString(r["Transactions"]));

        txtTitle.Text = Convert.ToString(r["AccountTitle"]);
        chkActive.Checked = Convert.ToString(r["IsActive"]) != "N";
        divKind.Visible = false;
    }

    private void ShowAdd()
    {
        DataRow p = string.IsNullOrEmpty(ParentId) ? null : LoadAccount(ParentId);

        if (p == null)
        {
            Response.Redirect("ChartOfAccount.aspx");
            return;
        }

        if (Convert.ToString(p["IsHeadAccount"]) != "Y")
        {
            Response.Redirect("ChartOfAccount.aspx");     // a transaction account cannot have accounts under it
            return;
        }

        int level = Convert.ToInt32(p["TotLevel"]);
        string next = new clsChartOfAccount { CompanyId = CurrentCompanyId, ParentId = ParentId }.NextAccountId(level);

        litTitle.Text = "Add an account below " + HttpUtility.HtmlEncode(ParentId);
        litInfo.Text = Line("Under", ParentId + " - " + Convert.ToString(p["AccountTitle"]))
                     + Line("Nature", Convert.ToString(p["Nature"]))
                     + Line("New account id", string.IsNullOrEmpty(next) ? "(cannot be generated)" : next + "  (given automatically when saved)");
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        var obj = new clsChartOfAccount
        {
            CompanyId = CurrentCompanyId,
            AccountId = IsEdit ? EditId : "",
            ParentId = IsEdit ? "" : ParentId,
            AccountTitle = txtTitle.Text.Trim(),
            IsHeadAccount = IsEdit ? "N" : rblKind.SelectedValue,
            IsActive = chkActive.Checked ? "Y" : "N"
        };

        if (!obj.SaveAccount())
        {
            litMsg.Text = "<div class=\"alert alert-danger py-2\">" + HttpUtility.HtmlEncode(obj.ResultMessage) + "</div>";
            return;
        }

        Response.Redirect("ChartOfAccount.aspx?" + (IsEdit ? "updated=" : "added=") + HttpUtility.UrlEncode(obj.AccountId) + "&q=" + HttpUtility.UrlEncode(obj.AccountId));
    }
}
