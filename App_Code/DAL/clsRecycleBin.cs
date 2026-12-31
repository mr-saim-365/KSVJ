using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Web;

// Delete for the setup records, in three steps:
//   1. a record that is used anywhere is refused;
//   2. an unused one moves to tb_recycle_bin (SQL\recycle_bin.sql) - it leaves its table, so lists and
//      dropdowns need no "deleted" filter;
//   3. a super user restores it or deletes it permanently (Admin\RecycleBin.aspx).
public class clsRecycleBin : cls_Database
{
    private class Item
    {
        public string Title, Table, Key, Name;
        public string[] Uses;                  // "table.column|label" where the record may be referred to
        public string Unique, Scope;           // restore is refused when another row has the same Unique (within Scope)
        public string[] Parents = new string[0];   // "column=table.key" that must still exist on restore
        public string[] Children = new string[0];  // "table.column": rows that belong to the record and go with it
        public string Prepare;                     // SQL run just before the record is taken out (same transaction)
        public string Block, BlockRestore;         // SQL answering why it must not happen (@ID, @Company); no row = fine
    }

    private static readonly Dictionary<string, Item> Items = new Dictionary<string, Item>
    {
        { "family", new Item { Title = "Family", Table = "tb_member_family_mst", Key = "FamilyID",
            Name = "s.FamilyName", Unique = "FamilyName", Scope = "CompanyID",
            Uses = new[] { "tb_member_mst.FamilyID|members", "tb_member_mst_temp.FamilyID|registration requests",
                "tb_member_wife_det.FamilyID|wife records", "tb_member_wife_det_temp.FamilyID|registration requests",
                "tb_member_eduction_survey.FamilyID|education surveys" } } },

        { "category", new Item { Title = "Member Category", Table = "tb_member_category", Key = "CategoryID",
            Name = "s.Category", Unique = "Category",
            Uses = new[] { "tb_member_mst.DughterOfJamat|members", "tb_member_mst_temp.DughterOfJamat|registration requests" } } },

        { "feeslab", new Item { Title = "Monthly Fee Slab", Table = "tb_member_monthly_fee_slab", Key = "FeeSlabId",
            Name = "CONCAT('Amount ', s.Amount, ' from ', CONVERT(varchar(11), s.SDate, 106))",
            Uses = new[] { "tb_member_monthly_fee.FeeSlabID|member fee entries", "tb_member_monthly_fee_months.FeeSlabID|fee months" } } },

        { "city", new Item { Title = "City", Table = "CityMaster", Key = "CityID",
            Name = "s.CityName", Unique = "CityName", Scope = "CountryID",
            Parents = new[] { "CountryID=CountryMaster.CountryId" },
            Uses = new[] { "Company_Branches.CityId|branches", "Company_Mst.CityId|companies", "User_mst.CityId|users",
                "CountryPorts.CityId|ports", "Employee_mst.CityId|employees",
                "tb_member_mst.FromCityID|members", "tb_member_mst.LivingCityID|members",
                "tb_member_mst_temp.FromCityID|registration requests", "tb_member_mst_temp.LivingCityID|registration requests",
                "tb_member_living_det.LivingCityID|member living history", "tb_member_living_det_temp.LivingCityID|registration requests",
                "tb_member_eduction_survey.FromCityID|education surveys", "tb_member_eduction_survey.LivingCityID|education surveys" } } },

        { "country", new Item { Title = "Country", Table = "CountryMaster", Key = "CountryId",
            Name = "s.CountryName", Unique = "CountryName",
            Uses = new[] { "CityMaster.CountryID|cities", "Company_Branches.CountryId|branches", "Company_Mst.CountryId|companies",
                "User_mst.CountryId|users", "CountryPorts.CountryId|ports", "Employee_mst.CountryId|employees",
                "Customers.CountryId|customers", "Suppliers.CountryId|suppliers",
                "Account_Transaction.CountryId|account transactions", "Account_VoucherEMaster.CountryId|vouchers",
                "tb_member_child_class_det.CountryId|child class records",
                "tb_member_mst.FromCountryID|members", "tb_member_mst.LivingCountryID|members",
                "tb_member_mst_temp.FromCountryID|registration requests", "tb_member_mst_temp.LivingCountryID|registration requests",
                "tb_member_living_det.LivingCountryID|member living history", "tb_member_living_det_temp.LivingCountryID|registration requests",
                "tb_member_eduction_survey.FromCountryID|education surveys", "tb_member_eduction_survey.LivingCountryID|education surveys" } } },

        { "company", new Item { Title = "Company", Table = "Company_Mst", Key = "CompanyId",
            Name = "s.CompanyName", Unique = "CompanyName",
            Uses = new[] { "User_mst.CompanyId|users", "Company_Branches.CompanyID|branches", "User_RoleType.CompanyID|roles",
                "tb_member_mst.CompanyID|members", "tb_member_family_mst.CompanyID|families",
                "Account_VoucherEMaster.CompanyId|vouchers", "Account_Transaction.CompanyId|account transactions" } } },

        { "branch", new Item { Title = "Branch", Table = "Company_Branches", Key = "BranchID",
            Name = "s.BranchName", Unique = "BranchName", Scope = "CompanyID",
            Uses = new[] { "User_mst.BranchId|users", "Account_Transaction.BranchId|account transactions",
                "Account_VoucherEMaster.BranchId|vouchers", "Company_Departments.BranchId|departments",
                "Company_Email.BranchId|email settings", "Company_EmailLog.BranchId|email log",
                "Doc_Numbering_Series.BranchId|document numbering", "Company_Approval_Workflow.BranchId|approval workflows",
                "App_Approval_Transaction.BranchId|approvals", "Employee_mst.BranchId|employees" } } },

        { "electionyear", new Item { Title = "Election Year", Table = "tb_Election_Years", Key = "ElectionYearID",
            Name = "CONVERT(varchar(50), s.ElectionYear)", Unique = "ElectionYear", Scope = "CompanyID",
            Uses = new[] { "tb_Election_Contributors.ElectionYearID|candidates", "tb_Election_Position.ElectionYearID|positions",
                "tb_Election_Voter_Rule.ElectionYearID|voter rules", "tb_Election_Votes_Cast.ElectionYearID|votes",
                "tb_Election_Votes_Cast_List.ElectionYearID|votes" } } },

        { "electionposition", new Item { Title = "Election Position", Table = "tb_Election_Position", Key = "ElectionPositionID",
            Name = "s.PositionName", Unique = "PositionName", Scope = "ElectionYearID",
            Parents = new[] { "ElectionYearID=tb_Election_Years.ElectionYearID" },
            Uses = new[] { "tb_Election_Contributors.ElectionPositionID|candidates", "tb_Election_Votes_Cast.ElectionPositionID|votes" } } },

        { "contributor", new Item { Title = "Election Candidate", Table = "tb_Election_Contributors", Key = "ElectionContributorsID",
            Name = "(SELECT TOP 1 m.MemberName FROM tb_member_mst m WHERE m.memberId = s.MemberID)",
            Parents = new[] { "ElectionYearID=tb_Election_Years.ElectionYearID", "ElectionPositionID=tb_Election_Position.ElectionPositionID" },
            Uses = new[] { "tb_Election_Votes_Cast.ElectionContributorsID|votes" } } },

        { "newsletter", new Item { Title = "Newsletter", Table = "tb_NewsLetter", Key = "Id",
            Name = "s.DocTitle", Uses = new string[0] } },

        { "positionname", new Item { Title = "Position Name", Table = "master_ElectionPosition", Key = "PositionListID",
            Name = "s.PositionName", Unique = "PositionName", Scope = "CompanyID", Uses = new string[0] } },

        { "committee", new Item { Title = "Committee", Table = "master_Committee", Key = "CommitteeID",
            Name = "s.CommitteeName", Unique = "CommitteeName", Scope = "CompanyID", Uses = new string[0] } },
    };

