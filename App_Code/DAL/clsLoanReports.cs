using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;

// Loan Reports (the sheets of Loan.xlsx as reports; ReportKit model: screen, print, PDF and Excel through clsExcelExport).
//   Issued      loan paid to the borrower month by month (sheet "Loan Issued")
//   Received    installments received month by month (sheet "Loan Rcvd")
//   Position    loan, received, balance, last receipt per borrower, sub-total per category (sheet "Final Loan Position")
//   Guarantors  borrower, contact, both guarantors, status, bond paper, advance cheques (sheet "Guarantors")
//   Detail      one borrower: paid and received per month for every fiscal year + guarantors (sheet "P. Out")
// Rows come from clsLoanRegister (sp_Loan_Register_List, sp_Loan_Report_Monthly).
public static class clsLoanReports
{
    public const int MaxMonths = 72;
    private const string Jamat = "Kathiawar Sunni Vohra Jamat";
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private static decimal Dec(object v)
    {
        return v == null || v == DBNull.Value ? 0m : Convert.ToDecimal(v);
    }

    private static string Str(DataRow r, string col)
    {
        return r.Table.Columns.Contains(col) && r[col] != DBNull.Value ? Convert.ToString(r[col]).Trim() : "";
    }

    private static int? SerialOf(DataRow r)
    {
        return r["LoanSerialNo"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["LoanSerialNo"]);
    }

    private static string MonthText(object d)
    {
        return d == null || d == DBNull.Value ? "" : Convert.ToDateTime(d).ToString("MMM-yyyy", Inv);
    }

    public static List<DateTime> Months(DateTime from, DateTime to)
    {
        var list = new List<DateTime>();

        for (var m = new DateTime(from.Year, from.Month, 1); m <= to; m = m.AddMonths(1))
            list.Add(m);

        return list;
    }

    // the category order of the sheets: Staff, H.E., Member, Wasahat, then anything else
    private static int CategoryOrder(string c)
    {
        int i = Array.IndexOf(clsLoanRegister.Categories, c);
        return i < 0 ? 99 : i;
    }

    private static string CategoryTitle(string c)
    {
        switch (c)
        {
            case "Staff": return "Staff Loan";
            case "H.E.": return "Higher Education Loan";
            case "Member": return "Member Loan";
            case "Wasahat": return "Wasahat Loan";
            default: return string.IsNullOrEmpty(c) ? "Other Loan" : c + " Loan";
        }
    }

    private static List<IGrouping<string, DataRow>> ByCategory(DataTable loans)
    {
        return loans.AsEnumerable()
                    .GroupBy(r => Str(r, "LoanCategory"))
                    .OrderBy(g => CategoryOrder(g.Key)).ThenBy(g => g.Key)
                    .ToList();
    }

    // Adds group rows, data rows, a sub-total per category and the grand total. numFrom = first column that is summed.
    private static void AddGrouped(RkReport rep, DataTable loans, Func<DataRow, object[]> rowOf, int numFrom, bool skipEmpty = false)
    {
        int n = rep.Columns.Length;
        var grand = new decimal[n];

        foreach (var g in ByCategory(loans))
        {
            var sub = new decimal[n];
            var rows = new List<object[]>();

            foreach (DataRow r in g)
            {
                object[] cells = rowOf(r);

                if (cells == null)
                    continue;

                rows.Add(cells);

                for (int i = numFrom; i < n; i++)
                    if (cells[i] is decimal)
                        sub[i] += (decimal)cells[i];
            }

            if (skipEmpty && rows.Count == 0)
                continue;

            rep.Rows.Add(new RkRow { Kind = "group", Label = CategoryTitle(g.Key) });

            foreach (object[] cells in rows)
                rep.Rows.Add(new RkRow { Kind = "data", Cells = cells });

            var subCells = new object[n];

            for (int i = numFrom; i < n; i++)
            {
                if (rep.Columns[i].Kind == "num")
                    subCells[i] = sub[i];

                grand[i] += sub[i];
            }

            rep.Rows.Add(new RkRow { Kind = "subtotal", Label = "Total " + CategoryTitle(g.Key) + " (" + rows.Count + ")", Cells = subCells });
        }

        var tot = new object[n];

        for (int i = numFrom; i < n; i++)
            if (rep.Columns[i].Kind == "num")
                tot[i] = grand[i];

        rep.Rows.Add(new RkRow { Kind = "total", Label = "Total Loan", Cells = tot });
    }

