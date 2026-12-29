using SelectPdf;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web.Script.Serialization;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class MemberFeeReceipt : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string MemberId => Request.QueryString["id"];

    protected void Page_PreRender(object sender, EventArgs e)
    {
        bool showForm = pnlReceiptForm.Visible;
        pnlMemberCol.CssClass = showForm ? "col-12 col-xl-3 member-compact" : "col-12";
        pnlFormCol.CssClass = showForm ? "col-12 col-xl-9" : "d-none";

        if (gvPaymentHistory.Visible && gvPaymentHistory.Rows.Count > 0)
        {
            gvPaymentHistory.HeaderRow.TableSection = TableRowSection.TableHeader;
        }

        if (gvDonation.Visible && gvDonation.Rows.Count > 0)
        {
            gvDonation.HeaderRow.TableSection = TableRowSection.TableHeader;
        }

        // Re-register PDF buttons on EVERY request (postbacks rebuild the grid
        // from ViewState, so RowDataBound doesn't fire and registration is lost)
        RegisterPdfButtons(gvPaymentHistory, "btnDownloadPaymentPdf");
        RegisterPdfButtons(gvDonation, "btnDownloadDonationPdf");
    }

    private void RegisterPdfButtons(GridView grid, string buttonId)
    {
        var sm = ScriptManager.GetCurrent(Page);
        if (sm == null) return;

        foreach (GridViewRow row in grid.Rows)
        {
            if (row.RowType != DataControlRowType.DataRow) continue;

            var btn = row.FindControl(buttonId) as LinkButton;
            if (btn != null)
                sm.RegisterPostBackControl(btn);
        }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(MemberId))
        {
            Response.Redirect("~/Admin/MemberList.aspx");
            return;
        }

        // the monthly pivot of this member's donations (nature of payment x month)
        hlPivot.NavigateUrl = "~/Admin/DonationPivot.aspx?mid=" + Server.UrlEncode(MemberId);

        if (!IsPostBack)
        {
            LoadMemberContext();
            BindOpenMemberDropdown();
            BindPaymentForDropdown();
            BindDebitAccountDropdown();
            BindGrids();
        }
    }

    private void LoadMemberContext()
    {
        var memberObj = new clsmembers { MemberID = MemberId, CompanyID = CurrentCompanyId };

        if (!memberObj.LoadMemberMst())
        {
            toastrError(memberObj.ErrMessage);
            return;
        }

        // the monthly fee is charged only to active Member-type members; Generate Fee is offered for them, the others get a note
        bool feeMember = memberObj.DughterOfJamat == "0" && memberObj.Status == "0";
        string sessionMember = Convert.ToString(Session["MemberId"]);
        bool isStaff = string.IsNullOrEmpty(sessionMember) || sessionMember == "0";
        btnGenFee.Visible = feeMember && isStaff;
        if (!feeMember)
            litTypeNote.Text = "<div class=\"alert alert-secondary py-2 small\">This member is " +
                (memberObj.DughterOfJamat == "2" ? "<b>Overseas</b>" : memberObj.DughterOfJamat == "1" ? "<b>DOJ</b>" : "<b>inactive</b>") +
                ": the monthly fee is not generated. Earlier donation history, if any, is shown below. When the member is changed to an active <b>Member</b>, " +
                "use <b>Generate Fee</b> to create the fee from the date he became a normal member.</div>";

        // the confirm popup of "Email to member" names the address the ledger will go to
        btnLedgerEmail.OnClientClick = clsMemberLedgerReport.EmailConfirmScript(memberObj.EmailID);

        litMembershipNo.Text = memberObj.MemberShipNo;
        litMemberName.Text = memberObj.MemberName;
        litFatherName.Text = memberObj.MemberFatherName;
        litFamilyName.Text = ResolveFamilyName(memberObj.FamilyID);
        imgMember.ImageUrl = string.IsNullOrEmpty(memberObj.PicPath)
    ? "~/Images/avatar.png"
    : memberObj.PicPath;
    }

    private string ResolveFamilyName(string familyId)
    {
        var memberObj = new clsmembers { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (memberObj.SearchFamilyName(ref ds) && ds.Tables.Count > 0)
        {
            foreach (DataRow row in ds.Tables[0].Rows)
            {
                if (row["FamilyID"].ToString() == familyId)
                    return row["FamilyName"].ToString();
            }
        }
        return "";
    }

    private void BindPaymentForDropdown()
    {
        var supportObj = new clsmemberSupportPayments { SupportType = "3", CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (supportObj.SearchSupportPaymentTypes(ref ds))
            modGeneral.PopulateComboBox(ds, ddlPaymentFor, "SupportId", "SupportName", "Select Payment For");
    }

    private void BindDebitAccountDropdown()
    {
        var accountObj = new clsAccountMaster { IsHeadAccount = "N", CompanyId = CurrentCompanyId };

        // Matches the original: a different account-tree scope for company "10"
        // versus everyone else.
        if (CurrentCompanyId != "10")
        {
            accountObj.IsChildOF = "1306";
            accountObj.IsChildOF1 = "1307";
        }
        else
        {
            accountObj.IsChildOF1 = "13";
        }

        DataSet ds = new DataSet();
        if (accountObj.LoadType(ref ds))
            modGeneral.PopulateComboBox(ds, ddlDebitAccount, "AccountId", "AccountTitle", "Select Debit Account");
    }

    private void BindGrids()
    {
        var feeObj = new clsmemberContribution { MemberID = MemberId, CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (!feeObj.LoadMemberFeeDataSet(ref ds))
        {
            toastrError(feeObj.ErrMessage);
            return;
        }

        if (ds.Tables.Count > 0)
        {
            DataTable dtPayment = ds.Tables[0];

            DataView dvPayment = dtPayment.DefaultView;

            dvPayment.Sort = "TransDate DESC";


            gvPaymentHistory.DataSource = dvPayment;
            gvPaymentHistory.DataBind();


            if (gvPaymentHistory.HeaderRow != null)
            {
                gvPaymentHistory.HeaderRow.TableSection =
                    TableRowSection.TableHeader;
            }
        }
        else
        {
            gvPaymentHistory.DataSource = null;
            gvPaymentHistory.DataBind();
        }

        if (ds.Tables.Count > 1)
        {
            DataTable dtDonation = ds.Tables[1];

            // Display other contributions New -> Old as well
            DataView dvDonation = dtDonation.DefaultView;

            dvDonation.Sort = "TransDate DESC";


            gvDonation.DataSource = dvDonation;
            gvDonation.DataBind();


            if (gvDonation.HeaderRow != null)
            {
                gvDonation.HeaderRow.TableSection =
                    TableRowSection.TableHeader;
            }
        }
        else
        {
            gvDonation.DataSource = null;
            gvDonation.DataBind();
        }

        BindSummary(ds);
    }

    // ------------------------------------------------------------ donation summary (KPIs + charts)

    private class Rec
    {
        public DateTime Date;
        public decimal Amount;
        public string Nature;
        public bool Fee;        // monthly fee contribution (table 0) or other donation (table 1)
        public bool Locked;
    }

    private static string ColStr(DataRow r, string col)
    {
        return r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToString(r[col]) : "";
    }

    private static decimal ColDec(DataRow r, string col)
    {
        decimal v;
        return decimal.TryParse(ColStr(r, col), NumberStyles.Any, CultureInfo.InvariantCulture, out v) ? v : 0m;
    }

    private static bool IsLocked(DataRow r)
    {
        string s = ColStr(r, "Locked");
        return s == "1" || s.Equals("True", StringComparison.OrdinalIgnoreCase);
    }

    private static string Rs(decimal v)
    {
        return "Rs. " + v.ToString("N0", CultureInfo.InvariantCulture);
    }

    // fiscal year Jul-Jun: the year in which the fiscal year starts
    private static int FyStart(DateTime d)
    {
        return d.Month >= 7 ? d.Year : d.Year - 1;
    }

    private static string Kpi(string label, string value, string sub, string css = "")
    {
        return "<div class=\"dh-kpi " + css + "\"><div class=\"l\">" + HttpUtility.HtmlEncode(label) + "</div><div class=\"v\">" +
               HttpUtility.HtmlEncode(value) + "</div><div class=\"s\">" + HttpUtility.HtmlEncode(sub) + "</div></div>";
    }

    private void BindSummary(DataSet ds)
    {
        var all = new List<Rec>();
        decimal feeCharged = 0, feePaid = 0;

        if (ds != null && ds.Tables.Count > 0)
            foreach (DataRow r in ds.Tables[0].Rows)
            {
                feeCharged += ColDec(r, "Debit");
                feePaid += ColDec(r, "Credit");

                if (ColDec(r, "Credit") > 0)
                    all.Add(new Rec { Date = Convert.ToDateTime(r["TransDate"]), Amount = ColDec(r, "Credit"), Nature = ColStr(r, "TransTypeName") == "" ? "Monthly fee" : ColStr(r, "TransTypeName"), Fee = true, Locked = IsLocked(r) });
            }

        if (ds != null && ds.Tables.Count > 1)
            foreach (DataRow r in ds.Tables[1].Rows)
                if (ColDec(r, "Credit") > 0)
                    all.Add(new Rec { Date = Convert.ToDateTime(r["TransDate"]), Amount = ColDec(r, "Credit"), Nature = ColStr(r, "TransTypeName") == "" ? "Other donation" : ColStr(r, "TransTypeName"), Fee = false, Locked = IsLocked(r) });

        // period
        DateTime today = DateTime.Today, from = DateTime.MinValue, to = DateTime.MaxValue;
        string range = ddlRange.SelectedValue;

        if (range == "12m") { from = new DateTime(today.Year, today.Month, 1).AddMonths(-11); to = today; }
        else if (range == "fy") { from = new DateTime(FyStart(today), 7, 1); to = from.AddYears(1).AddDays(-1); }
        else if (range == "pfy") { from = new DateTime(FyStart(today) - 1, 7, 1); to = from.AddYears(1).AddDays(-1); }

        var inRange = all.Where(x => x.Locked && x.Date.Date >= from && x.Date.Date <= to).ToList();
        var draft = all.Where(x => !x.Locked).ToList();

        decimal total = inRange.Sum(x => x.Amount);
        decimal paidFee = inRange.Where(x => x.Fee).Sum(x => x.Amount);
        decimal paidOther = total - paidFee;
        var lastRec = all.Where(x => x.Locked).OrderByDescending(x => x.Date).FirstOrDefault();
        decimal balance = feePaid - feeCharged;       // monthly fee account: paid minus charged (same sign as the member list: credit = paid ahead)

        var k = new System.Text.StringBuilder("<div class=\"dh-kpis\">");
        k.Append(Kpi("Total donated", Rs(total), inRange.Count + " receipt(s)", "good"));
        k.Append(Kpi("Monthly fee paid", Rs(paidFee), inRange.Count(x => x.Fee) + " receipt(s)"));
        k.Append(Kpi("Other donations", Rs(paidOther), inRange.Count(x => !x.Fee) + " receipt(s)"));
        k.Append(Kpi("Average receipt", inRange.Count == 0 ? "-" : Rs(Math.Round(total / inRange.Count)), "in this period"));
        k.Append(Kpi("Last donation", lastRec == null ? "-" : lastRec.Date.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture),
                     lastRec == null ? "" : Rs(lastRec.Amount) + " - " + lastRec.Nature));
        k.Append(Kpi(balance >= 0 ? "Fee balance (credit)" : "Fee dues (to pay)", Rs(Math.Abs(balance)),
                     balance >= 0 ? "paid in advance" : "charged and not yet paid", balance >= 0 ? "good" : "bad"));
        if (draft.Count > 0)
            k.Append(Kpi("Draft receipts", draft.Count.ToString(CultureInfo.InvariantCulture), Rs(draft.Sum(x => x.Amount)) + " not locked yet", "warn"));
        k.Append("</div>");
        litKpis.Text = k.ToString();

        if (inRange.Count == 0)
        {
            pnlCharts.Visible = false;
            litNoData.Text = "<div class=\"dh-empty\"><i class=\"fa-regular fa-face-meh d-block mb-1\" style=\"font-size:28px;opacity:.5\"></i>No locked donation in this period.</div>";
            return;
        }

        pnlCharts.Visible = true;
        litNoData.Text = "";

        // by nature of payment
        var byNature = inRange.GroupBy(x => x.Nature).Select(g => new { Name = g.Key, Sum = g.Sum(x => x.Amount) }).OrderByDescending(x => x.Sum).ToList();

        // over time: per fiscal year for "All time", per month otherwise
        var labels = new List<string>(); var fee = new List<decimal>(); var other = new List<decimal>();

        if (range == "all")
        {
            int y0 = FyStart(inRange.Min(x => x.Date)), y1 = FyStart(inRange.Max(x => x.Date));
            for (int y = y0; y <= y1; y++)
            {
                var part = inRange.Where(x => FyStart(x.Date) == y).ToList();
                labels.Add("FY " + y + "-" + ((y + 1) % 100).ToString("00"));
                fee.Add(part.Where(x => x.Fee).Sum(x => x.Amount));
                other.Add(part.Where(x => !x.Fee).Sum(x => x.Amount));
            }
            litTimeTitle.Text = "<div class=\"dh-chart-title\">Donated per fiscal year (Jul-Jun)</div>";
        }
        else
        {
            DateTime m0 = new DateTime(from.Year, from.Month, 1), m1 = range == "12m" ? new DateTime(today.Year, today.Month, 1) : new DateTime(to.Year, to.Month, 1);
            for (DateTime m = m0; m <= m1; m = m.AddMonths(1))
            {
                var part = inRange.Where(x => x.Date.Year == m.Year && x.Date.Month == m.Month).ToList();
                labels.Add(m.ToString("MMM-yy", CultureInfo.InvariantCulture));
                fee.Add(part.Where(x => x.Fee).Sum(x => x.Amount));
                other.Add(part.Where(x => !x.Fee).Sum(x => x.Amount));
            }
            litTimeTitle.Text = "<div class=\"dh-chart-title\">Donated per month</div>";
        }

        // monthly fee charged (Debit) vs paid (Credit) per fiscal year, whole history
        var cpYears = new SortedDictionary<int, decimal[]>();
        if (ds != null && ds.Tables.Count > 0)
            foreach (DataRow r in ds.Tables[0].Rows)
            {
                if (r["TransDate"] == DBNull.Value) continue;
                int fy = FyStart(Convert.ToDateTime(r["TransDate"]));
                if (!cpYears.ContainsKey(fy)) cpYears[fy] = new decimal[2];
                cpYears[fy][0] += ColDec(r, "Debit");
                cpYears[fy][1] += ColDec(r, "Credit");
            }

        var data = new Dictionary<string, object>
        {
            { "nature", new Dictionary<string, object> { { "labels", byNature.Select(x => x.Name).ToList() }, { "values", byNature.Select(x => x.Sum).ToList() } } },
            { "time", new Dictionary<string, object> { { "labels", labels }, { "fee", fee }, { "other", other } } },
            { "cp", new Dictionary<string, object> {
                { "labels", cpYears.Keys.Select(y => "FY " + y + "-" + ((y + 1) % 100).ToString("00")).ToList() },
                { "charged", cpYears.Values.Select(v => v[0]).ToList() },
                { "paid", cpYears.Values.Select(v => v[1]).ToList() } } }
        };

        string json = new JavaScriptSerializer().Serialize(data).Replace("</", "<\\/");
        ScriptManager.RegisterStartupScript(this, GetType(), "khDrawNow", "khDraw(" + json + ");", true);
    }

    protected void ddlRange_SelectedIndexChanged(object sender, EventArgs e)
    {
        BindGrids();
    }

    // ------------------------------------------------------------ member ledger (show / print / email)

    private static DateTime? LedgerDate(string s)
    {
        DateTime d;
        return DateTime.TryParseExact((s ?? "").Trim(), "dd-MM-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) ? d : (DateTime?)null;
    }

    private bool BuildLedger(out MemberLedgerData data)
    {
        data = null;

        if (!string.IsNullOrWhiteSpace(txtLedgerFrom.Text) && LedgerDate(txtLedgerFrom.Text) == null ||
            !string.IsNullOrWhiteSpace(txtLedgerTo.Text) && LedgerDate(txtLedgerTo.Text) == null)
        {
            toastrError("Enter the dates as dd-MM-yyyy.");
            return false;
        }

        string error;
        if (!clsMemberLedgerReport.Build(MemberId, CurrentCompanyId, LedgerDate(txtLedgerFrom.Text), LedgerDate(txtLedgerTo.Text), "", out data, out error))
        {
            toastrError(error);
            return false;
        }
        return true;
    }

    protected void btnLedger_Click(object sender, EventArgs e)
    {
        litLedgerMsg.Text = "";
        pnlLedger.Visible = !pnlLedger.Visible;

        if (pnlLedger.Visible)
        {
            MemberLedgerData data;
            if (BuildLedger(out data))
                litLedger.Text = clsMemberLedgerReport.ToHtml(data);
        }
    }

    protected void btnLedgerShow_Click(object sender, EventArgs e)
    {
        litLedgerMsg.Text = "";
        pnlLedger.Visible = true;
        MemberLedgerData data;
        if (BuildLedger(out data))
            litLedger.Text = clsMemberLedgerReport.ToHtml(data);
    }

    protected void btnLedgerEmail_Click(object sender, EventArgs e)
    {
        pnlLedger.Visible = true;
        MemberLedgerData data;
        if (!BuildLedger(out data))
            return;

        litLedger.Text = clsMemberLedgerReport.ToHtml(data);

        // the result stays on the page (a toast alone disappears after a few seconds) and is also in Email History
        string error;
        if (clsMemberLedgerReport.Email(data, out error))
        {
            if (clsMemberLedgerReport.LastWasTestMode)
            {
                litLedgerMsg.Text = "<div class=\"alert alert-warning py-2 mb-2\"><i class=\"fa-solid fa-flask me-1\"></i> <b>Test mode: the email was NOT sent.</b> The mail for " +
                                    HttpUtility.HtmlEncode(data.Email) + " (with the ledger PDF) was saved in <code>App_Data\\email_test</code>. Set <code>SMTP_TestMode</code> to false to send for real.</div>";
                toastrSuccess("Test mode: the email was saved in App_Data\\email_test, not sent.");
            }
            else
            {
                litLedgerMsg.Text = "<div class=\"alert alert-success py-2 mb-2\"><i class=\"fa-solid fa-circle-check me-1\"></i> <b>Email sent</b> to " +
                                    HttpUtility.HtmlEncode(data.Email) + " at " + DateTime.Now.ToString("hh:mm tt", CultureInfo.InvariantCulture) + " (ledger attached as PDF). It is recorded in Email History.</div>";
                toastrSuccess("The ledger was sent to " + data.Email + ".");
            }
        }
        else
        {
            litLedgerMsg.Text = "<div class=\"alert alert-danger py-2 mb-2\"><i class=\"fa-solid fa-triangle-exclamation me-1\"></i> <b>Email NOT sent.</b> " +
                                HttpUtility.HtmlEncode(error) + "</div>";
            toastrError(error);
        }
    }

    /// <summary>
    /// Simplified from the original's overlapping Locked/Debit/RoleIDCompanyWise
    /// conditions (which partially contradicted each other and relied on a
    /// session permission flag I can't verify the meaning of here): locked
    /// records can only be unposted; unlocked records can be edited or deleted.
    /// </summary>
    private void ApplyRowVisibility(GridViewRow row, object dataItem)
    {
        // FIX: "Locked" is a SQL bit column - DataBinder.Eval(...).ToString()
        // on a bit value returns "True"/"False", not "1"/"0", so comparing
        // against "1" alone always failed. Checking both representations.
        string locked = DataBinder.Eval(dataItem, "Locked")?.ToString();
        bool isLocked = locked == "1" || string.Equals(locked, "True", StringComparison.OrdinalIgnoreCase);

        var btnEdit = row.FindControl("btnEdit") as LinkButton;
        var btnDelete = row.FindControl("btnDelete") as LinkButton;
        var btnUnPost = row.FindControl("btnUnPost") as LinkButton;

        if (btnEdit != null) btnEdit.Visible = !isLocked;
        if (btnDelete != null) btnDelete.Visible = !isLocked;
        if (btnUnPost != null) btnUnPost.Visible = isLocked;
    }

    protected void gvPaymentHistory_RowDataBound(
  object sender,
  GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow)
            return;

        if (e.Row.RowType == DataControlRowType.DataRow)
            ApplyRowVisibility(e.Row, e.Row.DataItem);

        e.Row.Cells[3].CssClass = "donation-amount";
        e.Row.Cells[2].CssClass = "received-amount";

        LinkButton btnPdf =
            e.Row.FindControl("btnDownloadPaymentPdf") as LinkButton;

        if (btnPdf == null)
            return;

        string voucherId =
            DataBinder.Eval(e.Row.DataItem, "VoucherID")?.ToString();

        btnPdf.Visible =
            !string.IsNullOrWhiteSpace(voucherId);

        var btnPrev = e.Row.FindControl("btnPreviewPayment") as LinkButton;
        if (btnPrev != null) btnPrev.Visible = btnPdf.Visible;

        ScriptManager.GetCurrent(Page)
            .RegisterPostBackControl(btnPdf);
    }

    protected void gvDonation_RowDataBound(
        object sender,
        GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow)
            return;

        if (e.Row.RowType == DataControlRowType.DataRow)
            ApplyRowVisibility(e.Row, e.Row.DataItem);

        e.Row.Cells[2].CssClass = "received-amount";

        LinkButton btnPdf =
            e.Row.FindControl("btnDownloadDonationPdf") as LinkButton;

        if (btnPdf == null)
            return;

        string voucherId =
            DataBinder.Eval(e.Row.DataItem, "VoucherID")?.ToString();

        btnPdf.Visible =
            !string.IsNullOrWhiteSpace(voucherId);

        var btnPrev = e.Row.FindControl("btnPreviewDonation") as LinkButton;
        if (btnPrev != null) btnPrev.Visible = btnPdf.Visible;

        // PDF must be a normal postback, not UpdatePanel AJAX
        ScriptManager.GetCurrent(Page)
            .RegisterPostBackControl(btnPdf);
    }

    protected void gvPaymentHistory_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        HandleFeeCommand(e.CommandName, e.CommandArgument.ToString());
    }

    protected void gvDonation_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        HandleFeeCommand(e.CommandName, e.CommandArgument.ToString());
    }

    private void HandleFeeCommand(string commandName, string feeId)
    {
        switch (commandName)
        {
            case "EditFee":
                LoadFeeForEdit(feeId);
                break;

            case "DeleteFee":
                DeleteFee(feeId);
                break;

            case "UnPostFee":
                UnPostFee(feeId);
                break;

            case "PreviewPayment":
                ShowPreview(feeId, 0);
                break;

            case "PreviewDonation":
                ShowPreview(feeId, 1);
                break;
        }
    }

    private void ShowPreview(string memberFeeId, int tableIndex)
    {
        try
        {
            DataSet ds = new DataSet();
            var feeObj = new clsmemberContribution { MemberID = MemberId, CompanyID = CurrentCompanyId };

            if (!feeObj.LoadMemberFeeDataSet(ref ds))
            {
                toastrError(string.IsNullOrEmpty(feeObj.ErrMessage) ? "Unable to load record." : feeObj.ErrMessage);
                return;
            }

            if (ds.Tables.Count <= tableIndex)
            {
                toastrError("Record not found.");
                return;
            }

            DataRow found = null;
            foreach (DataRow r in ds.Tables[tableIndex].Rows)
            {
                if (r["MemberFeeID"].ToString() == memberFeeId) { found = r; break; }
            }

            if (found == null)
            {
                toastrError("Record not found.");
                return;
            }

            // Same "Payment For" logic as the PDF handlers
            string note = "";
            if (tableIndex == 0 && found.Table.Columns.Contains("MonthName")
                && !string.IsNullOrWhiteSpace(found["MonthName"]?.ToString()))
                note = found["MonthName"].ToString();
            else if (found.Table.Columns.Contains("TransTypeName"))
                note = found["TransTypeName"]?.ToString();

            string html = BuildPaymentPdfHtml(found, note, true);

            string script = "showPreview(\"" + HttpUtility.JavaScriptStringEncode(html) + "\");";
            ScriptManager.RegisterStartupScript(this, GetType(), "preview_" + Guid.NewGuid(), script, true);
        }
        catch (Exception ex)
        {
            toastrError(ex.Message);
        }
    }

    private void ClearForm()
    {
        hdnFeeId.Value = "";
        txtChequeNo.Text = "";
        txtChequeDate.Text = "";
        txtCredit.Text = "";
        txtNarration.Text = "";
        txtReceiptDate.Text = DateTime.Now.ToString("dd-MM-yyyy");
        ddlPaymentFor.SelectedValue = "0";
        ddlDebitAccount.SelectedValue = "0";
        chkCheque.Checked = false;
        litFormTitle.Text = "Add Payment Receipt";
    }

    protected void btnAddNew_Click(object sender, EventArgs e)
    {
        ClearForm();
        pnlReceiptForm.Visible = true;
    }

    protected void btnFormCancel_Click(object sender, EventArgs e)
    {
        ClearForm();
        pnlReceiptForm.Visible = false;
    }

    private static string ToHtmlDateValue(string displayDate)
    {
        if (string.IsNullOrEmpty(displayDate)) return "";
        return DateTime.TryParseExact(displayDate, modGeneral.SHORTDATEFORMATDISPLAY, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime dt)
            ? dt.ToString("dd-MM-yyyy")
            : "";
    }

    private static string ToShortDateDisplay(string htmlDateValue)
    {
        if (string.IsNullOrEmpty(htmlDateValue)) return "";
        return DateTime.TryParseExact(htmlDateValue, "dd-MM-yyyy", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime dt)
            ? dt.ToString(modGeneral.SHORTDATEFORMATDISPLAY)
            : "";
    }

    private void LoadFeeForEdit(string feeId)
    {
        var feeObj = new clsmemberContribution { MemberID = MemberId, CompanyID = CurrentCompanyId, MemberFeeID = feeId };

        if (!feeObj.LoadMemberFeeIDWise())
        {
            toastrError(feeObj.ErrMessage);
            return;
        }

        ClearForm();

        hdnFeeId.Value = feeObj.MemberFeeID;
        litFormTitle.Text = "Edit Payment Receipt";

        chkCheque.Checked = feeObj.PaymentMode == "2";

        SetDropdownIfExists(ddlDebitAccount, feeObj.AccountID);
        SetDropdownIfExists(ddlPaymentFor, feeObj.SupportId);

        txtReceiptDate.Text = ToHtmlDateValue(feeObj.TransDate);
        txtChequeNo.Text = feeObj.ChequeNo;
        txtChequeDate.Text = ToHtmlDateValue(feeObj.ChequeDate);
        txtCredit.Text = feeObj.Credit;
        txtNarration.Text = feeObj.Narration;

        pnlReceiptForm.Visible = true;
    }

    private static void SetDropdownIfExists(DropDownList ddl, string value)
    {
        if (string.IsNullOrEmpty(value)) return;
        var item = ddl.Items.FindByValue(value);
        if (item != null) ddl.SelectedValue = value;
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        SaveReceipt(locked: false);
    }

    protected void btnLock_Click(object sender, EventArgs e)
    {
        SaveReceipt(locked: true);
    }

    private void SaveReceipt(bool locked)
    {
        if (ddlPaymentFor.SelectedValue == "0")
        {
            toastrError("Please select the Receipt Nature.");
            return;
        }
        if (ddlDebitAccount.SelectedValue == "0")
        {
            toastrError("Please select the Debit Account.");
            return;
        }
        if (string.IsNullOrEmpty(txtReceiptDate.Text))
        {
            toastrError("Please enter the Receipt Date.");
            return;
        }

        decimal amountValue;
        string cleanAmount = (txtCredit.Text ?? "").Replace(",", "").Trim();

        if (!decimal.TryParse(cleanAmount,
                System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture,
                out amountValue) || amountValue == 0)
        {
            toastrError("Please enter a valid Amount.");
            return;
        }

        if (!chkCheque.Checked)
        {
            // Cash: cheque details are not applicable
            txtChequeNo.Text = "";
            txtChequeDate.Text = "";
        }
        else
        {
            if (string.IsNullOrWhiteSpace(txtChequeNo.Text))
            {
                toastrError("Please enter the Cheque No.");
                return;
            }
            if (string.IsNullOrWhiteSpace(txtChequeDate.Text))
            {
                toastrError("Please enter the Cheque Date.");
                return;
            }
        }

        var feeObj = new clsmemberContribution
        {
            CompanyID = CurrentCompanyId,
            MemberID = MemberId,
            AccountID = ddlDebitAccount.SelectedValue,
            SupportId = ddlPaymentFor.SelectedValue,
            TransType = "3",
            TransDate = ToShortDateDisplay(txtReceiptDate.Text),
            ChequeNo = txtChequeNo.Text.Trim(),
            ChequeDate = ToShortDateDisplay(txtChequeDate.Text),
            Credit = amountValue.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Debit = "0",
            Narration = txtNarration.Text.Trim(),
            PaymentMode = chkCheque.Checked ? "2" : "1",
            Locked = locked ? "1" : "0",
            PostDate = DateTime.Now.ToString(modGeneral.SHORTDATEFORMATDISPLAY),

            
        };

        bool success;
        bool isEdit = !string.IsNullOrEmpty(hdnFeeId.Value);

        if (isEdit)
        {
            feeObj.MemberFeeID = hdnFeeId.Value;
            success = feeObj.UpdateMemberMonthlyFee();
        }
        else
        {
            success = feeObj.InsertMemberMonthlyFee();
        }

        if (!success)
        {
            toastrError(string.IsNullOrEmpty(feeObj.ErrMessage) ? "Failed to save record." : feeObj.ErrMessage);
            return;
        }

        // Capture values BEFORE ClearForm() wipes the form
        string natureText = ddlPaymentFor.SelectedItem != null ? ddlPaymentFor.SelectedItem.Text : "";
        string receivedIn = ddlDebitAccount.SelectedItem != null ? ddlDebitAccount.SelectedItem.Text : "";   // head of receiving (account the money went into)
        string receiptDate = txtReceiptDate.Text.Trim();
        string amountText = amountValue.ToString(System.Globalization.CultureInfo.InvariantCulture);

        toastrSuccess(isEdit ? "Record updated successfully." : "Record added successfully.");

        // Email the member only on Save & Lock
        if (locked)
        {
            SendReceiptLockedEmail(natureText, receiptDate, amountText, receivedIn);
            SendReceiptWhatsApp(natureText, receiptDate, amountText, receivedIn);
        }

        ClearForm();
        pnlReceiptForm.Visible = false;
        BindGrids();
    }

    // WhatsApp message with the receipt, sent only when WA_ReceiptTemplate (the name of an approved template) is set in Web.config.
    // The template must have exactly these 5 body parameters, in this order:
    //   {{1}} member name   {{2}} amount (no "Rs.")   {{3}} donation for   {{4}} receipt date   {{5}} received in (head)
    // The result (also a failure) is in WhatsApp History; a failure never undoes the saved receipt.
    private void SendReceiptWhatsApp(string natureText, string receiptDate, string amountText, string receivedIn)
    {
        try
        {
            string template = ConfigurationManager.AppSettings["WA_ReceiptTemplate"];
            if (string.IsNullOrWhiteSpace(template))
                return;     // WhatsApp receipts are not switched on

            var memberObj = new clsmembers { MemberID = MemberId, CompanyID = CurrentCompanyId };
            if (!memberObj.LoadMemberMst())
                return;

            if (string.IsNullOrWhiteSpace(memberObj.CellNo))
            {
                toastrError("Receipt saved, but this member has no mobile number for WhatsApp.");
                return;
            }

            decimal amount;
            decimal.TryParse(amountText, System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out amount);

            string memberName = ((memberObj.Title ?? "") + " " + (memberObj.MemberName ?? "")).Trim();
            string lang = ConfigurationManager.AppSettings["WA_ReceiptTemplateLang"];

            WaResult r = clsWhatsApp.SendTemplate(
                memberObj.CellNo, template.Trim(), string.IsNullOrWhiteSpace(lang) ? "en" : lang.Trim(),
                new List<string> { memberName, amount.ToString("N0"), natureText, receiptDate, receivedIn },
                "Donation Receipt", MemberId);

            if (!r.Ok)
                toastrError("Receipt saved, but WhatsApp was not sent: " + r.Error);
        }
        catch (Exception ex)
        {
            toastrError("Receipt saved, but WhatsApp was not sent: " + ex.Message);
        }
    }

    private void SendReceiptLockedEmail(string natureText, string receiptDate, string amountText, string receivedIn)
    {
        bool emailStarted = false;

        try
        {
            // Load the member from the id in the query string
            var memberObj = new clsmembers { MemberID = MemberId, CompanyID = CurrentCompanyId };

            if (!memberObj.LoadMemberMst())
            {
                toastrError("Receipt saved, but member record could not be loaded for email.");
                return;
            }

            string memberEmail = memberObj.EmailID;

            if (string.IsNullOrWhiteSpace(memberEmail))
            {
                clsEmailHistory.NotSent("Donation Receipt", "", "Donation Receipt - Rs. " + amountText + " - " + memberObj.MemberName,
                    "The member has no email address on record.", MemberId);
                toastrError("Receipt saved, but this member has no email address.");
                return;
            }

            string smtpHost = ConfigurationManager.AppSettings["SMTP_Host"];
            int smtpPort = int.Parse(ConfigurationManager.AppSettings["SMTP_Port"]);
            string smtpUser = ConfigurationManager.AppSettings["SMTP_Username"];
            string smtpPass = ConfigurationManager.AppSettings["SMTP_Password"];
            string smtpFrom = ConfigurationManager.AppSettings["SMTP_From"];
            int maxRetries = int.Parse(ConfigurationManager.AppSettings["SMTP_MaxRetries"] ?? "3");
            bool ignoreCert = bool.Parse(ConfigurationManager.AppSettings["SMTP_IgnoreInvalidCert"] ?? "false");

            decimal amount;
            decimal.TryParse(amountText, System.Globalization.NumberStyles.Number,
                System.Globalization.CultureInfo.InvariantCulture, out amount);

            string memberName = ((memberObj.Title ?? "") + " " + (memberObj.MemberName ?? "")).Trim();

            string emailBody = clsEmailTemplate.Build(
                "Donation Receipt",
                memberName,
                "We have received your donation. Thank you for your contribution. Your receipt details are below.",
                new List<KeyValuePair<string, string>>
                {
                new KeyValuePair<string, string>("Membership #", memberObj.MemberShipNo ?? ""),
                new KeyValuePair<string, string>("Member name", memberName),
                new KeyValuePair<string, string>("Donation for", natureText),
                new KeyValuePair<string, string>("Received in (head)", receivedIn),
                new KeyValuePair<string, string>("Receipt date", receiptDate),
                new KeyValuePair<string, string>("Amount", "Rs. " + amount.ToString("N0"))
                },
                "Amount received", "Rs. " + amount.ToString("N0"),
                "May Allah accept your contribution and reward you.");

            // donation summary (all time) with the doughnut. A failure here must never stop the receipt email.
            byte[] chartPng = null;
            try
            {
                string summaryHtml = BuildSummaryEmailHtml(out chartPng);
                if (!string.IsNullOrEmpty(summaryHtml))
                {
                    int idx = emailBody.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);
                    emailBody = idx >= 0 ? emailBody.Insert(idx, summaryHtml) : emailBody + summaryHtml;
                }
                else
                {
                    chartPng = null;   // no summary in the body, so no image to attach
                }
            }
            catch { chartPng = null; /* send the email without the summary */ }

            emailStarted = true;
            clsSendImplicitSslEmail.SendEmail(
                smtpHost, smtpPort, smtpUser, smtpPass, smtpFrom, "KSVJ Receipt",
                memberEmail.Trim(), "", "Donation Receipt - Kathiawar Sunni Vohra Jamat",
                emailBody, null, null, maxRetries, ignoreCert, "Donation Receipt", MemberId,
                chartPng, "natureChart");
        }
        catch (Exception ex)
        {
            // a failure inside SendEmail is already in the history; this covers one that happened before it
            if (!emailStarted)
                clsEmailHistory.NotSent("Donation Receipt", "", "Donation Receipt - Rs. " + amountText, ex.Message, MemberId);

            // The receipt is already saved and locked, so don't fail the save because of email
            toastrError("Receipt saved, but email could not be sent: " + ex.Message);
        }
    }

    // draws the doughnut (transparent background, so it also looks right in dark mode)
    private static byte[] BuildDoughnutPng(List<KeyValuePair<string, decimal>> items, string[] pal)
    {
        const int size = 480;   // drawn at 2x, shown at 220px so it stays sharp on phones
        decimal sum = items.Sum(x => x.Value);
        if (sum <= 0) return null;

        using (var bmp = new System.Drawing.Bitmap(size, size))
        using (var g = System.Drawing.Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(System.Drawing.Color.Transparent);

            var rect = new System.Drawing.Rectangle(10, 10, size - 20, size - 20);
            float start = -90f;

            for (int i = 0; i < items.Count; i++)
            {
                float sweep = (float)(items[i].Value * 360m / sum);
                using (var br = new System.Drawing.SolidBrush(System.Drawing.ColorTranslator.FromHtml(pal[i % pal.Length])))
                    g.FillPie(br, rect, start, sweep);
                start += sweep;
            }

            // cut the hole (58%, same as the page chart)
            int hole = (int)(rect.Width * 0.58);
            var inner = new System.Drawing.Rectangle(rect.X + (rect.Width - hole) / 2, rect.Y + (rect.Height - hole) / 2, hole, hole);
            g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceCopy;
            using (var clear = new System.Drawing.SolidBrush(System.Drawing.Color.Transparent))
                g.FillEllipse(clear, inner);

            using (var ms = new System.IO.MemoryStream())
            {
                bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                return ms.ToArray();
            }
        }
    }

    // doughnut image on top, legend with amount and % below (the legend is plain HTML, so it never gets cut off)
    private static string EmailDoughnutBlock(List<KeyValuePair<string, decimal>> items, string[] pal, decimal total)
    {
        var s = new System.Text.StringBuilder();
        s.Append("<div style=\"text-align:center;margin:4px 0 8px 0;\"><img src=\"cid:natureChart\" width=\"220\" height=\"220\" alt=\"By nature of payment\" style=\"display:block;margin:0 auto;border:0;\" /></div>");

        for (int i = 0; i < items.Count; i++)
        {
            int pct = total > 0 ? (int)Math.Round(items[i].Value * 100 / total) : 0;
            s.Append("<table width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"table-layout:fixed;font-size:12px;color:#344054;margin-top:4px;\"><tr>" +
                     "<td width=\"16\" style=\"vertical-align:middle;\"><span style=\"color:" + pal[i % pal.Length] + ";font-size:14px;\">&#9632;</span></td>" +
                     "<td style=\"word-wrap:break-word;\">" + HttpUtility.HtmlEncode(items[i].Key) + " (" + pct + "%)</td>" +
                     "<td width=\"45%\" align=\"right\" style=\"white-space:nowrap;font-weight:bold;\">" + Rs(items[i].Value) + "</td></tr></table>");
        }
        return s.ToString();
    }

    // ------------------------------------------------------------ donation summary for the email body (no JS, inline-CSS tables only)

    private static string EmailBar(decimal a, string colorA, decimal b, string colorB, decimal max)
    {
        int pa = max <= 0 ? 0 : (int)Math.Round(a * 100 / max);
        int pb = max <= 0 ? 0 : (int)Math.Round(b * 100 / max);
        if (a > 0 && pa < 1) pa = 1;
        if (b > 0 && pb < 1) pb = 1;
        if (pa + pb > 100) pb = 100 - pa;
        int rest = 100 - pa - pb;

        var s = new System.Text.StringBuilder("<table width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"background:#eef1f5;border-radius:3px;\"><tr>");
        if (pa > 0) s.Append("<td width=\"" + pa + "%\" height=\"14\" bgcolor=\"" + colorA + "\" style=\"font-size:1px;line-height:14px;\">&nbsp;</td>");
        if (pb > 0) s.Append("<td width=\"" + pb + "%\" height=\"14\" bgcolor=\"" + colorB + "\" style=\"font-size:1px;line-height:14px;\">&nbsp;</td>");
        if (rest > 0 || (pa == 0 && pb == 0)) s.Append("<td height=\"14\" style=\"font-size:1px;line-height:14px;\">&nbsp;</td>");
        s.Append("</tr></table>");
        return s.ToString();
    }

    private static string EmailKpi(string label, string value, string color)
    {
        return "<td width=\"50%\" style=\"padding:4px;vertical-align:top;\"><table width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"table-layout:fixed;border:1px solid #e3e8ef;background:#f9fafc;border-radius:6px;\"><tr><td style=\"padding:8px 10px;\">" +
               "<div style=\"font-size:10px;font-weight:bold;letter-spacing:.04em;text-transform:uppercase;color:#6b7a90;\">" + HttpUtility.HtmlEncode(label) + "</div>" +
               "<div style=\"font-size:16px;font-weight:bold;color:" + color + ";margin-top:2px;white-space:nowrap;\">" + HttpUtility.HtmlEncode(value) + "</div>" +
               "</td></tr></table></td>";
    }

    // label (left) and amount (right) on one line, the bar full-width below it: fits any phone width
    private static string EmailRow(string label, string value, string barHtml)
    {
        return "<table width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"table-layout:fixed;font-size:12px;color:#344054;margin-top:8px;\">" +
               "<tr><td style=\"padding:0 6px 3px 0;word-wrap:break-word;\">" + HttpUtility.HtmlEncode(label) + "</td>" +
               "<td width=\"48%\" align=\"right\" style=\"padding:0 0 3px 0;white-space:nowrap;font-weight:bold;\">" + HttpUtility.HtmlEncode(value) + "</td></tr>" +
               "<tr><td colspan=\"2\">" + barHtml + "</td></tr></table>";
    }

    private static string EmailSectionTitle(string t)
    {
        return "<div style=\"font-size:13px;font-weight:bold;color:#344054;margin:16px 0 6px 0;\">" + HttpUtility.HtmlEncode(t) + "</div>";
    }

    private static string FyLabel(int y)
    {
        return "FY " + y + "-" + ((y + 1) % 100).ToString("00");
    }

    private string BuildSummaryEmailHtml(out byte[] chartPng)
    {
        chartPng = null;

        DataSet ds = new DataSet();
        var feeObj = new clsmemberContribution { MemberID = MemberId, CompanyID = CurrentCompanyId };
        if (!feeObj.LoadMemberFeeDataSet(ref ds)) return "";

        var all = new List<Rec>();
        decimal feeCharged = 0, feePaid = 0;
        var cpYears = new SortedDictionary<int, decimal[]>();

        if (ds.Tables.Count > 0)
            foreach (DataRow r in ds.Tables[0].Rows)
            {
                feeCharged += ColDec(r, "Debit");
                feePaid += ColDec(r, "Credit");

                if (r["TransDate"] != DBNull.Value)
                {
                    int fy = FyStart(Convert.ToDateTime(r["TransDate"]));
                    if (!cpYears.ContainsKey(fy)) cpYears[fy] = new decimal[2];
                    cpYears[fy][0] += ColDec(r, "Debit");
                    cpYears[fy][1] += ColDec(r, "Credit");
                }

                if (ColDec(r, "Credit") > 0 && r["TransDate"] != DBNull.Value)
                    all.Add(new Rec
                    {
                        Date = Convert.ToDateTime(r["TransDate"]),
                        Amount = ColDec(r, "Credit"),
                        Nature = ColStr(r, "TransTypeName") == "" ? "Monthly fee" : ColStr(r, "TransTypeName"),
                        Fee = true,
                        Locked = IsLocked(r)
                    });
            }

        if (ds.Tables.Count > 1)
            foreach (DataRow r in ds.Tables[1].Rows)
                if (ColDec(r, "Credit") > 0 && r["TransDate"] != DBNull.Value)
                    all.Add(new Rec
                    {
                        Date = Convert.ToDateTime(r["TransDate"]),
                        Amount = ColDec(r, "Credit"),
                        Nature = ColStr(r, "TransTypeName") == "" ? "Other donation" : ColStr(r, "TransTypeName"),
                        Fee = false,
                        Locked = IsLocked(r)
                    });

        var locked = all.Where(x => x.Locked).ToList();
        if (locked.Count == 0) return "";

        decimal total = locked.Sum(x => x.Amount);
        decimal paidFee = locked.Where(x => x.Fee).Sum(x => x.Amount);
        decimal paidOther = total - paidFee;
        decimal balance = feePaid - feeCharged;

        var h = new System.Text.StringBuilder();
        h.Append("<div style=\"font-family:'Segoe UI',Arial,sans-serif;max-width:600px;margin:20px auto 0 auto;padding:12px;border:1px solid #e3e8ef;border-radius:10px;background:#ffffff;\">");
        h.Append("<div style=\"font-size:15px;font-weight:bold;color:#1e3a5f;\">Your donation summary (all time)</div>");

        // KPIs: 2 per row so large amounts fit on a phone
        h.Append("<table width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" style=\"table-layout:fixed;margin-top:8px;\"><tr>");
        h.Append(EmailKpi("Total donated", Rs(total), "#1b7a3d"));
        h.Append(EmailKpi("Monthly fee paid", Rs(paidFee), "#1f2a44"));
        h.Append("</tr><tr>");
        h.Append(EmailKpi("Other donations", Rs(paidOther), "#1f2a44"));
        h.Append(EmailKpi("Receipts", locked.Count.ToString(CultureInfo.InvariantCulture), "#1f2a44"));
        h.Append("</tr><tr>");
        h.Append(EmailKpi("Average receipt", Rs(Math.Round(total / locked.Count)), "#1f2a44"));
        h.Append(EmailKpi(balance >= 0 ? "Fee balance (credit)" : "Fee dues (to pay)", Rs(Math.Abs(balance)), balance >= 0 ? "#1b7a3d" : "#b3261e"));
        h.Append("</tr></table>");

        // by nature of payment: doughnut image + legend
        var byNature = locked.GroupBy(x => x.Nature).Select(g => new { Name = g.Key, Sum = g.Sum(x => x.Amount) }).OrderByDescending(x => x.Sum).ToList();
        decimal maxNature = byNature.Max(x => x.Sum);
        string[] pal = { "#2c7be5", "#1b9e5a", "#f2a900", "#8e44ad", "#e5533d", "#17a2b8", "#6c757d", "#d63384", "#795548", "#00897b" };

        h.Append(EmailSectionTitle("By nature of payment"));

        var natureItems = byNature.Select(x => new KeyValuePair<string, decimal>(x.Name, x.Sum)).ToList();
        try { chartPng = BuildDoughnutPng(natureItems, pal); } catch { chartPng = null; }

        if (chartPng != null)
        {
            h.Append(EmailDoughnutBlock(natureItems, pal, total));
        }
        else
        {
            // fallback: the bars, if the image could not be drawn
            for (int i = 0; i < byNature.Count; i++)
            {
                int pct = total > 0 ? (int)Math.Round(byNature[i].Sum * 100 / total) : 0;
                h.Append(EmailRow(byNature[i].Name + " (" + pct + "%)", Rs(byNature[i].Sum),
                                  EmailBar(byNature[i].Sum, pal[i % pal.Length], 0, "#000000", maxNature)));
            }
        }

        // donated per fiscal year: monthly fee (green) + other (blue), stacked
        int y0 = FyStart(locked.Min(x => x.Date)), y1 = FyStart(locked.Max(x => x.Date));
        var fyRows = new List<KeyValuePair<int, decimal[]>>();
        for (int y = y0; y <= y1; y++)
        {
            var part = locked.Where(x => FyStart(x.Date) == y).ToList();
            fyRows.Add(new KeyValuePair<int, decimal[]>(y, new[] { part.Where(x => x.Fee).Sum(x => x.Amount), part.Where(x => !x.Fee).Sum(x => x.Amount) }));
        }
        decimal maxFy = fyRows.Max(x => x.Value[0] + x.Value[1]);

        h.Append(EmailSectionTitle("Donated per fiscal year (Jul-Jun)"));
        foreach (var kv in fyRows)
            h.Append(EmailRow(FyLabel(kv.Key), Rs(kv.Value[0] + kv.Value[1]),
                              EmailBar(kv.Value[0], "#1b9e5a", kv.Value[1], "#2c7be5", maxFy)));
        h.Append("<div style=\"font-size:11px;color:#6b7a90;margin-top:6px;\"><span style=\"color:#1b9e5a;\">&#9632;</span> Monthly fee &nbsp; <span style=\"color:#2c7be5;\">&#9632;</span> Other donations</div>");

        // monthly fee charged vs paid per fiscal year
        if (cpYears.Count > 0)
        {
            decimal maxCp = cpYears.Values.Max(v => Math.Max(v[0], v[1]));
            h.Append(EmailSectionTitle("Monthly fee charged vs paid per fiscal year"));
            foreach (var kv in cpYears)
            {
                h.Append(EmailRow(FyLabel(kv.Key) + " - Charged", Rs(kv.Value[0]), EmailBar(kv.Value[0], "#e5533d", 0, "#000000", maxCp)));
                h.Append(EmailRow(FyLabel(kv.Key) + " - Paid", Rs(kv.Value[1]), EmailBar(kv.Value[1], "#1b9e5a", 0, "#000000", maxCp)));
            }
            h.Append("<div style=\"font-size:11px;color:#6b7a90;margin-top:6px;\"><span style=\"color:#e5533d;\">&#9632;</span> Charged &nbsp; <span style=\"color:#1b9e5a;\">&#9632;</span> Paid</div>");
        }

        h.Append("</div>");
        return h.ToString();
    }

    private void DeleteFee(string feeId)
    {
        var feeObj = new clsmemberContribution { MemberFeeID = feeId, CompanyID = CurrentCompanyId };

        if (feeObj.DeleteMemberFeeID())
        {
            toastrSuccess("Record deleted successfully.");
            BindGrids();
        }
        else
        {
            toastrError(string.IsNullOrEmpty(feeObj.ErrMessage) ? "Failed to delete record." : feeObj.ErrMessage);
        }
    }

    private void UnPostFee(string feeId)
    {
        var feeObj = new clsmemberContribution { MemberFeeID = feeId, CompanyID = CurrentCompanyId };

        if (feeObj.MemberFeeUnLock())
        {
            toastrSuccess("Record unposted successfully.");
            BindGrids();
        }
        else
        {
            toastrError(string.IsNullOrEmpty(feeObj.ErrMessage) ? "Failed to unpost record." : feeObj.ErrMessage);
        }
    }

    protected void btnDownloadPaymentPdf_Click(object sender, EventArgs e)
    {
        LinkButton btn = sender as LinkButton;

        if (btn == null)
            return;

        string memberFeeId = btn.CommandArgument;

        if (string.IsNullOrWhiteSpace(memberFeeId))
        {
            toastrError("Payment record not found.");
            return;
        }

        DataSet ds = new DataSet();

        var feeObj = new clsmemberContribution
        {
            MemberID = MemberId,
            CompanyID = CurrentCompanyId
        };

        if (!feeObj.LoadMemberFeeDataSet(ref ds))
        {
            toastrError(
                string.IsNullOrEmpty(feeObj.ErrMessage)
                    ? "Unable to load payment information."
                    : feeObj.ErrMessage
            );
            return;
        }

        if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            toastrError("Payment record not found.");
            return;
        }

        DataRow paymentRow = null;

        foreach (DataRow row in ds.Tables[0].Rows)
        {
            if (row["MemberFeeID"].ToString() == memberFeeId)
            {
                paymentRow = row;
                break;
            }
        }
        if (paymentRow == null)
        {
            toastrError("Payment record not found.");
            return;
        }

        string note = "";
        if (paymentRow.Table.Columns.Contains("MonthName") && !string.IsNullOrWhiteSpace(paymentRow["MonthName"]?.ToString()))
            note = paymentRow["MonthName"].ToString();
        else if (paymentRow.Table.Columns.Contains("TransTypeName"))
            note = paymentRow["TransTypeName"]?.ToString();

        string html = BuildPaymentPdfHtml(paymentRow, note);

        byte[] pdfBytes = GeneratePaymentPdf(html);

        string fileName =
            "MonthlyDonation_" +
            memberFeeId +
            ".pdf";

        Response.Clear();
        Response.ClearHeaders();
        Response.ClearContent();

        Response.ContentType = "application/pdf";

        Response.AddHeader(
            "Content-Disposition",
            "attachment; filename=\"" + fileName + "\""
        );

        Response.BinaryWrite(pdfBytes);
        Response.Flush();

        HttpContext.Current.ApplicationInstance.CompleteRequest();
    }

    protected void btnDownloadDonationPdf_Click(object sender, EventArgs e)
    {
        LinkButton btn = sender as LinkButton;

        if (btn == null)
            return;

        string voucherId = btn.CommandArgument;

        if (string.IsNullOrWhiteSpace(voucherId))
            return;

        DataSet ds = new DataSet();

        var contributionObj = new clsmemberContribution
        {
            MemberID = MemberId,
            CompanyID = CurrentCompanyId
        };

        if (!contributionObj.LoadMemberFeeDataSet(ref ds))
        {
            toastrError(
                string.IsNullOrEmpty(contributionObj.ErrMessage)
                    ? "Unable to load contribution information."
                    : contributionObj.ErrMessage
            );
            return;
        }

        if (ds.Tables.Count < 2 ||
            ds.Tables[1].Rows.Count == 0)
        {
            toastrError("Contribution record not found.");
            return;
        }

        DataRow contributionRow = null;

        foreach (DataRow row in ds.Tables[1].Rows)
        {
            if (row["VoucherID"].ToString() == voucherId)
            {
                contributionRow = row;
                break;
            }
        }

        if (contributionRow == null)
        {
            toastrError("Contribution record not found.");
            return;
        }

        string note = "";

        if (contributionRow.Table.Columns.Contains("TransTypeName"))
            note = contributionRow["TransTypeName"]?.ToString();

        string html = BuildPaymentPdfHtml(contributionRow, note);

        byte[] pdfBytes = GeneratePaymentPdf(html);

        string fileName =
            "Other Contribution_" +
            voucherId +
            ".pdf";

        Response.Clear();
        Response.ClearHeaders();
        Response.ClearContent();

        Response.ContentType = "application/pdf";

        Response.AddHeader(
            "Content-Disposition",
            "attachment; filename=\"" + fileName + "\""
        );

        Response.BinaryWrite(pdfBytes);

        Response.Flush();

        HttpContext.Current.ApplicationInstance.CompleteRequest();
    }

    private static string PdfRow(string label, string value)
    {
        return "<tr>" +
               "<td class='k'>" + HttpUtility.HtmlEncode(label) + "</td>" +
               "<td class='v'>" + HttpUtility.HtmlEncode(value ?? "") + "</td>" +
               "</tr>";
    }

    private string BuildPaymentPdfHtml(DataRow row, string note, bool preview = false)
    {
        var memberObj = new clsmembers
        {
            MemberID = MemberId,
            CompanyID = CurrentCompanyId
        };

        if (!memberObj.LoadMemberMst())
        {
            throw new Exception(
                string.IsNullOrEmpty(memberObj.ErrMessage)
                    ? "Member record not found."
                    : memberObj.ErrMessage
            );
        }

        string memberFeeId =
            row.Table.Columns.Contains("MemberFeeID") && row["MemberFeeID"] != DBNull.Value
                ? row["MemberFeeID"].ToString() : "";

        string voucherId =
            row.Table.Columns.Contains("VoucherID") && row["VoucherID"] != DBNull.Value
                ? row["VoucherID"].ToString() : "";

        string referenceNo;
        if (!string.IsNullOrWhiteSpace(memberFeeId) && !string.IsNullOrWhiteSpace(voucherId))
            referenceNo = memberFeeId + " / " + voucherId;
        else if (!string.IsNullOrWhiteSpace(memberFeeId))
            referenceNo = memberFeeId;
        else
            referenceNo = voucherId;

        decimal amount = 0;
        if (row.Table.Columns.Contains("Credit") && row["Credit"] != DBNull.Value)
            decimal.TryParse(row["Credit"].ToString(), out amount);

        string paymentDate = "";
        if (row.Table.Columns.Contains("TransDate") && row["TransDate"] != DBNull.Value)
        {
            DateTime date;
            paymentDate = DateTime.TryParse(row["TransDate"].ToString(), out date)
                ? date.ToString("dd-MMM-yyyy")
                : row["TransDate"].ToString();
        }

        string membershipDate = "";
        if (!string.IsNullOrWhiteSpace(memberObj.MemberShipDt))
        {
            DateTime date;
            membershipDate = DateTime.TryParse(memberObj.MemberShipDt, out date)
                ? date.ToString("dd-MMM-yyyy")
                : memberObj.MemberShipDt;
        }

        string amountInWords = AmountToWords(amount);
        string memberName = ((memberObj.Title ?? "") + " " + (memberObj.MemberName ?? "")).Trim();
        string familyName = ResolveFamilyName(memberObj.FamilyID);
        string generatedOn = DateTime.Now.ToString("dd-MMM-yyyy hh:mm tt");

        // Narration -> Note / Remarks
        string narration = "";
        if (row.Table.Columns.Contains("Narration") && row["Narration"] != DBNull.Value)
            narration = row["Narration"].ToString().Trim();

        // Safety cap so a very long narration can't push the page to 2 pages
        if (narration.Length > 150)
            narration = narration.Substring(0, 150) + "...";

        // Encode for HTML and keep line breaks from multi-line narrations
        string narrationHtml = Server.HtmlEncode(narration)
            .Replace("\r\n", "<br/>")
            .Replace("\n", "<br/>");

        // Builds ONE receipt. Called twice: member copy + office copy.
        Func<string, string> buildCopy = copyLabel =>
        {
            return @"
<div class='receipt'>

    <table class='header'>
        <tr>
            <td>
                <div class='org-name'>Kathiawar Sunni Vohra Jamat</div>
                <div class='org-address'>553/C, Haji Suleman Haji Omer Street, Adamjee Nagar, K.C.H.S. Karachi-75350</div>
                <div class='org-contact'>Email: ksvj_karachi@yahoo.com &nbsp;|&nbsp; Phone: 021-34931434</div>
            </td>
        </tr>
    </table>
    <div class='gold-bar'>&nbsp;</div>

    <div class='body'>

        <table class='title-table'>
            <tr>
                <td>
                    <div class='receipt-title'>PAYMENT RECEIPT</div>
                    <div class='receipt-sub'>Official acknowledgement of payment received</div>
                </td>
                <td class='ref-box'>
                    <div class='ref-label'>Reference No.</div>
                    <div class='ref-value'>" + Server.HtmlEncode(referenceNo) + @"</div>
                </td>
            </tr>
        </table>

        <table class='amount-card'>
            <tr>
                <td style='width:32%;'>
                    <div class='amount-label'>Amount Received</div>
                    <div class='amount-value'>Rs. " + amount.ToString("N0") + @"</div>
                </td>
                <td style='width:53%;'>
                    <div class='amount-label'>Amount in Words</div>
                    <div class='amount-words'>" + Server.HtmlEncode(amountInWords) + @"</div>
                </td>
                <td style='width:15%; text-align:right;'>
                    <span class='paid-badge'>PAID</span>
                </td>
            </tr>
        </table>

        <table class='sections'>
            <tr>
                <td style='padding-right:12px;'>
                    <div class='section-title'>Member Information</div>
                    <table class='info'>"
                            + PdfRow("Member ID", MemberId)
                            + PdfRow("Membership #", memberObj.MemberShipNo)
                            + PdfRow("Name", memberName)
                            + PdfRow("Father Name", memberObj.MemberFatherName)
                            + PdfRow("Family Name", familyName) + @"
                    </table>
                </td>
                <td style='padding-left:12px;'>
                    <div class='section-title'>Payment Details</div>
                    <table class='info'>"
                            + PdfRow("Payment Date", paymentDate)
                            + PdfRow("Membership Date", membershipDate)
                            + PdfRow("Reference #", referenceNo)
                            + PdfRow("Payment For", note) + @"
                    </table>
                </td>
            </tr>
        </table>

        <table class='note-box'>
            <tr>
                <td>
                    <div class='note-title'>Note / Remarks</div>
                    <div class='note-text'>" + narrationHtml + @"</div>
                </td>
            </tr>
        </table>

        <table class='signature-section'>
            <tr>
                <td>
                    <div class='signature-line'></div>
                    <div class='signature-name'>Accountant</div>
                </td>
                <td>
                    <div class='signature-line'></div>
                    <div class='signature-name'>Secretary</div>
                </td>
            </tr>
        </table>

        <div class='footer'>
            Computer-generated receipt &nbsp;|&nbsp; Generated on " + generatedOn + @"
        </div>

    </div>
</div>";
        };

        var sb = new System.Text.StringBuilder();

        sb.Append(@"
<html>
<head>
<meta charset='utf-8' />
<style>
    body { font-family: 'Segoe UI', Arial, sans-serif; font-size: 11px; color: #1f2937; margin: 0; padding: 0; }
    table { border-collapse: collapse; }

    .receipt { border: 1px solid #cbd5e1; }

    /* Header */
    .header { width: 100%; background: #1e3a5f; }
    .header td { text-align: center; padding: 10px 16px 9px 16px; }
    .org-name { font-size: 18px; font-weight: bold; color: #ffffff; letter-spacing: 1px; }
    .org-address { font-size: 10px; color: #cbd5e1; margin-top: 3px; }
    .org-contact { font-size: 10px; color: #cbd5e1; margin-top: 2px; }
    .gold-bar { width: 100%; height: 4px; background: #c9a227; font-size: 1px; line-height: 4px; }

    .body { padding: 0 18px 8px 18px; }

    /* Title row */
    .title-table { width: 100%; margin-top: 10px; }
    .title-table td { vertical-align: middle; }
    .receipt-title { font-size: 17px; font-weight: bold; color: #1e3a5f; letter-spacing: 2px; }
    .receipt-sub { font-size: 10px; color: #6b7280; margin-top: 2px; }
    .ref-box { text-align: right; }
    .ref-label { font-size: 9px; color: #6b7280; text-transform: uppercase; letter-spacing: 1px; }
    .ref-value { font-size: 13px; font-weight: bold; color: #111827; margin-top: 1px; }

    /* Amount card */
    .amount-card { width: 100%; margin-top: 10px; background: #eef3f9; border: 1px solid #c3d1e3; border-left: 5px solid #1e3a5f; }
    .amount-card td { padding: 8px 14px; vertical-align: middle; }
    .amount-label { font-size: 9px; color: #5a6b80; text-transform: uppercase; letter-spacing: 1.5px; }
    .amount-value { font-size: 22px; font-weight: bold; color: #1e3a5f; margin-top: 2px; }
    .amount-words { font-size: 12px; font-weight: bold; color: #1f2937; margin-top: 4px; }
    .paid-badge { display: inline-block; padding: 3px 12px; background: #1e3a5f; color: #ffffff; font-size: 10px; font-weight: bold; letter-spacing: 2px; border-radius: 10px; }

    /* Info sections */
    .sections { width: 100%; margin-top: 10px; }
    .sections > tbody > tr > td { width: 50%; vertical-align: top; }
    .section-title { font-size: 10px; font-weight: bold; color: #1e3a5f; text-transform: uppercase; letter-spacing: 1.5px; padding-bottom: 4px; border-bottom: 2px solid #c9a227; margin-bottom: 2px; }
    .info { width: 100%; }
    .info td { padding: 4px 3px; border-bottom: 1px solid #e5e7eb; vertical-align: middle; }
    .info .k { width: 40%; color: #6b7280; font-size: 12px; }
    .info .v { width: 60%; font-weight: bold; color: #111827; }

    /* Note / Remarks */
    .note-box { width: 100%; margin-top: 10px; border: 1px solid #e5e7eb; background: #fafafa; }
    .note-box td { padding: 6px 10px; vertical-align: top; height: 34px; }
    .note-title { font-size: 9px; color: #6b7280; text-transform: uppercase; letter-spacing: 1.5px; margin-bottom: 3px; }
    .note-text { font-size: 11px; color: #1f2937; }

    /* Signatures */
    .signature-section { width: 100%; margin-top: 60px; }
    .signature-section td { width: 50%; text-align: center; vertical-align: bottom; }
    .signature-line { border-top: 1px solid #374151; width: 150px; margin: 0 auto 4px auto; }
    .signature-name { font-weight: bold; font-size: 11px; color: #374151; }

    /* Footer */
    .footer { margin-top: 8px; padding-top: 5px; border-top: 1px solid #e5e7eb; text-align: center; font-size: 9px; color: #9ca3af; }

    /* Cut line between the two copies */
    /* Cut line between the two copies */
    .cut-line { width: 100%; margin: 12px 0; }
    .cut-line td { text-align: center; font-size: 9px; color: #9ca3af; letter-spacing: 2px; border-top: 1px dashed #9ca3af; padding-top: 3px; }
</style>");

        if (preview)
        {
            sb.Append(@"
<style>
    @page { size: A4 portrait; margin: 15mm 20mm; }
    @media screen {
        body { padding: 15px 20px; background: #ffffff; }
    }
</style>");
        }

        sb.Append(@"
</head>
<body>");

        sb.Append(buildCopy("Member Copy"));

        sb.Append(@"
<table class='cut-line'>
    <tr><td>CUT HERE</td></tr>
</table>");

        sb.Append(buildCopy("Office Copy"));

        sb.Append(@"
</body>
</html>");

        return sb.ToString();
    }

    private string AmountToWords(decimal amount)
    {
        long number = (long)Math.Floor(amount);

        if (number == 0)
            return "Rupees. Zero only.";

        string words = NumberToWords(number);

        return "Rupees. " + words + " only.";
    }

    private string NumberToWords(long number)
    {
        if (number == 0)
            return "Zero";

        if (number < 0)
            return "Minus " + NumberToWords(Math.Abs(number));

        string words = "";

        if (number / 10000000 > 0)
        {
            words += NumberToWords(number / 10000000) + " Crore ";
            number %= 10000000;
        }

        if (number / 100000 > 0)
        {
            words += NumberToWords(number / 100000) + " Lakh ";
            number %= 100000;
        }

        if (number / 1000 > 0)
        {
            words += NumberToWords(number / 1000) + " Thousand ";
            number %= 1000;
        }

        if (number / 100 > 0)
        {
            words += NumberToWords(number / 100) + " Hundred ";
            number %= 100;
        }

        if (number > 0)
        {
            if (words != "")
                words += "and ";

            string[] units =
            {
            "Zero",
            "One",
            "Two",
            "Three",
            "Four",
            "Five",
            "Six",
            "Seven",
            "Eight",
            "Nine",
            "Ten",
            "Eleven",
            "Twelve",
            "Thirteen",
            "Fourteen",
            "Fifteen",
            "Sixteen",
            "Seventeen",
            "Eighteen",
            "Nineteen"
        };

            string[] tens =
            {
            "",
            "",
            "Twenty",
            "Thirty",
            "Forty",
            "Fifty",
            "Sixty",
            "Seventy",
            "Eighty",
            "Ninety"
        };

            if (number < 20)
            {
                words += units[number];
            }
            else
            {
                words += tens[number / 10];

                if (number % 10 > 0)
                    words += " " + units[number % 10];
            }
        }

        return words.Trim();
    }

    private byte[] GeneratePaymentPdf(string html)
    {
        HtmlToPdf converter = new HtmlToPdf();

        converter.Options.PdfPageSize = SelectPdf.PdfPageSize.A4;
        converter.Options.PdfPageOrientation = SelectPdf.PdfPageOrientation.Portrait;

        converter.Options.MarginTop = 15;
        converter.Options.MarginBottom = 15;
        converter.Options.MarginLeft = 20;
        converter.Options.MarginRight = 20;

        SelectPdf.PdfDocument doc =
            converter.ConvertHtmlString(html);

        byte[] pdfBytes = doc.Save();

        doc.Close();

        return pdfBytes;
    }


    // searchable list of every member: choosing one opens that member's fee receipt page
    private void BindOpenMemberDropdown()
    {
        string sessionMember = Convert.ToString(Session["MemberId"]);
        if (!string.IsNullOrEmpty(sessionMember) && sessionMember != "0")
        {
            ddlOpenMember.Visible = false;      // a member login sees only their own page
            return;
        }

        var obj = new clsmembers { SearchText = "", CompanyID = CurrentCompanyId, MemberID = "0" };
        var ds = new DataSet();

        ddlOpenMember.Items.Clear();
        ddlOpenMember.Items.Add(new ListItem("-- open another member --", ""));

        if (!obj.SearchRecordsMemberMst(ref ds) || ds.Tables.Count == 0)
            return;

        foreach (DataRow r in ds.Tables[0].Rows)
        {
            ddlOpenMember.Items.Add(new ListItem(
                Convert.ToString(r["MemberName"]) + " | " + Convert.ToString(r["MemberShipNo"]),
                Convert.ToString(r["MemberID"])));
        }

        var current = ddlOpenMember.Items.FindByValue(MemberId);
        if (current != null) ddlOpenMember.SelectedValue = MemberId;
    }

    protected void btnGenFee_Click(object sender, EventArgs e)
    {
        txtGenFrom.Text = DateTime.Today.ToString("dd-MM-yyyy");
        pnlGenFee.Visible = true;
    }

    protected void btnGenFeeCancel_Click(object sender, EventArgs e)
    {
        pnlGenFee.Visible = false;
    }

    // creates this member's monthly fee from the chosen date up to today (sp_tb_member_fee_gen_member: Member type only, no double charge)
    protected void btnGenFeeRun_Click(object sender, EventArgs e)
    {
        DateTime from;
        if (!DateTime.TryParseExact(txtGenFrom.Text.Trim(), "dd-MM-yyyy", System.Globalization.CultureInfo.InvariantCulture,
                                    System.Globalization.DateTimeStyles.None, out from))
        {
            toastrError("Enter the date as dd-MM-yyyy.");
            return;
        }

        var obj = new clsMonthDetail { CompanyId = CurrentCompanyId };
        var ds = new DataSet();

        if (!obj.GenerateMemberFee(MemberId, from, ref ds))
        {
            toastrError(string.IsNullOrEmpty(obj.ErrMessage) ? "The fee could not be generated." : obj.ErrMessage);
            return;
        }

        int generated = 0, already = 0, noSlab = 0;
        decimal total = 0;
        if (ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0)
        {
            DataRow r = ds.Tables[0].Rows[0];
            generated = Convert.ToInt32(r["MonthsGenerated"]);
            total = Convert.ToDecimal(r["TotalAmount"]);
            already = Convert.ToInt32(r["MonthsAlreadyCharged"]);
            noSlab = Convert.ToInt32(r["MonthsWithoutSlab"]);
        }

        string msg = generated + " month(s) generated, Rs. " + total.ToString("N0");
        if (already > 0) msg += "; " + already + " month(s) already existed";
        if (noSlab > 0) msg += "; " + noSlab + " month(s) skipped: no fee slab";

        if (noSlab > 0) toastrError(msg); else toastrSuccess(msg);

        pnlGenFee.Visible = false;
        BindGrids();
    }

    protected void ddlOpenMember_SelectedIndexChanged(object sender, EventArgs e)
    {
        int id;
        if (int.TryParse(ddlOpenMember.SelectedValue, out id) && id > 0)
            Response.Redirect("~/Admin/MemberFeeReceipt.aspx?id=" + id);
    }

    protected void btnBack_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/MemberList.aspx?id=" + Server.UrlEncode(MemberId));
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