    static clsRecycleBin()
    {
        // ── money entries: posted entries are never removed, they are unposted first ──

        Items.Add("voucher", new Item { Title = "Voucher", Table = "Account_VoucherEMaster", Key = "VoucherId",
            Name = "CONCAT(s.VoucherType, ' voucher ', s.VoucherId, ' dated ', CONVERT(varchar(11), s.VoucherDate, 106))",
            Uses = new string[0], Children = new[] { "Account_VoucherEDetail.VoucherId" },
            Block = "SELECT CASE " +
                "WHEN NOT EXISTS (SELECT 1 FROM Account_VoucherEMaster WHERE VoucherId = @ID AND CompanyId = @Company) THEN 'The voucher was not found.' " +
                "WHEN EXISTS (SELECT 1 FROM Account_VoucherEMaster WHERE VoucherId = @ID AND ISNULL(IsPost, 0) = 1) " +
                "  OR EXISTS (SELECT 1 FROM Account_Transaction WHERE VoucherId = @ID) THEN 'A posted voucher cannot be deleted. Unpost it first.' " +
                "WHEN EXISTS (SELECT 1 FROM Account_VoucherEMaster WHERE VoucherId = @ID AND " +
                "  dbo.fnFiscalYearIsOpen(CONVERT(varchar(50), @Company), FiscalYearId) = 0) THEN 'This fiscal year is closed: the voucher cannot be deleted.' " +
                "END" });

        Items.Add("fee", new Item { Title = "Fee / Donation Receipt", Table = "tb_member_monthly_fee", Key = "memberFeeID",
            Name = "CONCAT((SELECT TOP 1 m.MemberName FROM tb_member_mst m WHERE m.memberId = s.memberID), ' - ', " +
                   "CASE WHEN ISNULL(s.Credit, 0) <> 0 THEN CONCAT('paid ', s.Credit) ELSE CONCAT('charge ', s.Debit) END, " +
                   "' on ', CONVERT(varchar(11), s.TransDate, 106))",
            Uses = new[] { "MemberOnlinePayment.MemberFeeID|online payments", "tb_Member_Payment_Acc_Det.memberFeeID|payment account records" },
            Parents = new[] { "memberID=tb_member_mst.memberId" },
            Block = "SELECT 'A posted entry cannot be deleted. Unpost it first.' FROM tb_member_monthly_fee WHERE memberFeeID = @ID AND Locked = 1" });

        Items.Add("loan", new Item { Title = "Loan", Table = "tb_member_loan_det", Key = "LoanApprovalID",
            Name = "CONCAT('Loan ', s.LoanSerialNo, ' - ', COALESCE((SELECT TOP 1 m.MemberName FROM tb_member_mst m WHERE m.memberId = s.MemberID), s.BorrowerName), ' - ', s.ApprovedAmount)",
            Uses = new[] { "tb_member_loan_payment.LoanApprovalID|payments / recoveries (delete them first)" },
            Parents = new[] { "MemberID=tb_member_mst.memberId" } });

        Items.Add("loanpayment", new Item { Title = "Loan Payment", Table = "tb_member_loan_payment", Key = "LoanPaymentID",
            Name = "CONCAT((SELECT TOP 1 m.MemberName FROM tb_member_mst m WHERE m.memberId = s.MemberID), ' - paid ', s.Credit, ' received ', s.Debit, ' on ', CONVERT(varchar(11), s.TransDate, 106))",
            Uses = new string[0],
            Parents = new[] { "LoanApprovalID=tb_member_loan_det.LoanApprovalID", "MemberID=tb_member_mst.memberId" },
// An entry with an automatic voucher (loan_voucher_posting.sql) goes with its voucher. An older posted entry, whose voucher
            // was made by hand, still cannot be deleted. A restored entry comes back without voucher: edit and save it to post it again.
            Block = "SELECT TOP 1 CASE " +
                "WHEN p.Post = 1 AND m.VoucherId IS NULL THEN 'A posted payment cannot be deleted.' " +
                "WHEN m.VoucherId IS NOT NULL AND dbo.fnFiscalYearIsOpen(CONVERT(varchar(50), @Company), m.FiscalYearId) = 0 THEN 'The voucher of this entry belongs to a closed fiscal year.' " +
                "WHEN p.Credit > 0 AND (SELECT SUM(ISNULL(x.Credit, 0)) - SUM(ISNULL(x.Debit, 0)) FROM tb_member_loan_payment x WHERE x.LoanApprovalID = p.LoanApprovalID) < p.Credit " +
                "THEN 'The borrower has already returned part of this amount: delete the recoveries first.' ELSE '' END " +
                "FROM tb_member_loan_payment p LEFT JOIN Account_VoucherEMaster m ON m.CompanyId = @Company AND " +
                "m.VoucherId = TRY_CONVERT(bigint, NULLIF(CONVERT(varchar(50), p.VoucherId), '')) WHERE p.LoanPaymentID = @ID",
            Prepare = "DECLARE @V bigint = (SELECT NULLIF(TRY_CONVERT(bigint, NULLIF(CONVERT(varchar(50), VoucherId), '')), 0) FROM tb_member_loan_payment WHERE LoanPaymentID = @ID); " +
                "IF @V IS NOT NULL BEGIN " +
                "DELETE FROM Account_Transaction WHERE VoucherId = @V AND CompanyId = @Company; " +
                "DELETE FROM Account_VoucherEDetail WHERE VoucherId = @V AND CompanyId = @Company; " +
                "DELETE FROM Account_VoucherEMaster WHERE VoucherId = @V AND CompanyId = @Company; " +
                "UPDATE tb_member_loan_payment SET VoucherId = NULL, Post = 0 WHERE LoanPaymentID = @ID; END" });

        Items["voucher"].BlockRestore =
            "SELECT 'This fiscal year is closed: the voucher cannot be restored.' WHERE EXISTS (SELECT 1 FROM tb_recycle_bin b " +
            "CROSS APPLY (SELECT CONVERT(xml, b.RowData) AS x) v " +
            "WHERE b.ItemType = 'voucher' AND b.ItemId = @ID AND dbo.fnFiscalYearIsOpen(CONVERT(varchar(50), @Company), " +
            "v.x.value('(//Account_VoucherEMaster/FiscalYearId)[1]', 'int')) = 0)";
    }

