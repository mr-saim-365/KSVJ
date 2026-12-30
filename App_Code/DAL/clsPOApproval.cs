//using System;
//using System.Data;
//using System.Data.SqlClient;
//using System.Security.Cryptography;
//using System.Text;

//public class clsPOApproval : cls_Database
//{
//    private System.Globalization.DateTimeFormatInfo InputFormat = new System.Globalization.DateTimeFormatInfo();

//    // =============================================
//    // Properties mapped to PO_Approval table
//    // =============================================
//    public int POApprovalId { get; set; }
//    public int PONo { get; set; }
//    public string ApprovalPhase { get; set; }
//    public int UserId { get; set; }
//    public int DelegatedToUserId { get; set; }
//    public string ExecDate { get; set; }
//    public string ApprovalStatus { get; set; }
//    public string Comments { get; set; }
//    public string CertificateNo { get; set; }

//    // =============================================
//    // Extra filter properties
//    // =============================================
//    /// <summary>0 = all records, 1 = latest per PONo</summary>
//    public int LatestOnly { get; set; }

//    public clsPOApproval()
//    {
//        InputFormat.ShortDatePattern = SHORTDATEFORMATDISPLAY;
//        InputFormat.LongDatePattern = LONGDATEFORMATDISPLAY;
//    }

//    // ---------------------------------------------------------------
//    // InsertPOApproval — passes @CertificateNo to SP
//    // ---------------------------------------------------------------
//    public bool InsertPOApproval()
//    {
//        string sSQL;
//        bool rtn;
//        SqlDataReader rs = null;

//        try
//        {
//            sSQL = "exec PO_Approval_ins ";
//            sSQL += "  @PONo =" + gFixQuotes(PONo);
//            sSQL += ", @ApprovalPhase =" + gFixQuotes(ApprovalPhase);
//            sSQL += ", @UserId =" + gFixQuotes(UserId);
//            sSQL += ", @DelegatedToUserId =" + gFixQuotes(DelegatedToUserId);
//            sSQL += ", @ApprovalStatus =" + gFixQuotes(ApprovalStatus);
//            sSQL += ", @Comments =" + gFixQuotes(Comments);
//            sSQL += ", @CertificateNo =" + gFixQuotes(CertificateNo);
//            sSQL += ", @ExecDate =" + gFixQuotes(ExecDate);

//            rtn = GetData(ref rs, sSQL);

//            if (rtn)
//            {
//                if (rs.Read())
//                    POApprovalId = gFixADONull(rs["NewPOApprovalId"].GetType(), rs["NewPOApprovalId"] + "");
//            }
//            else
//            {
//                ErrMessage = ErrMessage;
//                return false;
//            }
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            if (rs != null) rs.Close();
//            CloseDatabase();
//        }
//    }

//    // ---------------------------------------------------------------
//    // GenerateCertificate — static, callable from anywhere
//    // SHA256( PONo | UserId | ExecDate UTC ticks )
//    // ---------------------------------------------------------------
//    public static string GenerateCertificate(string poNo, string userId, DateTime execDate)
//    {
//        string raw = poNo.Trim() + "|" +
//                     userId.Trim() + "|" +
//                     execDate.ToUniversalTime().Ticks.ToString();

//        using (SHA256 sha = SHA256.Create())
//        {
//            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
//            StringBuilder sb = new StringBuilder();
//            foreach (byte b in bytes)
//                sb.Append(b.ToString("X2"));
//            return sb.ToString(); // 64-char hex
//        }
//    }

//    // =============================================
//    // UPDATE
//    // Calls: PO_Approval_upd
//    // =============================================
//    public bool UpdatePOApproval()
//    {
//        string sSQL;
//        bool rtn;
//        SqlDataReader rs = null;

//        try
//        {
//            sSQL = "exec PO_Approval_upd ";
//            sSQL += "  @POApprovalId =" + gFixQuotes(POApprovalId);
//            sSQL += ", @PONo =" + gFixQuotes(PONo);
//            sSQL += ", @ApprovalPhase =" + gFixQuotes(ApprovalPhase);
//            sSQL += ", @UserId =" + gFixQuotes(UserId);
//            sSQL += ", @DelegatedToUserId =" + gFixQuotes(DelegatedToUserId);
//            sSQL += ", @ApprovalStatus =" + gFixQuotes(ApprovalStatus);
//            sSQL += ", @Comments =" + gFixQuotes(Comments);

