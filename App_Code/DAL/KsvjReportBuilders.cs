using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Text.RegularExpressions;

// Builds the KSVJ reports (data -> RkReport) from explicit parameters. The pages (Admin/MemberDuesDetail,
// AccountsLedger, AccountSummary) only read their filters and call these methods; the data comes from the cls classes
// (clsmembers, clsReports) which call the stored procedures.
// Each method returns null and sets "message" (and "kind": info / warning / danger) when there is nothing to show.
public static class KsvjReportBuilders
{


    // ---------------------------------------------------------------- Members List Detail

    public static RkReport MemberList(string companyId, IList<string> typeIds, string typeText, string status, string statusText,
                                      IList<string> familyIds, string familyText, string maritalId, string maritalText,
                                      string bloodId, string bloodText, string memberName, out string message, out string kind, bool moreColumns = false)
    {
        message = null;
        kind = "info";

        var ids = new List<string>();

        if (familyIds != null)
            foreach (string f in familyIds)
                if (!string.IsNullOrEmpty(f) && f != "0")
                    ids.Add(f);

        bool allFamilies = ids.Count == 0;

        if (allFamilies)
            ids.Add("");

        // member types (0 Member, 1 DOJ, 2 Overseas): none chosen = all types
        var types = new List<string>();

        if (typeIds != null)
            foreach (string t in typeIds)
                if (!string.IsNullOrEmpty(t))        // "0" is a real type here (Member)
                    types.Add(t);

        bool allTypes = types.Count == 0;

        if (allTypes)
            types.Add("");

        DataTable dt = null;
        var seen = new HashSet<string>();

        foreach (string typeId in types)
        foreach (string fid in ids)
        {
            var obj = new clsmembers
            {
                CompanyID = companyId,
                Status = status,
                FamilyID = fid,
                BloodGroupID = bloodId,
                DughterOfJamat = typeId,
                MartialStatus = maritalId,   // <-- check the property name in clsmembers
                TransType = "21"             // same as MemberDues, so the Dues column is filled
            };

            var ds = new DataSet();

            if (!obj.LoadMembers(ref ds) || ds.Tables.Count == 0)
            {
                message = string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to load the members." : obj.ErrMessage;
                kind = "danger";
                return null;
            }

            if (dt == null)
                dt = ds.Tables[0].Clone();

            foreach (DataRow r in ds.Tables[0].Rows)
                if (seen.Add(Convert.ToString(r["memberId"])))
                    dt.ImportRow(r);
        }

        // name filter: part of the member's name or of the name with father's name
        string nameFilter = (memberName ?? "").Trim();

        if (dt != null && nameFilter.Length > 0)
        {
            for (int i = dt.Rows.Count - 1; i >= 0; i--)
            {
                string n1 = Convert.ToString(dt.Rows[i]["MemberName"]) ?? "";
                string n2 = dt.Columns.Contains("MemberWithFather") ? Convert.ToString(dt.Rows[i]["MemberWithFather"]) ?? "" : "";

                if (n1.IndexOf(nameFilter, StringComparison.OrdinalIgnoreCase) < 0 && n2.IndexOf(nameFilter, StringComparison.OrdinalIgnoreCase) < 0)
                    dt.Rows.RemoveAt(i);
            }
        }

        if (dt == null || dt.Rows.Count == 0)
        {
            message = "No record exists for these filters.";
            return null;
        }

        dt.DefaultView.Sort = "MemberFamilyName ASC, SNFamilyWise ASC, MemberName ASC";
        DataTable sorted = dt.DefaultView.ToTable();

        // running serial number (the "#" column of the grid)
        sorted.Columns.Add("SNo", typeof(string));
        for (int i = 0; i < sorted.Rows.Count; i++)
            sorted.Rows[i]["SNo"] = (i + 1).ToString();

        var lines = new List<string>
    {
        "Kathiawar Sunni Vohra Jamat",
        "Member type: " + (allTypes ? "All" : typeText) +
        "   |   Status: " + statusText +
        "   |   Marital status: " + (string.IsNullOrEmpty(maritalId) ? "All" : maritalText) +
        "   |   Family: " + (allFamilies ? "All" : familyText) +
        "   |   Blood group: " + (bloodId == "0" || string.IsNullOrEmpty(bloodId) ? "All" : bloodText) +
        (nameFilter.Length > 0 ? "   |   Name contains: " + nameFilter : ""),
        "Members listed: " + sorted.Rows.Count
    };

        var colList = new List<RkColumn>
        {
            new RkColumn("SNo", "#", "text", "5", true) { PhoneHide = true },
            new RkColumn("SNFamilyWise", "S #2", "text", "6", true) { PhoneHide = true },
          new RkColumn("PicPath", "Photo", "img", "8", true),
        new RkColumn("DOJ", "DOJ", "date", "12"),
        new RkColumn("MemberShipNo", "Membership No", "text", "14", true),
        new RkColumn("MemberWithFather", "Member Name With Father", "text", "34"),
        new RkColumn("DOB", "Date of Birth", "date", "12"),
        new RkColumn("MemberShipDt", "Membership Dt", "date", "12"),
        new RkColumn("Gender1", "Gender", "text", "8", true),
        new RkColumn("CellNo", "Contact No.", "text", "13"),
        new RkColumn("CNICNo", "CNIC No", "text", "16", true),
        new RkColumn("BloodGroup", "Group", "text", "7", true),
        new RkColumn("Statu", "Status", "text", "8", true),
        new RkColumn("DeathOn", "Death On", "date", "12")
    };

        // screen and Excel: more of the member's data (the PDF stays on one page width); the full record of every member
        // with wives, children, education and profession is the "Backup (all data)" workbook
        if (moreColumns)
        {
            foreach (var c in new[]
            {
                new { F = "MaritalStatus1", H = "Marital Status", W = "10" },
                new { F = "EmailID", H = "Email", W = "26" },
                new { F = "EmergencyContactNo", H = "Emergency Contact", W = "15" },
                new { F = "PostalAddress", H = "Address", W = "40" },
                new { F = "CurrentCity", H = "City", W = "12" },
                new { F = "Territory", H = "Territory", W = "12" },
                new { F = "Remarks", H = "Remarks", W = "24" }
            })
                if (sorted.Columns.Contains(c.F))
                    colList.Add(new RkColumn(c.F, c.H, "text", c.W));
        }

        colList.Add(new RkColumn("Dues", "Dues", "num", "12"));
        RkColumn[] cols = colList.ToArray();

        RkReport rep = ReportKit.Build("Members List Detail", lines, sorted, cols, "MemberFamilyName", new[] { "Dues" },
                                       "Family: ", "Grand total", true);
        rep.SheetName = "Members List";

        return rep;
    }


