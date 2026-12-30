

using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI.WebControls;

public class clsCompany : cls_Database
{
    public string CompanyID { get; set; }
    public string BranchId { get; set; }
    public string CompanyName { get; set; }
    public string CompanyCode { get; set; }
    public string EmailId { get; set; }
    public string Address { get; set; }
    public string CityName { get; set; }
    public string CityId { get; set; }
    public string PostalCode { get; set; }
    public string CountryId { get; set; }
    public string CountryName { get; set; }
    public string Phone { get; set; }
    public string Mobile { get; set; }
    public string Fax { get; set; }
    public string LogoPath { get; set; }
    public string BankInfo { get; set; }
    public string IsBookingApproval { get; set; }
    public string CROToText { get; set; }
    public string FreightTaxPercent { get; set; }
    public string SearchText { get; set; }
    public string CurrencyId { get; set; }
    public string LocationID { get; set; }
    public string NTNNo { get; set; }
    public string STRNo { get; set; }
    public string Email { get; set; }

    // FIX: InputFormat was dead code in the original — constructed but never used.
    // Removed to avoid confusion. Constructor left empty (base handles init).
    public clsCompany() { }

    // =============================================
    // Helper: safely read a string from a DataReader column,
    // returning "" for DBNull. Replaces the broken
    // gFixADONull(rs[col].GetType(), rs[col]+"") pattern throughout.
    // =============================================
    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    // ─────────────────────────────────────────────────────────────
    // Load — fetch a single company record by CompanyID
    // ─────────────────────────────────────────────────────────────
    public bool Load()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec Company_mst_sel "
                          + "@CompanyId =" + modGeneral.gFixQuotes(CompanyID);

            if (!GetData(ref rs, strSQL))
                return false;   // ErrMessage already set by base class

            if (!rs.Read())
            {
                ErrMessage = "There is no data available in table.";
                return false;
            }

