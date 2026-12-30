// ════════════════════════════════════════════════════════════════
//  DBHelper.cs  —  App_Code/DBHelper.cs
//
//  Sits on top of cls_Database.
//  Replaces ALL your cls_ wrapper classes (clsCustomer, clsSupplier etc)
//
//  3 methods cover everything:
//  ┌──────────────────────────────────────────────────────────────┐
//  │ ExecSP_DataTable  → use for _sel SPs (returns rows)          │
//  │ ExecSP_NonQuery   → use for _ins/_upd/_del (no rows back)    │
//  │ ExecSP_WithReturn → use for _ins/_upd that return saved row  │
//  └──────────────────────────────────────────────────────────────┘
// ════════════════════════════════════════════════════════════════
using System;
using System.Data;
using System.Data.SqlClient;
using System.Text;

public static class DBHelper
{
    // ════════════════════════════════════════════════════════════════
    //  ExecSP_DataTable
    //  For: _sel stored procedures — returns rows as DataTable
    // ════════════════════════════════════════════════════════════════
    public static DataTable ExecSP_DataTable(string spName,
                                          params SqlParameter[] parms)
    {
        var db = new cls_Database();
        var dt = new DataTable();
        try
        {
            if (!db.OpenDatabase())
                throw new Exception("Cannot open database. " + db.ErrMessage);

            using (var cmd = BuildCommand(db.ConnectionString, spName, parms))
            using (var da = new SqlDataAdapter(cmd))
            {
                System.Diagnostics.Debug.WriteLine(GetExecText(cmd));   // diagnostic
                da.Fill(dt);
            }
            return dt;
        }
        finally { db.CloseDatabase(); }
    }

    // ════════════════════════════════════════════════════════════════
    //  ExecSP_NonQuery
    //  For: _ins / _upd / _del stored procedures
    //  Returns SP RETURN value:  0 = success,  99999 = error
    // ════════════════════════════════════════════════════════════════
    public static int ExecSP_NonQuery(string spName,
                                       params SqlParameter[] parms)
    {
        var db = new cls_Database();
        try
        {
            if (!db.OpenDatabase())
                throw new Exception("Cannot open database. " + db.ErrMessage);

            using (var cmd = BuildCommand(db.ConnectionString, spName, parms))
            {
                var retVal = new SqlParameter("@ReturnValue", SqlDbType.Int)
                { Direction = ParameterDirection.ReturnValue };
                cmd.Parameters.Add(retVal);

                System.Diagnostics.Debug.WriteLine(GetExecText(cmd));   // diagnostic
                cmd.ExecuteNonQuery();
                return retVal.Value != null ? (int)retVal.Value : 0;
            }
        }
        finally { db.CloseDatabase(); }
    }

    // ════════════════════════════════════════════════════════════════
    //  ExecSP_WithReturn
    //  For: _ins / _upd SPs that SELECT back the saved row
    //  Returns DataTable of saved row + RETURN code via out parameter
    // ════════════════════════════════════════════════════════════════
    public static DataTable ExecSP_WithReturn(string spName,
                                               out int returnCode,
                                               params SqlParameter[] parms)
    {
        var db = new cls_Database();
        var dt = new DataTable();
        returnCode = 0;
        try
        {
            if (!db.OpenDatabase())
                throw new Exception("Cannot open database. " + db.ErrMessage);

            using (var cmd = BuildCommand(db.ConnectionString, spName, parms))
            {
                var retVal = new SqlParameter("@ReturnValue", SqlDbType.Int)
                { Direction = ParameterDirection.ReturnValue };
                cmd.Parameters.Add(retVal);

                System.Diagnostics.Debug.WriteLine(GetExecText(cmd));   // diagnostic
                using (var da = new SqlDataAdapter(cmd))
                    da.Fill(dt);

                returnCode = retVal.Value != null ? (int)retVal.Value : 0;
                return dt;
            }
        }
        finally { db.CloseDatabase(); }
    }

    // ════════════════════════════════════════════════════════════════
    //  GetNextNo  — convenience helper for auto-number SPs
    // ════════════════════════════════════════════════════════════════
    public static string GetNextNo(string spName, string columnName)
    {
        try
        {
            DataTable dt = ExecSP_DataTable(spName);
            return dt.Rows.Count > 0
                ? SafeStr(dt.Rows[0][columnName]) : "";
        }
        catch { return ""; }
    }