    // ---------------------------------------------------------------- Members Dues Detail

    // familyIds: the families (casts) chosen on the page; none = all families. One call of the procedure per family, the
    // members of all of them are listed once.
    public static RkReport MemberDues(string companyId, string daughter, string daughterText, string status, string statusText,
                                      IList<string> familyIds, string familyText, string bloodId, string bloodText,
                                      string duesPosition, string duesText, out string message, out string kind)
    {
        message = null;
        kind = "info";

        var ids = new List<string>();

        if (familyIds != null)
            foreach (string f in familyIds)
                if (!string.IsNullOrEmpty(f) && f != "0")
                    ids.Add(f);

        bool allFamilies = ids.Count == 0;

        if (allFamilies)
            ids.Add("");

        DataTable dt = null;
        var seen = new HashSet<string>();

        foreach (string fid in ids)
        {
            var obj = new clsmembers
            {
                CompanyID = companyId,
                Status = status,
                FamilyID = fid,
                BloodGroupID = bloodId,
                DughterOfJamat = daughter,
                DuesPosition = duesPosition,
                TransType = "21"
            };

            var ds = new DataSet();

            if (!obj.LoadMembers(ref ds) || ds.Tables.Count == 0)
            {
                message = string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to load the members." : obj.ErrMessage;
                kind = "danger";
                return null;
            }

            if (dt == null)
                dt = ds.Tables[0].Clone();

            foreach (DataRow r in ds.Tables[0].Rows)
                if (seen.Add(Convert.ToString(r["memberId"])))
                    dt.ImportRow(r);
        }

        if (dt == null || dt.Rows.Count == 0)
        {
            message = "No record exists for these filters.";
            return null;
        }
        dt.DefaultView.Sort = "MemberFamilyName ASC, MemberName ASC";
        DataTable sorted = dt.DefaultView.ToTable();

        var lines = new List<string>
        {
            "Kathiawar Sunni Vohra Jamat",
            "Member type: " + daughterText +
            "   |   Status: " + statusText +
            "   |   Family: " + (allFamilies ? "All" : familyText) +
            "   |   Blood group: " + (bloodId == "0" || string.IsNullOrEmpty(bloodId) ? "All" : bloodText) +
            "   |   Dues: " + duesText,
            "Members listed: " + sorted.Rows.Count
        };

        var cols = new[]
        {
            new RkColumn("MemberID", "ID", "text", "8", true),
            new RkColumn("MemberShipNo", "Membership No", "text", "15", true),
            new RkColumn("MemberWithFather", "Member Name With Father", "text", "38"),
            new RkColumn("CellNo", "Contact No.", "text", "14"),
            new RkColumn("CNICNo", "CNIC No", "text", "17", true),
            new RkColumn("BloodGroup", "Blood Group", "text", "9", true),
            new RkColumn("DOB", "Date of Birth", "date", "13"),
            new RkColumn("MemberShipDt", "Membership Date", "date", "13"),
            new RkColumn("Statu", "Status", "text", "9", true),
            new RkColumn("MaritalStatus1", "Marital", "text", "10"),
            new RkColumn("Dues", "Dues", "num", "13"),
            new RkColumn("MonthlyStatus", "Monthly Status", "text", "16")
        };

        RkReport rep = ReportKit.Build("Members Dues Detail", lines, sorted, cols, "MemberFamilyName", new[] { "Dues" },
                                       "Family: ", "Grand total", true);
        rep.SheetName = "Members Dues";

        return rep;
    }

