using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

public class clsCustomersAndVendors : cls_Database
{
    public string ID { get; set; }
    public string CompanyId { get; set; }
    public string Name { get; set; }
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
    public string WorkForId { get; set; }

    public clsCustomersAndVendors() { }

    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    public bool Load()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec CustomersAndVendors_sel2 "
                          + " @ID=" + modGeneral.gFixQuotes(ID);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available in table.";
                return false;
            }

            ID = SafeStr(rs, "ID");
            Name = SafeStr(rs, "Name");
            Code = SafeStr(rs, "Code");
            Email = SafeStr(rs, "Email");
            Address = SafeStr(rs, "Address");
            City = SafeStr(rs, "City");
            PostCode = SafeStr(rs, "PostCode");
            CountryId = SafeStr(rs, "CountryId");
            CurrencyId = SafeStr(rs, "CurrencyId");
            Phone = SafeStr(rs, "Phone");
            Mobile = SafeStr(rs, "Mobile");
            Fax = SafeStr(rs, "Fax");
            AccountId = SafeStr(rs, "AccountId");
            OwnerName = SafeStr(rs, "OwnerName");
            CNICNo = SafeStr(rs, "CNICNo");
            IsActive = SafeStr(rs, "IsActive");
            GSTAccount = SafeStr(rs, "GSTAccount");
            IsMultiPurpuse = SafeStr(rs, "IsMultiPurpuse");
            CompanyId = SafeStr(rs, "CompanyId");
            ContactPerson1 = SafeStr(rs, "ContactPerson1");
            CellNo1 = SafeStr(rs, "CellNo1");
            ContactPerson2 = SafeStr(rs, "ContactPerson2");
            CellNo2 = SafeStr(rs, "CellNo2");
            CreditDays = SafeStr(rs, "CreditDays");
            CategoryID = SafeStr(rs, "CategoryID");
            Category = SafeStr(rs, "ExpHeadName");
            NTNNo = SafeStr(rs, "NTNNo");
            SalesTaxNo = SafeStr(rs, "SalesTaxNo");
            SBRNo = SafeStr(rs, "SBRNo");
            ActiveStatus = SafeStr(rs, "ActiveStatus");
            UnderSection = SafeStr(rs, "UnderSection");
            Service = SafeStr(rs, "Service");
            IncomeTaxDeduction = SafeStr(rs, "IncomeTaxDeduction");
            CountryName = SafeStr(rs, "CountryName");
            AccountType = SafeStr(rs, "AccountType");
            LastUpdateUser = SafeStr(rs, "LastUpdateUser");
            IsImporter = SafeStr(rs, "IsImporter");
            IsImporters = SafeStr(rs, "IsImporters");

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

    public bool LoadAllSP(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Work_Distribution_SP_dropdown "
                        + " @SpID=" + modGeneral.gFixQuotes(SPId)
                        + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                        + " ,@WorkForId=" + modGeneral.gFixQuotes(WorkForId);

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

    public bool LoadAllRecords(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec CustomersAndVendors_sel "
                        + " @ID=" + modGeneral.gFixQuotes(ID)
                        + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                        + " ,@CategoryID=" + modGeneral.gFixQuotes(CategoryID)
                        + " ,@IsMultipurpuse=" + modGeneral.gFixQuotes(IsMultiPurpuse)
                        + " ,@IsActive=" + modGeneral.gFixQuotes(IsActive)
                        + " ,@IsImporter=" + modGeneral.gFixQuotes(IsImporter)
                        + " ,@GSTAccount=" + modGeneral.gFixQuotes(GSTAccount)
                        + " ,@AccountId=" + modGeneral.gFixQuotes(AccountId);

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

    public bool LoadAllRecordsDropDown(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec CustomersAndVendors_sel_dropdown "
                        + " @ID=" + modGeneral.gFixQuotes(ID)
                        + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                        + " ,@IsMultipurpuse=" + modGeneral.gFixQuotes(IsMultiPurpuse)
                        + " ,@IsImporter=" + modGeneral.gFixQuotes(IsImporter);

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
            string sSQL = "exec CustomersAndVendors_ins "
                        + "  @Name =" + modGeneral.gFixQuotes(Name)
                        + " ,@Code=" + modGeneral.gFixQuotes(Code)
                        + " ,@Email =" + modGeneral.gFixQuotes(Email)
                        + " ,@OwnerName=" + modGeneral.gFixQuotes(OwnerName)
                        + " ,@CNICNo=" + modGeneral.gFixQuotes(CNICNo)
                        + " ,@Address =" + modGeneral.gFixQuotes(Address)
                        + " ,@City =" + modGeneral.gFixQuotes(City)
                        + " ,@PostCode =" + modGeneral.gFixQuotes(PostCode)
                        + " ,@CountryId =" + modGeneral.gFixQuotes(CountryId)
                        + " ,@Phone =" + modGeneral.gFixQuotes(Phone)
                        + " ,@Mobile =" + modGeneral.gFixQuotes(Mobile)
                        + " ,@Fax =" + modGeneral.gFixQuotes(Fax)
                        + " ,@AccountId =" + modGeneral.gFixQuotes(AccountId)
                        + " ,@CurrencyId =" + modGeneral.gFixQuotes(CurrencyId)
                        + " ,@IsActive =" + modGeneral.gFixQuotes(IsActive)
                        + " ,@LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
                        + " ,@LastUpdateDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT))
                        + " ,@CompanyId =" + modGeneral.gFixQuotes(CompanyId)
                        + " ,@IsMultiPurpuse =" + modGeneral.gFixQuotes(IsMultiPurpuse)
                        + " ,@ContactPerson1=" + modGeneral.gFixQuotes(ContactPerson1)
                        + " ,@CellNo1=" + modGeneral.gFixQuotes(CellNo1)
                        + " ,@CreditDays =" + modGeneral.gFixQuotes(CreditDays)
                        + " ,@CategoryID =" + modGeneral.gFixQuotes(CategoryID)
                        + " ,@NTNNo =" + modGeneral.gFixQuotes(NTNNo)
                        + " ,@SalesTaxNo =" + modGeneral.gFixQuotes(SalesTaxNo)
                        + " ,@SBRNo =" + modGeneral.gFixQuotes(SBRNo)
                        + " ,@GSTAccount =" + modGeneral.gFixQuotes(GSTAccount)
                        + " ,@UnderSection =" + modGeneral.gFixQuotes(UnderSection)
                        + " ,@Service =" + modGeneral.gFixQuotes(Service)
                        + " ,@IncomeTaxDeduction =" + modGeneral.gFixQuotes(IncomeTaxDeduction)
                        + " ,@IsImporter=" + modGeneral.gFixQuotes(IsImporter);

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no ID was returned by the stored procedure.";
                return false;
            }

            ID = rs[0] == DBNull.Value ? "" : rs[0].ToString();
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
            string sSQL = "exec CustomersAndVendors_upd "
                        + "  @ID =" + modGeneral.gFixQuotes(ID)
                        + " ,@Name =" + modGeneral.gFixQuotes(Name)
                        + " ,@Code=" + modGeneral.gFixQuotes(Code)
                        + " ,@Email =" + modGeneral.gFixQuotes(Email)
                        + " ,@OwnerName=" + modGeneral.gFixQuotes(OwnerName)
                        + " ,@CNICNo=" + modGeneral.gFixQuotes(CNICNo)
                        + " ,@Address =" + modGeneral.gFixQuotes(Address)
                        + " ,@City =" + modGeneral.gFixQuotes(City)
                        + " ,@PostCode =" + modGeneral.gFixQuotes(PostCode)
                        + " ,@CountryId =" + modGeneral.gFixQuotes(CountryId)
                        + " ,@Phone =" + modGeneral.gFixQuotes(Phone)
                        + " ,@Mobile =" + modGeneral.gFixQuotes(Mobile)
                        + " ,@Fax =" + modGeneral.gFixQuotes(Fax)
                        + " ,@AccountId =" + modGeneral.gFixQuotes(AccountId)
                        + " ,@CurrencyId =" + modGeneral.gFixQuotes(CurrencyId)
                        + " ,@IsActive =" + modGeneral.gFixQuotes(IsActive)
                        + " ,@LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
                        + " ,@LastUpdateDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT))
                        + " ,@CompanyId =" + modGeneral.gFixQuotes(CompanyId)
                        + " ,@IsMultiPurpuse =" + modGeneral.gFixQuotes(IsMultiPurpuse)
                        + " ,@ContactPerson1=" + modGeneral.gFixQuotes(ContactPerson1)
                        + " ,@CreditDays =" + modGeneral.gFixQuotes(CreditDays)
                        + " ,@CellNo1=" + modGeneral.gFixQuotes(CellNo1)
                        + " ,@CategoryID =" + modGeneral.gFixQuotes(CategoryID)
                        + " ,@NTNNo =" + modGeneral.gFixQuotes(NTNNo)
                        + " ,@SalesTaxNo =" + modGeneral.gFixQuotes(SalesTaxNo)
                        + " ,@SBRNo =" + modGeneral.gFixQuotes(SBRNo)
                        + " ,@GSTAccount =" + modGeneral.gFixQuotes(GSTAccount)
                        + " ,@UnderSection =" + modGeneral.gFixQuotes(UnderSection)
                        + " ,@Service =" + modGeneral.gFixQuotes(Service)
                        + " ,@IncomeTaxDeduction =" + modGeneral.gFixQuotes(IncomeTaxDeduction)
                        + " ,@IsImporter=" + modGeneral.gFixQuotes(IsImporter);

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
            string sSQL = "exec CustomersAndVendors_del "
                        + "@ID=" + modGeneral.gFixQuotes(ID);

            bool rtn = Execute(sSQL);

            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "Delete failed for ID " + ID + ".";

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

    public bool SearchVendor(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec CustomersAndVendors_Search "
                        + "@SearchText=" + modGeneral.gFixQuotes(SearchText ?? "")
                        + " ,@CompanyId=" + modGeneral.gFixQuotes(CompanyId);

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