    private static string FilterLine(string category, string status)
    {
        return "Category: " + (string.IsNullOrEmpty(category) ? "All" : category)
             + "   |   Status: " + (string.IsNullOrEmpty(status) ? "All" : status);
    }

    // ---- Issued / Received: borrower x month ----
    // received = false: loan paid to the borrower (sheet "Loan Issued"); true: installments received (sheet "Loan Rcvd").
    // Opening = balance before the period, Closing = balance at the end of the period. A loan without opening balance
    // and without any entry in the period is not listed.
    public static RkReport BuildMonthly(DataTable loans, DataTable monthly, DateTime from, DateTime to, bool received, string category, string status)
    {
        List<DateTime> months = Months(from, to);
        int n = months.Count;

        var cols = new List<RkColumn>
        {
            new RkColumn("Serial", "S #", "int", "6", true) { PhoneHide = true },
            new RkColumn("Borrower", "Particulars", "text", "28"),
            new RkColumn("Category", "Category", "text", "9", true),
            new RkColumn("Opening", "Opening Bal.", "num", "13")
        };

        foreach (DateTime m in months)
            cols.Add(new RkColumn("M" + m.ToString("yyyyMM", Inv), m.ToString("MMM-yy", Inv), "num", "11"));

        cols.Add(new RkColumn("Total", received ? "Total Rcvd" : "Total Paid", "num", "13"));
        cols.Add(new RkColumn("Closing", "Balance", "num", "13"));

        string title = received ? "Loan Received" : "Loan Issued";
        var rep = new RkReport { Title = title, Columns = cols.ToArray(), Landscape = true, SheetName = title, PhoneCards = false };
        rep.Lines.Add(Jamat);
        rep.Lines.Add((received ? "Loan Status (Installments Rcvd from Borrower)" : "Loan Status (Paid to Borrower)")
                      + "   |   Period: " + from.ToString("dd-MMM-yyyy", Inv) + " to " + to.ToString("dd-MMM-yyyy", Inv));
        rep.Lines.Add(FilterLine(category, status));

        // loan -> opening (paid - received before the period) and month amounts
        var opening = new Dictionary<int, decimal>();
        var amounts = new Dictionary<int, Dictionary<DateTime, decimal[]>>();

        foreach (DataRow r in monthly.Rows)
        {
            int id = Convert.ToInt32(r["LoanApprovalID"]);

            if (r["MonthStart"] == DBNull.Value)
            {
                opening[id] = Dec(r["Paid"]) - Dec(r["Received"]);
                continue;
            }

            Dictionary<DateTime, decimal[]> byMonth;
            if (!amounts.TryGetValue(id, out byMonth))
                amounts[id] = byMonth = new Dictionary<DateTime, decimal[]>();

            byMonth[Convert.ToDateTime(r["MonthStart"])] = new[] { Dec(r["Paid"]), Dec(r["Received"]) };
        }

        AddGrouped(rep, loans, r =>
        {
            int id = Convert.ToInt32(r["LoanApprovalID"]);
            decimal open, paid = 0, rcvd = 0;
            opening.TryGetValue(id, out open);

            Dictionary<DateTime, decimal[]> byMonth;
            amounts.TryGetValue(id, out byMonth);

            if (open == 0 && byMonth == null)
                return null;

            var cells = new object[n + 6];
            cells[0] = SerialOf(r);
            cells[1] = Str(r, "Borrower");
            cells[2] = Str(r, "LoanCategory");
            cells[3] = open;

            if (byMonth != null)
            {
                for (int i = 0; i < n; i++)
                {
                    decimal[] v;

                    if (!byMonth.TryGetValue(months[i], out v))
                        continue;

                    paid += v[0];
                    rcvd += v[1];

                    decimal shown = received ? v[1] : v[0];
                    if (shown != 0)
                        cells[i + 4] = shown;
                }
            }

            cells[n + 4] = received ? rcvd : paid;
            cells[n + 5] = open + paid - rcvd;
            return cells;
        }, 3, true);

        return rep;
    }

