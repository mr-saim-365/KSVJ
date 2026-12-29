using System;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class CommitteeList : System.Web.UI.Page
{
    private string CurrentUserId => Session["UserId"]?.ToString();
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack) BindList();
    }

    private DataTable LoadRows()
    {
        var obj = new clsCommittee { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (!obj.Load(ref ds))
        {
            Toast("error", obj.ErrMessage);
            return new DataTable();
        }

        return ds.Tables[0];
    }

    private void BindList()
    {
        DataTable rows = LoadRows();
        rptCommittee.DataSource = rows;
        rptCommittee.DataBind();
        pnlEmpty.Visible = rows.Rows.Count == 0;
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        var obj = new clsCommittee
        {
            CommitteeID = hdnCommitteeId.Value,
            CompanyID = CurrentCompanyId,
            CommitteeName = txtName.Text,
            IsActive = chkActive.Checked,
            UserId = CurrentUserId
        };

        if (!obj.Save())
        {
            Toast("error", obj.ErrMessage);
            return;
        }

        Toast("success", "Committee saved.");
        ClearForm();
        BindList();
    }

    protected void btnCancel_Click(object sender, EventArgs e)
    {
        ClearForm();
    }

    protected void rptCommittee_ItemCommand(object sender, RepeaterCommandEventArgs e)
    {
        string id = Convert.ToString(e.CommandArgument);

        if (e.CommandName == "EditRow")
        {
            foreach (DataRow row in LoadRows().Rows)
            {
                if (Convert.ToString(row["CommitteeID"]) != id) continue;

                hdnCommitteeId.Value = id;
                txtName.Text = Convert.ToString(row["CommitteeName"]);
                chkActive.Checked = Convert.ToBoolean(row["IsActive"]);
                btnSave.Text = "Update";
                btnCancel.Visible = true;
                txtName.Focus();
            }
        }
        else if (e.CommandName == "DeleteRow")
        {
            var obj = new clsCommittee { CommitteeID = id, CompanyID = CurrentCompanyId };

            if (obj.Delete())
            {
                Toast("success", "Committee deleted.");
                ClearForm();
                BindList();
            }
            else
            {
                Toast("error", obj.ErrMessage);
            }
        }
    }

    private void ClearForm()
    {
        hdnCommitteeId.Value = "";
        txtName.Text = "";
        chkActive.Checked = true;
        btnSave.Text = "Add";
        btnCancel.Visible = false;
    }

    private void Toast(string kind, string message)
    {
        string script = $"toastr.{kind}('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        ScriptManager.RegisterStartupScript(this, GetType(), "toast_" + Guid.NewGuid(), script, true);
    }
}
