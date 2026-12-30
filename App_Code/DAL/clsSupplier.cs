//using System;
//using System.Data;
//using System.Data.SqlClient;

//public class clsSupplier : cls_Database
//{
//    public string SupplierId { get; set; }
//    public string CompanyId { get; set; }
//    public string SupplierName { get; set; }
//    public string Phone { get; set; }
//    public string Mobile { get; set; }
//    public string Fax { get; set; }
//    public string Email { get; set; }
//    public string Address { get; set; }
//    public string City { get; set; }
//    public string PostCode { get; set; }
//    public string CountryId { get; set; }
//    public string OwnerName { get; set; }
//    public string CNICNo { get; set; }
//    public string ContactPerson1 { get; set; }
//    public string CellNo1 { get; set; }
//    public string ContactPerson2 { get; set; }
//    public string CellNo2 { get; set; }
//    public string IsMultiPurpuse { get; set; }
//    public string CategoryID { get; set; }
//    public string NTNNo { get; set; }
//    public string SalesTaxNo { get; set; }
//    public string SBRNo { get; set; }
//    public string SalesPersonID { get; set; }
//    public string AccountId { get; set; }
//    public string IsActive { get; set; }
//    public string CreditDays { get; set; }
//    public string LastUpdateDate { get; set; }
//    public string LastUpdateUser { get; set; }
//    public string SearchText { get; set; }
//    public string CountryName { get; set; }
//    public string AccountType { get; set; }
//    public string Category { get; set; }
//    public string IsMultiPurpuse2 { get; set; }
//    public string CurrencyId { get; set; }
//    public string UnderSection { get; set; }
//    public string IncomeTaxDeduction { get; set; }
//    public string ActiveStatus { get; set; }
//    public string Service { get; set; }
//    public string Service1 { get; set; }
//    public string GSTAccount { get; set; }
//    public string IsImporter { get; set; }
//    public string SPId { get; set; }
//    public string IsImporters { get; set; }
//    public string Code { get; set; }
//    public string ReceivableAccountId { get; set; }
//    public string RegistrationType { get; set; }
//    public string IsPartOfAging { get; set; }
//    public string IsPartOfAging1 { get; set; }
//    public string SearchTerm { get; set; }
//    public string FullAddress { get; set; }
//    public string IsExists { get; set; }

//    private System.Globalization.DateTimeFormatInfo InputFormat = new System.Globalization.DateTimeFormatInfo();

//    public clsSupplier()
//    {
//        InputFormat.ShortDatePattern = SHORTDATEFORMATDISPLAY;
//        InputFormat.LongDatePattern = LONGDATEFORMATDISPLAY;
//    }

//    public bool Load()
//    {
//        string strSQL;
//        bool bRtn;
//        SqlDataReader rs = null;

//        try
//        {
//            strSQL = "exec Suppliers_sel2 ";
//            strSQL += " @SupplierId =" + gFixQuotes(SupplierId) + " ";
//            strSQL += " ,@AccountID =" + gFixQuotes(AccountId) + " ";

//            bRtn = GetData(ref rs, strSQL);

