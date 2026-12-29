using System;
using System.Data;
using System.Globalization;
using System.Web.SessionState;

// The fiscal year a user works in. At login the year marked Active (Fiscal Year screen) is used; the user can switch to
// another year in Setup -> Working Fiscal Year (Admin/WorkingFiscalYear.aspx). The choice lasts for that login only:
// the next login starts on the active year again.
// Session keys (read by the reports and by AppSession): ActiveFYID, FYName, FYDateFrom, FYDateTo (yyyy-MM-dd), FYActive.
public static class FiscalYearSession
{
    // the fiscal years of a company (newest first), null when they cannot be loaded
    public static DataTable List(string companyId)
    {
        var fy = new clsFiscalYear { CompanyID = companyId };
        var ds = new DataSet();

        if (!fy.LoadAllRecords(ref ds) || ds.Tables.Count == 0)
            return null;

        DataTable dt = ds.Tables[0];
        dt.DefaultView.Sort = "StartDate DESC";
        return dt.DefaultView.ToTable();
    }

    private static bool IsActive(DataRow r)
    {
        string a = Convert.ToString(r["Active"]);
        return a.Equals("True", StringComparison.OrdinalIgnoreCase) || a == "1";
    }

    // Puts a fiscal year into the session: the chosen one (if it exists), else the year marked Active, else the newest.
    public static bool Apply(HttpSessionState session, string companyId, string chosenId = null)
    {
        return ApplyCore((k, v) => session[k] = v, companyId, chosenId);
    }

    public static bool Apply(IHttpSessionState session, string companyId, string chosenId = null)
    {
        return ApplyCore((k, v) => session[k] = v, companyId, chosenId);
    }

    private static bool ApplyCore(Action<string, object> set, string companyId, string chosenId)
    {
        DataTable dt = List(companyId);

        if (dt == null || dt.Rows.Count == 0)
            return false;

        DataRow pick = null;

        if (!string.IsNullOrWhiteSpace(chosenId))
            foreach (DataRow r in dt.Rows)
                if (Convert.ToString(r["FiscalYearId"]) == chosenId.Trim()) { pick = r; break; }

        if (pick == null)
            foreach (DataRow r in dt.Rows)          // newest first: the latest Active year wins
                if (IsActive(r)) { pick = r; break; }

        if (pick == null)
            pick = dt.Rows[0];

        set("ActiveFYID", Convert.ToString(pick["FiscalYearId"]));
        set("ActiveFiscalYearId", Convert.ToString(pick["FiscalYearId"]));
        set("FYName", Convert.ToString(pick["YearName"]));
        set("FYDateFrom", Convert.ToDateTime(pick["StartDate"]).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        set("FYDateTo", Convert.ToDateTime(pick["EndDate"]).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        set("FYActive", IsActive(pick) ? "True" : "False");

        return true;
    }

    // A fiscal year is OPEN when it is marked Active; every other year is CLOSED (its data cannot be changed).
    // If no year of the company is marked Active, the newest one counts as open. Same rule as dbo.fnFiscalYearIsOpen.
    public static bool IsOpen(string companyId, string fiscalYearId)
    {
        DataTable dt = List(companyId);

        if (dt == null || dt.Rows.Count == 0 || string.IsNullOrWhiteSpace(fiscalYearId))
            return false;

        bool anyActive = false;
        bool chosenActive = false;

        foreach (DataRow r in dt.Rows)
            if (IsActive(r))
            {
                anyActive = true;

                if (Convert.ToString(r["FiscalYearId"]) == fiscalYearId.Trim())
                    chosenActive = true;
            }

        if (chosenActive)
            return true;

        // newest year (List is newest first) when nothing is marked Active
        return !anyActive && Convert.ToString(dt.Rows[0]["FiscalYearId"]) == fiscalYearId.Trim();
    }
    // The date ranges of the CLOSED fiscal years of a company (a year that is not open: nothing dated in it may be added, changed or deleted).
    public static System.Collections.Generic.List<DateTime[]> ClosedRanges(string companyId)
    {
        var ranges = new System.Collections.Generic.List<DateTime[]>();
        DataTable dt = List(companyId);

        if (dt == null)
            return ranges;

        // same rule as IsOpen (one query): open = marked Active, or the newest year when none is marked Active
        bool anyActive = false;
        foreach (DataRow r in dt.Rows)
            if (IsActive(r)) anyActive = true;

        for (int i = 0; i < dt.Rows.Count; i++)
        {
            DataRow r = dt.Rows[i];
            bool open = IsActive(r) || (!anyActive && i == 0);

            if (!open)
                ranges.Add(new[] { Convert.ToDateTime(r["StartDate"]).Date, Convert.ToDateTime(r["EndDate"]).Date });
        }

        return ranges;
    }

    public static bool InAnyRange(System.Collections.Generic.List<DateTime[]> ranges, DateTime date)
    {
        foreach (DateTime[] r in ranges)
            if (date.Date >= r[0] && date.Date <= r[1])
                return true;

        return false;
    }

    // true when the date is inside a closed fiscal year
    public static bool IsDateInClosedYear(string companyId, DateTime date)
    {
        return InAnyRange(ClosedRanges(companyId), date);
    }

    public const string ClosedYearMessage = "This date is in a closed fiscal year: records of a closed year can only be viewed.";

    // A session that has no working year yet (for example a login made before this was added) gets the active year.
    public static void EnsureSet(HttpSessionState session)
    {
        EnsureCore(Convert.ToString(session["ActiveFYID"]), Convert.ToString(session["CompanyId"]), (k, v) => session[k] = v);
    }

    public static void EnsureSet(IHttpSessionState session)
    {
        EnsureCore(Convert.ToString(session["ActiveFYID"]), Convert.ToString(session["CompanyId"]), (k, v) => session[k] = v);
    }

    private static void EnsureCore(string id, string company, Action<string, object> set)
    {
        if ((string.IsNullOrWhiteSpace(id) || id == "0") && !string.IsNullOrWhiteSpace(company))
            ApplyCore(set, company, null);
    }
}