    // ---- Final Loan Position ----
    public static RkReport BuildPosition(DataTable loans, string asAt, string category, string status)
    {
        var cols = new[]
        {
            new RkColumn("Serial", "S #", "int", "6", true) { PhoneHide = true },
            new RkColumn("Borrower", "Particulars", "text", "28"),
            new RkColumn("Father", "Father / Husband", "text", "22"),
            new RkColumn("Category", "Category", "text", "9", true),
            new RkColumn("LoanFor", "Loan For", "text", "16"),
            new RkColumn("Paid", "Loan", "num", "14"),
            new RkColumn("Received", "Received", "num", "14"),
            new RkColumn("Balance", "Balance", "num", "14"),
            new RkColumn("LastRcvd", "Last Installment", "text", "13", true),
            new RkColumn("Status", "Status", "text", "10", true)
        };

        var rep = new RkReport { Title = "Final Loan Position", Columns = cols, Landscape = true, SheetName = "Final Loan Position" };
        rep.Lines.Add(Jamat);
        rep.Lines.Add("Loan Status   |   As at: " + (string.IsNullOrEmpty(asAt) ? DateTime.Today.ToString("dd-MMM-yyyy", Inv)
                                                    : DateTime.ParseExact(asAt, "yyyy-MM-dd", Inv).ToString("dd-MMM-yyyy", Inv)));
        rep.Lines.Add(FilterLine(category, status));

        AddGrouped(rep, loans, r => new object[]
        {
            SerialOf(r), Str(r, "Borrower"), Str(r, "FatherName"), Str(r, "LoanCategory"), Str(r, "LoanForName"),
            Dec(r["Paid"]), Dec(r["Received"]), Dec(r["Balance"]),
            Str(r, "LoanStatus") == "Cleared" ? "Cleared" : MonthText(r["LastReceived"]),
            Str(r, "LoanStatus")
        }, 5);

        return rep;
    }

    // ---- Guarantors ----
    public static RkReport BuildGuarantors(DataTable loans, string category, string status)
    {
        var cols = new[]
        {
            new RkColumn("Serial", "S #", "int", "6", true) { PhoneHide = true },
            new RkColumn("Borrower", "Student / Borrower Name", "text", "24"),
            new RkColumn("Father", "Father's / Husband Name", "text", "20"),
            new RkColumn("Contact", "Contacts", "text", "18"),
            new RkColumn("Category", "Catg.", "text", "8", true),
            new RkColumn("G1", "Guarantor", "text", "22"),
            new RkColumn("G1Contact", "Contact", "text", "16"),
            new RkColumn("G2", "Guarantor 2", "text", "22"),
            new RkColumn("G2Contact", "Contact", "text", "16"),
            new RkColumn("CurrentStatus", "Current Status", "text", "18"),
            new RkColumn("Paid", "Given", "num", "13"),
            new RkColumn("Received", "Received", "num", "13"),
            new RkColumn("Balance", "Balance", "num", "13"),
            new RkColumn("Bond", "Bond Paper", "text", "7", true),
            new RkColumn("AdvChq", "Adv Chq.s", "text", "7", true)
        };

        var rep = new RkReport { Title = "Loan Guarantors", Columns = cols, Landscape = true, SheetName = "Guarantors" };
        rep.Lines.Add(Jamat);
        rep.Lines.Add("Borrowers and Guarantors   |   " + FilterLine(category, status));

        var tot = new decimal[3];

        foreach (DataRow r in loans.AsEnumerable().OrderBy(x => SerialOf(x) ?? int.MaxValue).ThenBy(x => Convert.ToInt32(x["LoanApprovalID"])))
        {
            decimal paid = Dec(r["Paid"]), rcvd = Dec(r["Received"]), bal = Dec(r["Balance"]);
            tot[0] += paid; tot[1] += rcvd; tot[2] += bal;

            rep.Rows.Add(new RkRow
            {
                Kind = "data",
                Cells = new object[]
                {
                    SerialOf(r), Str(r, "Borrower"), Str(r, "FatherName"), Str(r, "Contact"), Str(r, "LoanCategory"),
                    Str(r, "Guarantor1Name"), Str(r, "Guarantor1Contact"), Str(r, "Guarantor2Name"), Str(r, "Guarantor2Contact"),
                    Str(r, "CurrentStatus"), paid, rcvd, bal, Str(r, "BondPaper"), Str(r, "AdvanceCheques")
                }
            });
        }

        var cells = new object[cols.Length];
        cells[10] = tot[0]; cells[11] = tot[1]; cells[12] = tot[2];
        rep.Rows.Add(new RkRow { Kind = "total", Label = "Total (" + loans.Rows.Count + ")", Cells = cells });

        return rep;
    }

