using System;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web.UI.WebControls;

public partial class OnlineUsersPage : SuperUserPage
{
    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsPostBack) return;

        txtFrom.Text = DateTime.Today.AddDays(-6).ToString("yyyy-MM-dd");
        txtTo.Text = DateTime.Today.ToString("yyyy-MM-dd");
        Bind();
    }

    private void Bind()
    {
        if (pnlHistory.Visible) BindHistory();
        else BindOnline();
    }

    private void BindOnline()
    {
        clsSignIns.Sweep(Session.Timeout);
        var list = clsSignIns.Online.Values.OrderByDescending(x => x.LastSeenAt).ToList();
        rptOnline.DataSource = list;
        rptOnline.DataBind();

        int active = list.Count(x => x.IdleMinutes < 5);
        litSummary.Text = list.Select(x => x.UserId).Distinct().Count() + " user(s) signed in &middot; " + list.Count + " session(s) &middot; " +
                          active + " active &middot; as of " + DateTime.Now.ToString("HH:mm:ss");
    }

    private void BindHistory()
    {
        DateTime from = ReadDate(txtFrom, DateTime.Today.AddDays(-6));
        DateTime to = ReadDate(txtTo, DateTime.Today);
        if (to < from) { DateTime swap = from; from = to; to = swap; }

        var obj = new clsSignIns();
        DataSet ds = new DataSet();
        if (!obj.History(ref ds, from, to.AddDays(1), txtSearch.Text, chkDeleted.Checked)) { Toast("error", obj.ErrMessage); return; }

        DataTable rows = ds.Tables[0];
        rptHistory.DataSource = rows;
        rptHistory.DataBind();
        litHistory.Text = rows.Rows.Count + " sign-in(s) &middot; " + rows.Rows.Cast<DataRow>().Select(r => Convert.ToString(r["UserId"])).Distinct().Count() +
                          " user(s) &middot; " + from.ToString("dd-MMM") + " to " + to.ToString("dd-MMM-yyyy");
    }

    private static DateTime ReadDate(TextBox box, DateTime otherwise)
    {
        DateTime value;
        return DateTime.TryParseExact(box.Text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out value) ? value : otherwise;
    }

    private void ShowTab(bool history)
    {
        pnlHistory.Visible = history;
        pnlNow.Visible = !history;
        tabHistory.CssClass = history ? "nav-link active" : "nav-link";
        tabNow.CssClass = history ? "nav-link" : "nav-link active";
        Bind();
    }

    protected void tabNow_Click(object sender, EventArgs e) { ShowTab(false); }
    protected void tabHistory_Click(object sender, EventArgs e) { ShowTab(true); }
    protected void btnRefresh_Click(object sender, EventArgs e) { Bind(); }
    protected void btnShow_Click(object sender, EventArgs e) { BindHistory(); }

    protected void rptOnline_ItemCommand(object sender, RepeaterCommandEventArgs e)
    {
        OnlineEntry entry;
        string key = Convert.ToString(e.CommandArgument);

        if (e.CommandName == "Kick" && key != Session.SessionID && clsSignIns.Online.TryGetValue(key, out entry))
        {
            entry.SignOutRequested = true;      // applied on that user's next click
            Toast("success", entry.UserName + " will be signed out on their next click.");
        }

        BindOnline();
    }

    protected void rptHistory_ItemCommand(object sender, RepeaterCommandEventArgs e)
    {
        long id;
        if (long.TryParse(Convert.ToString(e.CommandArgument), out id) && (e.CommandName == "del" || e.CommandName == "restore"))
        {
            clsSignIns.SetDeleted(id, e.CommandName == "del", Convert.ToString(Session["UserName"]));
            Toast("success", e.CommandName == "del" ? "Record deleted (hidden)." : "Record restored.");
        }

        BindHistory();
    }

    protected static string NameOf(object fullName, object userName)
    {
        string name = Convert.ToString(fullName);
        return name.Trim().Length > 0 ? name : Convert.ToString(userName);
    }

    protected static string DotCss(int idleMinutes)
    {
        return idleMinutes < 5 ? "on" : idleMinutes < 30 ? "idle" : "away";
    }

    protected static string Duration(object signedIn, object signedOut)
    {
        TimeSpan t = (signedOut == DBNull.Value ? DateTime.Now : (DateTime)signedOut) - (DateTime)signedIn;
        if (t.TotalMinutes < 1) return "under 1 min";
        if (t.TotalHours < 1) return (int)t.TotalMinutes + " min";
        return t.TotalDays < 1 ? (int)t.TotalHours + "h " + t.Minutes + "m" : (int)t.TotalDays + "d " + t.Hours + "h";
    }
}