    // ════════════════════════════════════════════════════════════════
    //  TestConnection — call from Dashboard to confirm DB is working
    // ════════════════════════════════════════════════════════════════
    public static bool TestConnection(out string errorMessage)
    {
        var db = new cls_Database();
        bool ok = db.OpenDatabase();
        errorMessage = ok ? "" : db.ErrMessage;
        if (ok) db.CloseDatabase();
        return ok;
    }

    // ════════════════════════════════════════════════════════════════
    //  DIAGNOSTIC — builds the "exec spName @p=val, ..." text for logging
    //  NOTE: for debugging / pasting into SSMS only. Never build real
    //        commands by concatenating values (SQL injection risk).
    // ════════════════════════════════════════════════════════════════
    public static string GetExecText(SqlCommand cmd)
    {
        if (cmd == null) return "";

        // Plain T-SQL query (not an SP)
        if (cmd.CommandType != CommandType.StoredProcedure)
            return cmd.CommandText;

        var sb = new StringBuilder();
        sb.Append("exec ").Append(cmd.CommandText);

        bool first = true;
        foreach (SqlParameter p in cmd.Parameters)
        {
            // Skip the return-value param; it isn't part of the call text
            if (p.Direction == ParameterDirection.ReturnValue)
                continue;

            sb.Append(first ? " " : ", ");
            first = false;

            sb.Append(p.ParameterName).Append("=").Append(FormatValue(p));

            if (p.Direction == ParameterDirection.Output ||
                p.Direction == ParameterDirection.InputOutput)
                sb.Append(" OUTPUT");
        }
        return sb.ToString();
    }

    private static string FormatValue(SqlParameter p)
    {
        if (p.Value == null || p.Value == DBNull.Value)
            return "NULL";

        switch (p.SqlDbType)
        {
            case SqlDbType.NVarChar:
            case SqlDbType.NChar:
            case SqlDbType.NText:
                return "N'" + p.Value.ToString().Replace("'", "''") + "'";

            case SqlDbType.VarChar:
            case SqlDbType.Char:
            case SqlDbType.Text:
            case SqlDbType.UniqueIdentifier:
                return "'" + p.Value.ToString().Replace("'", "''") + "'";

            case SqlDbType.Date:
            case SqlDbType.DateTime:
            case SqlDbType.DateTime2:
            case SqlDbType.SmallDateTime:
                return "'" + Convert.ToDateTime(p.Value)
                                    .ToString("yyyy-MM-dd HH:mm:ss") + "'";

            case SqlDbType.Bit:
                return Convert.ToBoolean(p.Value) ? "1" : "0";

            default:   // int, bigint, decimal, money, float, etc.
                return p.Value.ToString();
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  SAFE VALUE HELPERS
    // ════════════════════════════════════════════════════════════════

    /// <summary>Returns empty string if null/DBNull, else trimmed string.</summary>
    public static string SafeStr(object o)
        => (o == null || o == DBNull.Value) ? "" : o.ToString().Trim();

    /// <summary>Returns 0 if null/DBNull, else integer.</summary>
    public static int SafeInt(object o)
        => (o == null || o == DBNull.Value) ? 0 : Convert.ToInt32(o);

    /// <summary>Returns 0.00 if null/DBNull, else decimal.</summary>
    public static decimal SafeDec(object o)
        => (o == null || o == DBNull.Value) ? 0m : Convert.ToDecimal(o);

    /// <summary>Returns false if null/DBNull, else boolean.</summary>
    public static bool SafeBool(object o)
        => o != null && o != DBNull.Value && Convert.ToBoolean(o);

    /// <summary>Returns DateTime.Today if null/DBNull, else DateTime.</summary>
    public static DateTime SafeDate(object o)
        => (o == null || o == DBNull.Value)
           ? DateTime.Today : Convert.ToDateTime(o);

    // ════════════════════════════════════════════════════════════════
    //  Private — builds SqlCommand using cls_Database connection string
    // ════════════════════════════════════════════════════════════════
    private static SqlCommand BuildCommand(string connStr,
                                            string spName,
                                            SqlParameter[] parms)
    {
        var con = new SqlConnection(connStr);
        con.Open();
        var cmd = new SqlCommand(spName, con)
        {
            CommandType = CommandType.StoredProcedure,
            CommandTimeout = 120
        };
        if (parms != null)
            foreach (var p in parms)
                cmd.Parameters.Add(p);
        return cmd;
    }
}