    public static string TitleOf(string type)
    {
        Item item;
        return Items.TryGetValue(type, out item) ? item.Title : type;
    }

    /// <summary>Moves an unused record to the recycle bin. False: ErrMessage says why, nothing changed.</summary>
    public bool Remove(string type, string id)
    {
        return InTransaction((connection, tx) =>
        {
            Item item;
            int key;
            if (!Items.TryGetValue(type, out item) || !int.TryParse(id, out key)) return "Unknown record.";

            string blocked = Ask(connection, tx, item.Block, key);
            if (blocked.Length > 0) return blocked;

            if (item.Prepare != null) Ask(connection, tx, item.Prepare, key);

            DataTable row = Query(connection, tx,
                "SELECT * FROM " + item.Table + " WITH (UPDLOCK) WHERE " + item.Key + " = @ID", key);
            if (row.Rows.Count == 0) return "Record not found.";

            var used = new List<string>();
            foreach (string use in item.Uses)
            {
                string[] parts = use.Split('|');
                string[] at = parts[0].Split('.');
                string live = at[0] == "User_mst" || at[0] == "User_RoleType" ? " AND ISNULL(IsDeleted, 0) = 0" : "";

                if (!used.Contains(parts[1]) && Count(connection, tx,
                        "SELECT COUNT(*) FROM " + at[0] + " WHERE TRY_CONVERT(int, " + at[1] + ") = @ID" + live, key) > 0)
                    used.Add(parts[1]);
            }

            if (used.Count > 0)
                return "Cannot delete: this " + item.Title.ToLower() + " is used by " + string.Join(", ", used) + ".";

            string name = Convert.ToString(Query(connection, tx,
                "SELECT " + item.Name + " FROM " + item.Table + " s WHERE s." + item.Key + " = @ID", key).Rows[0][0]);

            // the record and the rows that belong to it are kept together
            var data = new DataSet("bin");
            row.TableName = item.Table;
            data.Tables.Add(row);
            foreach (string child in item.Children)
            {
                string[] at = child.Split('.');
                DataTable rows = Query(connection, tx, "SELECT * FROM " + at[0] + " WITH (UPDLOCK) WHERE " + at[1] + " = @ID", key);
                rows.TableName = at[0];
                data.Tables.Add(rows);
            }
            var xml = new StringWriter();
            data.WriteXml(xml, XmlWriteMode.WriteSchema);

            var save = new SqlCommand(
                "INSERT INTO tb_recycle_bin (CompanyID, ItemType, ItemId, ItemName, RowData, DeletedBy) " +
                "VALUES (@Company, @Type, @ID, @Name, @Data, @User)", connection, tx);
            save.Parameters.AddWithValue("@Company", Session("CompanyId"));
            save.Parameters.AddWithValue("@Type", type);
            save.Parameters.AddWithValue("@ID", key);
            save.Parameters.AddWithValue("@Name", name.Length > 300 ? name.Substring(0, 300) : name);
            save.Parameters.AddWithValue("@Data", xml.ToString());
            save.Parameters.AddWithValue("@User", Session("UserId"));
            save.ExecuteNonQuery();

            foreach (string child in item.Children)
            {
                string[] at = child.Split('.');
                Run(connection, tx, "DELETE FROM " + at[0] + " WHERE " + at[1] + " = @ID", key);
            }
            Run(connection, tx, "DELETE FROM " + item.Table + " WHERE " + item.Key + " = @ID", key);
            return "";
        });
    }

