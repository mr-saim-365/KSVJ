// ════════════════════════════════════════════════════════════════
//  clsCompanyApprovalDepartments.cs
//  C# conversion of clsCompanyApproval.vb. Inherits cls_Database.
//  Table: Company_Departments  (procs _ins/_upd/_del/_sel)
// ════════════════════════════════════════════════════════════════
using System;
using System.Data;
using System.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;

public class clsCompanyApprovalDepartments : cls_Database
{
    private readonly DateTimeFormatInfo InputFormat = new DateTimeFormatInfo();

    public int    DepartmentId;
    public int    CompanyId;
    public int    BranchId;
    public string DepartmentName;
    public string DepartmentCode;
    public int    IsActive;          // BIT: 1=Active, 0=Inactive
    public int    CreatedBy;
    public string CreatedDate;
    public int    ModifiedBy;
    public string ModifiedDate;

    public clsCompanyApprovalDepartments()
    {
        InputFormat.ShortDatePattern = modGeneral.SHORTDATEFORMATDISPLAY;
        InputFormat.LongDatePattern = modGeneral.LONGDATEFORMATDISPLAY;
    }

    public bool LoadAllRecords(ref DataSet rs)
    {
        try
        {
            if (CompanyId <= 0) { ErrMessage = "CompanyId is required."; return false; }

            string sSQL = "EXEC dbo.Company_Departments_sel";
            sSQL += " @DepartmentId = " + modGeneral.gFixQuotes(DepartmentId.ToString());
            sSQL += " ,@CompanyId   = " + modGeneral.gFixQuotes(CompanyId.ToString());
            sSQL += " ,@BranchId    = " + modGeneral.gFixQuotes(BranchId.ToString());

            bool rtn = GetDataSet(ref rs, sSQL);
            if (!rtn) { ErrMessage = "Failed to load department records."; return false; }

            if (rs == null || rs.Tables.Count == 0 || rs.Tables[0].Rows.Count == 0)
            { ErrMessage = "No department records found."; return false; }

            return true;
        }
        catch (SqlException ex)
        {
            switch (ex.Number)
            {
                case 547:  ErrMessage = "Foreign key constraint violation."; break;
                case 2627: ErrMessage = "Duplicate record found."; break;
                case 201:  ErrMessage = "Missing required stored procedure parameter."; break;
                default:   ErrMessage = "SQL Error [" + ex.Number + "]: " + ex.Message; break;
            }
            LogError(ex, "LoadAllRecords");
            return false;
        }
        catch (Exception ex)
        {
            ErrMessage = "Unexpected error: " + ex.Message;
            LogError(ex, "LoadAllRecords");
            return false;
        }
        finally { CloseDatabase(); }
    }

    private void LogError(Exception ex, string methodName)
    {
        string logMessage = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") +
                            " | " + methodName + " | " + ex.Message;
        Debug.WriteLine("[ERROR] " + logMessage);
    }

    public bool InsertDepartment()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Company_Departments_ins ";
            sSQL += "  @CompanyId ="      + modGeneral.gFixQuotes(CompanyId);
            sSQL += ", @BranchId ="       + modGeneral.gFixQuotes(BranchId);
            sSQL += ", @DepartmentName =" + modGeneral.gFixQuotes(DepartmentName);
            sSQL += ", @DepartmentCode =" + modGeneral.gFixQuotes(DepartmentCode);
            sSQL += ", @IsActive ="       + modGeneral.gFixQuotes(IsActive);
            sSQL += ", @CreatedBy ="      + modGeneral.gFixQuotes(CreatedBy);
            sSQL += ", @ModifiedBy ="     + modGeneral.gFixQuotes(ModifiedBy);

            if (!string.IsNullOrEmpty(CreatedDate))
                sSQL += ", @CreatedDate=" + modGeneral.gFixQuotes(
                    DateTime.Parse(CreatedDate, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT));
            else
                sSQL += ", @CreatedDate=NULL";

