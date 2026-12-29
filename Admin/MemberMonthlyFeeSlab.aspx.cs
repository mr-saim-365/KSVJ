using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class Admin_MemberMonthlyFeeSlab : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            BindGrid();
        }
    }

    protected void Page_PreRender(object sender, EventArgs e)
    {
        if (gvFeeSlab.Visible && gvFeeSlab.Rows.Count > 0)
        {
            gvFeeSlab.HeaderRow.TableSection = TableRowSection.TableHeader;
        }
    }

    private void BindGrid()
    {
        var FeeObj = new clsmemberFeeDetail {CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (!FeeObj.LoadFeeSlabDataSet(ref ds))
        {
            toastrError(FeeObj.ErrMessage);
            ShowEmptyState();
            return;
        }

        if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            ShowEmptyState();
            return;
        }

        pnlEmpty.Visible = false;
        gvFeeSlab.Visible = true;
        gvFeeSlab.DataSource = ds.Tables[0];
        gvFeeSlab.DataBind();
    }

    /// <summary>
    /// GridView still renders a collapsed single-cell row whenever it's bound
    /// to zero rows, even with EmptyDataText="" - an empty string still
    /// counts as "set". The robust fix is to not let the grid render into the
    /// DOM at all when there's nothing to show - hide it entirely and let
    /// pnlEmpty do the messaging instead.
    /// </summary>
    private void ShowEmptyState()
    {
        pnlEmpty.Visible = true;
        gvFeeSlab.Visible = false;
        gvFeeSlab.DataSource = null;
        gvFeeSlab.DataBind();
    }

    protected void gvFeeSlab_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string feeSlabId = e.CommandArgument.ToString();

        switch (e.CommandName)
        {
            case "EditFeeSlab":
                LoadFeeSlabForEdit(feeSlabId);
                break;

            case "DeleteFeeSlab":
                DeleteFeeSlab(feeSlabId);
                break;
        }
    }
    private void ClearForm()
    {
        hdnFeeSlabId.Value = "";

        txtFeeSlabID.Text = "";
        cboCategory.SelectedValue = "0";
        txtAmount.Text = "";
        txtLateCharges.Text = "";
        txtStartingDate.Text = "";
        txtEndingDate.Text = "";

        litFormTitle.Text = "Add Fee Slab";
    }

    protected void btnAddNew_Click(object sender, EventArgs e)
    {
        ClearForm();

        pnlFeeSlabForm.Visible = true;
    }

    protected void btnFormCancel_Click(object sender, EventArgs e)
    {
        ClearForm();

        pnlFeeSlabForm.Visible = false;
    }

    private void LoadFeeSlabForEdit(string feeSlabId)
    {
        var feeSlabObj = new clsmemberFeeDetail
        {
            FeeSlabId = feeSlabId
        };

        if (!feeSlabObj.LoadFeeSlab())
        {
            toastrError(feeSlabObj.ErrMessage);
            return;
        }

        ClearForm();

        hdnFeeSlabId.Value = feeSlabObj.FeeSlabId;

        litFormTitle.Text = "Edit Fee Slab";

        txtFeeSlabID.Text = feeSlabObj.FeeSlabId;

        cboCategory.SelectedValue = feeSlabObj.SupportId;
        txtAmount.Text = feeSlabObj.Amount;
        txtLateCharges.Text = feeSlabObj.LateCharges;
        txtStartingDate.Text = feeSlabObj.SDate;
        txtEndingDate.Text = feeSlabObj.EDate;

        pnlFeeSlabForm.Visible = true;
    }

    protected void btnSaveFeeSlab_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid)
            return;

        var feeSlabObj = new clsmemberFeeDetail
        {
            CompanyID = CurrentCompanyId,
            FeeSlabId = hdnFeeSlabId.Value,
            SupportId = cboCategory.SelectedValue,
            Amount = txtAmount.Text.Trim(),
            LateCharges = txtLateCharges.Text.Trim(),
            SDate = txtStartingDate.Text.Trim(),
            EDate = txtEndingDate.Text.Trim()
        };

        bool success;

        bool isEdit =
            !string.IsNullOrEmpty(hdnFeeSlabId.Value);

        if (isEdit)
        {

            success = feeSlabObj.UpdateFeeSlab();
        }
        else
        {
            success = feeSlabObj.InsertFeeSlab();
        }

        if (!success)
        {
            toastrError(
                string.IsNullOrEmpty(feeSlabObj.ErrMessage)
                    ? "Failed to save fee slab."
                    : feeSlabObj.ErrMessage
            );

            return;
        }

        toastrSuccess(
            isEdit
                ? "Fee slab updated successfully."
                : "Fee slab added successfully."
        );

        ClearForm();

        pnlFeeSlabForm.Visible = false;

        BindGrid();
    }

    private void DeleteFeeSlab(string feeSlabId)
    {
        var feeSlabObj = new clsmemberFeeDetail
        {
            FeeSlabId = feeSlabId
        };

        if (feeSlabObj.DeleteFeeSlab())
        {
            toastrSuccess("Fee slab deleted successfully.");

            BindGrid();
        }
        else
        {
            toastrError(
                string.IsNullOrEmpty(feeSlabObj.ErrMessage)
                    ? "Failed to delete fee slab."
                    : feeSlabObj.ErrMessage
            );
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