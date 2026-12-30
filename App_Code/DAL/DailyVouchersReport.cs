using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;

// Daily Vouchers - Nature Wise (Reports -> Accounts). Data: dbo.Account_Daily_Vouchers_Nature (SQL/daily_vouchers_nature.sql).
// Detail = every voucher line of the days, grouped "date - nature" with sub-totals; Summary = per day and nature: vouchers, debit, credit.
public class clsDailyVouchers : cls_Database
{
    public bool Load(string companyId, DateTime from, DateTime to, string nature, bool postedOnly, ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Account_Daily_Vouchers_Nature"
                        + " @CompanyID=" + modGeneral.gFixQuotes(companyId)
                        + ", @DateFrom='" + from.ToString(modGeneral.SQLSHORTDATEFORMAT) + "'"
                        + ", @DateTo='" + to.ToString(modGeneral.SQLSHORTDATEFORMAT) + "'"
                        + ", @Nature=" + modGeneral.gFixQuotes(nature)
                        + ", @PostedOnly=" + (postedOnly ? "1" : "0");

            return GetDataSet(ref rs, sSQL);
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            CloseDatabase();
        }
    }
}

public static class DailyVouchersReport
{
    private static string D(DateTime d) { return d.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture); }

    // the data for the filters; null + message when there is nothing to show
    public static DataTable Load(string companyId, DateTime from, DateTime to, string nature, bool postedOnly, out string message, out string kind)
    {
        message = null;
        kind = "info";

        if (from > to)
        {
            message = "Date From is after Date To.";
            kind = "warning";
            return null;
        }

        var svc = new clsDailyVouchers();
        var ds = new DataSet();

        if (!svc.Load(companyId, from, to, nature, postedOnly, ref ds) || ds.Tables.Count == 0)
        {
            message = string.IsNullOrEmpty(svc.ErrMessage) ? "Unable to load the vouchers." : svc.ErrMessage;
            kind = "danger";
            return null;
        }

        if (ds.Tables[0].Rows.Count == 0)
        {
            message = "No " + (postedOnly ? "posted " : "") + "vouchers in this period.";
            return null;
        }

        return ds.Tables[0];
    }

    private static List<string> Lines(string subtitle, DateTime from, DateTime to, string natureText, bool postedOnly, string tail)
    {
        return new List<string>
        {
            "Kathiawar Sunni Vohra Jamat",
            subtitle + "   |   Period: " + D(from) + " to " + D(to) + "   |   Nature: " + natureText + "   |   " + (postedOnly ? "Posted vouchers" : "Posted and not posted vouchers"),
            tail
        };
    }

    public static RkReport Detail(DataTable data, DateTime from, DateTime to, string natureText, bool postedOnly)
    {
        DataTable dt = data.Copy();
        dt.Columns.Add("Status", typeof(string));

        foreach (DataRow r in dt.Rows)
            r["Status"] = Convert.ToBoolean(r["IsPost"]) ? "Posted" : "Not posted";

        int vouchers = dt.AsEnumerable().Select(r => Convert.ToString(r["VoucherId"])).Distinct().Count();

        var cols = new[]
        {
            new RkColumn("VoucherId", "Voucher #", "text", "10", true),
            new RkColumn("VoucherType", "Type", "text", "6", true),
            new RkColumn("AccountID", "Account ID", "text", "16", true),
            new RkColumn("AccountTitle", "Account Title", "text", "34"),
            new RkColumn("Narration", "Narration", "text", "50"),
            new RkColumn("Status", "Status", "text", "11", true),
            new RkColumn("Debit", "Debit", "num", "15"),
            new RkColumn("Credit", "Credit", "num", "15")
        };

        RkReport rep = ReportKit.Build("Daily Vouchers - Nature Wise", Lines("Detail", from, to, natureText, postedOnly,
                                       vouchers + " vouchers, " + dt.Rows.Count + " lines"),
                                       dt, cols, "GroupName", new[] { "Debit", "Credit" }, "", "Grand total", true);
        rep.SheetName = "Daily Vouchers";
        return rep;
    }

    public static RkReport Summary(DataTable data, DateTime from, DateTime to, string natureText, bool postedOnly)
    {
        var sum = new DataTable();
        sum.Columns.Add("Day", typeof(string));
        sum.Columns.Add("Nature", typeof(string));
        sum.Columns.Add("Vouchers", typeof(int));
        sum.Columns.Add("Debit", typeof(decimal));
        sum.Columns.Add("Credit", typeof(decimal));

        // rows arrive ordered by date, then nature
        foreach (var g in data.AsEnumerable().GroupBy(r => new { Date = Convert.ToDateTime(r["VoucherDate"]).Date, Nature = Convert.ToString(r["Nature"]) }))
            sum.Rows.Add(D(g.Key.Date), g.Key.Nature, g.Select(r => Convert.ToString(r["VoucherId"])).Distinct().Count(),
                         g.Sum(r => Convert.ToDecimal(r["Debit"])), g.Sum(r => Convert.ToDecimal(r["Credit"])));

        var cols = new[]
        {
            new RkColumn("Nature", "Nature", "text", "20"),
            new RkColumn("Vouchers", "Vouchers", "int", "10"),
            new RkColumn("Debit", "Debit", "num", "16"),
            new RkColumn("Credit", "Credit", "num", "16")
        };

        RkReport rep = ReportKit.Build("Daily Vouchers - Nature Wise (summary)", Lines("Summary", from, to, natureText, postedOnly,
                                       "A voucher counts once in every nature it has a line in"),
                                       sum, cols, "Day", new[] { "Debit", "Credit" }, "", "Grand total", false);
        rep.SheetName = "Summary";
        return rep;
    }
}