//            if (bRtn)
//            {
//                if (rs.Read())
//                {
//                    SupplierId = gFixADONull(rs["SupplierId"].GetType(), rs["SupplierId"] + "");
//                    SupplierName = gFixADONull(rs["SupplierName"].GetType(), rs["SupplierName"] + "");
//                    Code = gFixADONull(rs["Code"].GetType(), rs["Code"] + "");
//                    Email = gFixADONull(rs["Email"].GetType(), rs["Email"] + "");
//                    Address = gFixADONull(rs["Address"].GetType(), rs["Address"] + "");
//                    City = gFixADONull(rs["City"].GetType(), rs["City"] + "");
//                    PostCode = gFixADONull(rs["PostCode"].GetType(), rs["PostCode"] + "");
//                    CountryId = gFixADONull(rs["CountryId"].GetType(), rs["CountryId"] + "");
//                    CurrencyId = gFixADONull(rs["CurrencyId"].GetType(), rs["CurrencyId"] + "");
//                    Phone = gFixADONull(rs["Phone"].GetType(), rs["Phone"] + "");
//                    Mobile = gFixADONull(rs["Mobile"].GetType(), rs["Mobile"] + "");
//                    Fax = gFixADONull(rs["Fax"].GetType(), rs["Fax"] + "");
//                    AccountId = gFixADONull(rs["AccountId"].GetType(), rs["AccountId"] + "");
//                    ReceivableAccountId = gFixADONull(rs["ReceivableAccountId"].GetType(), rs["ReceivableAccountId"] + "");
//                    OwnerName = gFixADONull(rs["OwnerName"].GetType(), rs["OwnerName"] + "");
//                    CNICNo = gFixADONull(rs["CNICNo"].GetType(), rs["CNICNo"] + "");
//                    IsActive = gFixADONull(rs["IsActive"].GetType(), rs["IsActive"] + "");
//                    IsPartOfAging = gFixADONull(rs["IsPartOfAging"].GetType(), rs["IsPartOfAging"] + "");
//                    GSTAccount = gFixADONull(rs["GSTAccount"].GetType(), rs["GSTAccount"] + "");
//                    RegistrationType = gFixADONull(rs["RegistrationType"].GetType(), rs["RegistrationType"] + "");
//                    IsMultiPurpuse = gFixADONull(rs["IsMultiPurpuse"].GetType(), rs["IsMultiPurpuse"] + "");
//                    CompanyId = gFixADONull(rs["CompanyId"].GetType(), rs["CompanyId"] + "");
//                    ContactPerson1 = gFixADONull(rs["ContactPerson1"].GetType(), rs["ContactPerson1"] + "");
//                    CellNo1 = gFixADONull(rs["CellNo1"].GetType(), rs["CellNo1"] + "");
//                    ContactPerson2 = gFixADONull(rs["ContactPerson2"].GetType(), rs["ContactPerson2"] + "");
//                    CellNo2 = gFixADONull(rs["CellNo2"].GetType(), rs["CellNo2"] + "");
//                    CreditDays = gFixADONull(rs["CreditDays"].GetType(), rs["CreditDays"] + "");
//                    CategoryID = gFixADONull(rs["CategoryID"].GetType(), rs["CategoryID"] + "");
//                    Category = gFixADONull(rs["ItemGroupName"].GetType(), rs["ItemGroupName"] + "");
//                    NTNNo = gFixADONull(rs["NTNNo"].GetType(), rs["NTNNo"] + "");
//                    SalesTaxNo = gFixADONull(rs["SalesTaxNo"].GetType(), rs["SalesTaxNo"] + "");
//                    SBRNo = gFixADONull(rs["SBRNo"].GetType(), rs["SBRNo"] + "");
//                    ActiveStatus = gFixADONull(rs["ActiveStatus"].GetType(), rs["ActiveStatus"] + "");
//                    UnderSection = gFixADONull(rs["UnderSection"].GetType(), rs["UnderSection"] + "");
//                    Service = gFixADONull(rs["Service"].GetType(), rs["Service"] + "");
//                    IncomeTaxDeduction = gFixADONull(rs["IncomeTaxDeduction"].GetType(), rs["IncomeTaxDeduction"] + "");
//                    CountryName = gFixADONull(rs["CountryName"].GetType(), rs["CountryName"] + "");
//                    AccountType = gFixADONull(rs["AccountType"].GetType(), rs["AccountType"] + "");
//                    FullAddress = gFixADONull(rs["FullAddress"].GetType(), rs["FullAddress"] + "");
//                    LastUpdateUser = gFixADONull(rs["LastUpdateUser"].GetType(), rs["LastUpdateUser"] + "");
//                    IsImporter = gFixADONull(rs["IsImporter"].GetType(), rs["IsImporter"] + "");
//                    IsImporters = gFixADONull(rs["IsImporters"].GetType(), rs["IsImporters"] + "");

//                    if (!Convert.IsDBNull(rs["LastUpdateDate"]))
//                        LastUpdateDate = gFixADONull(rs["LastUpdateDate"].GetType(), string.Format("{0:" + LONGDATEFORMATDISPLAY + "}", rs["LastUpdateDate"]) + "");
//                    else
//                        LastUpdateDate = "";

//                    return true;
//                }
//                else
//                {
//                    ErrMessage = "There is no data available in table.";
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
//        }
//    }

//    public bool LoadAllSP(ref DataSet rs)
//    {
//        string sSQL;
//        bool rtn;

//        try
//        {
//            sSQL = "exec Work_Distribution_SP_dropdown ";
//            sSQL += " @SpID =" + gFixQuotes(SPId) + " ";
//            sSQL += " ,@CompanyID =" + gFixQuotes(CompanyId) + " ";

//            rtn = GetDataSet(ref rs, sSQL);

//            if (!rtn) ErrMessage = ErrMessage;
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//    }

//    public bool LoadAllRecords(ref DataSet rs)
//    {
//        string sSQL;
//        bool rtn;