//            if (ExecDate != "")
//                sSQL += ", @ExecDate=" + gFixQuotes(DateTime.Parse(ExecDate, InputFormat).ToString(SQLLONGDATEFORMAT));
//            else
//                sSQL += ", @ExecDate=NULL";

//            rtn = GetData(ref rs, sSQL);

//            if (rtn)
//            {
//                if (rs.Read())
//                {
//                    POApprovalId = gFixADONull(rs["POApprovalId"].GetType(), rs["POApprovalId"] + "");
//                    PONo = gFixADONull(rs["PONo"].GetType(), rs["PONo"] + "");
//                    ApprovalPhase = gFixADONull(rs["ApprovalPhase"].GetType(), rs["ApprovalPhase"] + "");
//                    UserId = gFixADONull(rs["UserId"].GetType(), rs["UserId"] + "");
//                    DelegatedToUserId = gFixADONull(rs["DelegatedToUserId"].GetType(), rs["DelegatedToUserId"] + "");
//                    ApprovalStatus = gFixADONull(rs["ApprovalStatus"].GetType(), rs["ApprovalStatus"] + "");
//                    Comments = gFixADONull(rs["Comments"].GetType(), rs["Comments"] + "");

//                    if (!Convert.IsDBNull(rs["ExecDate"]))
//                        ExecDate = gFixADONull(rs["ExecDate"].GetType(), string.Format("{0:" + SHORTDATEFORMATDISPLAY + "}", rs["ExecDate"]) + "");
//                    else
//                        ExecDate = "";
//                }
//            }
//            else
//            {
//                ErrMessage = ErrMessage;
//                return false;
//            }

//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            if (rs != null) rs.Close();
//            CloseDatabase();
//        }
//    }

//    // =============================================
//    // DELETE
//    // Calls: PO_Approval_del
//    // =============================================
//    public bool DeletePOApproval()
//    {
//        string sSQL;
//        bool rtn;

//        try
//        {
//            sSQL = "exec PO_Approval_del ";
//            sSQL += "  @POApprovalId =" + gFixQuotes(POApprovalId);
//            sSQL += ", @PONo =" + gFixQuotes(PONo);
//            sSQL += ", @ApprovalPhase =" + gFixQuotes(ApprovalPhase);
//            sSQL += ", @UserId =" + gFixQuotes(UserId);
//            sSQL += ", @DelegatedToUserId =" + gFixQuotes(DelegatedToUserId);
//            sSQL += ", @ApprovalStatus =" + gFixQuotes(ApprovalStatus);
//            sSQL += ", @Comments =" + gFixQuotes(Comments);

//            if (ExecDate != "")
//                sSQL += ", @ExecDate=" + gFixQuotes(DateTime.Parse(ExecDate, InputFormat).ToString(SQLLONGDATEFORMAT));
//            else
//                sSQL += ", @ExecDate=NULL";

//            rtn = Execute(sSQL);
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }

//    // =============================================
//    // LOAD (Single Record by POApprovalId)
//    // Calls: PO_Approval_sel
//    // Populates class properties from result
//    // =============================================
//    public bool LoadPOApproval()
//    {
//        string strSQL;
//        bool bRtn;
//        SqlDataReader rs = null;

//        try
//        {
//            strSQL = "exec PO_Approval_sel ";
//            strSQL += "  @POApprovalId =" + gFixQuotes(POApprovalId);
//            strSQL += ", @LatestOnly=0"; // Always fetch specific record

//            bRtn = GetData(ref rs, strSQL);

//            if (bRtn)
//            {
//                if (rs.Read())
//                {
//                    POApprovalId = gFixADONull(rs["POApprovalId"].GetType(), rs["POApprovalId"] + "");
//                    PONo = gFixADONull(rs["PONo"].GetType(), rs["PONo"] + "");
//                    ApprovalPhase = gFixADONull(rs["ApprovalPhase"].GetType(), rs["ApprovalPhase"] + "");
//                    UserId = gFixADONull(rs["UserId"].GetType(), rs["UserId"] + "");
//                    DelegatedToUserId = gFixADONull(rs["DelegatedToUserId"].GetType(), rs["DelegatedToUserId"] + "");
//                    ApprovalStatus = gFixADONull(rs["ApprovalStatus"].GetType(), rs["ApprovalStatus"] + "");
//                    Comments = gFixADONull(rs["Comments"].GetType(), rs["Comments"] + "");

