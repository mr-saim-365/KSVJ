using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

public class cls_Country : cls_Database
{

    public string CountryID { get; set; }
    public string CompanyID { get; set; }
    public string CountryCode { get; set; }
    public string CountryName { get; set; }
    public string LangCode { get; set; }
    public string CurrencyCode { get; set; }
    public string CurrencyRate { get; set; }
    public string IsBaseCurrency { get; set; }
    public string LastUpdateUser { get; set; }
    public string LastUpdateDate { get; set; }
    public string SearchText { get; set; }


    public cls_Country() { }


    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    public bool Load()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec Country_sel "
                          + " @CountryID=" + modGeneral.gFixQuotes(CountryID)
                          + " , @IsBaseCurrency=" + modGeneral.gFixQuotes(IsBaseCurrency);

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
            CurrencyCode = SafeStr(rs, "CurrencyCode");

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

    public bool LoadByCurrencyCode()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec Currency_sel "
                          + " @CurrencyCode=" + modGeneral.gFixQuotes(CurrencyCode);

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
            LangCode = SafeStr(rs, "LangCode");
            CurrencyCode = SafeStr(rs, "CurrencyCode");
            CurrencyRate = SafeStr(rs, "CurrencyRate");
            IsBaseCurrency = SafeStr(rs, "IsBaseCurrency");
            LastUpdateUser = SafeStr(rs, "LastUpdateUser");

            // FIX: VB used Format(rs("LastUpdateDate"), LONGDATEFORMATDISPLAY)
            // which crashes on DBNull. Replaced with a safe TryParse approach.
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
            string sSQL = "exec Country_mst_sel "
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

    public bool LoadActiveCountry(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Country_sel "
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

    public bool LoadAllCurrency(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Country_selCurrency";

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
            string sSQL = "exec Country_ins"
                        + "  @CountryCode =" + modGeneral.gFixQuotes(CountryCode)
                        + ", @CountryName =" + modGeneral.gFixQuotes(CountryName)
                        + ", @CurrencyCode =" + modGeneral.gFixQuotes(CurrencyCode)
                        //+ ", @IsBaseCurrency =" + modGeneral.gFixQuotes(IsBaseCurrency)
                        + ", @LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
                        + ", @LastUpdateDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT));

            if (!GetData(ref rs, sSQL))
                return false;

            // FIX: assert Read() succeeded before accessing rs[0]
            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no CountryID was returned by the stored procedure.";
                return false;
            }

            CountryID = rs[0] == DBNull.Value ? "" : rs[0].ToString();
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
            string sSQL = "exec Country_upd"
                        + "  @CountryID =" + modGeneral.gFixQuotes(CountryID)
                        + ", @CountryCode =" + modGeneral.gFixQuotes(CountryCode)
                        + ", @CountryName =" + modGeneral.gFixQuotes(CountryName)
                        + ", @CurrencyCode =" + modGeneral.gFixQuotes(CurrencyCode)
                        //+ ", @IsBaseCurrency =" + modGeneral.gFixQuotes(IsBaseCurrency)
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
        if (bin.Remove("country", CountryID)) return true;
        ErrMessage = bin.ErrMessage;
        return false;
    }

    public bool SearchCountry(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Country_search "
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