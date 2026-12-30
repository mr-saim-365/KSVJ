using System;
using System.Data;
using System.Data.SqlClient;

public class cls_City : cls_Database
{
    public string CountryID { get; set; }
    public string CompanyID { get; set; }
    public string CityId { get; set; }
    public string CountryCode { get; set; }
    public string CountryName { get; set; }
    public string CityCode { get; set; }
    public string CityName { get; set; }
    public string LastUpdateUser { get; set; }
    public string LastUpdateDate { get; set; }
    public string SearchText { get; set; }

    public cls_City() { }

    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    public bool Load()
    {
        SqlDataReader rs = null;

        try
        {
            string strSQL = "exec City_mst_sel "
                          + "@CountryID=" + modGeneral.gFixQuotes(CountryID)
                          + " , @CityId=" + modGeneral.gFixQuotes(CityId);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            CountryID = SafeStr(rs, "CountryID");
            CountryCode = SafeStr(rs, "CountryCode");
            CountryName = SafeStr(rs, "CountryName");
            CityId = SafeStr(rs, "CityId");
            CityCode = SafeStr(rs, "CityCode");
            CityName = SafeStr(rs, "CityName");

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
            string sSQL = "exec City_mst_sel "
                        + " @CountryID=" + modGeneral.gFixQuotes(CountryID);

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
            string sSQL = "exec City_ins"
                        + " @CityCode =" + modGeneral.gFixQuotes(CityCode)
                        + ", @CityName =" + modGeneral.gFixQuotes(CityName)
                        + ", @CountryID =" + modGeneral.gFixQuotes(CountryID)
                        + ", @LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
                        + ", @LastUpdateDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT));

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no CityId was returned by the stored procedure.";
                return false;
            }

            CityId = rs[0] == DBNull.Value ? "" : rs[0].ToString();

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
            string sSQL = "exec City_upd"
                        + "  @CityId =" + modGeneral.gFixQuotes(CityId)
                        + ", @CityCode =" + modGeneral.gFixQuotes(CityCode)
                        + ", @CityName =" + modGeneral.gFixQuotes(CityName)
                        + ", @CountryID =" + modGeneral.gFixQuotes(CountryID)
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
        // refused when used; otherwise moved to the recycle bin (clsRecycleBin)
        var bin = new clsRecycleBin();
        if (bin.Remove("city", CityId)) return true;
        ErrMessage = bin.ErrMessage;
        return false;
    }

    public bool SearchCity(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec City_mst_search "
                        + " @SearchText =" + modGeneral.gFixQuotes(SearchText ?? "");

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
}