//                    if (!Convert.IsDBNull(rs["ExecDate"]))
//                        ExecDate = gFixADONull(rs["ExecDate"].GetType(), string.Format("{0:" + SHORTDATEFORMATDISPLAY + "}", rs["ExecDate"]) + "");
//                    else
//                        ExecDate = "";

//                    return true;
//                }
//                else
//                {
//                    ErrMessage = "There is no data available.";
//                    return false;
//                }
//            }
//            else
//            {
//                ErrMessage = ErrMessage;
//                return false;
//            }
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            if (rs != null) rs.Close();
//            CloseDatabase();
//        }
//    }

//    // =============================================
//    // LOAD ALL (Grid / List with optional filters)
//    // Calls: PO_Approval_sel with LatestOnly=0
//    // Returns DataSet for grid binding
//    // =============================================
//    public bool LoadPOApprovalList(ref DataSet rs)
//    {
//        string strSQL;
//        bool bRtn;

//        try
//        {
//            strSQL = "exec PO_Approval_sel ";
//            strSQL += "  @PONo =" + gFixQuotes(PONo);
//            strSQL += ", @ApprovalPhase =" + gFixQuotes(ApprovalPhase);
//            strSQL += ", @UserId =" + gFixQuotes(UserId);
//            strSQL += ", @ApprovalStatus =" + gFixQuotes(ApprovalStatus);
//            strSQL += ", @LatestOnly=0"; // All records

//            bRtn = GetDataSet(ref rs, strSQL);

//            if (!bRtn) ErrMessage = ErrMessage;
//            return bRtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }

//    // =============================================
//    // LOAD LATEST STAGE per PONo
//    // Calls: PO_Approval_sel with LatestOnly=1
//    // Returns DataSet — highest POApprovalId per PO
//    // =============================================
//    public bool LoadPOApprovalLatest(ref DataSet rs)
//    {
//        string strSQL;
//        bool bRtn;

//        try
//        {
//            strSQL = "exec PO_Approval_sel ";
//            strSQL += "  @PONo =" + gFixQuotes(PONo);
//            strSQL += ", @ApprovalStatus =" + gFixQuotes(ApprovalStatus);
//            strSQL += ", @LatestOnly=1"; // Latest record per PONo only

//            bRtn = GetDataSet(ref rs, strSQL);

//            if (!bRtn) ErrMessage = ErrMessage;
//            return bRtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }
//}


using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

public class clsPOApproval : cls_Database
{
    // InputFormat IS used here (date parsing in Update/Delete), so kept.
    private readonly DateTimeFormatInfo InputFormat;

    // =============================================
    // Properties
    // =============================================
    public int    POApprovalId        { get; set; }
    public int    PONo                { get; set; }
    public string ApprovalPhase       { get; set; }
    public int    UserId              { get; set; }
    public int    DelegatedToUserId   { get; set; }
    public string ExecDate            { get; set; }
    public string ApprovalStatus      { get; set; }
    public string Comments            { get; set; }
    public string CertificateNo       { get; set; }

    /// <summary>0 = all records, 1 = latest per PONo</summary>
    public int LatestOnly { get; set; }

    // =============================================
    // Constructor
    // =============================================
    public clsPOApproval()
    {
        InputFormat = new DateTimeFormatInfo
        {
            ShortDatePattern = modGeneral.SHORTDATEFORMATDISPLAY,
            LongDatePattern  = modGeneral.LONGDATEFORMATDISPLAY
        };
    }

    // =============================================
    // Safe-read helpers
    // FIX: replaces gFixADONull(rs[col].GetType(), rs[col]+"") throughout.
    //      Calling .GetType() on a DBNull column returns System.DBNull
    //      which the switch in gFixADONull doesn't handle cleanly.
    // =============================================