    // ---- one borrower ("P. Out"): Jul..Jun rows, a Paid / Rcvd pair of columns per fiscal year (July - June) ----
    public static RkReport BuildDetail(DataRow loan, DataTable monthly)
    {
        var data = monthly.AsEnumerable().Where(r => r["MonthStart"] != DBNull.Value).ToList();
        int firstFy = 0, lastFy = 0;

        Func<DateTime, int> fyOf = d => d.Month >= 7 ? d.Year : d.Year - 1;     // fiscal year starting 1 July of that year

        if (data.Count > 0)
        {
            firstFy = data.Min(r => fyOf(Convert.ToDateTime(r["MonthStart"])));
            lastFy = data.Max(r => fyOf(Convert.ToDateTime(r["MonthStart"])));
        }
        else
        {
            firstFy = lastFy = fyOf(DateTime.Today);
        }

        var years = Enumerable.Range(firstFy, lastFy - firstFy + 1).ToList();
        var cols = new List<RkColumn> { new RkColumn("Month", "Month", "text", "12", true) };

        foreach (int y in years)
        {
            string fy = y + "-" + ((y + 1) % 100).ToString("00");
            cols.Add(new RkColumn("P" + y, fy + " Loan Paid", "num", "13"));
            cols.Add(new RkColumn("R" + y, fy + " Loan Rcvd.", "num", "13"));
        }

        string name = Str(loan, "Borrower");
        var rep = new RkReport { Title = "Loan Detail - " + name, Columns = cols.ToArray(), Landscape = years.Count > 3, SheetName = "Loan Detail", PhoneCards = false };
        rep.Lines.Add(Jamat);
        rep.Lines.Add("Loan Detail   |   S # " + Str(loan, "LoanSerialNo") + "   |   " + name
                      + (Str(loan, "FatherName").Length > 0 ? "  (" + Str(loan, "FatherName") + ")" : "")
                      + (Str(loan, "MemberShipNo").Length > 0 ? "   |   Membership # " + Str(loan, "MemberShipNo") : ""));
        rep.Lines.Add("Loan for: " + Str(loan, "LoanCategory") + (Str(loan, "LoanForName").Length > 0 ? " - " + Str(loan, "LoanForName") : "")
                      + "   |   Contact #: " + Str(loan, "Contact"));
        rep.Lines.Add("Loan Amount: " + Dec(loan["Paid"]).ToString("N0", Inv)
                      + "   |   Received Amount: " + Dec(loan["Received"]).ToString("N0", Inv)
                      + "   |   Balance Amount: " + Dec(loan["Balance"]).ToString("N0", Inv)
                      + "   |   Last Installment: " + (Str(loan, "LoanStatus") == "Cleared" ? "Cleared" : MonthText(loan["LastReceived"])));
        rep.Lines.Add("1st Guarantor: " + Str(loan, "Guarantor1Name") + (Str(loan, "Guarantor1Contact").Length > 0 ? " (" + Str(loan, "Guarantor1Contact") + ")" : "")
                      + "   |   2nd Guarantor: " + Str(loan, "Guarantor2Name") + (Str(loan, "Guarantor2Contact").Length > 0 ? " (" + Str(loan, "Guarantor2Contact") + ")" : ""));

        var extra = new List<string>();
        if (Str(loan, "CurrentStatus").Length > 0) extra.Add("Remarks: " + Str(loan, "CurrentStatus"));
        if (Str(loan, "Remarks").Length > 0) extra.Add(Str(loan, "Remarks"));
        if (Str(loan, "BondPaper").Length > 0) extra.Add("Bond paper: " + Str(loan, "BondPaper"));
        if (Str(loan, "AdvanceCheques").Length > 0) extra.Add("Advance cheques: " + Str(loan, "AdvanceCheques"));
        if (Dec(loan["PreviousLoanAmount"]) > 0) extra.Add("Previous loan (settled before Jul-2021): " + Dec(loan["PreviousLoanAmount"]).ToString("N0", Inv));
        if (extra.Count > 0) rep.Lines.Add(string.Join("   |   ", extra));

        var amount = data.ToDictionary(r => Convert.ToDateTime(r["MonthStart"]), r => new[] { Dec(r["Paid"]), Dec(r["Received"]) });
        int nc = cols.Count;
        var tot = new decimal[nc];

        for (int k = 0; k < 12; k++)
        {
            int month = (k + 6) % 12 + 1;     // July .. June
            var cells = new object[nc];
            cells[0] = CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(month);

            for (int j = 0; j < years.Count; j++)
            {
                var d = new DateTime(month >= 7 ? years[j] : years[j] + 1, month, 1);
                decimal[] v;

                if (!amount.TryGetValue(d, out v))
                    continue;

                if (v[0] != 0) cells[1 + j * 2] = v[0];
                if (v[1] != 0) cells[2 + j * 2] = v[1];
                tot[1 + j * 2] += v[0];
                tot[2 + j * 2] += v[1];
            }

            rep.Rows.Add(new RkRow { Kind = "data", Cells = cells });
        }

        var totCells = new object[nc];
        for (int i = 1; i < nc; i++) totCells[i] = tot[i];
        rep.Rows.Add(new RkRow { Kind = "total", Label = "Total", Cells = totCells });

        return rep;
    }