    // ---------------------------------------------------------------- Member Child Detail

    public static RkReport MemberChildren(string companyId, string status, string statusText,
                                          IList<string> familyIds, string familyText, string maritalId, string maritalText,
                                          string gender, string genderText, string age, string bloodId, string bloodText,
                                          out string message, out string kind)
    {
        message = null;
        kind = "info";

        var ids = new List<string>();

        if (familyIds != null)
            foreach (string f in familyIds)
                if (!string.IsNullOrEmpty(f) && f != "0")
                    ids.Add(f);

        bool allFamilies = ids.Count == 0;

        if (allFamilies)
            ids.Add("");

        DataTable dt = null;
        var seen = new HashSet<string>();

        foreach (string fid in ids)
        {
            var obj = new clsmembers
            {
                CompanyID = companyId,
                Status = status,
                FamilyID = fid,
                BloodGroupID = bloodId,
                MartialStatus = maritalId,
                Age = age,
                Gender = gender,
                ChildNotMember = "True"
            };

            var ds = new DataSet();

            if (!obj.LoadMembersChild(ref ds) || ds.Tables.Count == 0)
            {
                message = string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to load the children." : obj.ErrMessage;
                kind = "danger";
                return null;
            }

            if (dt == null)
                dt = ds.Tables[0].Clone();

            foreach (DataRow r in ds.Tables[0].Rows)
                if (seen.Add(Convert.ToString(r["MemberChildID"])))
                    dt.ImportRow(r);
        }

        if (dt == null || dt.Rows.Count == 0)
        {
            message = "No record exists for these filters.";
            return null;
        }

        dt.DefaultView.Sort = "MemberFamilyName ASC, MemeberFather ASC, ChildName ASC";
        DataTable sorted = dt.DefaultView.ToTable();

        var lines = new List<string>
    {
        "Kathiawar Sunni Vohra Jamat",
        "Status: " + (string.IsNullOrEmpty(status) ? "All" : statusText) +
        "   |   Family: " + (allFamilies ? "All" : familyText) +
        "   |   Marital status: " + (string.IsNullOrEmpty(maritalId) ? "All" : maritalText) +
        "   |   Gender: " + (string.IsNullOrEmpty(gender) ? "All" : genderText) +
        "   |   Blood group: " + (bloodId == "0" || string.IsNullOrEmpty(bloodId) ? "All" : bloodText) +
        (string.IsNullOrEmpty(age) ? "" : "   |   Age >= " + age),
        "Children listed: " + sorted.Rows.Count
    };

        var cols = new[]
        {
        new RkColumn("MemeberFather", "Father's Name", "text", "30"),
        new RkColumn("MemberChildID", "Child ID", "text", "10", true),
        new RkColumn("ChildName", "Child Name", "text", "30"),
        new RkColumn("Genders", "Sex", "text", "8", true),
        new RkColumn("CellNo", "Cell No", "text", "15", true),
        new RkColumn("BloodGroup", "Blood Group", "text", "9", true),
        new RkColumn("DOB", "Date of Birth", "date", "13"),
        new RkColumn("Age", "Age", "text", "16")
    };

        RkReport rep = ReportKit.Build("Children Detail", lines, sorted, cols, "MemberFamilyName", null,
                                       "Family: ", "Total", false);
        rep.SheetName = "Children";

        return rep;
    }

