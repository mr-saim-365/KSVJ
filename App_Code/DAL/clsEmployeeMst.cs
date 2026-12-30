using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

public class clsEmployeeMst : cls_Database
{
    public string CompanyId { get; set; }
    public string EmpID { get; set; }
    public string EmpCode { get; set; }
    public string BranchId { get; set; }
    public string BranchName { get; set; }
    public string EmpDeptId { get; set; }
    public string MainDeptID { get; set; }
    public string DeptName { get; set; }
    public string MainDeptName { get; set; }
    public string EmpType { get; set; }
    public string EmpName { get; set; }
    public string FatherName { get; set; }
    public string Gender { get; set; }
    public string Designation { get; set; }
    public string DOB { get; set; }
    public string JoiningDate { get; set; }
    public string ResigningDate { get; set; }
    public string CNICNo { get; set; }
    public string CellNo { get; set; }
    public string EmergencyContactName { get; set; }
    public string EmergencyContactNo { get; set; }
    public string EmailID { get; set; }
    public string PostalAddress { get; set; }
    public string PostalZipCode { get; set; }
    public string BloodType { get; set; }
    public string MaritalStatus { get; set; }
    public string Dependents { get; set; }
    public string ProfilePhoto { get; set; }
    public string Del { get; set; }
    public string IsSalaryTransfer { get; set; }
    public string IsOTApply { get; set; }
    public string IsActive { get; set; }
    public string IsAttRequired { get; set; }
    public string BankName { get; set; }
    public string AccountNo { get; set; }
    public string Qualification { get; set; }
    public string LastCompany { get; set; }
    public string Note { get; set; }
    public string CreatedOn { get; set; }
    public string CreatedBy { get; set; }
    public string LastUpdatedon { get; set; }
    public string LastUpdatedBy { get; set; }
    public string BloodGroupID { get; set; }
    public string BloodGroup { get; set; }
    public string StateId { get; set; }
    public string CountryId { get; set; }
    public string CityId { get; set; }
    public string CountryName { get; set; }
    public string CityName { get; set; }
    public string SearchText { get; set; }
    public string IsOTOnHolidays { get; set; }
    public string FormBNo { get; set; }
    public string PermanentAddress { get; set; }
    public string RosterId { get; set; }
    public string RosterCategory { get; set; }
    public string MonthID { get; set; }
    public string CNICNoFormB { get; set; }
    public int ShowAll { get; set; }

    private readonly DateTimeFormatInfo InputFormat = new DateTimeFormatInfo();

    public clsEmployeeMst()
    {
        InputFormat.ShortDatePattern = modGeneral.SHORTDATEFORMATDISPLAY;
        InputFormat.LongDatePattern = modGeneral.LONGDATEFORMATDISPLAY;
    }

    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    private static string SafeDate(SqlDataReader rs, string column, string format)
    {
        object raw = rs[column];
        if (raw != DBNull.Value && DateTime.TryParse(raw.ToString(), out DateTime parsed))
            return parsed.ToString(format);
        return "";
    }

    public bool Load()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec Employee_mst_sel "
                          + " @EmpID=" + modGeneral.gFixQuotes(EmpID)
                          + " , @ShowAll=" + modGeneral.gFixQuotes(ShowAll.ToString());

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            CompanyId = SafeStr(rs, "CompanyId");
            EmpID = SafeStr(rs, "EmpID");
            EmpCode = SafeStr(rs, "EmpCode");
            ProfilePhoto = SafeStr(rs, "ProfilePhoto");
            EmpType = SafeStr(rs, "EmpType");
            EmpName = SafeStr(rs, "EmpName");
            FatherName = SafeStr(rs, "FatherName");
            BranchId = SafeStr(rs, "BranchId");
            BranchName = SafeStr(rs, "BranchName");
            EmpDeptId = SafeStr(rs, "EmpDeptId");
            DeptName = SafeStr(rs, "DeptName");
            MainDeptID = SafeStr(rs, "MainDeptID");
            MainDeptName = SafeStr(rs, "MainDeptName");
            Gender = SafeStr(rs, "Gender");
            Designation = SafeStr(rs, "Designation");
            CNICNoFormB = SafeStr(rs, "CNICNoFormB");

            DOB = SafeDate(rs, "DOB", modGeneral.SHORTDATEFORMATDISPLAY);
            JoiningDate = SafeDate(rs, "JoiningDate", modGeneral.SHORTDATEFORMATDISPLAY);
            ResigningDate = SafeDate(rs, "ResigningDate", modGeneral.SHORTDATEFORMATDISPLAY);

