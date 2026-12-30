using System;
using System.Data;
using System.Data.SqlClient;

public class clsLnkUserType : cls_Database
{
    public string UserID { get; set; }
    public string UserTypeId { get; set; }
    public string LastUpdateUser { get; set; }
    public string LastUpdateDate { get; set; }
    public string CompanyId { get; set; }

    public clsLnkUserType() { }

    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    public bool Load()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec LnkUserType_sel "
                          + "@UserID=" + modGeneral.gFixQuotes(UserID);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            UserID = SafeStr(rs, "UserID");
            CompanyId = SafeStr(rs, "CompanyID");
            UserTypeId = SafeStr(rs, "UserTypeId");
            LastUpdateUser = SafeStr(rs, "LastUpdateUser");

            object rawDate = rs["LastUpdateDate"];
            if (rawDate != DBNull.Value && DateTime.TryParse(rawDate.ToString(), out DateTime parsedDate))
                LastUpdateDate = parsedDate.ToString(modGeneral.LONGDATEFORMATDISPLAY);
            else
                LastUpdateDate = "";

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
            string sSQL = "exec LnkUserType_sel "
                        + " @UserID=" + modGeneral.gFixQuotes(UserID)
                        + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyId);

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
            string sSQL = "exec LnkUserType_ins"
                        + "  @UserID =" + modGeneral.gFixQuotes(UserID)
                        + ", @UserTypeId =" + modGeneral.gFixQuotes(UserTypeId)
                        + ", @LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
                        + ", @LastUpdateDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT));

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no UserID was returned by the stored procedure.";
                return false;
            }

            UserID = rs[0] == DBNull.Value ? "" : rs[0].ToString();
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
            string sSQL = "exec LnkUserType_upd"
                        + "  @UserID =" + modGeneral.gFixQuotes(UserID)
                        + ", @UserTypeId =" + modGeneral.gFixQuotes(UserTypeId)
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
            string sSQL = "exec LnkUserType_del"
                        + "  @UserID =" + modGeneral.gFixQuotes(UserID);

            bool rtn = Execute(sSQL);

            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "Delete failed for UserID " + UserID + ".";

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