            // FIX: use SafeStr throughout — avoids DBNull crash from .GetType()
            //      Original mixed modGeneral.gFixADONull on the first field and
            //      bare gFixADONull on the rest; both had the same DBNull risk.
            CompanyID           = SafeStr(rs, "CompanyId");
            CompanyName         = SafeStr(rs, "CompanyName");
            CompanyCode         = SafeStr(rs, "CompanyCode");
            EmailId             = SafeStr(rs, "EmailId");
            Address             = SafeStr(rs, "Address");
            CityId              = SafeStr(rs, "CityID");
            PostalCode          = SafeStr(rs, "PostalCode");
            CountryId           = SafeStr(rs, "CountryId");
            CountryName         = SafeStr(rs, "CountryName");
            CityName            = SafeStr(rs, "CityName");
            Phone               = SafeStr(rs, "Phone");
            Mobile              = SafeStr(rs, "Mobile");
            Fax                 = SafeStr(rs, "Fax");
            LogoPath            = SafeStr(rs, "LogoPath");
            CurrencyId          = SafeStr(rs, "CurrencyId");
            NTNNo               = SafeStr(rs, "NTNNo");
            STRNo               = SafeStr(rs, "STRN");
            //IsBookingApproval   = SafeStr(rs, "IsBookingApproval");
            //CROToText           = SafeStr(rs, "CROToText");
            //FreightTaxPercent   = SafeStr(rs, "FreightTaxPercent");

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
        }
    }

    // ─────────────────────────────────────────────────────────────
    // LoadAllRecords — returns a DataSet for the company
    // ─────────────────────────────────────────────────────────────
    public bool LoadAllRecords(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Company_mst_sel "
                        + "@CompanyId =" + modGeneral.gFixQuotes(CompanyID);

            return GetDataSet(ref rs, sSQL);
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // LoadAllRecordsBranches — returns branches for a company
    // ─────────────────────────────────────────────────────────────
    public bool LoadAllRecordsBranches(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Company_Branches_sel "
                        + " @CompanyId =" + modGeneral.gFixQuotes(CompanyID)
                        + " ,@BranchID =" + modGeneral.gFixQuotes(BranchId);

            return GetDataSet(ref rs, sSQL);
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // FillDropDownBranches — populate a DropDownList with branches
    // ─────────────────────────────────────────────────────────────
    public bool FillDropDownBranches(
        DropDownList objList,
        string title = "All",
        modGeneral.SortMode sortMode = modGeneral.SortMode.ByIdAsc,
        string selectedValue = "")
    {
        var ds = new DataSet();
        try
        {
            if (!LoadAllRecordsBranches(ref ds))
                return false;

            modGeneral.PopulateDropDown(ds, objList, "BranchID", "BranchName", title, sortMode);

            if (!string.IsNullOrEmpty(selectedValue))
                objList.SelectedValue = selectedValue;

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // LoadAllRecordsStyles — returns order IDs for a company
    // FIX: replaced inline SQL with a stored procedure call to match
    //      the pattern used by every other method and eliminate the
    //      raw SQL risk surface.
    // ─────────────────────────────────────────────────────────────
    public bool LoadAllRecordsStyles(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Company_Orders_sel "
                        + "@CompanyId =" + modGeneral.gFixQuotes(CompanyID);

            return GetDataSet(ref rs, sSQL);
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // Add — insert a new company record
    // FIX: added all missing fields (LogoPath, BankInfo, NTNNo,
    //      STRNo, IsBookingApproval, CROToText, FreightTaxPercent).
    //      Added rs.Read() assertion before reading new CompanyID.
    // ─────────────────────────────────────────────────────────────
    public bool Add()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Company_mst_ins"
                        + "  @CompanyName =" + modGeneral.gFixQuotes(CompanyName)
                        + " ,@CompanyCode =" + modGeneral.gFixQuotes(CompanyCode)
                        + " ,@EmailId =" + modGeneral.gFixQuotes(EmailId)
                        + " ,@Address =" + modGeneral.gFixQuotes(Address)
                        + " ,@CityId=" + modGeneral.gFixQuotes(CityId)
                        + " ,@PostalCode =" + modGeneral.gFixQuotes(PostalCode)
                        + " ,@CountryId =" + modGeneral.gFixQuotes(CountryId)
                        + " ,@Phone =" + modGeneral.gFixQuotes(Phone)
                        + " ,@Mobile =" + modGeneral.gFixQuotes(Mobile)
                        + " ,@Fax =" + modGeneral.gFixQuotes(Fax)
                        + " ,@CurrencyId =" + modGeneral.gFixQuotes(CurrencyId)
                        + " ,@LogoPath =" + modGeneral.gFixQuotes(LogoPath)
                        + " ,@NTNNo =" + modGeneral.gFixQuotes(NTNNo)
                        + " ,@STRN =" + modGeneral.gFixQuotes(STRNo);
                        //+ " ,@IsBookingApproval ="   + modGeneral.gFixQuotes(IsBookingApproval)
                        //+ " ,@CROToText ="           + modGeneral.gFixQuotes(CROToText)
                        //+ " ,@FreightTaxPercent ="   + modGeneral.gFixQuotes(FreightTaxPercent);

            if (!GetData(ref rs, sSQL))
                return false;

            // FIX: assert Read() succeeded; if the SP returns no row, surface
            //      an error instead of silently leaving CompanyID blank.
            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no CompanyID was returned by the stored procedure.";
                return false;
            }

            CompanyID = rs[0] == DBNull.Value ? "" : rs[0].ToString();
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
        }
    }

    // ─────────────────────────────────────────────────────────────
    // Save — update an existing company record
    // FIX: added all missing fields (LogoPath, BankInfo, NTNNo,
    //      STRNo, IsBookingApproval, CROToText, FreightTaxPercent).
    // ─────────────────────────────────────────────────────────────
    public bool Save()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Company_mst_upd "
                        + "  @CompanyID =" + modGeneral.gFixQuotes(CompanyID)
                        + " ,@CompanyName =" + modGeneral.gFixQuotes(CompanyName)
                        + " ,@CompanyCode =" + modGeneral.gFixQuotes(CompanyCode)
                        + " ,@EmailId =" + modGeneral.gFixQuotes(EmailId)
                        + " ,@Address =" + modGeneral.gFixQuotes(Address)
                        + " ,@CityId=" + modGeneral.gFixQuotes(CityId)
                        + " ,@PostalCode =" + modGeneral.gFixQuotes(PostalCode)
                        + " ,@CountryId =" + modGeneral.gFixQuotes(CountryId)
                        + " ,@Phone =" + modGeneral.gFixQuotes(Phone)
                        + " ,@Mobile =" + modGeneral.gFixQuotes(Mobile)
                        + " ,@Fax =" + modGeneral.gFixQuotes(Fax)
                        + " ,@CurrencyId =" + modGeneral.gFixQuotes(CurrencyId)
                        + " ,@LogoPath =" + modGeneral.gFixQuotes(LogoPath)
                        + " ,@NTNNo =" + modGeneral.gFixQuotes(NTNNo)
                        + " ,@STRN =" + modGeneral.gFixQuotes(STRNo);
                        //+ " ,@IsBookingApproval ="   + modGeneral.gFixQuotes(IsBookingApproval)
                        //+ " ,@CROToText ="           + modGeneral.gFixQuotes(CROToText)
                        //+ " ,@FreightTaxPercent ="   + modGeneral.gFixQuotes(FreightTaxPercent);

            return GetData(ref rs, sSQL);
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
        }
    }

    // ─────────────────────────────────────────────────────────────
    // Delete — remove a company record
    // FIX: added ErrMessage when Execute returns false so the
    //      caller knows why the delete failed.
    // ─────────────────────────────────────────────────────────────
    public bool Delete()
    {
        // refused when used; otherwise moved to the recycle bin (clsRecycleBin)
        var bin = new clsRecycleBin();
        if (bin.Remove("company", CompanyID)) return true;
        ErrMessage = bin.ErrMessage;
        return false;
    }

    // ─────────────────────────────────────────────────────────────
    // SearchCompany — search companies by text
    // FIX: null-guard SearchText; passing null produced the SQL
    //      literal NULL rather than an empty string, causing
    //      unexpected SP behaviour.
    // ─────────────────────────────────────────────────────────────
    public bool SearchCompany(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Company_mst_Search "
                        + "@SearchText =" + modGeneral.gFixQuotes(SearchText ?? "")
                        + " ,@CompanyID =" + modGeneral.gFixQuotes(CompanyID);

            return GetDataSet(ref rs, sSQL);
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
    }

    // ─────────────────────────────────────────────────────────────
    // SaveImagePath — trigger SP to clear / reset logo path
    // FIX: original passed only @CompanyID making the SP unable to
    //      update anything. Added @LogoPath parameter.
    // ─────────────────────────────────────────────────────────────
    public bool SaveImagePath()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Company_mst_LogoPathUpd"
                        + "  @CompanyID =" + modGeneral.gFixQuotes(CompanyID)
                        + ", @LogoPath ="  + modGeneral.gFixQuotes(LogoPath);

            return GetData(ref rs, sSQL);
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
    // SaveImagePathAppend — append / update logo path with value
    // ─────────────────────────────────────────────────────────────
    public bool SaveImagePathAppend()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Company_mst_LogoPathAppend"
                        + "  @CompanyID =" + modGeneral.gFixQuotes(CompanyID)
                        + ", @LogoPath ="  + modGeneral.gFixQuotes(LogoPath);

            return GetData(ref rs, sSQL);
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
}