using System;
using System.Data;
using System.Web.UI.WebControls;

public partial class CityList : System.Web.UI.Page
{
    protected void Page_Load(object sender, EventArgs e)
    {

        if (!IsPostBack)
        {
            BindGrid();
        }

    }

    private void BindGrid()
    {
        var cityObj = new cls_City
        {
            SearchText = txtSearch.Text.Trim()
        };

        DataSet ds = new DataSet();

        if (!cityObj.SearchCity(ref ds))
        {
            toastrError(cityObj.ErrMessage);
            pnlEmpty.Visible = true;
            gvCity.DataSource = null;
            gvCity.DataBind();
            return;
        }

        if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            pnlEmpty.Visible = true;
            gvCity.DataSource = null;
            gvCity.DataBind();
            return;
        }

        pnlEmpty.Visible = false;
        gvCity.DataSource = ds.Tables[0];
        gvCity.DataBind();

        gvCity.HeaderRow.TableSection = TableRowSection.TableHeader;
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

    protected void btnAddCity_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/CityManage.aspx");
    }

    protected void gvCity_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string cityId = e.CommandArgument.ToString();

        switch (e.CommandName)
        {
            case "EditCity":
                Response.Redirect("~/Admin/CityManage.aspx?id=" + Server.UrlEncode(cityId));
                break;

            case "DeleteCity":
                DeleteCity(cityId);
                break;
        }
    }

    private void DeleteCity(string cityId)
    {
        // FIX: the original VB page's lnkDelete_Click called an unrelated class
        // (clsVExpHeads.DeleteInventoryDet) instead of actually deleting the city -
        // this now correctly calls cls_City.Delete().
        var cityObj = new cls_City { CityId = cityId };

        if (cityObj.Delete())
        {
            toastrSuccess("City deleted successfully.");
            BindGrid();
        }
        else
        {
            toastrError(string.IsNullOrEmpty(cityObj.ErrMessage) ? "Failed to delete city." : cityObj.ErrMessage);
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