            CNICNo = SafeStr(rs, "CNICNo");
            CellNo = SafeStr(rs, "CellNo");
            EmergencyContactName = SafeStr(rs, "EmergencyContactName");
            EmergencyContactNo = SafeStr(rs, "EmergencyContactNo");
            EmailID = SafeStr(rs, "EmailID");
            PostalAddress = SafeStr(rs, "PostalAddress");
            BloodType = SafeStr(rs, "BloodType");
            MaritalStatus = SafeStr(rs, "MaritalStatus");
            Dependents = SafeStr(rs, "Dependents");
            CountryId = SafeStr(rs, "CountryId");
            CityId = SafeStr(rs, "CityId");
            CountryName = SafeStr(rs, "CountryName");
            CityName = SafeStr(rs, "CityName");
            Del = SafeStr(rs, "Del");
            IsSalaryTransfer = SafeStr(rs, "IsSalaryTransfer");
            IsOTApply = SafeStr(rs, "IsOTApply");
            IsActive = SafeStr(rs, "IsActive");
            IsAttRequired = SafeStr(rs, "IsAttRequired");
            AccountNo = SafeStr(rs, "AccountNo");
            BankName = SafeStr(rs, "BankName");
            Qualification = SafeStr(rs, "Qualification");
            LastCompany = SafeStr(rs, "LastCompany");
            Note = SafeStr(rs, "Note");
            IsOTOnHolidays = SafeStr(rs, "IsOTOnHolidays");
            FormBNo = SafeStr(rs, "FormBNo");
            PermanentAddress = SafeStr(rs, "PermanentAddress");
            RosterId = SafeStr(rs, "RosterId");
            RosterCategory = SafeStr(rs, "Category");
            // ShowAll = SafeStr(rs, "ShowAll");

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
            string strSQL = "exec Employee_mst_sel "
                          + "  @EmpID=" + modGeneral.gFixQuotes(EmpID)
                          + "  ,@BranchId=" + modGeneral.gFixQuotes(BranchId)
                          + "  ,@MainDeptID=" + modGeneral.gFixQuotes(MainDeptID)
                          + "  ,@EmpDeptId=" + modGeneral.gFixQuotes(EmpDeptId)
                          + "  ,@EmpType=" + modGeneral.gFixQuotes(EmpType)
                          + "  ,@BloodType=" + modGeneral.gFixQuotes(BloodType)
                          + "  ,@ShowAll=" + modGeneral.gFixQuotes(ShowAll.ToString());

            if (!string.IsNullOrEmpty(JoiningDate))
                strSQL += ", @JoiningDate= " + modGeneral.gFixQuotes(DateTime.Parse(JoiningDate, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT));
            else
                strSQL += ", @JoiningDate=NULL";

            bool rtn = GetDataSet(ref rs, strSQL);

            if (!rtn)
                ErrMessage = ErrMessage;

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