    public bool Restore(int binId)
    {
        return InTransaction((connection, tx) =>
        {
            DataTable bin = Query(connection, tx, "SELECT ItemType, ItemId, RowData FROM tb_recycle_bin WITH (UPDLOCK) WHERE BinId = @ID", binId);
            Item item;
            if (bin.Rows.Count == 0 || !Items.TryGetValue(Convert.ToString(bin.Rows[0]["ItemType"]), out item))
                return "This item is not in the recycle bin.";

            int key = Convert.ToInt32(bin.Rows[0]["ItemId"]);
            var data = new DataSet();
            data.ReadXml(new StringReader(Convert.ToString(bin.Rows[0]["RowData"])));
            DataTable row = data.Tables[item.Table];

            string blocked = Ask(connection, tx, item.BlockRestore, key);
            if (blocked.Length > 0) return blocked;

            if (Count(connection, tx, "SELECT COUNT(*) FROM " + item.Table + " WHERE " + item.Key + " = @ID", key) > 0)
                return "Cannot restore: the record number is in use again.";

            foreach (string parent in item.Parents)
            {
                string[] p = parent.Split('=', '.');   // column, table, key
                int value;
                if (int.TryParse(Convert.ToString(row.Rows[0][p[0]]), out value) && value > 0 &&
                    Count(connection, tx, "SELECT COUNT(*) FROM " + p[1] + " WHERE " + p[2] + " = @ID", value) == 0)
                    return "Cannot restore: its " + Items.Values.Where(i => i.Table == p[1]).Select(i => i.Title.ToLower()).DefaultIfEmpty("member").First() + " no longer exists. Restore that first.";
            }

            if (item.Unique != null)
            {
                var same = new SqlCommand("SELECT COUNT(*) FROM " + item.Table + " WHERE " + item.Unique + " = @Name" +
                    (item.Scope == null ? "" : " AND " + item.Scope + " = @Scope"), connection, tx);
                same.Parameters.AddWithValue("@Name", row.Rows[0][item.Unique]);
                if (item.Scope != null) same.Parameters.AddWithValue("@Scope", row.Rows[0][item.Scope]);
                if (Convert.ToInt32(same.ExecuteScalar()) > 0)
                    return "Cannot restore: another " + item.Title.ToLower() + " now has the same name.";
            }

            Write(connection, tx, item.Table, row);
            foreach (string child in item.Children)
            {
                string table = child.Split('.')[0];
                if (data.Tables.Contains(table)) Write(connection, tx, table, data.Tables[table]);
            }

            Run(connection, tx, "DELETE FROM tb_recycle_bin WHERE BinId = @ID", binId);
            return "";
        });
    }

