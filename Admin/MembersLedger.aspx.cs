
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class Admin_MembersLedger : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string CurrentMemberId => Session["MemberId"]?.ToString();
    private bool IsMember => !string.IsNullOrEmpty(CurrentMemberId) && CurrentMemberId != "0";

    // grid columns
    private const int ColParticulars = 6;
    private const int ColDebit = 7;
    private const int ColCredit = 8;
    private const int ColBalance = 9;

    // totals filled by LoadReport, used by the footer
    private decimal totalDebit = 0, totalCredit = 0, closing = 0;

    private string infoMember = "", infoPeriod = "";

    private class LedgerRow
    {
        public DateTime Date;
        public long FeeId;
        public string Voucher, Particulars;
        public decimal Debit, Credit;
        public string SupportId, TypeName;   // new
        public bool Locked;                  // the receipt is locked (posted); a draft receipt is not in the accounts yet
    }

    // "Ledger" column: did the row reach the accounts? (only receipts - Credit - are accounting entries; a monthly fee charge is not)
    private static string LedgerStatus(LedgerRow row, Dictionary<string, int[]> vouchers)
    {
        if (row.Credit <= 0)
            return "-";

        string v = (row.Voucher ?? "").Trim();

        if (v == "" || v == "0")
            return row.Locked ? "No voucher" : "Not locked";

        int[] st;
        if (vouchers != null && vouchers.TryGetValue(v, out st))
            return st[1] > 0 ? "Posted to ledger" : "Voucher not posted";

        return "Voucher not found";
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsPostBack)
            return;

        LoadMembers();
        BindNatureDropdown();
        // Opened from a member page (?id=31): pick the member and show the report
        string linkId = (Request.QueryString["id"] ?? "").Trim();

        if (!IsMember && linkId.Length > 0 && ddlMembers.Items.FindByValue(linkId) != null)
        {
            ddlMembers.SelectedValue = linkId;
            LoadReport();
        }
        else if (IsMember)
        {
            LoadReport();
        }
    }

    protected void Page_PreRender(object sender, EventArgs e)
    {
        if (gvLedger.Visible && gvLedger.Rows.Count > 0)
            gvLedger.HeaderRow.TableSection = TableRowSection.TableHeader;
    }


    private void BindNatureDropdown()
    {
        var supportObj = new clsmemberSupportPayments { SupportType = "3", CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (supportObj.SearchSupportPaymentTypes(ref ds))
            modGeneral.PopulateComboBox(ds, ddlNature, "SupportId", "SupportName", "All Natures");
    }

    private void LoadMembers()
    {
        var obj = new clsmembers
        {
            SearchText = "",
            CompanyID = CurrentCompanyId,
            MemberID = IsMember ? CurrentMemberId : "0"
        };

        DataSet ds = new DataSet();
        ddlMembers.Items.Clear();

        if (!IsMember)
            ddlMembers.Items.Add(new ListItem("-- select member --", ""));

        if (!obj.SearchRecordsMemberMst(ref ds) || ds.Tables.Count == 0)
        {
            toastrError(string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to load members." : obj.ErrMessage);
            return;
        }

        foreach (DataRow r in ds.Tables[0].Rows)
        {
            ddlMembers.Items.Add(new ListItem(
                Convert.ToString(r["MemberName"]) + "  |  " +
                Convert.ToString(r["MemberShipNo"]) + "  |  " +
                Convert.ToString(r["CNICNo"]),
                Convert.ToString(r["MemberID"])));
        }

        if (IsMember)
        {
            ddlMembers.SelectedValue = CurrentMemberId;
            ddlMembers.Enabled = false;
        }
    }

    // ------------------------------------------------------------ report

    private static bool MatchesNature(LedgerRow row, string natureId, string natureText)
    {
        // prefer the id when the data has it, otherwise compare the nature name
        if (!string.IsNullOrEmpty(row.SupportId))
            return row.SupportId == natureId;

        return string.Equals((row.TypeName ?? "").Trim(), (natureText ?? "").Trim(),
            StringComparison.OrdinalIgnoreCase);
    }

    private bool LoadReport()
    {
        string memberId = IsMember ? CurrentMemberId : ddlMembers.SelectedValue;

        if (string.IsNullOrEmpty(memberId))
        {
            toastrWarning("Please select a member.");
            ShowEmptyState();
            return false;
        }

        DateTime? from = null, to = null;
        DateTime d;

        if (!string.IsNullOrWhiteSpace(txtFrom.Text))
        {
            if (!DateTime.TryParseExact(txtFrom.Text, modGeneral.SHORTDATEFORMATDISPLAY, CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
            {
                toastrWarning("Invalid From date.");
                ShowEmptyState();
                return false;
            }
            from = d;
        }

        if (!string.IsNullOrWhiteSpace(txtTo.Text))
        {
            if (!DateTime.TryParseExact(txtTo.Text, modGeneral.SHORTDATEFORMATDISPLAY, CultureInfo.InvariantCulture, DateTimeStyles.None, out d))
            {
                toastrWarning("Invalid To date.");
                ShowEmptyState();
                return false;
            }
            to = d;
        }

        // member header
        var memberObj = new clsmembers { MemberID = memberId, CompanyID = CurrentCompanyId };

        if (!memberObj.LoadMemberMst())
        {
            toastrError(string.IsNullOrEmpty(memberObj.ErrMessage) ? "Member record not found." : memberObj.ErrMessage);
            ShowEmptyState();
            return false;
        }

        // the confirm popup of "Email to member" names the address the ledger will go to; the email goes to the member whose ledger is shown
        lnkEmail.OnClientClick = clsMemberLedgerReport.EmailConfirmScript(memberObj.EmailID);
        ViewState["LedgerMemberId"] = memberId;

        // fee data: Table 0 = monthly fees, Table 1 = other contributions
        var feeObj = new clsmemberContribution { MemberID = memberId, CompanyID = CurrentCompanyId };
        var ds = new DataSet();

        if (!feeObj.LoadMemberFeeDataSet(ref ds))
        {
            toastrError(string.IsNullOrEmpty(feeObj.ErrMessage) ? "Unable to load ledger." : feeObj.ErrMessage);
            ShowEmptyState();
            return false;
        }

        var all = new List<LedgerRow>();

        for (int t = 0; t < 2 && t < ds.Tables.Count; t++)
            foreach (DataRow r in ds.Tables[t].Rows)
                all.Add(ToLedgerRow(r));

        // vouchers of the member's receipts: IsPost and the number of ledger lines (for the "Ledger" column)
        var vouchers = new Dictionary<string, int[]>();
        var dv = new DataSet();

        if (feeObj.LoadVoucherStatus(ref dv) && dv.Tables.Count > 0)
            foreach (DataRow r in dv.Tables[0].Rows)
                vouchers[Convert.ToString(r["VoucherID"]).Trim()] = new[] { Convert.ToInt32(r["IsPost"]), Convert.ToInt32(r["LedgerLines"]) };

        all.Sort((a, b) =>
        {
            int c = a.Date.CompareTo(b.Date);
            return c != 0 ? c : a.FeeId.CompareTo(b.FeeId);
        });

        string natureId = ddlNature.SelectedValue;
        string natureText = ddlNature.SelectedItem != null ? ddlNature.SelectedItem.Text : "";
        bool filterNature = !string.IsNullOrEmpty(natureId) && natureId != "0";

        if (filterNature)
            all.RemoveAll(r => !MatchesNature(r, natureId, natureText));

        // grid source
        var dt = new DataTable();
        dt.Columns.Add("RowType", typeof(string));   // "open" or "row"
        dt.Columns.Add("Date", typeof(string));
        dt.Columns.Add("Voucher", typeof(string));
        dt.Columns.Add("LedgerStatus", typeof(string));
        dt.Columns.Add("MemberNo", typeof(string));
        dt.Columns.Add("MemberId", typeof(string));
        dt.Columns.Add("Nature", typeof(string));
        dt.Columns.Add("Particulars", typeof(string));
        dt.Columns.Add("Debit", typeof(decimal));
        dt.Columns.Add("Credit", typeof(decimal));
        dt.Columns.Add("Balance", typeof(string));

        // everything before From rolls into the opening balance
        decimal running = 0;
        var inRange = new List<LedgerRow>();

        foreach (var row in all)
        {
            if (from.HasValue && row.Date < from.Value.Date)
            {
                running += row.Debit - row.Credit;
                continue;
            }
            if (to.HasValue && row.Date > to.Value.Date)
                continue;

            inRange.Add(row);
        }

        decimal opening = running;

        dt.Rows.Add("open", "", "", "", "", "", "", "Opening Balance", DBNull.Value, DBNull.Value, FormatBalance(opening));

        totalDebit = 0;
        totalCredit = 0;

        foreach (var row in inRange)
        {
            running += row.Debit - row.Credit;
            totalDebit += row.Debit;
            totalCredit += row.Credit;

            dt.Rows.Add("row",
                row.Date == DateTime.MinValue ? "" : row.Date.ToString("dd-MMM-yy"),
                (row.Voucher ?? "").Trim() == "0" ? "" : row.Voucher,
                LedgerStatus(row, vouchers),
                memberObj.MemberShipNo,
                memberId,
                row.TypeName,
                row.Particulars,
                row.Debit != 0 ? (object)row.Debit : DBNull.Value,
                row.Credit != 0 ? (object)row.Credit : DBNull.Value,
                FormatBalance(running));
        }

        closing = running;

        // info line above the grid (also used as the Excel titles)
        string memberName = ((memberObj.Title ?? "") + " " + (memberObj.MemberName ?? "")).Trim();
        infoMember = memberName + "  |  Membership # " + memberObj.MemberShipNo
                   + "  |  Father: " + memberObj.MemberFatherName
                   + "  |  Family: " + ResolveFamilyName(memberObj.FamilyID);
        infoPeriod = "Period: " + (from.HasValue ? from.Value.ToString("dd-MMM-yyyy") : "Beginning")
                 + " to " + (to.HasValue ? to.Value.ToString("dd-MMM-yyyy") : "Date")
                 + (filterNature ? "  |  Nature: " + natureText : "");

        litInfo.Text =
     "<div class='ledger-head'>" +
         "<div class='ledger-title'>Member Ledger</div>" +
         "<div class='ledger-org'>Kathiawar Sunni Vohra Jamat</div>" +
         "<div class='ledger-meta'><strong>" + Server.HtmlEncode(infoMember) + "</strong></div>" +
         "<div class='ledger-meta'>" + Server.HtmlEncode(infoPeriod) + "</div>" +
     "</div>";

        pnlEmpty.Visible = false;
        gvLedger.Visible = true;
        gvLedger.DataSource = dt;
        gvLedger.DataBind();

        lnkExcel.Visible = true;
        lnkEmail.Visible = true;
        btnPrint.Visible = true;
        return true;
    }

    private void ShowEmptyState()
    {
        litInfo.Text = "";
        pnlEmpty.Visible = true;
        gvLedger.Visible = false;
        gvLedger.DataSource = null;
        gvLedger.DataBind();
        lnkExcel.Visible = false;
        lnkEmail.Visible = false;
        btnPrint.Visible = false;
    }

    protected void gvLedger_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        if (e.Row.RowType == DataControlRowType.DataRow)
        {
            var drv = (DataRowView)e.Row.DataItem;

            if (Convert.ToString(drv["RowType"]) == "open")
            {
                e.Row.BackColor = ColorTranslator.FromHtml("#EEF0F4");
                e.Row.Font.Bold = true;
            }
        }
        else if (e.Row.RowType == DataControlRowType.Footer)
        {
            e.Row.BackColor = ColorTranslator.FromHtml("#EEF0F4");
            e.Row.Font.Bold = true;

            e.Row.Cells[ColParticulars].Text = "Total / Closing Balance";
            e.Row.Cells[ColParticulars].HorizontalAlign = HorizontalAlign.Right;

            e.Row.Cells[ColDebit].Text = totalDebit.ToString("n2");
            e.Row.Cells[ColDebit].HorizontalAlign = HorizontalAlign.Right;

            e.Row.Cells[ColCredit].Text = totalCredit.ToString("n2");
            e.Row.Cells[ColCredit].HorizontalAlign = HorizontalAlign.Right;

            e.Row.Cells[ColBalance].Text = FormatBalance(closing);
            e.Row.Cells[ColBalance].HorizontalAlign = HorizontalAlign.Right;
        }

        PhoneCards.Row(gvLedger, e, "Particulars", "Nature of Payment");     // on a phone every line is a small card
    }

    // ------------------------------------------------------------ events

    protected void btnShow_Click(object sender, EventArgs e)
    {
        LoadReport();
    }

    protected void lnkExcel_Click(object sender, EventArgs e)
    {
        if (!LoadReport())
            return;

        var titles = new List<string>
        {
            "Member Ledger",
            infoMember,
            infoPeriod
        };

        string id = IsMember ? CurrentMemberId : ddlMembers.SelectedValue;

        clsExcelExport.StreamGridView(Context, gvLedger,
            "MemberLedger-" + id + "-" + DateTime.Today.ToString("yyyyMMdd"), titles, true);
    }

    // sends the ledger of the chosen member and period to the member (PDF attached); recorded in Email History
    protected void lnkEmail_Click(object sender, EventArgs e)
    {
        // the member of the ledger on the screen (the drop-down may have been changed after Proceed)
        string shown = Convert.ToString(ViewState["LedgerMemberId"]);
        string memberId = IsMember ? CurrentMemberId : (!string.IsNullOrEmpty(shown) ? shown : ddlMembers.SelectedValue);
        if (string.IsNullOrEmpty(memberId))
        {
            toastrWarning("Please select a member.");
            return;
        }

        DateTime? from = null, to = null;
        DateTime d;
        if (!string.IsNullOrWhiteSpace(txtFrom.Text) && DateTime.TryParseExact(txtFrom.Text, modGeneral.SHORTDATEFORMATDISPLAY, CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) from = d;
        if (!string.IsNullOrWhiteSpace(txtTo.Text) && DateTime.TryParseExact(txtTo.Text, modGeneral.SHORTDATEFORMATDISPLAY, CultureInfo.InvariantCulture, DateTimeStyles.None, out d)) to = d;

        string natureText = ddlNature.SelectedValue == "0" || string.IsNullOrEmpty(ddlNature.SelectedValue) ? "" : ddlNature.SelectedItem.Text;

        MemberLedgerData data;
        string error;

        if (!clsMemberLedgerReport.Build(memberId, CurrentCompanyId, from, to, natureText, out data, out error))
        {
            toastrError(error);
            return;
        }

        // show the ledger again (the postback clears the grid) and keep the result visible on the page
        LoadReport();

        if (clsMemberLedgerReport.Email(data, out error))
        {
            if (clsMemberLedgerReport.LastWasTestMode)
            {
                litEmailMsg.Text = "<div class='alert alert-warning py-2'><b>Test mode: the email was NOT sent.</b> The mail for " + Server.HtmlEncode(data.Email) +
                                   " (with the ledger PDF) was saved in <code>App_Data\\email_test</code>. Set <code>SMTP_TestMode</code> to false to send for real.</div>";
                toastrSuccess("Test mode: the email was saved in App_Data\\email_test, not sent.");
            }
            else
            {
                litEmailMsg.Text = "<div class='alert alert-success py-2'><b>Email sent</b> to " + Server.HtmlEncode(data.Email) + " at " +
                                   DateTime.Now.ToString("hh:mm tt", CultureInfo.InvariantCulture) + " (ledger attached as PDF). It is recorded in Email History.</div>";
                toastrSuccess("The ledger was sent to " + data.Email + ".");
            }
        }
        else
        {
            litEmailMsg.Text = "<div class='alert alert-danger py-2'><b>Email NOT sent.</b> " + Server.HtmlEncode(error) + "</div>";
            toastrError(error);
        }
    }

    // ------------------------------------------------------------ helpers

    private static string FormatBalance(decimal v)
    {
        return Math.Abs(v).ToString("n2") + (v > 0 ? " Dr" : v < 0 ? " Cr" : "");
    }

    private static LedgerRow ToLedgerRow(DataRow r)
    {
        Func<string, string> str = col =>
            r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? r[col].ToString() : "";

        Func<string, decimal> dec = col =>
        {
            decimal v;
            return decimal.TryParse(str(col), out v) ? v : 0m;
        };

        string month = str("MonthName");
        string type = str("TransTypeName");

        string particulars = !string.IsNullOrWhiteSpace(month)
            ? (string.IsNullOrWhiteSpace(type) ? "Monthly Fee" : type) + " - " + month
            : type;

        string narration = str("Narration").Trim();
        if (narration.Length > 0)
            particulars += (particulars.Length > 0 ? " (" : "(") + narration + ")";

        DateTime date;
        long feeId;
        long.TryParse(str("MemberFeeID"), out feeId);

        return new LedgerRow
        {
            Date = DateTime.TryParse(str("TransDate"), out date) ? date.Date : DateTime.MinValue,
            FeeId = feeId,
            Voucher = str("VoucherID"),
            Particulars = particulars,
            Debit = dec("Debit"),
            Credit = dec("Credit"),
            SupportId = str("SupportId"),
            TypeName = type,
            Locked = str("Locked") == "1" || string.Equals(str("Locked"), "True", StringComparison.OrdinalIgnoreCase)
        };
    }

    private string ResolveFamilyName(string familyId)
    {
        var memberObj = new clsmembers { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (memberObj.SearchFamilyName(ref ds) && ds.Tables.Count > 0)
            foreach (DataRow row in ds.Tables[0].Rows)
                if (row["FamilyID"].ToString() == familyId)
                    return row["FamilyName"].ToString();

        return "";
    }

    private void toastrError(string message)
    {
        string script = $"toastr.error('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        ScriptManager.RegisterStartupScript(this, GetType(), "toastrError_" + Guid.NewGuid(), script, true);
    }

    private void toastrSuccess(string message)
    {
        string script = $"toastr.success('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        ScriptManager.RegisterStartupScript(this, GetType(), "toastrSuccess_" + Guid.NewGuid(), script, true);
    }

    private void toastrWarning(string message)
    {
        string script = $"toastr.warning('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        ScriptManager.RegisterStartupScript(this, GetType(), "toastrWarning_" + Guid.NewGuid(), script, true);
    }
}