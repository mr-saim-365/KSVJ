// ════════════════════════════════════════════════════════════════
//  clsEmailLog.cs  —  App_Code/clsEmailLog.cs
//  C# conversion of clsEmailLog.vb. Inherits cls_Database.
//  CRUD over Company_EmailLog via _ins/_sel/_upd/_del procs.
// ════════════════════════════════════════════════════════════════
using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

public class clsEmailLog : cls_Database
{
    public string LogID;
    public string CompanyId;
    public string BranchId;
    public string ReportName;
    public string SendingFrequency;
    public string SentDate;
    public string Status;
    public string CreatedOn;
    public string CreatedBy;
    public string LastUpdateOn;
    public string LastUpdateBy;

    // Extended columns
    public string PageName       = "";
    public string SentFrom       = "";
    public string SentTo         = "";
    public string Subject        = "";
    public string SmtpHost       = "";
    public string SmtpPort       = "";
    public string SslProtocol    = "";
    public string AttemptCount   = "1";
    public string ErrorMessage   = "";
    public string ServerIP       = "";
    public string SmtpMessageID  = "";
    public string SentByUser     = "";
    public string ClientIP       = "";
    public string DurationMs     = "";

    private readonly DateTimeFormatInfo InputFormat = new DateTimeFormatInfo();

    public clsEmailLog()
    {
        InputFormat.ShortDatePattern = modGeneral.SHORTDATEFORMATDISPLAY;
        InputFormat.LongDatePattern  = modGeneral.LONGDATEFORMATDISPLAY;
    }

    public bool Add()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Company_EmailLog_ins ";
            sSQL += "  @CompanyID ="       + modGeneral.gFixQuotes(CompanyId);
            sSQL += ", @BranchID ="        + modGeneral.gFixQuotes(BranchId);
            sSQL += ", @ReportName ="      + modGeneral.gFixQuotes(ReportName);
            sSQL += ", @SendingFrequency =" + modGeneral.gFixQuotes(SendingFrequency);
            sSQL += ", @SentDate ="        + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT));
            sSQL += ", @Status ="          + modGeneral.gFixQuotes(Status);
            sSQL += ", @PageName ="        + modGeneral.gFixQuotes(PageName);
            sSQL += ", @SentFrom ="        + modGeneral.gFixQuotes(SentFrom);
            sSQL += ", @SentTo ="          + modGeneral.gFixQuotes(SentTo);
            sSQL += ", @Subject ="         + modGeneral.gFixQuotes(Subject);
            sSQL += ", @SmtpHost ="        + modGeneral.gFixQuotes(SmtpHost);
            sSQL += ", @SmtpPort ="        + modGeneral.gFixQuotes(SmtpPort);
            sSQL += ", @SslProtocol ="     + modGeneral.gFixQuotes(SslProtocol);
            sSQL += ", @AttemptCount ="    + modGeneral.gFixQuotes(AttemptCount);
            sSQL += ", @ErrorMessage ="    + modGeneral.gFixQuotes(ErrorMessage);
            sSQL += ", @ServerIP ="        + modGeneral.gFixQuotes(ServerIP);
            sSQL += ", @SmtpMessageID ="   + modGeneral.gFixQuotes(SmtpMessageID);
            sSQL += ", @SentByUser ="      + modGeneral.gFixQuotes(SentByUser);
            sSQL += ", @ClientIP ="        + modGeneral.gFixQuotes(ClientIP);
            sSQL += ", @DurationMs ="      + modGeneral.gFixQuotes(DurationMs);

            bool rtn = GetData(ref rs, sSQL);
            if (rtn) { if (rs.Read()) LogID = DBHelper.SafeStr(rs[0]); }
            else return false;
            return rtn;
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { rs?.Close(); CloseDatabase(); }
    }

    public bool Load()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec Company_EmailLog_sel ";
            strSQL += "@LogID=" + modGeneral.gFixQuotes(LogID);

            bool bRtn = GetData(ref rs, strSQL);
            if (bRtn)
            {
                if (rs.Read())
                {
                    LogID            = DBHelper.SafeStr(rs["LogID"]);
                    CompanyId        = DBHelper.SafeStr(rs["CompanyId"]);
                    BranchId         = DBHelper.SafeStr(rs["BranchId"]);
                    ReportName       = DBHelper.SafeStr(rs["ReportName"]);
                    SendingFrequency = DBHelper.SafeStr(rs["SendingFrequency"]);
                    SentDate         = DBHelper.SafeStr(rs["SentDate"]);
                    Status           = DBHelper.SafeStr(rs["Status"]);
                    LastUpdateOn     = DBHelper.SafeStr(rs["LastUpdateOn"]);
                    LastUpdateBy     = DBHelper.SafeStr(rs["LastUpdateBy"]);
                    return true;
                }
                ErrMessage = "There is no data available.";
                return false;
            }
            return false;
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { rs?.Close(); CloseDatabase(); }
    }

    public bool LoadAllRecords(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Company_EmailLog_sel ";
            sSQL += " @LogID=" + modGeneral.gFixQuotes(LogID);
            return GetDataSet(ref rs, sSQL);
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool Save()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Company_EmailLog_upd ";
            sSQL += "  @LogID ="            + modGeneral.gFixQuotes(LogID);
            sSQL += " , @CompanyId ="       + modGeneral.gFixQuotes(CompanyId);
            sSQL += " , @BranchId ="        + modGeneral.gFixQuotes(BranchId);
            sSQL += " , @ReportName ="      + modGeneral.gFixQuotes(ReportName);
            sSQL += " , @SendingFrequency =" + modGeneral.gFixQuotes(SendingFrequency);
            sSQL += " , @SentDate ="        + modGeneral.gFixQuotes(SentDate);
            sSQL += " , @Status ="          + modGeneral.gFixQuotes(Status);
            sSQL += " , @LastUpdateBy ="    + modGeneral.gFixQuotes(LastUpdateBy);
            sSQL += " , @LastUpdateOn ="    + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT));

            bool rtn = GetData(ref rs, sSQL);
            if (rtn) { if (rs.Read()) LastUpdateOn = DBHelper.SafeStr(rs[0]); }
            else return false;
            return rtn;
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { rs?.Close(); CloseDatabase(); }
    }

    public bool Delete()
    {
        try
        {
            string sSQL = "exec Company_EmailLog_del";
            sSQL += "  @LogID =" + modGeneral.gFixQuotes(LogID);
            return Execute(sSQL);
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { CloseDatabase(); }
    }
}
