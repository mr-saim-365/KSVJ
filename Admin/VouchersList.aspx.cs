using System;
using System.Data;
using System.Drawing;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class Admin_VouchersList : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();

    // the working fiscal year (Accounts -> Working Fiscal Year) is closed: vouchers can only be viewed and printed
    private bool? _yearClosed;
    private bool YearClosed
    {
        get
        {
            if (_yearClosed == null)
                _yearClosed = !FiscalYearSession.IsOpen(CurrentCompanyId, Convert.ToString(Session["ActiveFYID"]));
            return _yearClosed.Value;
        }
    }

    // ---------------------------------------------------------------
    // Page lifecycle
    // ---------------------------------------------------------------

    protected void Page_Load(object sender, EventArgs e)
    {
        pnlCreate.Visible = !YearClosed;
        litYearNote.Text = YearClosed
            ? "<div class=\"alert alert-warning py-1 px-3 me-auto mb-0\"><i class=\"fa-solid fa-lock me-1\"></i>Fiscal year " + HttpUtility.HtmlEncode(Convert.ToString(Session["FYName"])) + " is closed: vouchers can only be viewed and printed.</div>"
            : "";

        if (!IsPostBack)
        {
            ShowQueryStringMessage();
            LoadVoucherType();
            RestoreState();     // coming back from a voucher (?keep=1): same filters and same page as before
            BindGrid();
        }
    }

    // ---------------------------------------------------------------
    // Remember the page and the filters while a voucher is opened, so Close / Save returns to the same place
    // ---------------------------------------------------------------

    private void SaveState()
    {
        Session["VL_State"] = new[]
        {
            gvVoucher.PageIndex.ToString(), cboVoucherType.SelectedValue, txtVoucherNo.Text, txtChequeNo.Text, txtDateFrom.Text, txtDateTo.Text
        };
    }

    private void RestoreState()
    {
        var s = Session["VL_State"] as string[];

        if (Request.QueryString["keep"] != "1" || s == null || s.Length < 6)
            return;

        if (cboVoucherType.Items.FindByValue(s[1]) != null)
            cboVoucherType.SelectedValue = s[1];

        txtVoucherNo.Text = s[2];
        txtChequeNo.Text = s[3];
        txtDateFrom.Text = s[4];
        txtDateTo.Text = s[5];

        int page;
        if (int.TryParse(s[0], out page))
            gvVoucher.PageIndex = page;
    }

    protected void gvVoucher_PageIndexChanging(object sender, GridViewPageEventArgs e)
    {
        gvVoucher.PageIndex = e.NewPageIndex;
        BindGrid();
    }

    protected void Page_PreRender(object sender, EventArgs e)
    {
        if (gvVoucher.Visible && gvVoucher.Rows.Count > 0)
        {
            gvVoucher.HeaderRow.TableSection = TableRowSection.TableHeader;
        }
    }

    // Message passed back from the voucher entry pages (?m=u => updated, anything else => added)
    private void ShowQueryStringMessage()
    {
        string m = Request.QueryString["m"];
        if (m == null)
            return;

        toastrSuccess(m == "u" ? "Voucher updated successfully."
            : m == "p" ? "Voucher saved and posted."
            : m == "d" ? "Voucher deleted."
            : "Voucher added successfully.");
    }

    // ---------------------------------------------------------------
    // Data loading
    // ---------------------------------------------------------------

    private void LoadVoucherType()
    {
        var objAccount = new clsAccountMaster1();
        DataSet ds = new DataSet();

        if (!objAccount.LoadVoucherType(ref ds))
        {
            toastrError(objAccount.ErrMessage);
            return;
        }

        if (ds.Tables.Count == 0)
            return;

        // Same job as the VB PopulateComboBox(ds, cbo, "VoucherCode", "VoucherName", "Select Voucher Type").
        // If you already have a PopulateComboBox helper in the C# project, use that instead so the
        // default item's value stays identical to the VB project.
        cboVoucherType.DataSource = ds.Tables[0];
        cboVoucherType.DataValueField = "VoucherCode";
        cboVoucherType.DataTextField = "VoucherName";
        cboVoucherType.DataBind();
        cboVoucherType.Items.Insert(0, new ListItem("Select Voucher Type", ""));
    }

    private string SearchDate(TextBox box, string yearKey)
    {
        if (!string.IsNullOrWhiteSpace(box.Text)) return box.Text.Trim();
        if (txtVoucherNo.Text.Trim().Length > 0 || txtChequeNo.Text.Trim().Length > 0) return "";
        return Convert.ToDateTime(Session[yearKey]).ToString("dd-MM-yyyy");
    }

    private void BindGrid()
    {
        var voucherObj = new clsVoucherEMaster
        {
            CompanyId = CurrentCompanyId,
            CountryId = Session["CountryId"]?.ToString(),
            VoucherId = txtVoucherNo.Text.Trim(),
            ChequeNo = txtChequeNo.Text.Trim(),
            VoucherType = cboVoucherType.SelectedValue,

            // an empty date box means the working fiscal year, except when a voucher or cheque number is searched: then all years
            DateFrom = SearchDate(txtDateFrom, "FYDateFrom"),
            DateTo = SearchDate(txtDateTo, "FYDateTo")
        };

        DataSet ds = new DataSet();

        if (!voucherObj.SearchRecords1(ref ds))
        {
            toastrError(voucherObj.ErrMessage);
            ShowEmptyState();
            return;
        }

        if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            ShowEmptyState();
            return;
        }

        pnlEmpty.Visible = false;
        gvVoucher.Visible = true;
        gvVoucher.DataSource = ds.Tables[0];

        // a search that finds fewer pages than the page we are on: go to the last page
        int lastPage = (ds.Tables[0].Rows.Count - 1) / gvVoucher.PageSize;
        if (gvVoucher.PageIndex > lastPage)
            gvVoucher.PageIndex = lastPage;

        gvVoucher.DataBind();
        SaveState();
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
        gvVoucher.Visible = false;
        gvVoucher.DataSource = null;
        gvVoucher.DataBind();
    }

    // ---------------------------------------------------------------
    // Search
    // ---------------------------------------------------------------

    protected void lnkSearch_Click(object sender, EventArgs e)
    {
        gvVoucher.PageIndex = 0;
        BindGrid();
    }

    // ---------------------------------------------------------------
    // Grid events
    // ---------------------------------------------------------------

    protected void gvVoucher_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        PhoneCards.Row(gvVoucher, e, "Narration");     // on a phone every voucher is a small card

        if (e.Row.RowType != DataControlRowType.DataRow)
            return;

        var drv = (DataRowView)e.Row.DataItem;

        string voucherId = Convert.ToString(drv["VoucherId"]);
        string voucherType = Convert.ToString(drv["VoucherType"]);
        bool isPosted = Convert.ToString(drv["IsPost"]) == "True";


        var btnCopy = (LinkButton)e.Row.FindControl("btnCopy");
        var btnUnpost = (LinkButton)e.Row.FindControl("btnUnpost");
        var btnDelete = (LinkButton)e.Row.FindControl("btnDelete");

        // Posted vouchers: read-only (print / copy / unpost). Unposted: editable (manage / delete).
        btnDelete.Visible = !isPosted;
        btnCopy.Visible = true;

        btnUnpost.Visible = isPosted && Convert.ToString(Session["RoleId"]) == "1";   // only the Admin

        if (YearClosed)
        {
            btnDelete.Visible = false;
            btnCopy.Visible = false;
            btnUnpost.Visible = false;
        }

        // Documents: green when the voucher has attachments, grey otherwise
        // (replaces the pdf.gif / x.gif images from the VB version)

        //bool hasDocs = ToInt(drv["IsDoc"]) > 0;
        //btnDoc.CssClass = "btn " + (hasDocs ? "btn-outline-success" : "btn-outline-secondary");
        //btnDoc.ToolTip = hasDocs ? "Documents attached" : "No documents - click to add";

        // The voucher number is a normal link to the voucher (read-only when posted; Print is on that screen): it opens in a new tab with the right click

        // Highlight the Amount cell for payments on hold
        if (Convert.ToString(drv["HoldPayments"]) == "Marked Hold")
        {
            e.Row.Cells[5].BackColor = Color.Red;
            e.Row.Cells[5].ForeColor = Color.White;
        }
    }

    // The edit (pencil) button: a normal link, so it opens in a new tab with the right click. Only for an unposted voucher of an open year
    // (a plain <a>: the master page hides an asp:HyperLink whose page is not in the user's menu, and VoucherEntry is not a menu page).
    protected string ManageLink(object voucherId, object isPost)
    {
        if (YearClosed || Convert.ToString(isPost) == "True")
            return "";

        return "<a class=\"btn btn-outline-primary\" title=\"Manage\" href=\"VoucherEntry.aspx?id=" + HttpUtility.UrlEncode(Convert.ToString(voucherId)) + "\"><i class=\"fa-solid fa-pen\"></i></a>";
    }

    protected void gvVoucher_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        string arg = Convert.ToString(e.CommandArgument);

        switch (e.CommandName)
        {
            case "DocVoucher":
                Response.Redirect("VoucherDocs.aspx?id=" + arg + "&rtn=1");
                break;

            case "ManageVoucher":
                ManageVoucher(arg);
                break;

            case "CopyVoucher":
                CopyVoucher(arg);
                break;

            case "UnpostVoucher":
                UnpostVoucher(arg);
                break;

            case "DeleteVoucher":
                DeleteVoucher(arg);
                break;
        }
    }

    // ---------------------------------------------------------------
    // Row actions
    // ---------------------------------------------------------------

    // arg = "VoucherId,VoucherType"
    private void ManageVoucher(string arg)
    {
        string[] parts = arg.Split(',');
        Response.Redirect("VoucherEntry.aspx?id=" + HttpUtility.UrlEncode(parts[0]));
    }

    // a copy is a new voucher started from this one: it opens in the entry screen to be checked and saved
    private void CopyVoucher(string voucherId)
    {
        Response.Redirect("VoucherEntry.aspx?id=add&copy=" + HttpUtility.UrlEncode(voucherId));
    }

    private clsVoucherEntry NewService()
    {
        return new clsVoucherEntry { CompanyId = CurrentCompanyId, UserId = Convert.ToString(Session["UserId"]), RoleId = Convert.ToString(Session["RoleId"]) };
    }

    private void DeleteVoucher(string voucherId)
    {
        var svc = NewService();

        if (svc.Delete(voucherId))
        {
            toastrSuccess("Voucher deleted successfully.");
            BindGrid();
        }
        else
        {
            toastrError(svc.ResultMessage);
        }
    }

    private void UnpostVoucher(string voucherId)
    {
        var svc = NewService();

        if (svc.Unpost(voucherId))
        {
            toastrSuccess("Voucher unposted successfully.");
            BindGrid();
        }
        else
        {
            toastrError(svc.ResultMessage);
        }
    }

    // ---------------------------------------------------------------
    // Create Voucher menu
    // ---------------------------------------------------------------

    protected void lnkCreatePV_Click(object sender, EventArgs e)
    {
        Response.Redirect("VoucherEntry.aspx?id=add&ty=PV");
    }

    protected void lnkCreateRV_Click(object sender, EventArgs e)
    {
        Response.Redirect("VoucherEntry.aspx?id=add&ty=RV");
    }

    protected void lnkCreateJV_Click(object sender, EventArgs e)
    {
        Response.Redirect("VoucherEntry.aspx?id=add&ty=JV");
    }

    // ---------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------

    // VB Val() equivalent for the IsDoc column
    private static int ToInt(object value)
    {
        if (value == null || value == DBNull.Value)
            return 0;

        return double.TryParse(Convert.ToString(value), out double d) ? (int)d : 0;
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
