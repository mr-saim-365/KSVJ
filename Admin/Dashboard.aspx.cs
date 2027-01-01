
using System;
using System.Data;
using System.Linq;
using System.Web.UI;


public partial class Dashboard : System.Web.UI.Page
{

    private string CurrentMemberId => Session["MemberId"]?.ToString();
    private bool IsMember => !string.IsNullOrEmpty(CurrentMemberId) && CurrentMemberId != "0";

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsPostBack) return;

        if (IsMember)
        {
            var updateRequestObj = new clsMemberUpdateRequest { MemberID = CurrentMemberId , Mode = "COPY" };
            if (!updateRequestObj.EnsureSnapshotExists())
            {
                System.Diagnostics.Debug.WriteLine("EnsureSnapshotExists failed: " + updateRequestObj.ErrMessage);
            }
            pnlAdminCards.Visible = false;
            pnlMemberCards.Visible = true;
        }
        else
        {
            // Admin/staff session - show pending self-registrations.
            pnlMemberCards.Visible = false;
            pnlAdminCards.Visible = true;
            BindMemberInsights();
            BindInsights();
            BindLoanInsights();
        }
    }

    // ------------------------------------------------------------ member insights (office)

    private void BindMemberInsights()
    {
        try
        {
            var obj = new clsMemberInsights { CompanyId = Session["CompanyId"]?.ToString() };
            var ds = new DataSet();

            if (!obj.Load(ref ds))
            {
                pnlMemberInsights.Visible = false;     // the procedure is not installed yet (SQL\dashboard_members.sql): the cards still work
                return;
            }

            var types = ds.Tables[0].Rows.Cast<DataRow>().ToList();
            int active = types.Sum(r => Convert.ToInt32(r["Active"]));
            int inactive = types.Sum(r => Convert.ToInt32(r["Inactive"]));

            var sb = new System.Text.StringBuilder("<div class=\"ins-kpis\">");
            sb.Append(Kpi("Active members", active.ToString("N0"), inactive.ToString("N0") + " inactive", "good"));

            foreach (DataRow r in types)
                sb.Append(Kpi(Convert.ToString(r["TypeName"]), Convert.ToInt32(r["Active"]).ToString("N0"), Convert.ToInt32(r["Inactive"]).ToString("N0") + " inactive"));

            sb.Append("</div>");
            litMemberKpis.Text = sb.ToString();

            var typeData = new System.Collections.Generic.Dictionary<string, object>
            {
                { "labels", types.Select(r => Convert.ToString(r["TypeName"])).ToList() },
                { "active", types.Select(r => Convert.ToInt32(r["Active"])).ToList() },
                { "inactive", types.Select(r => Convert.ToInt32(r["Inactive"])).ToList() }
            };
            var rows = ds.Tables[1].Rows.Cast<DataRow>().ToList();
            var months = new System.Collections.Generic.Dictionary<string, object>
            {
                { "labels", rows.Select(r => Convert.ToDateTime(r["MonthStart"]).ToString("MMM-yy", System.Globalization.CultureInfo.InvariantCulture)).ToList() },
                { "member", rows.Select(r => Convert.ToInt32(r["Members"])).ToList() },
                { "doj", rows.Select(r => Convert.ToInt32(r["Doj"])).ToList() },
                { "overseas", rows.Select(r => Convert.ToInt32(r["Overseas"])).ToList() }
            };

            var data = new System.Collections.Generic.Dictionary<string, object> { { "types", typeData }, { "months", months } };
            string json = new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(data).Replace("</", "<\\/");
            ClientScript.RegisterStartupScript(GetType(), "mbDrawNow", "mbDraw(" + json + ");", true);
        }
        catch (Exception ex)
        {
            pnlMemberInsights.Visible = false;
            System.Diagnostics.Debug.WriteLine("Dashboard member insights failed: " + ex.Message);
        }
    }

    // ------------------------------------------------------------ donation insights (office)

    private static string Rs(decimal v)
    {
        return "Rs. " + v.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string Kpi(string label, string value, string sub, string css = "")
    {
        return "<div class=\"ins-kpi " + css + "\"><div class=\"l\">" + System.Web.HttpUtility.HtmlEncode(label) + "</div><div class=\"v\">" +
               System.Web.HttpUtility.HtmlEncode(value) + "</div><div class=\"s\">" + System.Web.HttpUtility.HtmlEncode(sub) + "</div></div>";
    }

    private void BindInsights()
    {
        try
        {
            var obj = new clsDonationInsights { CompanyId = Session["CompanyId"]?.ToString() };
            var ds = new DataSet();

            if (!obj.Load(ref ds))
            {
                pnlInsights.Visible = false;     // the procedure is not installed yet (SQL\dashboard_donations.sql): the cards still work
                return;
            }

            DataRow k = ds.Tables[0].Rows[0];
            DateTime today = DateTime.Today;
            int fy = today.Month >= 7 ? today.Year : today.Year - 1;
            litFy.Text = fy + "-" + ((fy + 1) % 100).ToString("00");

            decimal thisFy = Convert.ToDecimal(k["ThisFY"]), lastFy = Convert.ToDecimal(k["LastFY"]);
            var sb = new System.Text.StringBuilder("<div class=\"ins-kpis\">");
            sb.Append(Kpi("Donated this fiscal year", Rs(thisFy), "last fiscal year: " + Rs(lastFy), "good"));
            sb.Append(Kpi("Donated this month", Rs(Convert.ToDecimal(k["ThisMonth"])), today.ToString("MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture)));
            sb.Append(Kpi("Receipts this fiscal year", Convert.ToInt32(k["ReceiptsFY"]).ToString("N0"), Convert.ToInt32(k["DonorsFY"]).ToString("N0") + " member donor(s)"));
            sb.Append(Kpi("Members with fee dues", Convert.ToInt32(k["MembersWithDues"]).ToString("N0"), "active Member-type members", "bad"));
            sb.Append(Kpi("Total fee dues", Rs(Convert.ToDecimal(k["TotalDues"])), "unpaid monthly fee", "bad"));
            sb.Append("</div>");
            litInsightKpis.Text = sb.ToString();

            var nature = new System.Collections.Generic.Dictionary<string, object>
            {
                { "labels", ds.Tables[1].Rows.Cast<DataRow>().Select(r => Convert.ToString(r["Nature"])).ToList() },
                { "values", ds.Tables[1].Rows.Cast<DataRow>().Select(r => Convert.ToDecimal(r["Total"])).ToList() }
            };
            var months = new System.Collections.Generic.Dictionary<string, object>
            {
                { "labels", ds.Tables[2].Rows.Cast<DataRow>().Select(r => Convert.ToDateTime(r["MonthStart"]).ToString("MMM-yy", System.Globalization.CultureInfo.InvariantCulture)).ToList() },
                { "fee", ds.Tables[2].Rows.Cast<DataRow>().Select(r => Convert.ToDecimal(r["FeePaid"])).ToList() },
                { "other", ds.Tables[2].Rows.Cast<DataRow>().Select(r => Convert.ToDecimal(r["OtherPaid"])).ToList() }
            };
            var donors = new System.Collections.Generic.Dictionary<string, object>
            {
                { "labels", ds.Tables[3].Rows.Cast<DataRow>().Select(r => Convert.ToString(r["MemberName"]) + " (" + Convert.ToString(r["MemberShipNo"]) + ")").ToList() },
                { "values", ds.Tables[3].Rows.Cast<DataRow>().Select(r => Convert.ToDecimal(r["Total"])).ToList() },
                { "ids", ds.Tables[3].Rows.Cast<DataRow>().Select(r => Convert.ToInt32(r["memberId"])).ToList() }
            };
            var dues = new System.Collections.Generic.Dictionary<string, object>
            {
                { "labels", ds.Tables[4].Rows.Cast<DataRow>().Select(r => Convert.ToString(r["MemberName"]) + " (" + Convert.ToString(r["MemberShipNo"]) + ")").ToList() },
                { "values", ds.Tables[4].Rows.Cast<DataRow>().Select(r => Convert.ToDecimal(r["Dues"])).ToList() },
                { "ids", ds.Tables[4].Rows.Cast<DataRow>().Select(r => Convert.ToInt32(r["memberId"])).ToList() }
            };

            var data = new System.Collections.Generic.Dictionary<string, object> { { "nature", nature }, { "months", months }, { "donors", donors }, { "dues", dues } };
            string json = new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(data).Replace("</", "<\\/");
            ClientScript.RegisterStartupScript(GetType(), "dbDrawNow", "dbDraw(" + json + ");", true);
        }
        catch (Exception ex)
        {
            pnlInsights.Visible = false;
            System.Diagnostics.Debug.WriteLine("Dashboard insights failed: " + ex.Message);
        }
    }

    // ------------------------------------------------------------ loan insights (roles with the Loan Register)

    private const int FollowUpMonths = 3;       // a running loan with nothing recovered for this long needs a follow-up
    private const int FollowUpRows = 15;

    private bool MayOpenLoans()
    {
        var role = new clsRoleType { RoleId = Convert.ToString(Session["RoleId"]), CompanyID = Convert.ToString(Session["CompanyId"]) };
        var ds = new DataSet();
        return role.GetRole(ref ds) && ds.Tables.Count > 0 && ds.Tables[0].Rows.Cast<DataRow>()
            .Any(r => string.Equals(Convert.ToString(r["ForMenu"]).Trim(), "LoanRegister.aspx", StringComparison.OrdinalIgnoreCase));
    }

    // The day the 3 months count from: the last recovery, or the last amount paid out, or a later agreed start of the recovery
    private static DateTime? QuietSince(DataRow r)
    {
        DateTime? last = null;
        foreach (string column in new[] { "LastReceived", "LastPaid", "RecoveryStartingMonth" })
            if (r[column] != DBNull.Value && (last == null || Convert.ToDateTime(r[column]) > last))
                last = Convert.ToDateTime(r[column]);
        return last;
    }

    // Loan Register list (sp_Loan_Register_List) and the monthly report (sp_Loan_Report_Monthly): the same figures as those pages
    private void BindLoanInsights()
    {
        try
        {
            if (!MayOpenLoans()) return;        // the panel stays hidden

            string company = Session["CompanyId"]?.ToString();
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            DateTime today = DateTime.Today, month = new DateTime(today.Year, today.Month, 1), from = month.AddMonths(-11);
            DataSet loanSet = new DataSet(), monthSet = new DataSet();

            if (!new clsLoanRegister { CompanyID = company }.List(ref loanSet) || loanSet.Tables.Count == 0 ||
                !new clsLoanRegister { CompanyID = company }.Monthly(from, month.AddMonths(1).AddDays(-1), ref monthSet) || monthSet.Tables.Count == 0)
                return;

            var running = loanSet.Tables[0].Rows.Cast<DataRow>().Where(r => Convert.ToString(r["LoanStatus"]) == "Running").ToList();
            var byMonth = monthSet.Tables[0].Rows.Cast<DataRow>().Where(r => r["MonthStart"] != DBNull.Value).ToList();
            Func<DateTime, string, decimal> sum = (m, column) =>
                byMonth.Where(r => Convert.ToDateTime(r["MonthStart"]) == m).Sum(r => Convert.ToDecimal(r[column]));

            DateTime limit = today.AddMonths(-FollowUpMonths);
            var quiet = running.Select(r => new { Row = r, Since = QuietSince(r) })
                               .Where(x => x.Since == null || x.Since.Value <= limit)
                               .OrderBy(x => x.Row["LastReceived"] == DBNull.Value ? DateTime.MinValue : Convert.ToDateTime(x.Row["LastReceived"])).ToList();

            decimal recovered = sum(month, "Received");
            var sb = new System.Text.StringBuilder("<div class=\"ins-kpis\">");
            sb.Append(Kpi("Total outstanding", Rs(running.Sum(r => Convert.ToDecimal(r["Balance"]))), "still to be recovered"));
            sb.Append(Kpi("Running loans", running.Count.ToString("N0"), loanSet.Tables[0].Rows.Count.ToString("N0") + " loans in the register"));
            sb.Append(Kpi("Recovered this month", Rs(recovered), "last month: " + Rs(sum(month.AddMonths(-1), "Received")), "good"));
            sb.Append(Kpi("Not paying", quiet.Count.ToString("N0"), Rs(quiet.Sum(x => Convert.ToDecimal(x.Row["Balance"]))) + ", " + FollowUpMonths + " months or more", quiet.Count > 0 ? "bad" : "good"));
            sb.Append("</div>");
            litLoanKpis.Text = sb.ToString();

            // follow-up list: the name only for the Admin, other roles see the serial number
            bool admin = Convert.ToString(Session["RoleId"]) == "1";
            Func<object, string> enc = v => System.Web.HttpUtility.HtmlEncode(Convert.ToString(v));
            Func<object, string> day = v => v == DBNull.Value ? "never" : Convert.ToDateTime(v).ToString("dd-MMM-yyyy", inv);
            var list = new System.Text.StringBuilder();

            if (quiet.Count == 0)
                list.Append("<div class=\"text-muted small\">Every running loan has a recovery in the last " + FollowUpMonths + " months.</div>");
            else
            {
                list.Append("<table class=\"table table-sm table-hover table-bordered mb-1\"><thead><tr><th>S #</th>" + (admin ? "<th>Borrower</th>" : "") +
                            "<th>Category</th><th class=\"n\">Balance (Rs.)</th><th>Last recovery</th><th></th></tr></thead><tbody>");
                foreach (var x in quiet.Take(FollowUpRows))
                {
                    DataRow r = x.Row;
                    list.Append("<tr><td>" + enc(r["LoanSerialNo"]) + "</td>" + (admin ? "<td>" + enc(r["Borrower"]) + "</td>" : "") +
                                "<td>" + enc(r["LoanCategory"]) + "</td><td class=\"n fw-semibold\">" + Convert.ToDecimal(r["Balance"]).ToString("N0", inv) +
                                "</td><td>" + day(r["LastReceived"]) + "</td><td class=\"n\"><a href=\"MemberLoanPaymentManage.aspx?lid=" + enc(r["LoanApprovalID"]) +
                                "&amp;id=" + enc(r["MemberID"]) + "&amp;from=reg\" class=\"btn btn-outline-primary btn-sm ln-btn\" title=\"Payments and recoveries of this loan\"><i class=\"bi bi-eye me-1\"></i> View loan</a></td></tr>");
                }
                list.Append("</tbody></table>");
                if (quiet.Count > FollowUpRows)
                    list.Append("<div class=\"text-muted small\">and " + (quiet.Count - FollowUpRows) + " more in the Loan Register</div>");
            }
            litLoanFollow.Text = list.ToString();

            var cats = running.GroupBy(r => Convert.ToString(r["LoanCategory"]))
                              .Select(g => new { g.Key, Total = g.Sum(r => Convert.ToDecimal(r["Balance"])) }).OrderByDescending(g => g.Total).ToList();
            var months = Enumerable.Range(0, 12).Select(i => from.AddMonths(i)).ToList();

            var data = new System.Collections.Generic.Dictionary<string, object>
            {
                { "cats", new System.Collections.Generic.Dictionary<string, object>
                    { { "labels", cats.Select(c => c.Key == "H.E." ? "Higher Education" : c.Key).ToList() }, { "values", cats.Select(c => c.Total).ToList() } } },
                { "months", new System.Collections.Generic.Dictionary<string, object>
                    { { "labels", months.Select(m => m.ToString("MMM-yy", inv)).ToList() },
                      { "paid", months.Select(m => sum(m, "Paid")).ToList() }, { "received", months.Select(m => sum(m, "Received")).ToList() } } }
            };
            string json = new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(data).Replace("</", "<\\/");
            pnlLoanInsights.Visible = true;
            ClientScript.RegisterStartupScript(GetType(), "lnDrawNow", "lnDraw(" + json + ");", true);
        }
        catch (Exception ex)
        {
            pnlLoanInsights.Visible = false;
            System.Diagnostics.Debug.WriteLine("Dashboard loan insights failed: " + ex.Message);
        }
    }

    protected void btnUpdateInfo_Click(object sender, EventArgs e)
    {
        Response.Redirect("MemberUpdateInformation.aspx");
    }

    protected void btnPasskeys_Click(object sender, EventArgs e)
    {
        Response.Redirect("Passkeys.aspx");
    }

    protected void btnIdCard_Click(object sender, EventArgs e)
    {
        Response.Redirect("MemberIdCard.aspx");
    }

    protected void btnNewsletter_Click(object sender, EventArgs e)
    {
        Response.Redirect("Newsletter.aspx");
    }

    protected void btnAdminNewsletter_Click(object sender, EventArgs e)
    {
        Response.Redirect("Newsletter.aspx");
    }

    protected void btnAdminFinancials_Click(object sender, EventArgs e)
    {
        Response.Redirect("FinancialStatistics.aspx");
    }


    protected void btnFinancials_Click(object sender, EventArgs e)
    {
        Response.Redirect("FinancialStatistics.aspx");
    }

    protected void btnApprovePayment_Click(object sender, EventArgs e)
    {
        Response.Redirect("TransactionHistory.aspx");
    }

    protected void btnApprovePublicPayment_Click(object sender, EventArgs e)
    {
        Response.Redirect("PublicTransactionHistory.aspx");
    }

    protected void btnMemberList_Click(object sender, EventArgs e)
    {
        Response.Redirect("MemberList.aspx");
    }

    protected void btnMemberDonationHistory_Click(object sender, EventArgs e)
    {
        Response.Redirect("MemberDonationHistory.aspx");
    }

    protected void btnEmailHistory_Click(object sender, EventArgs e)
    {
        Response.Redirect("EmailHistory.aspx");
    }

    protected void btnWhatsAppHistory_Click(object sender, EventArgs e)
    {
        Response.Redirect("WhatsAppHistory.aspx");
    }

    protected void btnVouchers_Click(object sender, EventArgs e)
    {
        Response.Redirect("VouchersList.aspx");
    }

    protected void btnLoanRegister_Click(object sender, EventArgs e)
    {
        Response.Redirect("LoanRegister.aspx");
    }

    protected void btnLoanReports_Click(object sender, EventArgs e)
    {
        Response.Redirect("LoanReports.aspx");
    }

    protected void btnCheckNewUpdates_Click(object sender, EventArgs e)
    {
        Response.Redirect("MemberListTemp.aspx");
    }

    protected void btnNewRequest_Click(object sender, EventArgs e)
    {
        Response.Redirect("MemberListNew.aspx");
    }

    protected void btnOver18_Click(object sender, EventArgs e)
    {
        Response.Redirect("MemberEighteen.aspx");
    }



    /// <summary>Runs a count SP and returns the first cell as text. Never throws.</summary>
    private string SafeCount(string spName)
    {
        try
        {
            DataTable dt = DBHelper.ExecSP_DataTable(spName);
            if (dt != null && dt.Rows.Count > 0 && dt.Columns.Count > 0)
                return DBHelper.SafeInt(dt.Rows[0][0]).ToString();
            return "0";
        }
        catch
        {
            return "0";
        }
    }
}