//        try
//        {
//            sSQL = "exec Suppliers_sel ";
//            sSQL += " @SupplierId =" + gFixQuotes(SupplierId) + " ";
//            sSQL += " ,@CompanyID =" + gFixQuotes(CompanyId) + " ";
//            sSQL += " ,@CategoryID =" + gFixQuotes(CategoryID) + " ";
//            sSQL += " ,@IsMultipurpuse =" + gFixQuotes(IsMultiPurpuse) + " ";
//            sSQL += " ,@IsPartOfAging =" + gFixQuotes(IsPartOfAging) + " ";
//            sSQL += " ,@IsActive =" + gFixQuotes(IsActive) + " ";
//            sSQL += " ,@IsImporter =" + gFixQuotes(IsImporter) + " ";
//            sSQL += " ,@GSTAccount =" + gFixQuotes(GSTAccount) + " ";
//            sSQL += " ,@AccountId =" + gFixQuotes(AccountId) + " ";

//            rtn = GetDataSet(ref rs, sSQL);

//            if (!rtn) ErrMessage = ErrMessage;
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//    }

//    public bool LoadSupplierAdvanceAccount(ref DataSet rs)
//    {
//        string sSQL;
//        bool rtn;

//        try
//        {
//            sSQL = "exec Suppliers_sel_dropdown_AdvAC ";
//            sSQL += "  @CompanyID =" + gFixQuotes(CompanyId) + " ";
//            sSQL += " ,@SearchTerm=" + gFixQuotes(SearchTerm) + " ";
//            sSQL += " ,@IsImporter=" + gFixQuotes(IsImporter) + " ";

//            rtn = GetDataSet(ref rs, sSQL);

//            if (!rtn) ErrMessage = ErrMessage;
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//    }

//    public bool LoadAllRecordsDropDown(ref DataSet rs)
//    {
//        string sSQL;
//        bool rtn;

//        try
//        {
//            sSQL = "exec Suppliers_sel_dropdown ";
//            sSQL += " @SupplierId =" + gFixQuotes(SupplierId) + " ";
//            sSQL += " ,@CompanyID =" + gFixQuotes(CompanyId) + " ";
//            sSQL += " ,@IsMultipurpuse =" + gFixQuotes(IsMultiPurpuse) + " ";
//            sSQL += " ,@IsImporter=" + gFixQuotes(IsImporter) + " ";
//            sSQL += " ,@IsActive=" + gFixQuotes(IsActive) + " ";
//            sSQL += " ,@SearchText=" + gFixQuotes(SearchText) + " ";

//            rtn = GetDataSet(ref rs, sSQL);

//            if (!rtn) ErrMessage = ErrMessage;
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//    }

//    public bool Add()
//    {
//        string sSQL;
//        bool rtn;
//        SqlDataReader rs = null;

//        try
//        {
//            sSQL = "exec Suppliers_ins ";
//            sSQL += "  @SupplierName =" + gFixQuotes(SupplierName);
//            sSQL += " ,@Code=" + gFixQuotes(Code);
//            sSQL += " ,@Email =" + gFixQuotes(Email);
//            sSQL += " ,@OwnerName=" + gFixQuotes(OwnerName);
//            sSQL += " ,@CNICNo=" + gFixQuotes(CNICNo);
//            sSQL += " ,@Address =" + gFixQuotes(Address);
//            sSQL += " ,@City =" + gFixQuotes(City);
//            sSQL += " ,@PostCode =" + gFixQuotes(PostCode);
//            sSQL += " ,@CountryId =" + gFixQuotes(CountryId);
//            sSQL += " ,@Phone =" + gFixQuotes(Phone);
//            sSQL += " ,@Mobile =" + gFixQuotes(Mobile);
//            sSQL += " ,@Fax =" + gFixQuotes(Fax);
//            sSQL += " ,@AccountId =" + gFixQuotes(AccountId);
//            sSQL += " ,@ReceivableAccountId =" + gFixQuotes(ReceivableAccountId);
//            sSQL += " ,@CurrencyId =" + gFixQuotes(CurrencyId);
//            sSQL += " ,@IsActive =" + gFixQuotes(IsActive);
//            sSQL += " ,@IsPartOfAging =" + gFixQuotes(IsPartOfAging);
//            sSQL += " ,@LastUpdateUser =" + gFixQuotes(LastUpdateUser);
//            sSQL += " ,@LastUpdateDate =" + gFixQuotes(DateTime.Now.ToString(SQLLONGDATEFORMAT));
//            sSQL += " ,@CompanyId =" + gFixQuotes(CompanyId);
//            sSQL += " ,@IsMultiPurpuse =" + gFixQuotes(IsMultiPurpuse);
//            sSQL += " ,@ContactPerson1=" + gFixQuotes(ContactPerson1);
//            sSQL += " ,@CellNo1=" + gFixQuotes(CellNo1);
//            sSQL += " ,@CreditDays =" + gFixQuotes(CreditDays);
//            sSQL += " ,@CategoryID =" + gFixQuotes(CategoryID);
//            sSQL += " ,@NTNNo =" + gFixQuotes(NTNNo);
//            sSQL += " ,@SalesTaxNo =" + gFixQuotes(SalesTaxNo);
//            sSQL += " ,@SBRNo =" + gFixQuotes(SBRNo);
//            sSQL += " ,@GSTAccount =" + gFixQuotes(GSTAccount);
//            sSQL += " ,@UnderSection =" + gFixQuotes(UnderSection);
//            sSQL += " ,@Service =" + gFixQuotes(Service);
//            sSQL += " ,@IncomeTaxDeduction =" + gFixQuotes(IncomeTaxDeduction);
//            sSQL += " ,@IsImporter=" + gFixQuotes(IsImporter);
//            sSQL += " ,@RegistrationType=" + gFixQuotes(RegistrationType);

