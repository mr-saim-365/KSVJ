using System;
using System.Data;
using System.Data.SqlClient;

// =================================================================
//  clsCompanyDepartments
//  Table  : Company_Departments
//  Procs  : Company_Departments_chk/ins/upd/del/sel
//  Converted from VB. FIX: replaced the gFixADONull(rs(col).GetType(), rs(col) & "")
//  pattern with a safe SafeStr helper (same fix already applied in clsCompany) -
//  the original pattern is unsafe against DBNull values. Dropped the dead
//  InputFormat field (constructed but never actually used, same as clsCompany).
// =================================================================
public class clsCompanyDepartments : cls_Database
{
    public string DepartmentId { get; set; }
    public string CompanyId { get; set; }
    public string BranchId { get; set; }
    public string DepartmentName { get; set; }
    public string DepartmentCode { get; set; }
    public string ApprovalSteps { get; set; }
    public string IsActive { get; set; }          // "1"/"0"/"" (filter)
    public string CreatedBy { get; set; }
    public string CreatedDate { get; set; }
    public string ModifiedBy { get; set; }
    public string ModifiedDate { get; set; }

    // filters / status
    public string SearchText { get; set; }
    public string Status { get; set; }
    public string Message { get; set; }

    public clsCompanyDepartments() { }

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

    public bool InsertDepartment()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Company_Departments_ins "
                        + "  @CompanyId =" + modGeneral.gFixQuotes(CompanyId)
                        + ", @BranchId =" + (string.IsNullOrEmpty(BranchId) || BranchId == "0" ? "NULL" : modGeneral.gFixQuotes(BranchId))
                        + ", @DepartmentName =" + modGeneral.gFixQuotes(DepartmentName)
                        + ", @DepartmentCode =" + modGeneral.gFixQuotes(DepartmentCode)
                        + ", @ApprovalSteps =" + modGeneral.gFixQuotes(ApprovalSteps)
                        + ", @IsActive =" + modGeneral.gFixQuotes(IsActive)
                        + ", @CreatedBy =" + modGeneral.gFixQuotes(CreatedBy)
                        + ", @ModifiedBy =" + modGeneral.gFixQuotes(ModifiedBy)
                        + ", @CreatedDate=" + NowLit()
                        + ", @ModifiedDate=" + NowLit();

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                DepartmentId = SafeStr(rs, "NewDepartmentId");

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

    public bool UpdateDepartment()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Company_Departments_upd "
                        + "  @DepartmentId =" + modGeneral.gFixQuotes(DepartmentId)
                        + ", @CompanyId =" + modGeneral.gFixQuotes(CompanyId)
                        + ", @BranchId =" + (string.IsNullOrEmpty(BranchId) || BranchId == "0" ? "NULL" : modGeneral.gFixQuotes(BranchId))
                        + ", @DepartmentName =" + modGeneral.gFixQuotes(DepartmentName)
                        + ", @DepartmentCode =" + modGeneral.gFixQuotes(DepartmentCode)
                        + ", @ApprovalSteps =" + modGeneral.gFixQuotes(ApprovalSteps)
                        + ", @IsActive =" + modGeneral.gFixQuotes(IsActive)
                        + ", @ModifiedBy =" + modGeneral.gFixQuotes(ModifiedBy)
                        + ", @ModifiedDate=" + NowLit();

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
            {
                DepartmentId = SafeStr(rs, "DepartmentId");
                DepartmentName = SafeStr(rs, "DepartmentName");
                DepartmentCode = SafeStr(rs, "DepartmentCode");
                ApprovalSteps = SafeStr(rs, "ApprovalSteps");
                IsActive = SafeStr(rs, "IsActive");
            }
            else
            {
                // FIX: the SP's own existence check (added when we fixed
                // Company_Departments_upd) means zero rows here signals the
                // DepartmentId genuinely didn't exist - surface that instead
                // of silently reporting success with nothing read back.
                ErrMessage = "Update failed because this department does not exist.";
                return false;
            }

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

    /// <summary>
    /// Soft delete - Company_Departments_del now sets IsActive = 0 rather than
    /// physically removing the row, and requires @ModifiedBy for the audit trail.
    /// </summary>
    public bool DeleteDepartment()
    {
        try
        {
            string sSQL = "exec Company_Departments_del "
                        + "  @DepartmentId =" + modGeneral.gFixQuotes(DepartmentId)
                        + ", @ModifiedBy =" + modGeneral.gFixQuotes(ModifiedBy);

            bool rtn = Execute(sSQL);

            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "Delete failed for DepartmentId " + DepartmentId + ".";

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

    public bool LoadDepartment()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec Company_Departments_sel "
                          + " @DepartmentId =" + modGeneral.gFixQuotes(DepartmentId);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            DepartmentId = SafeStr(rs, "DepartmentId");
            CompanyId = SafeStr(rs, "CompanyId");
            BranchId = SafeStr(rs, "BranchId");
            DepartmentName = SafeStr(rs, "DepartmentName");
            DepartmentCode = SafeStr(rs, "DepartmentCode");
            ApprovalSteps = SafeStr(rs, "ApprovalSteps");
            IsActive = SafeStr(rs, "IsActive");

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

    public bool LoadDepartmentList(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec Company_Departments_sel "
                          + "  @DepartmentId =" + modGeneral.gFixQuotes("0")
                          + ", @SearchText =" + modGeneral.gFixQuotes(SearchText)
                          + ", @CompanyId =" + modGeneral.gFixQuotes(CompanyId)
                          + ", @IsActive =" + (string.IsNullOrEmpty(IsActive) ? "NULL" : modGeneral.gFixQuotes(IsActive))
                          + ", @ValidateOnly =" + modGeneral.gFixQuotes("0");

            return GetDataSet(ref rs, strSQL);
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
