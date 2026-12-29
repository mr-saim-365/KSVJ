using System;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class RecycleBin : System.Web.UI.Page
{
    // super users only (User "Is Super Admin")
    private bool IsSuperUser
    {
        get
        {
            string flag = Convert.ToString(Session["IsAdmin"]);
            return flag == "1" || string.Equals(flag, "true", StringComparison.OrdinalIgnoreCase);
        }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        // checked on every request, postbacks included
        if (!IsSuperUser)
        {
            Response.Redirect("~/Admin/Dashboard.aspx", true);
            return;
        }

        if (!IsPostBack) BindList();
    }

    private void BindList()
    {
        var obj = new clsRecycleBin();
        DataSet ds = new DataSet();

        if (!obj.Load(ref ds))
        {
            Toast("error", obj.ErrMessage);
            return;
        }

        rptBin.DataSource = ds.Tables[0];
        rptBin.DataBind();
        pnlEmpty.Visible = ds.Tables[0].Rows.Count == 0;
    }

    protected void rptBin_ItemCommand(object sender, RepeaterCommandEventArgs e)
    {
        int binId;
        if (!IsSuperUser || !int.TryParse(Convert.ToString(e.CommandArgument), out binId)) return;

        var obj = new clsRecycleBin();

        if (e.CommandName == "Restore")
        {
            if (obj.Restore(binId)) Toast("success", "Restored.");
            else Toast("error", obj.ErrMessage);
        }
        else if (e.CommandName == "Purge")
        {
            if (obj.Purge(binId)) Toast("success", "Permanently deleted.");
            else Toast("error", obj.ErrMessage);
        }

        BindList();
    }

    private void Toast(string kind, string message)
    {
        string script = $"toastr.{kind}('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        ScriptManager.RegisterStartupScript(this, GetType(), "toast_" + Guid.NewGuid(), script, true);
    }
}
