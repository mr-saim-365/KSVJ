using System;
using System.Data;
using System.Web.UI.WebControls;

public partial class CountryList : System.Web.UI.Page
{
    private string CurrentUserId => Session["UserId"]?.ToString();

    protected void Page_Load(object sender, EventArgs e)
    {


        if (!IsPostBack)
        {
            BindGrid();
        }


    }

    private void BindGrid()
    {
        var countryObj = new cls_Country
        {
            SearchText = txtSearch.Text.Trim()
        };

        DataSet ds = new DataSet();

        if (!countryObj.SearchCountry(ref ds))
        {
            toastrError(countryObj.ErrMessage);
            pnlEmpty.Visible = true;
            gvCountry.DataSource = null;
            gvCountry.DataBind();
            return;
        }

        if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            pnlEmpty.Visible = true;
            gvCountry.DataSource = null;
            gvCountry.DataBind();
            return;
        }

        pnlEmpty.Visible = false;
        gvCountry.DataSource = ds.Tables[0];
        gvCountry.DataBind();

        gvCountry.HeaderRow.TableSection = TableRowSection.TableHeader;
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

    protected void btnAddCountry_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/CountryManage.aspx");
    }

    protected void gvCountry_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string countryId = e.CommandArgument.ToString();

        switch (e.CommandName)
        {
            case "EditCountry":
                Response.Redirect("~/Admin/CountryManage.aspx?id=" + Server.UrlEncode(countryId));
                break;

            case "DeleteCountry":
                DeleteCountry(countryId);
                break;
        }
    }

    private void DeleteCountry(string countryId)
    {
        var countryObj = new cls_Country
        {
            CountryID = countryId,
            LastUpdateUser = CurrentUserId
        };

        if (countryObj.Delete())
        {
            toastrSuccess("Country deleted successfully.");
            BindGrid();
        }
        else
        {
            // Country_del has a usage-guard (Cities/Branches/active Users referencing it),
            // so a failure here is often a meaningful "still in use" message worth showing as-is.
            toastrError(string.IsNullOrEmpty(countryObj.ErrMessage) ? "Failed to delete country." : countryObj.ErrMessage);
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
