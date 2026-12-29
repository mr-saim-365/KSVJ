using System;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class ElectionPositionList : System.Web.UI.Page
{
    private string CurrentUserId => Session["UserId"]?.ToString();
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            BindList();
            ClearForm();
        }
    }

    private DataTable LoadRows()
    {
        var obj = new clsPositionList();
        var ds = new DataSet();

        if (!obj.Load(CurrentCompanyId, ref ds))
        {
            Toast("error", obj.ErrMessage);
            return new DataTable();
        }

        return ds.Tables[0];
    }

    private void BindList()
    {
        DataTable rows = LoadRows();
        rptList.DataSource = rows;
        rptList.DataBind();
        pnlEmpty.Visible = rows.Rows.Count == 0;
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        string name = txtName.Text.Trim();
        int order, sits;

        if (name.Length == 0) { Toast("error", "Enter the position name."); return; }
        if (!int.TryParse(txtOrder.Text.Trim(), out order) || order < 1) { Toast("error", "Enter the order as a number."); return; }
        if (!int.TryParse(txtSits.Text.Trim(), out sits) || sits < 1) { Toast("error", "Enter the number of seats."); return; }

        var obj = new clsPositionList();

        if (!obj.Save(hdnId.Value, CurrentCompanyId, name, order, sits, CurrentUserId))
        {
            Toast("error", obj.ErrMessage);
            return;
        }

        Toast("success", "Position saved.");
        BindList();
        ClearForm();
    }

    protected void btnCancel_Click(object sender, EventArgs e)
    {
        ClearForm();
    }

    protected void rptList_ItemCommand(object sender, RepeaterCommandEventArgs e)
    {
        string id = Convert.ToString(e.CommandArgument);

        if (e.CommandName == "EditRow")
        {
            foreach (DataRow row in LoadRows().Rows)
            {
                if (Convert.ToString(row["PositionListID"]) != id) continue;

                hdnId.Value = id;
                txtName.Text = Convert.ToString(row["PositionName"]);
                txtOrder.Text = Convert.ToString(row["OrderID"]);
                txtSits.Text = Convert.ToString(row["Sits"]);
                btnSave.Text = "Update";
                btnCancel.Visible = true;
                txtName.Focus();
            }
        }
        else if (e.CommandName == "DeleteRow")
        {
            var obj = new clsPositionList();

            if (!obj.Delete(id))
            {
                Toast("error", obj.ErrMessage);
                return;
            }

            Toast("success", "Position name deleted.");
            BindList();
            ClearForm();
        }
    }

    // a new entry starts after the last order number, with one seat
    private void ClearForm()
    {
        hdnId.Value = "";
        txtName.Text = "";
        txtSits.Text = "1";

        int last = 0;
        foreach (DataRow row in LoadRows().Rows)
            last = Math.Max(last, Convert.ToInt32(row["OrderID"]));
        txtOrder.Text = (last + 1).ToString();

        btnSave.Text = "Add";
        btnCancel.Visible = false;
    }

    private void Toast(string kind, string message)
    {
        string script = $"toastr.{kind}('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        ScriptManager.RegisterStartupScript(this, GetType(), "toast_" + Guid.NewGuid(), script, true);
    }
}