//            rtn = GetData(ref rs, sSQL);

//            if (rtn)
//            {
//                if (rs.Read())
//                    SupplierId = gFixADONull(rs[0].GetType(), rs[0] + "");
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
//        }
//    }

//    public bool Save()
//    {
//        string sSQL;
//        bool rtn;
//        SqlDataReader rs = null;

//        try
//        {
//            sSQL = "exec Suppliers_upd ";
//            sSQL += "  @SupplierId =" + gFixQuotes(SupplierId);
//            sSQL += " ,@SupplierName =" + gFixQuotes(SupplierName);
//            sSQL += " ,@Code=" + gFixQuotes(Code);
//            sSQL += " ,@Email =" + gFixQuotes(Email);
//            sSQL += " ,@OwnerName=" + gFixQuotes(OwnerName);
//            sSQL += " ,@CNICNo=" + gFixQuotes(CNICNo);
//            sSQL += " ,@Address =" + gFixQuotes(Address);
//            sSQL += " ,@City =" + gFixQuotes(City);
//            sSQL += " ,@PostCode =" + gFixQuotes(PostCode);
//            sSQL += " ,@CountryId =" + gFixQuotes(CountryId);
//            sSQL += " ,@Phone =" + gFixQuotes(Phone);
//            sSQL += " ,@Mobile =" + gFixQuotes(Mobile);
//            sSQL += " ,@Fax =" + gFixQuotes(Fax);
//            sSQL += " ,@AccountId =" + gFixQuotes(AccountId);
//            sSQL += " ,@ReceivableAccountId =" + gFixQuotes(ReceivableAccountId);
//            sSQL += " ,@CurrencyId =" + gFixQuotes(CurrencyId);
//            sSQL += " ,@IsActive =" + gFixQuotes(IsActive);
//            sSQL += " ,@IsPartOfAging =" + gFixQuotes(IsPartOfAging);
//            sSQL += " ,@LastUpdateUser =" + gFixQuotes(LastUpdateUser);
//            sSQL += " ,@LastUpdateDate =" + gFixQuotes(DateTime.Now.ToString(SQLLONGDATEFORMAT));
//            sSQL += " ,@CompanyId =" + gFixQuotes(CompanyId);
//            sSQL += " ,@IsMultiPurpuse =" + gFixQuotes(IsMultiPurpuse);
//            sSQL += " ,@ContactPerson1=" + gFixQuotes(ContactPerson1);
//            sSQL += " ,@CreditDays =" + gFixQuotes(CreditDays);
//            sSQL += " ,@CellNo1=" + gFixQuotes(CellNo1);
//            sSQL += " ,@CategoryID =" + gFixQuotes(CategoryID);
//            sSQL += " ,@NTNNo =" + gFixQuotes(NTNNo);
//            sSQL += " ,@SalesTaxNo =" + gFixQuotes(SalesTaxNo);
//            sSQL += " ,@SBRNo =" + gFixQuotes(SBRNo);
//            sSQL += " ,@GSTAccount =" + gFixQuotes(GSTAccount);
//            sSQL += " ,@UnderSection =" + gFixQuotes(UnderSection);
//            sSQL += " ,@Service =" + gFixQuotes(Service);
//            sSQL += " ,@IncomeTaxDeduction =" + gFixQuotes(IncomeTaxDeduction);
//            sSQL += " ,@IsImporter=" + gFixQuotes(IsImporter);
//            sSQL += " ,@RegistrationType=" + gFixQuotes(RegistrationType);

//            rtn = GetData(ref rs, sSQL);

//            if (rtn)
//            {
//                if (rs.Read())
//                    LastUpdateDate = gFixADONull(rs[0].GetType(), rs[0] + "");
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
//        }
//    }

//    public bool Delete()
//    {
//        string sSQL;
//        bool rtn;

//        try
//        {
//            sSQL = "exec Suppliers_del ";
//            sSQL += "@SupplierId =" + gFixQuotes(SupplierId) + " ";

//            rtn = Execute(sSQL);
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//    }

//    public bool CheckAccountID()
//    {
//        string sSQL;
//        bool rtn;
//        SqlDataReader rs = null;