    public bool LoadAttendanceDetail(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec Employee_att_sel "
                          + "  @EmpCode=" + modGeneral.gFixQuotes(EmpCode)
                          + "  ,@BranchId=" + modGeneral.gFixQuotes(BranchId)
                          + "  ,@MainDeptID=" + modGeneral.gFixQuotes(MainDeptID)
                          + "  ,@EmpDeptId=" + modGeneral.gFixQuotes(EmpDeptId)
                          + "  ,@EmpType=" + modGeneral.gFixQuotes(EmpType)
                          + "  ,@MonthID=" + modGeneral.gFixQuotes(MonthID);

            bool rtn = GetDataSet(ref rs, strSQL);

            if (!rtn)
                ErrMessage = ErrMessage;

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

    public bool LoadAttendanceDetailPivot(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec Employee_att_sel_Pivot "
                          + "  @EmpCode=" + modGeneral.gFixQuotes(EmpCode)
                          + "  ,@BranchId=" + modGeneral.gFixQuotes(BranchId)
                          + "  ,@MainDeptID=" + modGeneral.gFixQuotes(MainDeptID)
                          + "  ,@EmpDeptId=" + modGeneral.gFixQuotes(EmpDeptId)
                          + "  ,@EmpType=" + modGeneral.gFixQuotes(EmpType)
                          + "  ,@MonthID=" + modGeneral.gFixQuotes(MonthID);

            bool rtn = GetDataSet(ref rs, strSQL);

            if (!rtn)
                ErrMessage = ErrMessage;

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

    public bool LoadAllRecordsDropDown(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec Employee_mst_sel_dropdown "
                          + "  @EmpID=" + modGeneral.gFixQuotes(EmpID)
                          + "  ,@EmpDeptId=" + modGeneral.gFixQuotes(EmpDeptId);

            bool rtn = GetDataSet(ref rs, strSQL);

            if (!rtn)
                ErrMessage = ErrMessage;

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

    public bool LoadAllRecordsMainDeptDropDown(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec Employee_Main_Dept_sel_dropdown "
                          + "  @MainDeptID=" + modGeneral.gFixQuotes(MainDeptID);

            bool rtn = GetDataSet(ref rs, strSQL);

            if (!rtn)
                ErrMessage = ErrMessage;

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

    public bool LoadAllRecordsDepartmentDropDown(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec Employee_Dept_sel_dropdown "
                          + "  @EmpDeptId=" + modGeneral.gFixQuotes(EmpDeptId);

            bool rtn = GetDataSet(ref rs, strSQL);

            if (!rtn)
                ErrMessage = ErrMessage;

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

    public bool LoadAllRecordsBloodGroup(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_BloodGroup_sel "
                        + " @BloodGroupID=" + modGeneral.gFixQuotes(BloodGroupID);

            bool rtn = GetDataSet(ref rs, sSQL);

            if (!rtn)
                ErrMessage = ErrMessage;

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

    public bool LoadCountry(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_CountryMaster_sel "
                        + " @Id=" + modGeneral.gFixQuotes(CountryId);

            bool rtn = GetDataSet(ref rs, sSQL);

            if (!rtn)
                ErrMessage = ErrMessage;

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

    public bool LoadState(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_StateMaster_sel "
                        + " @CountryID=" + modGeneral.gFixQuotes(CountryId);

            bool rtn = GetDataSet(ref rs, sSQL);

            if (!rtn)
                ErrMessage = ErrMessage;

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

    public bool LoadCity(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_CityMaster_sel "
                        + " @CountryID=" + modGeneral.gFixQuotes(CountryId);

            bool rtn = GetDataSet(ref rs, sSQL);

            if (!rtn)
                ErrMessage = ErrMessage;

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

    public bool SearchRecords(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec Employee_mst_search "
                          + "  @CompanyId=" + modGeneral.gFixQuotes(CompanyId)
                          + "  ,@SearchText=" + modGeneral.gFixQuotes(SearchText)
                          + "  ,@ShowAll=" + modGeneral.gFixQuotes(ShowAll.ToString());

            bool rtn = GetDataSet(ref rs, strSQL);

            if (!rtn)
                ErrMessage = ErrMessage;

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

    public bool DeleteEmployee()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec Employee_master_del "
                          + "@EmpID=" + modGeneral.gFixQuotes(EmpID);
            //strSQL += " ,@IsSupervisor=" + modGeneral.gFixQuotes(IsSupervisor);

            bool rtn = GetData(ref rs, strSQL);

            if (!rtn)
                ErrMessage = ErrMessage;

            return rtn;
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

    public bool InsertEmployee()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec Employee_mst_ins "
                          + "@EmpCode=" + modGeneral.gFixQuotes(EmpCode)
                          + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                          + " ,@BranchId=" + modGeneral.gFixQuotes(BranchId)
                          + " ,@MainDeptID=" + modGeneral.gFixQuotes(MainDeptID)
                          + " ,@EmpDeptId=" + modGeneral.gFixQuotes(EmpDeptId)
                          + " ,@EmpType=" + modGeneral.gFixQuotes(EmpType)
                          + " ,@EmpName=" + modGeneral.gFixQuotes(EmpName)
                          + " ,@FatherName=" + modGeneral.gFixQuotes(FatherName)
                          + " ,@Gender=" + modGeneral.gFixQuotes(Gender)
                          + " ,@Designation=" + modGeneral.gFixQuotes(Designation);

            if (!string.IsNullOrEmpty(DOB))
                strSQL += ", @DOB= " + modGeneral.gFixQuotes(DateTime.Parse(DOB, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT));
            else
                strSQL += ", @DOB=NULL";

            if (!string.IsNullOrEmpty(JoiningDate))
                strSQL += ", @JoiningDate= " + modGeneral.gFixQuotes(DateTime.Parse(JoiningDate, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT));
            else
                strSQL += ", @JoiningDate=NULL";

            if (!string.IsNullOrEmpty(ResigningDate))
                strSQL += ", @ResigningDate= " + modGeneral.gFixQuotes(DateTime.Parse(ResigningDate, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT));
            else
                strSQL += ", @ResigningDate=NULL";

            strSQL += " ,@CNICNo=" + modGeneral.gFixQuotes(CNICNo);
            strSQL += " ,@CellNo=" + modGeneral.gFixQuotes(CellNo);
            strSQL += " ,@EmergencyContactName=" + modGeneral.gFixQuotes(EmergencyContactName);
            strSQL += " ,@EmergencyContactNo=" + modGeneral.gFixQuotes(EmergencyContactNo);
            strSQL += " ,@EmailID=" + modGeneral.gFixQuotes(EmailID);
            strSQL += " ,@PostalAddress=" + modGeneral.gFixQuotes(PostalAddress);
            strSQL += " ,@CountryId=" + modGeneral.gFixQuotes(CountryId);
            strSQL += " ,@CityId=" + modGeneral.gFixQuotes(CityId);
            strSQL += " ,@BloodType=" + modGeneral.gFixQuotes(BloodType);
            strSQL += " ,@MaritalStatus=" + modGeneral.gFixQuotes(MaritalStatus);
            strSQL += " ,@Dependents=" + modGeneral.gFixQuotes(Dependents);
            strSQL += " ,@Del=" + modGeneral.gFixQuotes(Del);
            strSQL += " ,@IsSalaryTransfer=" + modGeneral.gFixQuotes(IsSalaryTransfer);
            strSQL += " ,@IsOTApply=" + modGeneral.gFixQuotes(IsOTApply);
            strSQL += " ,@IsActive=" + modGeneral.gFixQuotes(IsActive);
            strSQL += " ,@IsAttRequired=" + modGeneral.gFixQuotes(IsAttRequired);
            strSQL += " ,@BankName=" + modGeneral.gFixQuotes(BankName);
            strSQL += " ,@AccountNo=" + modGeneral.gFixQuotes(AccountNo);
            strSQL += " ,@Qualification=" + modGeneral.gFixQuotes(Qualification);
            strSQL += " ,@LastCompany=" + modGeneral.gFixQuotes(LastCompany);
            strSQL += " ,@Note=" + modGeneral.gFixQuotes(Note);
            strSQL += " ,@CreatedOn=" + modGeneral.gFixQuotes(CreatedOn);
            strSQL += " ,@CreatedBy=" + modGeneral.gFixQuotes(CreatedBy);
            strSQL += " ,@LastUpdatedon=" + modGeneral.gFixQuotes(LastUpdatedon);
            strSQL += " ,@LastUpdatedBy=" + modGeneral.gFixQuotes(LastUpdatedBy);
            strSQL += " ,@IsOTOnHolidays=" + modGeneral.gFixQuotes(IsOTOnHolidays);
            strSQL += " ,@FormBNo=" + modGeneral.gFixQuotes(FormBNo);
            strSQL += " ,@PermanentAddress=" + modGeneral.gFixQuotes(PermanentAddress);
            strSQL += " ,@RosterId=" + modGeneral.gFixQuotes(RosterId);

            bool rtn = GetData(ref rs, strSQL);

            if (rtn)
            {
                if (rs.Read())
                    EmpID = rs[0] == DBNull.Value ? "" : rs[0].ToString();
            }
            else
            {
                ErrMessage = ErrMessage;
                return false;
            }

            return rtn;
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

    public bool UpdateEmployee()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec Employee_mst_upd "
                          + " @EmpID=" + modGeneral.gFixQuotes(EmpID)
                          + ", @EmpCode=" + modGeneral.gFixQuotes(EmpCode)
                          + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                          + " ,@BranchId=" + modGeneral.gFixQuotes(BranchId)
                          + " ,@MainDeptID=" + modGeneral.gFixQuotes(MainDeptID)
                          + " ,@EmpDeptId=" + modGeneral.gFixQuotes(EmpDeptId)
                          + " ,@EmpType=" + modGeneral.gFixQuotes(EmpType)
                          + " ,@EmpName=" + modGeneral.gFixQuotes(EmpName)
                          + " ,@FatherName=" + modGeneral.gFixQuotes(FatherName)
                          + " ,@Gender=" + modGeneral.gFixQuotes(Gender)
                          + " ,@Designation=" + modGeneral.gFixQuotes(Designation);

            if (!string.IsNullOrEmpty(DOB))
                strSQL += ", @DOB= " + modGeneral.gFixQuotes(DateTime.Parse(DOB, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT));
            else
                strSQL += ", @DOB=NULL";

            if (!string.IsNullOrEmpty(JoiningDate))
                strSQL += ", @JoiningDate= " + modGeneral.gFixQuotes(DateTime.Parse(JoiningDate, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT));
            else
                strSQL += ", @JoiningDate=NULL";

            if (!string.IsNullOrEmpty(ResigningDate))
                strSQL += ", @ResigningDate= " + modGeneral.gFixQuotes(DateTime.Parse(ResigningDate, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT));
            else
                strSQL += ", @ResigningDate=NULL";

            strSQL += " ,@CNICNo=" + modGeneral.gFixQuotes(CNICNo);
            strSQL += " ,@CellNo=" + modGeneral.gFixQuotes(CellNo);
            strSQL += " ,@EmergencyContactName=" + modGeneral.gFixQuotes(EmergencyContactName);
            strSQL += " ,@EmergencyContactNo=" + modGeneral.gFixQuotes(EmergencyContactNo);
            strSQL += " ,@EmailID=" + modGeneral.gFixQuotes(EmailID);
            strSQL += " ,@PostalAddress=" + modGeneral.gFixQuotes(PostalAddress);
            strSQL += " ,@CountryId=" + modGeneral.gFixQuotes(CountryId);
            strSQL += " ,@CityId=" + modGeneral.gFixQuotes(CityId);
            strSQL += " ,@BloodType=" + modGeneral.gFixQuotes(BloodType);
            strSQL += " ,@MaritalStatus=" + modGeneral.gFixQuotes(MaritalStatus);
            strSQL += " ,@Dependents=" + modGeneral.gFixQuotes(Dependents);
            strSQL += " ,@Del=" + modGeneral.gFixQuotes(Del);
            strSQL += " ,@IsSalaryTransfer=" + modGeneral.gFixQuotes(IsSalaryTransfer);
            strSQL += " ,@IsOTApply=" + modGeneral.gFixQuotes(IsOTApply);
            strSQL += " ,@IsActive=" + modGeneral.gFixQuotes(IsActive);
            strSQL += " ,@IsAttRequired=" + modGeneral.gFixQuotes(IsAttRequired);
            strSQL += " ,@BankName=" + modGeneral.gFixQuotes(BankName);
            strSQL += " ,@AccountNo=" + modGeneral.gFixQuotes(AccountNo);
            strSQL += " ,@Qualification=" + modGeneral.gFixQuotes(Qualification);
            strSQL += " ,@LastCompany=" + modGeneral.gFixQuotes(LastCompany);
            strSQL += " ,@Note=" + modGeneral.gFixQuotes(Note);
            strSQL += " ,@CreatedOn=" + modGeneral.gFixQuotes(CreatedOn);
            strSQL += " ,@CreatedBy=" + modGeneral.gFixQuotes(CreatedBy);
            strSQL += " ,@LastUpdatedon=" + modGeneral.gFixQuotes(LastUpdatedon);
            strSQL += " ,@LastUpdatedBy=" + modGeneral.gFixQuotes(LastUpdatedBy);
            strSQL += " ,@IsOTOnHolidays=" + modGeneral.gFixQuotes(IsOTOnHolidays);
            strSQL += " ,@FormBNo=" + modGeneral.gFixQuotes(FormBNo);
            strSQL += " ,@PermanentAddress=" + modGeneral.gFixQuotes(PermanentAddress);
            strSQL += " ,@RosterId=" + modGeneral.gFixQuotes(RosterId);

            bool rtn = GetData(ref rs, strSQL);

            if (rtn)
            {
                if (rs.Read())
                    EmpID = rs[0] == DBNull.Value ? "" : rs[0].ToString();
            }
            else
            {
                ErrMessage = ErrMessage;
                return false;
            }

            return rtn;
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

    public bool UpdateEmployeePicture()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec Employee_mst_upd_pic "
                          + "@EmpCode=" + modGeneral.gFixQuotes(EmpCode)
                          + " ,@ProfilePhoto=" + modGeneral.gFixQuotes(ProfilePhoto);

            bool rtn = GetData(ref rs, strSQL);

            if (!rtn)
                ErrMessage = ErrMessage;

            return rtn;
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