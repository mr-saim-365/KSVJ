using System;
using System.Data;
using System.Web.UI.WebControls;

public partial class ActivityLog : System.Web.UI.Page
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
        var logObj = new clsAppActivityHistory
        {
            TableName = ddlTable.SelectedValue,
            WorkDid = ddlAction.SelectedValue,
            ExecDateFrom = txtDateFrom.Text.Trim(),
            ExecDateTo = txtDateTo.Text.Trim(),
            TopRows = ddlTopN.SelectedValue
        };

        DataSet ds = new DataSet();

        if (!logObj.LoadAllRecords(ref ds))
        {
            toastrError(logObj.ErrMessage);
            pnlEmpty.Visible = true;
            gvLog.DataSource = null;
            gvLog.DataBind();
            return;
        }

        if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            pnlEmpty.Visible = true;
            gvLog.DataSource = null;
            gvLog.DataBind();
            litSummary.Text = "No records found.";
            return;
        }

        pnlEmpty.Visible = false;
        gvLog.DataSource = ds.Tables[0];
        gvLog.DataBind();

        litSummary.Text = $"Showing {ds.Tables[0].Rows.Count} most recent matching records.";
    }

    protected void btnApply_Click(object sender, EventArgs e)
    {
        gvLog.PageIndex = 0;
        BindGrid();
    }

    protected void btnRefresh_Click(object sender, EventArgs e)
    {
        ddlTable.SelectedIndex = 0;
        ddlAction.SelectedIndex = 0;
        txtDateFrom.Text = "";
        txtDateTo.Text = "";
        ddlTopN.SelectedIndex = 0;
        gvLog.PageIndex = 0;
        BindGrid();
    }

    protected void gvLog_PageIndexChanging(object sender, GridViewPageEventArgs e)
    {
        gvLog.PageIndex = e.NewPageIndex;
        BindGrid();
    }

    /// <summary>Maps a WorkDid action value to its badge CSS class. Called from the markup's TemplateField.</summary>
    protected string GetActionBadgeClass(object workDid)
    {
        string action = workDid?.ToString() ?? "";

        switch (action)
        {
            case "Created": return "action-created";
            case "Updated": return "action-updated";
            case "Deleted": return "action-deleted";
            default: return "action-other";
        }
    }

    private void toastrError(string message)
    {
        string script = $"toastr.error('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        System.Web.UI.ScriptManager.RegisterStartupScript(this, GetType(), "toastrError_" + Guid.NewGuid(), script, true);
    }
}
