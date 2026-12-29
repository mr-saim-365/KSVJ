using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

// Double Posted Vouchers (Accounts menu), adapted from AH Denim's "Double Entered Invoices Check" (KSVJ has no purchase
// invoices): PV / RV / JV whose ledger lines were posted more than once. Proceed lists them, tick, preview, confirm, and
// the repeated copies are removed so each ledger line is posted once.
// Page -> clsVoucherDoublePost -> sp_Voucher_DoublePost_* (SQL/voucher_double_post.sql). Admin only (menu roles of Fiscal Year).
public partial class Admin_VoucherDoublePostCheck : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private bool IsMember => !string.IsNullOrEmpty(Session["MemberId"]?.ToString()) && Session["MemberId"].ToString() != "0";

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsMember)
        {
            Response.Redirect("Dashboard.aspx");
            return;
        }

        if (IsPostBack)
            return;

        txtTo.Text = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    private clsVoucherDoublePost NewObj()
    {
        return new clsVoucherDoublePost
        {
            CompanyID = CurrentCompanyId,
            DateFrom = txtFrom.Text.Trim(),
            DateTo = txtTo.Text.Trim(),
            VoucherType = ddlType.SelectedValue,
            UserId = Session["UserId"]?.ToString()
        };
    }

    private void BindList()
    {
        var obj = NewObj();
        var ds = new DataSet();

        pnlResult.Visible = true;
        if (!obj.List(ref ds) || ds.Tables.Count < 2)
        {
            Toast("error", obj.ErrMessage ?? "The list could not be loaded.");
            gvList.DataSource = null;
            gvList.DataBind();
            pnlNoLedger.Visible = false;
            return;
        }

        gvList.DataSource = ds.Tables[0];
        gvList.DataBind();
        btnPreview.Visible = ds.Tables[0].Rows.Count > 0;

        pnlNoLedger.Visible = ds.Tables[1].Rows.Count > 0;
        gvNoLedger.DataSource = ds.Tables[1];
        gvNoLedger.DataBind();
    }

    protected void btnProceed_Click(object sender, EventArgs e)
    {
        pnlPreview.Visible = false;
        pnlFixResult.Visible = false;
        BindList();
    }

    private string TickedIds()
    {
        var ids = new List<string>();
        foreach (GridViewRow row in gvList.Rows)
        {
            var chk = row.FindControl("chkPick") as CheckBox;
            if (chk != null && chk.Checked)
                ids.Add(Convert.ToString(gvList.DataKeys[row.RowIndex].Value));
        }
        return clsVoucherDoublePost.IdList(ids);
    }

    protected void btnPreview_Click(object sender, EventArgs e)
    {
        pnlFixResult.Visible = false;
        string ids = TickedIds();
        if (ids == "")
        {
            pnlPreview.Visible = false;
            Toast("warning", "Tick at least one voucher first.");
            return;
        }

        var obj = NewObj();
        var ds = new DataSet();
        if (!obj.Preview(ids, ref ds) || ds.Tables.Count == 0)
        {
            pnlPreview.Visible = false;
            Toast("error", obj.ErrMessage ?? "The preview could not be loaded.");
            return;
        }

        gvPreview.DataSource = ds.Tables[0];
        gvPreview.DataBind();
        hfPreviewIds.Value = ids;
        chkConfirm.Checked = false;
        pnlPreview.Visible = true;

        // closed fiscal years: the stored opening balances of the following years are not recalculated here
        bool closed = false;
        foreach (GridViewRow row in gvList.Rows)
        {
            var chk = row.FindControl("chkPick") as CheckBox;
            if (chk != null && chk.Checked && Convert.ToString(gvList.DataKeys[row.RowIndex]["FiscalYearStatus"]) == "Closed")
                closed = true;
        }
        litClosedNote.Text = closed
            ? "<div class='alert alert-warning py-2 my-2 small'>A ticked voucher belongs to a <b>closed</b> fiscal year. Its ledger is corrected, "
              + "but the opening balances already stored for the following years are not changed - check them on Fiscal Year OBs afterwards.</div>"
            : "";
    }

    protected void gvPreview_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow) return;
        if (Convert.ToString(DataBinder.Eval(e.Row.DataItem, "WhatHappens")).StartsWith("Remove"))
            e.Row.CssClass = "remove";
    }

    protected void btnFix_Click(object sender, EventArgs e)
    {
        string ids = hfPreviewIds.Value;

        // only what was previewed AND is still ticked
        var ticked = new HashSet<string>(TickedIds().Split(','));
        var run = new List<string>();
        foreach (string id in ids.Split(','))
            if (ticked.Contains(id))
                run.Add(id);
        ids = clsVoucherDoublePost.IdList(run);

        if (!chkConfirm.Checked || ids == "")
        {
            Toast("warning", "Nothing changed: preview the ticked vouchers and tick the confirmation first.");
            return;
        }

        var obj = NewObj();
        var ds = new DataSet();
        if (!obj.Fix(ids, ref ds) || ds.Tables.Count == 0)
        {
            Toast("error", obj.ErrMessage ?? "The fix could not be run.");
            return;
        }

        int ok = 0, err = 0;
        foreach (DataRow r in ds.Tables[0].Rows)
        {
            if (Convert.ToString(r["Result"]) == "OK") ok++; else err++;
        }

        pnlPreview.Visible = false;
        hfPreviewIds.Value = "";
        pnlFixResult.Visible = true;
        gvFix.DataSource = ds.Tables[0];
        gvFix.DataBind();

        BindList();
        Toast(err == 0 ? "success" : "warning", ok + " voucher(s) fixed" + (err > 0 ? ", " + err + " not changed (see the result)" : "") + ".");
    }

    private void Toast(string kind, string message)
    {
        string script = "toastr." + kind + "('" + HttpUtility.JavaScriptStringEncode(message) + "');";
        ScriptManager.RegisterStartupScript(this, GetType(), "toast_" + Guid.NewGuid(), script, true);
    }
}