    // ---- every sheet of Loan.xlsx in one workbook (Loan Reports -> "Excel (all sheets)") ----
    // Loan Issued and Loan Rcvd for the period, Final Loan Position as at asAt ("" = today), Guarantors, then one "P. Out" sheet
    // per borrower of the filter (all fiscal years, like the sheet). positionLoans = the loan list as at asAt; monthlyPeriod = sp_Loan_Report_Monthly for the period,
    // monthlyAll = the same for all dates and all loans. A sheet with nothing to show is left out.
    public static List<KeyValuePair<string, RkReport>> BuildAllSheets(DataTable loans, DataTable positionLoans, DataTable monthlyPeriod, DataTable monthlyAll,
                                                                      DateTime from, DateTime to, string asAt, string category, string status)
    {
        var sheets = new List<KeyValuePair<string, RkReport>>();

        RkReport issued = BuildMonthly(loans, monthlyPeriod, from, to, false, category, status);
        if (issued.Rows.Count > 1) sheets.Add(new KeyValuePair<string, RkReport>("Loan Issued", issued));

        RkReport received = BuildMonthly(loans, monthlyPeriod, from, to, true, category, status);
        if (received.Rows.Count > 1) sheets.Add(new KeyValuePair<string, RkReport>("Loan Rcvd", received));

        sheets.Add(new KeyValuePair<string, RkReport>("Final Loan Position", BuildPosition(positionLoans, asAt, category, status)));
        sheets.Add(new KeyValuePair<string, RkReport>("Guarantors", BuildGuarantors(loans, category, status)));

        // P. Out: in serial order, the payments of that loan only (BuildDetail reads every row it is given)
        var byLoan = monthlyAll.AsEnumerable().ToLookup(r => Convert.ToString(r["LoanApprovalID"]));
        var ordered = loans.AsEnumerable()
                           .OrderBy(r => CategoryOrder(Str(r, "LoanCategory")))
                           .ThenBy(r => SerialOf(r) ?? int.MaxValue)
                           .ThenBy(r => Str(r, "Borrower"));

        foreach (DataRow loan in ordered)
        {
            DataTable one = monthlyAll.Clone();
            foreach (DataRow m in byLoan[Convert.ToString(loan["LoanApprovalID"])])
                one.ImportRow(m);

            int? serial = SerialOf(loan);
            string name = "P.Out " + (serial.HasValue ? serial + " " : "") + Str(loan, "Borrower");
            sheets.Add(new KeyValuePair<string, RkReport>(name, BuildDetail(loan, one)));
        }

        return sheets;
    }
}
