using System;
using System.Data;
using System.Data.SqlClient;

public class clsCompanyEmail : cls_Database
{
    public string Id { get; set; }
    public string CompanyId { get; set; }
    public string ApprovalEmail { get; set; }
    public string LastUpdateUser { get; set; }
    public string LastUpdateDate { get; set; }
    public string SearchText { get; set; }

    public clsCompanyEmail() { }

    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    public bool Load()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec CompanyEmail_sel "
                          + "@Id=" + modGeneral.gFixQuotes(Id)
                          + " , @CompanyId=" + modGeneral.gFixQuotes(CompanyId);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            Id = SafeStr(rs, "Id");
            CompanyId = SafeStr(rs, "CompanyId");
            ApprovalEmail = SafeStr(rs, "ApprovalEmail");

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

    public bool LoadAllRecords(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec CompanyEmail_sel "
                        + "@Id=" + modGeneral.gFixQuotes(Id)
                        + " , @CompanyId=" + modGeneral.gFixQuotes(CompanyId);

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

    public bool Add()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec CompanyEmail_ins"
                        + " @CompanyId =" + modGeneral.gFixQuotes(CompanyId)
                        + ", @ApprovalEmail =" + modGeneral.gFixQuotes(ApprovalEmail)
                        + ", @LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
                        + ", @LastUpdateDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT));

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no Id was returned by the stored procedure.";
                return false;
            }

            Id = rs[0] == DBNull.Value ? "" : rs[0].ToString();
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

    public bool Save()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec CompanyEmail_upd"
                        + "  @Id =" + modGeneral.gFixQuotes(Id)
                        + ", @CompanyId =" + modGeneral.gFixQuotes(CompanyId)
                        + ", @ApprovalEmail =" + modGeneral.gFixQuotes(ApprovalEmail)
                        + ", @LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
                        + ", @LastUpdateDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT));

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read() && rs[0] != DBNull.Value)
                LastUpdateDate = rs[0].ToString();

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

    public bool Delete()
    {
        try
        {
            string sSQL = "exec CompanyEmail_del"
                        + "  @Id =" + modGeneral.gFixQuotes(Id);

            bool rtn = Execute(sSQL);

            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "Delete failed for Id " + Id + ".";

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
}