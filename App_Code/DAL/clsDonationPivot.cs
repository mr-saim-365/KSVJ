using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;

// Donation Pivot (Accounts menu): donations received by nature of payment (rows) and month (columns) for a period, all members or one member.
// The page calls this class, the class calls the stored procedure (SQL/donation_pivot.sql):
//   sp_Donation_Pivot   1 amount per nature and month (locked receipts), 2 the member when one member was asked for
// BuildReport turns the rows into a report (the ReportKit model: screen, print, PDF and Excel through clsExcelExport).
public class clsDonationPivot : cls_Database
{
    public string CompanyId { get; set; }
    public string MemberId { get; set; }
    public string MemberShipNo { get; set; }

    public const int MaxMonths = 36;

    public bool Load(DateTime from, DateTime to, ref DataSet ds)
    {
        try
        {
            return GetDataSet(ref ds, "exec sp_Donation_Pivot"
                + " @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                + ",@DateFrom=" + modGeneral.gFixQuotes(from.ToString("yyyy-MM-dd"))
                + ",@DateTo=" + modGeneral.gFixQuotes(to.ToString("yyyy-MM-dd"))
                + ",@MemberID=" + modGeneral.gFixQuotes(MemberId)
                + ",@MemberShipNo=" + modGeneral.gFixQuotes(MemberShipNo));
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }

    // The months of the period, first of each month ("Jul-26" ...)
    public static List<DateTime> Months(DateTime from, DateTime to)
    {
        var list = new List<DateTime>();
        var m = new DateTime(from.Year, from.Month, 1);

        while (m <= to)
        {
            list.Add(m);
            m = m.AddMonths(1);
        }

        return list;
    }

    // Rows: "Monthly fee" (always shown), then every other nature that has a receipt in the period with a sub-total, then the grand total.
    // Columns: the nature, one column per month, the total. A month without a receipt is left empty.
    public static RkReport BuildReport(DataSet ds, DateTime from, DateTime to, string memberLine)
    {
        List<DateTime> months = Months(from, to);
        DataTable data = ds.Tables[0];
        int n = months.Count;

        var cols = new List<RkColumn> { new RkColumn("Nature", "Nature of payment", "text", "28") };

        foreach (DateTime m in months)
            cols.Add(new RkColumn("M" + m.ToString("yyyyMM", CultureInfo.InvariantCulture), m.ToString("MMM-yy", CultureInfo.InvariantCulture), "num", "12"));

        cols.Add(new RkColumn("Total", "Total", "num", "14"));

        var rep = new RkReport { Title = "Donation Pivot", Columns = cols.ToArray(), Landscape = true, SheetName = "Donation Pivot", PhoneCards = false };     // 14 month columns: keep the table (it scrolls)
        rep.Lines.Add("Kathiawar Sunni Vohra Jamat");
        rep.Lines.Add("Donations received (locked receipts)   |   Period: " + from.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture) + " to " + to.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture)
                      + (string.IsNullOrEmpty(memberLine) ? "" : "   |   Member: " + memberLine));

        // nature -> month -> amount (the fee nature is SupportID 21)
        var feeRows = data.AsEnumerable().Where(r => Convert.ToInt32(r["IsFee"]) == 1).ToList();
        var other = data.AsEnumerable().Where(r => Convert.ToInt32(r["IsFee"]) == 0)
                        .GroupBy(r => Convert.ToInt32(r["SupportID"])).OrderBy(g => Convert.ToString(g.First()["Nature"]), StringComparer.OrdinalIgnoreCase).ToList();

        var grand = new decimal[n + 1];
        var otherSum = new decimal[n + 1];

        Func<IEnumerable<DataRow>, string, decimal[], object[]> rowOf = (rows, label, addTo) =>
        {
            var cells = new object[n + 2];
            cells[0] = label;
            decimal total = 0;

            foreach (DataRow r in rows)
            {
                int idx = months.IndexOf(Convert.ToDateTime(r["MonthStart"]));

                if (idx < 0)
                    continue;

                decimal v = Convert.ToDecimal(r["Amount"]);
                cells[idx + 1] = (cells[idx + 1] == null ? 0m : (decimal)cells[idx + 1]) + v;
                total += v;
                addTo[idx] += v;
            }

            cells[n + 1] = total;
            addTo[n] += total;
            return cells;
        };

        // monthly fee
        rep.Rows.Add(new RkRow { Kind = "group", Label = "Monthly fee" });
        rep.Rows.Add(new RkRow { Kind = "data", Cells = rowOf(feeRows, feeRows.Count > 0 ? Convert.ToString(feeRows[0]["Nature"]) : "Monthly Donation", grand) });

        // other donations, a row per nature
        if (other.Count > 0)
        {
            rep.Rows.Add(new RkRow { Kind = "group", Label = "Other donations" });

            foreach (var g in other)
            {
                rep.Rows.Add(new RkRow { Kind = "data", Cells = rowOf(g, Convert.ToString(g.First()["Nature"]), otherSum) });
            }

            var sub = new object[n + 2];
            sub[0] = null;

            for (int i = 0; i <= n; i++)
            {
                sub[i + 1] = otherSum[i];
                grand[i] += otherSum[i];
            }

            rep.Rows.Add(new RkRow { Kind = "subtotal", Label = "Total other donations", Cells = sub });
        }

        var tot = new object[n + 2];

        for (int i = 0; i <= n; i++)
            tot[i + 1] = grand[i];

        rep.Rows.Add(new RkRow { Kind = "total", Label = "Grand total", Cells = tot });

        return rep;
    }
}
