using System;
using System.Data;
using System.Web.UI.WebControls;
using System.Windows.Controls;

public partial class ElectionYear : System.Web.UI.Page
{
    private string CurrentUserId => Session["UserId"]?.ToString();
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();

    protected void Page_Load(object sender, EventArgs e)
    {


        if (!IsPostBack)
        {
            BindGrid();
        }


    }

    private void BindGrid()
    {
        var electionYearObj = new clsElection
        {
            SearchText = txtSearch.Text.Trim(),
            CompanyID = CurrentCompanyId

        };

        DataSet ds = new DataSet();

        if (!electionYearObj.SearchElectionYear(ref ds))
        {
            toastrError(electionYearObj.ErrMessage);
            pnlEmpty.Visible = true;
            gvFiscal.DataSource = null;
            gvFiscal.DataBind();
            return;
        }

        if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            pnlEmpty.Visible = true;
            gvFiscal.DataSource = null;
            gvFiscal.DataBind();
            return;
        }

        pnlEmpty.Visible = false;
        gvFiscal.DataSource = ds.Tables[0];
        gvFiscal.DataBind();


        if (gvFiscal.Rows.Count > 0)
        {
            gvFiscal.HeaderRow.TableSection = TableRowSection.TableHeader;
        }
    }

    protected void btnSearch_Click(object sender, EventArgs e)
    {
        BindGrid();
    }

    protected void btnRefresh_Click(object sender, EventArgs e)
    {
        txtSearch.Text = "";
        BindGrid();
    }

    protected void btnAddElectionYear_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/ElectionYearManage.aspx");
    }

    protected void gvFiscal_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string electionYearId = e.CommandArgument.ToString();

        switch (e.CommandName)
        {
            case "EditYear":
                Response.Redirect("~/Admin/ElectionYearManage.aspx?id=" + Server.UrlEncode(electionYearId));
                break;

            case "DeleteYear":
                DeleteYear(electionYearId);
                break;
        }
    }

    private void DeleteYear(string electionYearId)
    {
        var electionYearObj = new clsElection
        {
            ElectionYearID = electionYearId,
            LastUpdateUser = CurrentUserId
        };

        // a closed year cannot be changed or removed
        var current = new clsElection { ElectionYearID = electionYearId, CompanyID = CurrentCompanyId };
        if (!current.LoadElectionYear() || current.Active == "1" || current.Active.Equals("True", StringComparison.OrdinalIgnoreCase))
        {
            toastrError("This election year is closed and cannot be deleted.");
            BindGrid();
            return;
        }

        if (electionYearObj.DeleteElectionYear())
        {
            toastrSuccess("Election Year deleted successfully.");
            BindGrid();
        }
        else
        {
            // Country_del has a usage-guard (Cities/Branches/active Users referencing it),
            // so a failure here is often a meaningful "still in use" message worth showing as-is.
            toastrError(string.IsNullOrEmpty(electionYearObj.ErrMessage) ? "Failed to delete election year." : electionYearObj.ErrMessage);
        }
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
