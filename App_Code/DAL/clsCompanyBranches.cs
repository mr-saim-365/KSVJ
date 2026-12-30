using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI.WebControls;
using static modGeneral;

public class clsCompanyBranches : cls_Database
{
    public string BranchID { get; set; }
    public string CompanyID { get; set; }
    public string CompanyName { get; set; }
    public string BranchName { get; set; }
    public string EmailId { get; set; }
    public string Address { get; set; }
    public string CityId { get; set; }
    public string PostCode { get; set; }
    public string CountryId { get; set; }
    public string CurrencyId { get; set; }
    public string Phone { get; set; }
    public string CreatedOn { get; set; }
    public string CreatedBy { get; set; }
    public string LastUpdateOn { get; set; }
    public string LastUpdateBy { get; set; }
    public string SearchText { get; set; }

    public clsCompanyBranches() { }

    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    private string NowLit()
    {
        // Pakistan Standard Time (UTC+5), independent of server time zone
        DateTime pkt = DateTime.UtcNow.AddHours(5);
        return modGeneral.gFixQuotes(pkt.ToString(modGeneral.SQLLONGDATEFORMAT));
    }

    public bool Load()
    {
        SqlDataReader rs = null;

        try
        {
            string strSQL = "exec Company_Branches_sel "
                          + "@BranchID =" + modGeneral.gFixQuotes(BranchID);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available in table.";
                return false;
            }

            BranchID = SafeStr(rs, "BranchID");
            CompanyID = SafeStr(rs, "CompanyID");
            CompanyName = SafeStr(rs, "CompanyName");
            BranchName = SafeStr(rs, "BranchName");
            EmailId = SafeStr(rs, "EmailId");
            Address = SafeStr(rs, "Address");
            CityId = SafeStr(rs, "CityId");
            PostCode = SafeStr(rs, "PostCode");
            CountryId = SafeStr(rs, "CountryId");
            CurrencyId = SafeStr(rs, "CurrencyId");
            Phone = SafeStr(rs, "Phone");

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
            string sSQL = "exec Company_Branches_sel "
                        + "@CompanyID =" + modGeneral.gFixQuotes(CompanyID);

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

    /// <summary>
    /// Fill DropDownList with branches for the selected company.
    /// </summary>
    public bool FillDropDownBranches(
        ref DropDownList objList,
        string title = "All",
        SortMode sortMode = SortMode.ByIdAsc,
        string selectedValue = "")
    {
        DataSet ds = new DataSet();

        try
        {
            string sSQL = "exec Company_Branches_sel_dropdown "
                        + "@CompanyID =" + modGeneral.gFixQuotes(CompanyID);

            if (!GetDataSet(ref ds, sSQL))
                return false;

            PopulateDropDown(ds, objList, "BranchID", "BranchName", title, sortMode);

            if (!string.IsNullOrEmpty(selectedValue))
                objList.SelectedValue = selectedValue;

            return true;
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

    public bool SearchBranches(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Company_Branches_search "
                        + "@SearchText =" + modGeneral.gFixQuotes(SearchText ?? "")
                        + " ,@CompanyId =" + modGeneral.gFixQuotes(CompanyID);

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
            string sSQL = "exec Company_Branches_ins "
                        + " @CompanyID =" + modGeneral.gFixQuotes(CompanyID)
                        + ",@BranchName =" + modGeneral.gFixQuotes(BranchName)
                        + ",@Address =" + modGeneral.gFixQuotes(Address)
                        + ",@CityId =" + modGeneral.gFixQuotes(CityId)
                        + ",@PostCode =" + modGeneral.gFixQuotes(PostCode)
                        + ",@CountryId =" + modGeneral.gFixQuotes(CountryId)
                        + ",@CurrencyId =" + modGeneral.gFixQuotes(CurrencyId)
                        + ",@Phone =" + modGeneral.gFixQuotes(Phone)
                        + ",@CreatedOn =" + NowLit()
                        + ",@CreatedBy =" + modGeneral.gFixQuotes(CreatedBy);

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no BranchID was returned by the stored procedure.";
                return false;
            }

            BranchID = rs[0] == DBNull.Value ? "" : rs[0].ToString();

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
            string sSQL = "exec Company_Branches_upd "
                        + " @BranchID =" + modGeneral.gFixQuotes(BranchID)
                        + ",@CompanyID =" + modGeneral.gFixQuotes(CompanyID)
                        + ",@BranchName =" + modGeneral.gFixQuotes(BranchName)
                        + ",@Address =" + modGeneral.gFixQuotes(Address)
                        + ",@CityId =" + modGeneral.gFixQuotes(CityId)
                        + ",@PostCode =" + modGeneral.gFixQuotes(PostCode)
                        + ",@CountryId =" + modGeneral.gFixQuotes(CountryId)
                        + ",@CurrencyId =" + modGeneral.gFixQuotes(CurrencyId)
                        + ",@Phone =" + modGeneral.gFixQuotes(Phone)
                        + ",@LastUpdateOn =" + NowLit()
                        + ",@LastUpdateBy =" + modGeneral.gFixQuotes(LastUpdateBy);

            if (!GetData(ref rs, sSQL))
                return false;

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
        if (bin.Remove("branch", BranchID)) return true;
        ErrMessage = bin.ErrMessage;
        return false;
    }
}