//        try
//        {
//            sSQL = "exec Suppliers_Chk_AccountID ";
//            sSQL += "  @AccountID =" + gFixQuotes(AccountId);
//            sSQL += "  ,@SupplierId=" + gFixQuotes(SupplierId);

//            rtn = GetData(ref rs, sSQL);

//            if (rtn)
//            {
//                if (rs.Read())
//                    IsExists = gFixADONull(rs[0].GetType(), rs[0] + "");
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
//        }
//    }

//    public bool SearchVendor(ref DataSet rs)
//    {
//        string sSQL;
//        bool rtn;

//        try
//        {
//            sSQL = "exec Suppliers_Search ";
//            sSQL += "@SearchText =" + gFixQuotes(SearchText) + " ";
//            sSQL += " ,@CompanyId =" + gFixQuotes(CompanyId) + " ";

//            rtn = GetDataSet(ref rs, sSQL);

//            if (!rtn) ErrMessage = ErrMessage;
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//    }
//}


using System;
using System.Data;
using System.Data.SqlClient;

public class clsSupplier : cls_Database
{
    public string SupplierId { get; set; }
    public string CompanyId { get; set; }
    public string SupplierName { get; set; }
    public string Phone { get; set; }
    public string Mobile { get; set; }
    public string Fax { get; set; }
    public string Email { get; set; }
    public string Address { get; set; }
    public string City { get; set; }
    public string PostCode { get; set; }
    public string CountryId { get; set; }
    public string OwnerName { get; set; }
    public string CNICNo { get; set; }
    public string ContactPerson1 { get; set; }
    public string CellNo1 { get; set; }
    public string ContactPerson2 { get; set; }
    public string CellNo2 { get; set; }
    public string IsMultiPurpuse { get; set; }
    public string CategoryID { get; set; }
    public string NTNNo { get; set; }
    public string SalesTaxNo { get; set; }
    public string SBRNo { get; set; }
    public string SalesPersonID { get; set; }
    public string AccountId { get; set; }
    public string IsActive { get; set; }
    public string CreditDays { get; set; }
    public string LastUpdateDate { get; set; }
    public string LastUpdateUser { get; set; }
    public string SearchText { get; set; }
    public string CountryName { get; set; }
    public string AccountType { get; set; }
    public string Category { get; set; }
    public string IsMultiPurpuse2 { get; set; }
    public string CurrencyId { get; set; }
    public string UnderSection { get; set; }
    public string IncomeTaxDeduction { get; set; }
    public string ActiveStatus { get; set; }
    public string Service { get; set; }
    public string Service1 { get; set; }
    public string GSTAccount { get; set; }
    public string IsImporter { get; set; }
    public string SPId { get; set; }
    public string IsImporters { get; set; }
    public string Code { get; set; }
    public string ReceivableAccountId { get; set; }
    public string RegistrationType { get; set; }
    public string IsPartOfAging { get; set; }
    public string IsPartOfAging1 { get; set; }
    public string SearchTerm { get; set; }
    public string FullAddress { get; set; }
    public string IsExists { get; set; }

    // =============================================
    // Helper: safely read a string from a DataReader column,
    // returning "" for DBNull instead of crashing on .GetType().
    // Replaces the broken gFixADONull(rs[col].GetType(), rs[col]+"") pattern.
    // =============================================
    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    // =============================================
    // Constructor
    // InputFormat was dead code in the original (never used for parsing).
    // Removed to avoid confusion.
    // =============================================
    public clsSupplier() { }