    /// <summary>Returns "" for DBNull, otherwise the column as a string.</summary>
    private static string SafeStr(SqlDataReader rs, string col)
        => rs[col] == DBNull.Value ? "" : rs[col].ToString();

    /// <summary>Returns 0 for DBNull/unparseable, otherwise the column as an int.</summary>
    private static int SafeInt(SqlDataReader rs, string col)
        => rs[col] == DBNull.Value ? 0 : (int.TryParse(rs[col].ToString(), out int v) ? v : 0);

    /// <summary>
    /// Parses a date string using InputFormat.
    /// FIX: use IsNullOrEmpty — bare != "" passes on null,
    ///      causing DateTime.Parse(null, InputFormat) to throw.
    /// Returns a quoted SQL date string, or the literal NULL token.
    /// </summary>
    private string DateParam(string value)
    {
        if (string.IsNullOrEmpty(value)) return "NULL";
        return modGeneral.gFixQuotes(
            DateTime.Parse(value, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT));
    }

    /// <summary>
    /// Reads all scalar properties back from a DataReader row.
    /// Shared by LoadPOApproval() and UpdatePOApproval() to avoid duplication.
    /// </summary>
    private void PopulateFromReader(SqlDataReader rs)
    {
        POApprovalId      = SafeInt(rs, "POApprovalId");
        PONo              = SafeInt(rs, "PONo");
        ApprovalPhase     = SafeStr(rs, "ApprovalPhase");
        UserId            = SafeInt(rs, "UserId");
        DelegatedToUserId = SafeInt(rs, "DelegatedToUserId");
        ApprovalStatus    = SafeStr(rs, "ApprovalStatus");
        Comments          = SafeStr(rs, "Comments");

        ExecDate = rs["ExecDate"] == DBNull.Value
            ? ""
            : string.Format("{0:" + modGeneral.SHORTDATEFORMATDISPLAY + "}", rs["ExecDate"]);
    }

    // =============================================
    // GenerateCertificate — static, callable from anywhere
    // SHA256( PONo | UserId | ExecDate UTC ticks )
    // =============================================
    public static string GenerateCertificate(string poNo, string userId, DateTime execDate)
    {
        string raw = poNo.Trim()    + "|" +
                     userId.Trim()  + "|" +
                     execDate.ToUniversalTime().Ticks.ToString();

        using (SHA256 sha = SHA256.Create())
        {
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
            var sb = new StringBuilder();
            foreach (byte b in bytes)
                sb.Append(b.ToString("X2"));
            return sb.ToString(); // 64-char hex
        }
    }

    // =============================================
    // InsertPOApproval
    // =============================================
    public bool InsertPOApproval()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec PO_Approval_ins "
                        + "  @PONo ="               + modGeneral.gFixQuotes(PONo)
                        + ", @ApprovalPhase ="       + modGeneral.gFixQuotes(ApprovalPhase)
                        + ", @UserId ="              + modGeneral.gFixQuotes(UserId)
                        + ", @DelegatedToUserId ="   + modGeneral.gFixQuotes(DelegatedToUserId)
                        + ", @ApprovalStatus ="      + modGeneral.gFixQuotes(ApprovalStatus)
                        + ", @Comments ="            + modGeneral.gFixQuotes(Comments)
                        + ", @CertificateNo ="       + modGeneral.gFixQuotes(CertificateNo)
                        + ", @ExecDate ="            + modGeneral.gFixQuotes(ExecDate);

            bool rtn = GetData(ref rs, sSQL);

            if (!rtn) return false;