            bool rtn = GetData(ref rs, sSQL);
            if (rtn) { if (rs.Read()) DepartmentId = DBHelper.SafeInt(rs["NewDepartmentId"]); }
            else return false;
            return rtn;
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { rs?.Close(); CloseDatabase(); }
    }

    public bool UpdateDepartment()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Company_Departments_upd ";
            sSQL += "  @DepartmentId ="   + modGeneral.gFixQuotes(DepartmentId);
            sSQL += ", @CompanyId ="      + modGeneral.gFixQuotes(CompanyId);
            sSQL += ", @BranchId ="       + modGeneral.gFixQuotes(BranchId);
            sSQL += ", @DepartmentName =" + modGeneral.gFixQuotes(DepartmentName);
            sSQL += ", @DepartmentCode =" + modGeneral.gFixQuotes(DepartmentCode);
            sSQL += ", @IsActive ="       + modGeneral.gFixQuotes(IsActive);
            sSQL += ", @ModifiedBy ="     + modGeneral.gFixQuotes(ModifiedBy);

            if (!string.IsNullOrEmpty(ModifiedDate))
                sSQL += ", @ModifiedDate=" + modGeneral.gFixQuotes(
                    DateTime.Parse(ModifiedDate, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT));
            else
                sSQL += ", @ModifiedDate=NULL";

            bool rtn = GetData(ref rs, sSQL);
            if (rtn)
            {
                if (rs.Read())
                {
                    DepartmentId   = DBHelper.SafeInt(rs["DepartmentId"]);
                    CompanyId      = DBHelper.SafeInt(rs["CompanyId"]);
                    BranchId       = DBHelper.SafeInt(rs["BranchId"]);
                    DepartmentName = DBHelper.SafeStr(rs["DepartmentName"]);
                    DepartmentCode = DBHelper.SafeStr(rs["DepartmentCode"]);
                    IsActive       = DBHelper.SafeInt(rs["IsActive"]);
                    ModifiedBy     = DBHelper.SafeInt(rs["ModifiedBy"]);
                    ModifiedDate   = rs["ModifiedDate"] != DBNull.Value
                        ? Convert.ToDateTime(rs["ModifiedDate"]).ToString(modGeneral.SHORTDATEFORMATDISPLAY) : "";
                }
            }
            else return false;
            return rtn;
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { rs?.Close(); CloseDatabase(); }
    }

    public bool DeleteDepartment()
    {
        try
        {
            string sSQL = "exec Company_Departments_del ";
            sSQL += "  @DepartmentId =" + modGeneral.gFixQuotes(DepartmentId);
            return Execute(sSQL);
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool LoadDepartment()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec Company_Departments_sel ";
            strSQL += "  @DepartmentId =" + modGeneral.gFixQuotes(DepartmentId);

            bool bRtn = GetData(ref rs, strSQL);
            if (bRtn)
            {
                if (rs.Read())
                {
                    DepartmentId   = DBHelper.SafeInt(rs["DepartmentId"]);
                    CompanyId      = DBHelper.SafeInt(rs["CompanyId"]);
                    BranchId       = DBHelper.SafeInt(rs["BranchId"]);
                    DepartmentName = DBHelper.SafeStr(rs["DepartmentName"]);
                    DepartmentCode = DBHelper.SafeStr(rs["DepartmentCode"]);
                    IsActive       = DBHelper.SafeInt(rs["IsActive"]);
                    CreatedBy      = DBHelper.SafeInt(rs["CreatedBy"]);
                    ModifiedBy     = DBHelper.SafeInt(rs["ModifiedBy"]);
                    CreatedDate    = rs["CreatedDate"] != DBNull.Value
                        ? Convert.ToDateTime(rs["CreatedDate"]).ToString(modGeneral.SHORTDATEFORMATDISPLAY) : "";
                    ModifiedDate   = rs["ModifiedDate"] != DBNull.Value
                        ? Convert.ToDateTime(rs["ModifiedDate"]).ToString(modGeneral.SHORTDATEFORMATDISPLAY) : "";
                    return true;
                }
                ErrMessage = "There is no data available.";
                return false;
            }
            return false;
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { rs?.Close(); CloseDatabase(); }
    }

    public bool LoadDepartmentList(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec Company_Departments_sel ";
            strSQL += "  @CompanyId =" + modGeneral.gFixQuotes(CompanyId);
            strSQL += ", @BranchId =" + modGeneral.gFixQuotes(BranchId);
            strSQL += ", @DepartmentCode =" + modGeneral.gFixQuotes(DepartmentCode);
            strSQL += ", @IsActive =" + modGeneral.gFixQuotes(IsActive);
            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { CloseDatabase(); }
    }
}
