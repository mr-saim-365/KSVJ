//// ════════════════════════════════════════════════════════════════
////  clsAppActivityHistory.cs  —  App_Code/clsAppActivityHistory.cs
////  C# conversion of clsAppActivityHistory.vb. Inherits cls_Database.
//// ════════════════════════════════════════════════════════════════
//using System;
//using System.Data;
//using System.Data.SqlClient;

//public class clsAppActivityHistory : cls_Database
//{
//    public string HistoryId;
//    public string TableName;
//    public string RecordId;
//    public string WorkDid;
//    public string Remarks;
//    public string ExecDate;
//    public string UserId;
//    public string ExecDateFrom;
//    public string ExecDateTo;
//    public string TopRows = "500";

//    // ── Call from every Add/Save/Delete ──────────────────────────
//    public bool LogActivity(string tableName, string recordId, string action,
//                            string userId, string remarks = "")
//    {
//        SqlDataReader rs = null;
//        try
//        {
//            string sSQL = "exec App_Activity_History_ins";
//            sSQL += "  @TableName =" + modGeneral.gFixQuotes(tableName);
//            sSQL += " ,@RecordId =" + modGeneral.gFixQuotes(recordId);
//            sSQL += " ,@WorkDid ="  + modGeneral.gFixQuotes(action);
//            sSQL += " ,@UserId ="   + modGeneral.gFixQuotes(userId);
//            sSQL += " ,@Remarks ="  + modGeneral.gFixQuotes(remarks);

//            bool rtn = GetData(ref rs, sSQL);
//            if (rtn && rs.Read())
//                HistoryId = DBHelper.SafeStr(rs[0]);
//            return rtn;
//        }
//        catch (Exception e) { ErrMessage = e.Message; return false; }
//        finally { rs?.Close(); }
//    }

//    public bool LoadAllRecords(ref DataSet rs)
//    {
//        try
//        {
//            string sSQL = "exec App_Activity_History_sel";
//            sSQL += "  @TableName =" + modGeneral.gFixQuotes(TableName);
//            sSQL += " ,@RecordId =" + modGeneral.gFixQuotes(RecordId);
//            sSQL += " ,@UserId =" + modGeneral.gFixQuotes(UserId);
//            sSQL += " ,@WorkDid =" + modGeneral.gFixQuotes(WorkDid);
//            sSQL += " ,@ExecDateFrom =" + modGeneral.gFixQuotes(ExecDateFrom);
//            sSQL += " ,@ExecDateTo =" + modGeneral.gFixQuotes(ExecDateTo);
//            sSQL += " ,@TopRows =" + modGeneral.gFixQuotes(TopRows);

//            return GetDataSet(ref rs, sSQL);
//        }
//        catch (Exception e) { ErrMessage = e.Message; return false; }
//    }
//}

// ════════════════════════════════════════════════════════════════
//  clsAppActivityHistory.cs  —  App_Code/clsAppActivityHistory.cs
//  C# conversion of clsAppActivityHistory.vb. Inherits cls_Database.
// ════════════════════════════════════════════════════════════════
using System;
using System.Data;
using System.Data.SqlClient;

public class clsAppActivityHistory : cls_Database
{
    public string HistoryId;
    public string TableName;
    public string RecordId;
    public string WorkDid;
    public string Remarks;
    public string ExecDate;
    public string UserId;
    public string ExecDateFrom;
    public string ExecDateTo;
    public string TopRows = "500";

    /// <summary>
    /// Returns the requesting client's IP address, preferring X-Forwarded-For
    /// (set by a reverse proxy/load balancer) over the direct connection address.
    /// </summary>
    private static string GetClientIp()
    {
        var ctx = System.Web.HttpContext.Current;
        if (ctx == null) return "";

        string forwarded = ctx.Request.ServerVariables["HTTP_X_FORWARDED_FOR"];
        if (!string.IsNullOrEmpty(forwarded))
            return forwarded.Split(',')[0].Trim();

        return ctx.Request.UserHostAddress ?? "";
    }

    // ── Call from every Add/Save/Delete ──────────────────────────
    public bool LogActivity(string tableName, string recordId, string action,
                            string userId, string remarks = "")
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec App_Activity_History_ins";
            sSQL += "  @TableName =" + modGeneral.gFixQuotes(tableName);
            sSQL += " ,@RecordId =" + modGeneral.gFixQuotes(recordId);
            sSQL += " ,@WorkDid =" + modGeneral.gFixQuotes(action);
            sSQL += " ,@UserId =" + modGeneral.gFixQuotes(userId);
            sSQL += " ,@Remarks =" + modGeneral.gFixQuotes(remarks);
            // FIX: these two were declared as accepted params on the SP but never sent -
            // your spec requires IP address tracking for the activity log.
            sSQL += " ,@MachineName =" + modGeneral.gFixQuotes(Environment.MachineName);
            sSQL += " ,@IPAddress =" + modGeneral.gFixQuotes(GetClientIp());

            bool rtn = GetData(ref rs, sSQL);
            if (rtn && rs != null && rs.Read())
                HistoryId = DBHelper.SafeStr(rs[0]);
            return rtn;
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { rs?.Close(); }
    }

    public bool LoadAllRecords(ref DataSet rs)
    {
        try
        {
            // Filters at the database level before the TOP(@TopN) cutoff is applied -
            // important for a table this large, since filtering after fetching would
            // silently miss older matching rows that fell outside the fetched window.
            string sSQL = "exec App_Activity_History_sel";
            sSQL += "  @TableName =" + modGeneral.gFixQuotes(TableName);
            sSQL += " ,@RecordId =" + modGeneral.gFixQuotes(RecordId);
            sSQL += " ,@UserId =" + modGeneral.gFixQuotes(UserId);
            sSQL += " ,@WorkDid =" + modGeneral.gFixQuotes(WorkDid);
            sSQL += " ,@DateFrom =" + modGeneral.gFixQuotes(ExecDateFrom);
            sSQL += " ,@DateTo =" + modGeneral.gFixQuotes(ExecDateTo);
            sSQL += " ,@TopN =" + modGeneral.gFixQuotes(TopRows);
            return GetDataSet(ref rs, sSQL);
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
    }
}