    // =============================================
    // Load  — single record by SupplierId / AccountId
    // =============================================
    public bool Load()
    {
        SqlDataReader rs = null;

        try
        {
            string strSQL = "exec Suppliers_sel2 "
                          + " @SupplierId =" + modGeneral.gFixQuotes(SupplierId)
                          + " ,@AccountID ="  + modGeneral.gFixQuotes(AccountId);

            bool bRtn = GetData(ref rs, strSQL);

            if (!bRtn)
            {
                // ErrMessage already set by cls_Database
                return false;
            }

            if (!rs.Read())
            {
                ErrMessage = "There is no data available in table.";
                return false;
            }

            // FIX: use SafeStr throughout — avoids DBNull crash from .GetType()
            SupplierId          = SafeStr(rs, "SupplierId");
            SupplierName        = SafeStr(rs, "SupplierName");
            Code                = SafeStr(rs, "Code");
            Email               = SafeStr(rs, "Email");
            Address             = SafeStr(rs, "Address");
            City                = SafeStr(rs, "City");
            PostCode            = SafeStr(rs, "PostCode");
            CountryId           = SafeStr(rs, "CountryId");
            CurrencyId          = SafeStr(rs, "CurrencyId");
            Phone               = SafeStr(rs, "Phone");
            Mobile              = SafeStr(rs, "Mobile");
            Fax                 = SafeStr(rs, "Fax");
            AccountId           = SafeStr(rs, "AccountId");
            ReceivableAccountId = SafeStr(rs, "ReceivableAccountId");
            OwnerName           = SafeStr(rs, "OwnerName");
            CNICNo              = SafeStr(rs, "CNICNo");
            IsActive            = SafeStr(rs, "IsActive");
            IsPartOfAging       = SafeStr(rs, "IsPartOfAging");
            GSTAccount          = SafeStr(rs, "GSTAccount");
            RegistrationType    = SafeStr(rs, "RegistrationType");
            IsMultiPurpuse      = SafeStr(rs, "IsMultiPurpuse");
            CompanyId           = SafeStr(rs, "CompanyId");
            ContactPerson1      = SafeStr(rs, "ContactPerson1");
            CellNo1             = SafeStr(rs, "CellNo1");
            ContactPerson2      = SafeStr(rs, "ContactPerson2");
            CellNo2             = SafeStr(rs, "CellNo2");
            CreditDays          = SafeStr(rs, "CreditDays");
            CategoryID          = SafeStr(rs, "CategoryID");
            Category            = SafeStr(rs, "ItemGroupName");
            NTNNo               = SafeStr(rs, "NTNNo");
            SalesTaxNo          = SafeStr(rs, "SalesTaxNo");
            SBRNo               = SafeStr(rs, "SBRNo");
            ActiveStatus        = SafeStr(rs, "ActiveStatus");
            UnderSection        = SafeStr(rs, "UnderSection");
            Service             = SafeStr(rs, "Service");
            IncomeTaxDeduction  = SafeStr(rs, "IncomeTaxDeduction");
            CountryName         = SafeStr(rs, "CountryName");
            AccountType         = SafeStr(rs, "AccountType");
            FullAddress         = SafeStr(rs, "FullAddress");
            LastUpdateUser      = SafeStr(rs, "LastUpdateUser");
            IsImporter          = SafeStr(rs, "IsImporter");
            IsImporters         = SafeStr(rs, "IsImporters");

            // LastUpdateDate needs formatting — keep the DBNull guard
            LastUpdateDate = rs["LastUpdateDate"] == DBNull.Value
                ? ""
                : string.Format("{0:" + modGeneral.LONGDATEFORMATDISPLAY + "}", rs["LastUpdateDate"]);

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
        }
    }

    // =============================================
    // LoadAllSP  — work distribution dropdown
    // =============================================
    public bool LoadAllSP(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Work_Distribution_SP_dropdown "
                        + " @SpID =" + modGeneral.gFixQuotes(SPId)
                        + " ,@CompanyID =" + modGeneral.gFixQuotes(CompanyId);

            bool rtn = GetDataSet(ref rs, sSQL);

            // FIX: removed no-op  ErrMessage = ErrMessage
            return rtn;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
    }

    // =============================================
    // LoadAllRecords
    // =============================================
    public bool LoadAllRecords(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Suppliers_sel "
                        + " @SupplierId =" + modGeneral.gFixQuotes(SupplierId)
                        + " ,@CompanyID =" + modGeneral.gFixQuotes(CompanyId)
                        + " ,@CategoryID =" + modGeneral.gFixQuotes(CategoryID)
                        + " ,@IsMultipurpuse =" + modGeneral.gFixQuotes(IsMultiPurpuse)
                        + " ,@IsPartOfAging =" + modGeneral.gFixQuotes(IsPartOfAging)
                        + " ,@IsActive =" + modGeneral.gFixQuotes(IsActive)
                        + " ,@IsImporter =" + modGeneral.gFixQuotes(IsImporter)
                        + " ,@GSTAccount =" + modGeneral.gFixQuotes(GSTAccount)
                        + " ,@AccountId =" + modGeneral.gFixQuotes(AccountId);

            bool rtn = GetDataSet(ref rs, sSQL);
            return rtn;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
    }

    // =============================================
    // LoadSupplierAdvanceAccount
    // =============================================
    public bool LoadSupplierAdvanceAccount(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Suppliers_sel_dropdown_AdvAC "
                        + "  @CompanyID =" + modGeneral.gFixQuotes(CompanyId)
                        + " ,@SearchTerm=" + modGeneral.gFixQuotes(SearchTerm ?? "")
                        + " ,@IsImporter=" + modGeneral.gFixQuotes(IsImporter);

            bool rtn = GetDataSet(ref rs, sSQL);
            return rtn;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
    }