    // ---------------------------------------------------------------- Accounts Ledger (one or several accounts)

    private static string PlainNarration(string s)
    {
        if (string.IsNullOrEmpty(s))
            return "";

        s = Regex.Replace(s, "<[^>]+>", "");
        s = Regex.Replace(s, @"\s*[\r\n]+\s*", " - ");
        return s.Trim();
    }

    private static DataTable NewLedgerTable()
    {
        var disp = new DataTable();
        disp.Columns.Add("Acc", typeof(string));
        disp.Columns.Add("Date", typeof(DateTime));
        disp.Columns.Add("VType", typeof(string));
        disp.Columns.Add("VId", typeof(string));
        disp.Columns.Add("Chq", typeof(string));
        disp.Columns.Add("Narration", typeof(string));
        disp.Columns.Add("Debit", typeof(decimal));
        disp.Columns.Add("Credit", typeof(decimal));
        disp.Columns.Add("Balance", typeof(decimal));
        disp.Columns.Add("DrCr", typeof(string));
        return disp;
    }

    // Adds the ledger of one account to "disp"; "closing" = closing balance text ("32,234.00 Dr"); false + error on failure.
    // "label" goes into the Acc column (the group of the account in a ledger of several accounts).
    private static bool AddLedger(DataTable disp, string label, string companyId, string countryId, string accountId,
                                  string fiscalYearId, string hold, string voucherType, DateTime from, DateTime to,
                                  out string closing, out int rows, out string error)
    {
        closing = "";
        rows = 0;
        error = null;

        var obj = new clsReports
        {
            CompanyId = companyId,
            AccountId = accountId,
            AccountIDNew = accountId,
            CountryId = countryId,
            CurrencyCode = "PKR",
            ActiveFiscalYearID = fiscalYearId,
            HoldPayment = hold,
            VoucherType = voucherType == "0" ? "" : voucherType,
            DateFrom = from.ToString(modGeneral.SHORTDATEFORMATDISPLAY),
            DateTo = to.ToString(modGeneral.SHORTDATEFORMATDISPLAY)
        };

        var ds = new DataSet();

        if (!obj.rptAccountLedger(ref ds) || ds.Tables.Count == 0)
        {
            error = string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to load the ledger." : obj.ErrMessage;
            return false;
        }

        foreach (DataRow r in ds.Tables[0].Rows)
        {
            decimal bal = r["RunningBalance"] == DBNull.Value ? 0m : Convert.ToDecimal(r["RunningBalance"]);
            string type = Convert.ToString(r["RunningBalanceType"]);
            decimal signed = type == "Cr" ? -bal : bal;

            DateTime d = r["VoucherDate"] == DBNull.Value ? from : Convert.ToDateTime(r["VoucherDate"]);

            disp.Rows.Add(label, d,
                          Convert.ToString(r["VoucherType"]) == "OB" ? "" : Convert.ToString(r["VoucherType"]),
                          Convert.ToString(r["VoucherIDNType"]),
                          Convert.ToString(r["ChequeNumber"]),
                          PlainNarration(Convert.ToString(r["Narration"])),
                          Convert.ToDecimal(r["Debit"]),
                          Convert.ToDecimal(r["Credit"]),
                          signed,
                          type);

            closing = bal.ToString("#,##0.00", CultureInfo.InvariantCulture) + " " + type;
            rows++;
        }

        return true;
    }