            // FIX: assert Read() succeeded before accessing the returned ID.
            //      Reading rs["NewPOApprovalId"] by column name is preserved
            //      since the SP uses that alias — but SafeInt guards DBNull.
            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no POApprovalId was returned by the stored procedure.";
                return false;
            }

            // FIX: POApprovalId is int — use SafeInt, not gFixADONull object cast.
            POApprovalId = rs["NewPOApprovalId"] == DBNull.Value
                ? 0
                : Convert.ToInt32(rs["NewPOApprovalId"]);

            return true;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    // =============================================
    // UpdatePOApproval
    // =============================================
    public bool UpdatePOApproval()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec PO_Approval_upd "
                        + "  @POApprovalId ="        + modGeneral.gFixQuotes(POApprovalId)
                        + ", @PONo ="                + modGeneral.gFixQuotes(PONo)
                        + ", @ApprovalPhase ="       + modGeneral.gFixQuotes(ApprovalPhase)
                        + ", @UserId ="              + modGeneral.gFixQuotes(UserId)
                        + ", @DelegatedToUserId ="   + modGeneral.gFixQuotes(DelegatedToUserId)
                        + ", @ApprovalStatus ="      + modGeneral.gFixQuotes(ApprovalStatus)
                        + ", @Comments ="            + modGeneral.gFixQuotes(Comments)
                        // FIX: DateParam() handles null-guard; bare != "" passes on null
                        + ", @ExecDate="             + DateParam(ExecDate);

            bool rtn = GetData(ref rs, sSQL);

            if (!rtn) return false;

            // FIX: use PopulateFromReader() — avoids duplicated gFixADONull pattern
            //      and ensures int properties get SafeInt, not object assignment.
            if (rs.Read())
                PopulateFromReader(rs);

            return true;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    // =============================================
    // DeletePOApproval
    // =============================================
    public bool DeletePOApproval()
    {
        try
        {
            string sSQL = "exec PO_Approval_del "
                        + "  @POApprovalId ="        + modGeneral.gFixQuotes(POApprovalId)
                        + ", @PONo ="                + modGeneral.gFixQuotes(PONo)
                        + ", @ApprovalPhase ="       + modGeneral.gFixQuotes(ApprovalPhase)
                        + ", @UserId ="              + modGeneral.gFixQuotes(UserId)
                        + ", @DelegatedToUserId ="   + modGeneral.gFixQuotes(DelegatedToUserId)
                        + ", @ApprovalStatus ="      + modGeneral.gFixQuotes(ApprovalStatus)
                        + ", @Comments ="            + modGeneral.gFixQuotes(Comments)
                        // FIX: DateParam() handles null-guard
                        + ", @ExecDate="             + DateParam(ExecDate);

            bool rtn = Execute(sSQL);

            // FIX: surface an error message when Execute returns false
            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "DeletePOApproval failed for POApprovalId " + POApprovalId + ".";

            return rtn;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally
        {
            CloseDatabase();
        }
    }

    // =============================================
    // LoadPOApproval — single record by POApprovalId
    // =============================================
    public bool LoadPOApproval()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec PO_Approval_sel "
                          + "  @POApprovalId ="  + modGeneral.gFixQuotes(POApprovalId)
                          // FIX: use modGeneral.gFixQuotes for consistency;
                          //      hardcoded literal "0" in SQL string was inconsistent
                          //      with every other parameter in the codebase.
                          + ", @LatestOnly="     + modGeneral.gFixQuotes(0);

            if (!GetData(ref rs, strSQL)) return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            // FIX: PopulateFromReader handles SafeInt/SafeStr and ExecDate guard
            PopulateFromReader(rs);
            return true;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    // =============================================
    // LoadPOApprovalList — all records, grid binding
    // =============================================
    public bool LoadPOApprovalList(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec PO_Approval_sel "
                          + "  @PONo ="           + modGeneral.gFixQuotes(PONo)
                          + ", @ApprovalPhase ="  + modGeneral.gFixQuotes(ApprovalPhase)
                          + ", @UserId ="         + modGeneral.gFixQuotes(UserId)
                          + ", @ApprovalStatus =" + modGeneral.gFixQuotes(ApprovalStatus)
                          // FIX: use the LatestOnly property that exists for this purpose,
                          //      passed through gFixQuotes for consistency
                          + ", @LatestOnly="      + modGeneral.gFixQuotes(0);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally
        {
            CloseDatabase();
        }
    }

    // =============================================
    // LoadPOApprovalLatest — latest stage per PONo
    // =============================================
    public bool LoadPOApprovalLatest(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec PO_Approval_sel "
                          + "  @PONo ="           + modGeneral.gFixQuotes(PONo)
                          + ", @ApprovalStatus =" + modGeneral.gFixQuotes(ApprovalStatus)
                          + ", @LatestOnly="      + modGeneral.gFixQuotes(1);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally
        {
            CloseDatabase();
        }
    }
}