    // =============================================
    // LoadAllRecordsDropDown
    // =============================================
    public bool LoadAllRecordsDropDown(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Suppliers_sel_dropdown "
                        + " @SupplierId =" + modGeneral.gFixQuotes(SupplierId)
                        + " ,@CompanyID =" + modGeneral.gFixQuotes(CompanyId)
                        + " ,@IsMultipurpuse =" + modGeneral.gFixQuotes(IsMultiPurpuse)
                        + " ,@IsImporter=" + modGeneral.gFixQuotes(IsImporter)
                        + " ,@IsActive=" + modGeneral.gFixQuotes(IsActive)
                        + " ,@SearchText=" + modGeneral.gFixQuotes(SearchText ?? "");

            bool rtn = GetDataSet(ref rs, sSQL);
            return rtn;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
    }

    // =============================================
    // Add  — INSERT, returns new SupplierId
    // =============================================
    public bool Add()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec Suppliers_ins "
                        + "  @SupplierName ="         + modGeneral.gFixQuotes(SupplierName)
                        + " ,@Code="                  + modGeneral.gFixQuotes(Code)
                        + " ,@Email ="                + modGeneral.gFixQuotes(Email)
                        + " ,@OwnerName="             + modGeneral.gFixQuotes(OwnerName)
                        + " ,@CNICNo="                + modGeneral.gFixQuotes(CNICNo)
                        + " ,@Address ="              + modGeneral.gFixQuotes(Address)
                        + " ,@City ="                 + modGeneral.gFixQuotes(City)
                        + " ,@PostCode ="             + modGeneral.gFixQuotes(PostCode)
                        + " ,@CountryId ="            + modGeneral.gFixQuotes(CountryId)
                        + " ,@Phone ="                + modGeneral.gFixQuotes(Phone)
                        + " ,@Mobile ="               + modGeneral.gFixQuotes(Mobile)
                        + " ,@Fax ="                  + modGeneral.gFixQuotes(Fax)
                        + " ,@AccountId ="            + modGeneral.gFixQuotes(AccountId)
                        + " ,@ReceivableAccountId ="  + modGeneral.gFixQuotes(ReceivableAccountId)
                        + " ,@CurrencyId ="           + modGeneral.gFixQuotes(CurrencyId)
                        + " ,@IsActive ="             + modGeneral.gFixQuotes(IsActive)
                        + " ,@IsPartOfAging ="        + modGeneral.gFixQuotes(IsPartOfAging)
                        + " ,@LastUpdateUser ="       + modGeneral.gFixQuotes(LastUpdateUser)
                        + " ,@LastUpdateDate ="       + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT))
                        + " ,@CompanyId ="            + modGeneral.gFixQuotes(CompanyId)
                        + " ,@IsMultiPurpuse ="       + modGeneral.gFixQuotes(IsMultiPurpuse)
                        + " ,@ContactPerson1="        + modGeneral.gFixQuotes(ContactPerson1)
                        + " ,@CellNo1="               + modGeneral.gFixQuotes(CellNo1)
                        + " ,@CreditDays ="           + modGeneral.gFixQuotes(CreditDays)
                        + " ,@CategoryID ="           + modGeneral.gFixQuotes(CategoryID)
                        + " ,@NTNNo ="                + modGeneral.gFixQuotes(NTNNo)
                        + " ,@SalesTaxNo ="           + modGeneral.gFixQuotes(SalesTaxNo)
                        + " ,@SBRNo ="                + modGeneral.gFixQuotes(SBRNo)
                        + " ,@GSTAccount ="           + modGeneral.gFixQuotes(GSTAccount)
                        + " ,@UnderSection ="         + modGeneral.gFixQuotes(UnderSection)
                        + " ,@Service ="              + modGeneral.gFixQuotes(Service)
                        + " ,@IncomeTaxDeduction ="   + modGeneral.gFixQuotes(IncomeTaxDeduction)
                        + " ,@IsImporter="            + modGeneral.gFixQuotes(IsImporter)
                        + " ,@RegistrationType="      + modGeneral.gFixQuotes(RegistrationType);

            bool rtn = GetData(ref rs, sSQL);

            if (!rtn) return false;

            // FIX: assert Read() succeeded; if the SP returns no row,
            //      surface an error instead of silently leaving SupplierId blank.
            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no SupplierId was returned by the stored procedure.";
                return false;
            }

            SupplierId = rs[0] == DBNull.Value ? "" : rs[0].ToString();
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
        }
    }

    // =============================================
    // Save  — UPDATE existing supplier
    // =============================================
    public bool Save()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec Suppliers_upd "
                        + "  @SupplierId ="           + modGeneral.gFixQuotes(SupplierId)
                        + " ,@SupplierName ="         + modGeneral.gFixQuotes(SupplierName)
                        + " ,@Code="                  + modGeneral.gFixQuotes(Code)
                        + " ,@Email ="                + modGeneral.gFixQuotes(Email)
                        + " ,@OwnerName="             + modGeneral.gFixQuotes(OwnerName)
                        + " ,@CNICNo="                + modGeneral.gFixQuotes(CNICNo)
                        + " ,@Address ="              + modGeneral.gFixQuotes(Address)
                        + " ,@City ="                 + modGeneral.gFixQuotes(City)
                        + " ,@PostCode ="             + modGeneral.gFixQuotes(PostCode)
                        + " ,@CountryId ="            + modGeneral.gFixQuotes(CountryId)
                        + " ,@Phone ="                + modGeneral.gFixQuotes(Phone)
                        + " ,@Mobile ="               + modGeneral.gFixQuotes(Mobile)
                        + " ,@Fax ="                  + modGeneral.gFixQuotes(Fax)
                        + " ,@AccountId ="            + modGeneral.gFixQuotes(AccountId)
                        + " ,@ReceivableAccountId ="  + modGeneral.gFixQuotes(ReceivableAccountId)
                        + " ,@CurrencyId ="           + modGeneral.gFixQuotes(CurrencyId)
                        + " ,@IsActive ="             + modGeneral.gFixQuotes(IsActive)
                        + " ,@IsPartOfAging ="        + modGeneral.gFixQuotes(IsPartOfAging)
                        + " ,@LastUpdateUser ="       + modGeneral.gFixQuotes(LastUpdateUser)
                        + " ,@LastUpdateDate ="       + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT))
                        + " ,@CompanyId ="            + modGeneral.gFixQuotes(CompanyId)
                        + " ,@IsMultiPurpuse ="       + modGeneral.gFixQuotes(IsMultiPurpuse)
                        + " ,@ContactPerson1="        + modGeneral.gFixQuotes(ContactPerson1)
                        + " ,@CellNo1="               + modGeneral.gFixQuotes(CellNo1)
                        // FIX: ContactPerson2 and CellNo2 were missing from Save() — data loss bug
                        + " ,@ContactPerson2="        + modGeneral.gFixQuotes(ContactPerson2)
                        + " ,@CellNo2="               + modGeneral.gFixQuotes(CellNo2)
                        + " ,@CreditDays ="           + modGeneral.gFixQuotes(CreditDays)
                        + " ,@CategoryID ="           + modGeneral.gFixQuotes(CategoryID)
                        + " ,@NTNNo ="                + modGeneral.gFixQuotes(NTNNo)
                        + " ,@SalesTaxNo ="           + modGeneral.gFixQuotes(SalesTaxNo)
                        + " ,@SBRNo ="                + modGeneral.gFixQuotes(SBRNo)
                        + " ,@GSTAccount ="           + modGeneral.gFixQuotes(GSTAccount)
                        + " ,@UnderSection ="         + modGeneral.gFixQuotes(UnderSection)
                        + " ,@Service ="              + modGeneral.gFixQuotes(Service)
                        + " ,@IncomeTaxDeduction ="   + modGeneral.gFixQuotes(IncomeTaxDeduction)
                        + " ,@IsImporter="            + modGeneral.gFixQuotes(IsImporter)
                        + " ,@RegistrationType="      + modGeneral.gFixQuotes(RegistrationType);

            bool rtn = GetData(ref rs, sSQL);

            if (rtn && rs.Read())
                LastUpdateDate = rs[0] == DBNull.Value ? "" : rs[0].ToString();

            return rtn;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally
        {
            rs?.Close();
        }
    }

    // =============================================
    // Delete
    // =============================================
    public bool Delete()
    {
        try
        {
            string sSQL = "exec Suppliers_del "
                        + "@SupplierId =" + modGeneral.gFixQuotes(SupplierId);

            bool rtn = Execute(sSQL);

            // FIX: surface an error message when Execute returns false
            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "Delete failed for SupplierId " + SupplierId + ".";

            return rtn;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
    }

    // =============================================
    // CheckAccountID
    // =============================================
    public bool CheckAccountID()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec Suppliers_Chk_AccountID "
                        + "  @AccountID ="  + modGeneral.gFixQuotes(AccountId)
                        + "  ,@SupplierId=" + modGeneral.gFixQuotes(SupplierId);

            bool rtn = GetData(ref rs, sSQL);

            if (!rtn) return false;

            if (!rs.Read())
            {
                ErrMessage = "CheckAccountID returned no rows.";
                return false;
            }

            IsExists = rs[0] == DBNull.Value ? "" : rs[0].ToString();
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
        }
    }

    // =============================================
    // SearchVendor
    // =============================================
    public bool SearchVendor(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Suppliers_Search "
                        + "@SearchText =" + modGeneral.gFixQuotes(SearchText ?? "")
                        + " ,@CompanyId =" + modGeneral.gFixQuotes(CompanyId);

            bool rtn = GetDataSet(ref rs, sSQL);
            return rtn;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
    }
}