    public bool Purge(int binId)
    {
        string type = null;
        int key = 0;

        bool done = InTransaction((connection, tx) =>
        {
            DataTable bin = Query(connection, tx, "SELECT ItemType, ItemId FROM tb_recycle_bin WHERE BinId = @ID", binId);
            if (bin.Rows.Count == 0) return "This item is not in the recycle bin.";

            type = Convert.ToString(bin.Rows[0][0]);
            key = Convert.ToInt32(bin.Rows[0][1]);
            Run(connection, tx, "DELETE FROM tb_recycle_bin WHERE BinId = @ID", binId);
            return "";
        });

        // a newsletter's files are kept while it can be restored
        if (done && type == "newsletter" && HttpContext.Current != null)
        {
            try
            {
                string folder = HttpContext.Current.Server.MapPath("~/Admin/Documents/News/" + key);
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        return done;
    }

    public bool Load(ref DataSet ds)
    {
        try
        {
            return GetDataSet(ref ds,
                "SELECT b.BinId, b.ItemType, b.ItemName, b.DeletedOn, u.UserName AS DeletedByName " +
                "FROM tb_recycle_bin b LEFT JOIN User_mst u ON u.UserId = b.DeletedBy ORDER BY b.DeletedOn DESC",
                new Hashtable());
        }
        finally
        {
            CloseDatabase();
        }
    }

    // ── helpers ─────────────────────────────────────────────────────

    private bool InTransaction(Func<SqlConnection, SqlTransaction, string> work)
    {
        try
        {
            using (var connection = NewConnection())
            {
                connection.Open();
                // serializable: a record cannot start being used between the check and the delete
                using (SqlTransaction tx = connection.BeginTransaction(IsolationLevel.Serializable))
                {
                    ErrMessage = work(connection, tx);
                    if (ErrMessage.Length > 0) return false;   // disposing rolls back
                    tx.Commit();
                    return true;
                }
            }
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
    }

    private static void Write(SqlConnection connection, SqlTransaction tx, string table, DataTable rows)
    {
        if (rows.Rows.Count == 0) return;

        // computed columns cannot be written
        var computed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var find = new SqlCommand("SELECT name FROM sys.columns WHERE object_id = OBJECT_ID(@T) AND is_computed = 1", connection, tx);
        find.Parameters.AddWithValue("@T", table);
        using (SqlDataReader reader = find.ExecuteReader())
            while (reader.Read()) computed.Add(reader.GetString(0));

        using (var copy = new SqlBulkCopy(connection,
                   SqlBulkCopyOptions.KeepIdentity | SqlBulkCopyOptions.KeepNulls | SqlBulkCopyOptions.CheckConstraints, tx))
        {
            copy.DestinationTableName = table;
            foreach (DataColumn column in rows.Columns.Cast<DataColumn>().Where(c => !computed.Contains(c.ColumnName)))
                copy.ColumnMappings.Add(column.ColumnName, column.ColumnName);
            copy.WriteToServer(rows);
        }
    }

    private static string Ask(SqlConnection c, SqlTransaction tx, string sql, int id)
    {
        if (sql == null) return "";
        var command = new SqlCommand(sql, c, tx);
        command.Parameters.AddWithValue("@ID", id);
        command.Parameters.AddWithValue("@Company", Session("CompanyId"));
        return Convert.ToString(command.ExecuteScalar());
    }

    private static DataTable Query(SqlConnection c, SqlTransaction tx, string sql, int id)
    {
        var command = new SqlCommand(sql, c, tx);
        command.Parameters.AddWithValue("@ID", id);
        var table = new DataTable();
        using (SqlDataReader reader = command.ExecuteReader()) table.Load(reader);
        return table;
    }

    private static int Count(SqlConnection c, SqlTransaction tx, string sql, int id)
    {
        var command = new SqlCommand(sql, c, tx);
        command.Parameters.AddWithValue("@ID", id);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    private static void Run(SqlConnection c, SqlTransaction tx, string sql, int id)
    {
        var command = new SqlCommand(sql, c, tx);
        command.Parameters.AddWithValue("@ID", id);
        command.ExecuteNonQuery();
    }

    private static int Session(string key)
    {
        int value = 0;
        if (HttpContext.Current != null && HttpContext.Current.Session != null)
            int.TryParse(Convert.ToString(HttpContext.Current.Session[key]), out value);
        return value;
    }
}
