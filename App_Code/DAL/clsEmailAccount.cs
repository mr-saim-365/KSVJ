using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

public class clsEmailAccount : cls_Database
{
    public string ID             { get; set; }
    public string CompanyId      { get; set; }
    public string BranchId       { get; set; }
    public string EmailSender    { get; set; }
    public string DepartmentName { get; set; }
    public string EmailId        { get; set; }
    public string PassWord       { get; set; }
    public string SMTP           { get; set; }
    public string SMTPPORT       { get; set; }
    public string SSL            { get; set; }
    public string CreatedOn      { get; set; }
    public string CreatedBy      { get; set; }
    public string LastUpdateOn   { get; set; }
    public string LastUpdateBy   { get; set; }

    // Commented-out fields preserved from original VB — uncomment if needed:
    // public string EmailAccountId  { get; set; }
    // public string EmailAddress    { get; set; }
    // public string EmailLogin      { get; set; }
    // public string EmailPassword   { get; set; }
    // public string EmailSMTPServer { get; set; }

    private readonly DateTimeFormatInfo InputFormat;

    public clsEmailAccount()
    {
        InputFormat = new DateTimeFormatInfo
        {
            ShortDatePattern = modGeneral.SHORTDATEFORMATDISPLAY,
            LongDatePattern = modGeneral.LONGDATEFORMATDISPLAY
        };
    }

    // ─────────────────────────────────────────────────────────────
    // Load — fetch a single email account by CompanyId + DepartmentName
    // ─────────────────────────────────────────────────────────────
    public bool Load()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec Company_Email_sel "
                          + "@CompanyId="       + modGeneral.gFixQuotes(CompanyId)
                          + " , @DepartmentName=" + modGeneral.gFixQuotes(DepartmentName);

            if (!GetData(ref rs, strSQL))
            {
                // ErrMessage already set by base class
                return false;
            }

            if (rs.Read())
            {
                ID             = DBHelper.SafeStr(rs["ID"]);
                CompanyId      = DBHelper.SafeStr(rs["CompanyId"]);
                BranchId       = DBHelper.SafeStr(rs["BranchId"]);
                EmailSender    = DBHelper.SafeStr(rs["EmailSender"]);
                DepartmentName = DBHelper.SafeStr(rs["DepartmentName"]);
                EmailId        = DBHelper.SafeStr(rs["EmailId"]);
                PassWord       = DBHelper.SafeStr(rs["PassWord"]);
                SMTP           = DBHelper.SafeStr(rs["SMTP"]);
                SMTPPORT       = DBHelper.SafeStr(rs["SMTPPORT"]);
                SSL            = DBHelper.SafeStr(rs["SSL"]);
                LastUpdateOn   = DBHelper.SafeStr(rs["LastUpdateOn"]);
                LastUpdateBy   = DBHelper.SafeStr(rs["LastUpdateBy"]);
                return true;
            }

            ErrMessage = "There is no data available.";
            return false;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    // ─────────────────────────────────────────────────────────────
    // LoadAllRecords — returns a DataSet for a given ID
    // ─────────────────────────────────────────────────────────────
    public bool LoadAllRecords(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Company_Email_sel "
                        + " @Id=" + modGeneral.gFixQuotes(ID);

            bool rtn = GetDataSet(ref rs, sSQL);
            return rtn;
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

    // ─────────────────────────────────────────────────────────────
    // Add — insert a new email account record
    // ─────────────────────────────────────────────────────────────
    public bool Add()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Company_Email_ins "
                        // + "  @ID ="            + gFixQuotes(ID)          // commented out in original
                        + "   @CompanyId ="      + modGeneral.gFixQuotes(CompanyId)
                        + " , @BranchId ="       + modGeneral.gFixQuotes(BranchId)
                        + " , @EmailSender ="    + modGeneral.gFixQuotes(EmailSender)
                        + " , @DepartmentName =" + modGeneral.gFixQuotes(DepartmentName)
                        + " , @EmailId ="        + modGeneral.gFixQuotes(EmailId)
                        + " , @PassWord ="       + modGeneral.gFixQuotes(PassWord)
                        + " , @SMTP ="           + modGeneral.gFixQuotes(SMTP)
                        + " , @SMTPPORT ="       + modGeneral.gFixQuotes(SMTPPORT)
                        + " , @SSL ="            + modGeneral.gFixQuotes(SSL)
                        + " , @CreatedBy ="      + modGeneral.gFixQuotes(CreatedBy)
                        + " , @CreatedOn ="      + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT))
                        + " , @LastUpdateBy ="   + modGeneral.gFixQuotes(LastUpdateBy)
                        + " , @LastUpdateOn ="   + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT));

            if (!GetData(ref rs, sSQL))
            {
                return false;
            }

            if (rs.Read())
                ID = DBHelper.SafeStr(rs[0]);

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    // ─────────────────────────────────────────────────────────────
    // Save — update an existing email account record
    // ─────────────────────────────────────────────────────────────
    public bool Save()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Company_Email_upd "
                        + "  @ID ="            + modGeneral.gFixQuotes(ID)
                        + " , @CompanyId ="    + modGeneral.gFixQuotes(CompanyId)
                        + " , @BranchId ="     + modGeneral.gFixQuotes(BranchId)
                        + " , @EmailSender ="  + modGeneral.gFixQuotes(EmailSender)
                        + " , @DepartmentName =" + modGeneral.gFixQuotes(DepartmentName)
                        + " , @EmailId ="      + modGeneral.gFixQuotes(EmailId)
                        + " , @SMTP ="         + modGeneral.gFixQuotes(SMTP)
                        + " , @SMTPPORT ="     + modGeneral.gFixQuotes(SMTPPORT)
                        + " , @SSL ="          + modGeneral.gFixQuotes(SSL)
                        + " , @LastUpdateBy =" + modGeneral.gFixQuotes(LastUpdateBy)
                        + " , @LastUpdateOn =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT));

            if (!GetData(ref rs, sSQL))
            {
                return false;
            }

            if (rs.Read())
                LastUpdateOn = DBHelper.SafeStr(rs[0]);

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    // ─────────────────────────────────────────────────────────────
    // Delete — remove an email account record by ID
    // ─────────────────────────────────────────────────────────────
    public bool Delete()
    {
        try
        {
            string sSQL = "exec Company_Email_del"
                        + "  @Id =" + modGeneral.gFixQuotes(ID);

            return Execute(sSQL);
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