    // accountIds / accountTexts: the accounts chosen on the page (one = the normal ledger, several = one section per account)
    public static RkReport Ledger(string companyId, string countryId, IList<string> accountIds, IList<string> accountTexts,
                                  string fiscalYearId, string fiscalYearText, string hold, string voucherType, string voucherText,
                                  DateTime from, DateTime to, out string message, out string kind)
    {
        message = null;
        kind = "info";

        if (accountIds == null || accountIds.Count == 0)
        {
            message = "Please select an account.";
            kind = "warning";
            return null;
        }

        if (from > to)
        {
            message = "Date From is after Date To.";
            kind = "warning";
            return null;
        }

        bool multi = accountIds.Count > 1;
        DataTable disp = NewLedgerTable();
        string singleClosing = "";
        int withData = 0;

        for (int i = 0; i < accountIds.Count; i++)
        {
            string closing, error;
            int rows;
            int before = disp.Rows.Count;

            // the group label of an account is filled in after its closing balance is known
            if (!AddLedger(disp, accountTexts[i], companyId, countryId, accountIds[i], fiscalYearId, hold, voucherType, from, to,
                           out closing, out rows, out error))
            {
                message = error;
                kind = "danger";
                return null;
            }

            if (rows > 0)
            {
                withData++;
                singleClosing = closing;

                if (multi)
                    for (int r = before; r < disp.Rows.Count; r++)
                        disp.Rows[r]["Acc"] = accountTexts[i] + "      Closing balance: " + closing;
            }
        }

        if (disp.Rows.Count == 0)
        {
            message = multi ? "No transaction and no opening balance for the selected accounts in the period."
                            : "No transaction and no opening balance for this account in the period.";
            return null;
        }

        string period = "Fiscal year: " + fiscalYearText + "   |   Period: " + from.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture) +
                        " to " + to.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture) +
                        (voucherType == "0" || string.IsNullOrEmpty(voucherType) ? "" : "   |   Voucher type: " + voucherText);

        var lines = new List<string> { "Kathiawar Sunni Vohra Jamat" };

        if (multi)
        {
            lines.Add("Accounts: " + withData + " with entries (of " + accountIds.Count + " selected)");
            lines.Add(period);
        }
        else
        {
            lines.Add("Account: " + accountTexts[0]);
            lines.Add(period);
            lines.Add("Closing balance: " + singleClosing);
        }

        var cols = new[]
        {
            new RkColumn("Date", "Date", "date", "13"),
            new RkColumn("VType", "V. Type", "text", "8", true),
            new RkColumn("VId", "V. ID", "text", "12", true),
            new RkColumn("Chq", "Ch/Inv #", "text", "14"),
            new RkColumn("Narration", "Narration", "text", "60"),
            new RkColumn("Debit", "Debit", "num", "15"),
            new RkColumn("Credit", "Credit", "num", "15"),
            new RkColumn("Balance", "Balance", "num", "16"),
            new RkColumn("DrCr", "Dr/Cr", "text", "6", true)
        };

        RkReport rep = multi
            ? ReportKit.Build("Accounts Ledger", lines, disp, cols, "Acc", new[] { "Debit", "Credit" }, "", "Grand total", false, "Account total")
            : ReportKit.Build("Accounts Ledger", lines, disp, cols, null, new[] { "Debit", "Credit" }, "", "Total", false);

        rep.SheetName = "Ledger";

        return rep;
    }

    // ---------------------------------------------------------------- Account Summary (all accounts, or the chosen groups)

    public static RkReport Summary(string companyId, string countryId, IList<string> groupIds, IList<string> groupTexts,
                                   string fiscalYearId, string fiscalYearText, DateTime from, DateTime to,
                                   out string message, out string kind, string openingMode = "Y")
    {
        openingMode = openingMode == "O" ? "O" : "Y";

        message = null;
        kind = "info";

        if (from > to)
        {
            message = "Date From is after Date To.";
            kind = "warning";
            return null;
        }

        var ids = new List<string>();

        if (groupIds != null)
            foreach (string g in groupIds)
                if (!string.IsNullOrEmpty(g) && g != "0")
                    ids.Add(g);

        if (ids.Count == 0)
            ids.Add("");        // all accounts

        DataTable dt = null;
        var seen = new HashSet<string>();

        foreach (string g in ids)
        {
            var obj = new clsReports
            {
                CompanyId = companyId,
                AccountId = g,
                CountryId = countryId,
                ActiveFiscalYearID = fiscalYearId,
                OpeningMode = openingMode,
                DateFrom = from.ToString(modGeneral.SHORTDATEFORMATDISPLAY),
                DateTo = to.ToString(modGeneral.SHORTDATEFORMATDISPLAY)
            };

            var ds = new DataSet();

            if (!obj.rptAccountSummary(ref ds) || ds.Tables.Count == 0)
            {
                message = string.IsNullOrEmpty(obj.ErrMessage) ? "Unable to load the account summary." : obj.ErrMessage;
                kind = "danger";
                return null;
            }

            if (dt == null)
                dt = ds.Tables[0].Clone();

            // an account that sits under two chosen groups is listed once
            foreach (DataRow r in ds.Tables[0].Rows)
                if (seen.Add(Convert.ToString(r["AccountID"])))
                    dt.ImportRow(r);
        }

        if (dt == null || dt.Rows.Count == 0)
        {
            message = "No account has an opening balance or a transaction in this period.";
            return null;
        }

        dt.DefaultView.Sort = "ExpHeadName ASC, AccountID ASC";
        dt = dt.DefaultView.ToTable();

        string groupText = "";

        if (ids.Count > 0 && ids[0] != "" && groupTexts != null)
        {
            var names = new List<string>();
            foreach (string t in groupTexts) names.Add((t ?? "").Replace("\u00A0", "").Trim());
            groupText = "   |   Group: " + string.Join("; ", names);
        }

        var lines = new List<string>
        {
            "Kathiawar Sunni Vohra Jamat",
            "Fiscal year: " + fiscalYearText + "   |   Period: " + from.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture) +
                " to " + to.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture) + groupText,
            "Opening balance: " + (openingMode == "O"
                ? "entered one time (first year's opening + all transactions since then)"
                : "every year (this fiscal year's opening balance)") +
                "   |   Accounts listed: " + dt.Rows.Count
        };

        var cols = new[]
        {
            new RkColumn("AccountID", "Account ID", "text", "14", true),
            new RkColumn("AccountTitle", "Account Title", "text", "40"),
            new RkColumn("OpeningDebit", "Debit (Dr)", "num", "15"),
            new RkColumn("OpeningCredit", "Credit (Cr)", "num", "15"),
            new RkColumn("CurrentDebit", "Debit (Dr)", "num", "15"),
            new RkColumn("CurrentCredit", "Credit (Cr)", "num", "15"),
            new RkColumn("ClosingDebit", "Debit (Dr)", "num", "15"),
            new RkColumn("ClosingCredit", "Credit (Cr)", "num", "15")
        };

        // "Subtotal" in the Account ID column, "Summary for <group>" beside it (ReportKit splits the label on the tab)
        RkReport rep = ReportKit.Build("Account Summary", lines, dt, cols, "ExpHeadName",
                                       new[] { "OpeningDebit", "OpeningCredit", "CurrentDebit", "CurrentCredit", "ClosingDebit", "ClosingCredit" },
                                       "", "GRAND TOTAL\tCONSOLIDATED BALANCES", true, "Subtotal\tSummary for {0}");

        // two header rows: Opening Balance / Period Movements / Closing Balance over their Debit / Credit columns
        rep.Bands = new List<RkBand>
        {
            new RkBand("", 2),
            new RkBand("Opening Balance", 2),
            new RkBand("Period Movements", 2),
            new RkBand("Closing Balance", 2)
        };
        rep.BlankZeros = true;      // 0 shows empty in an account row and "-" in a subtotal, like the accounts' Excel layout
        rep.SheetName = "Account Summary";

        return rep;
    }
}