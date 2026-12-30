// ════════════════════════════════════════════════════════════════
//  clsCompanyApprovalAuthorities.cs
//  C# conversion of clsCompanyApprovalAuthorities.vb. Inherits cls_Database.
//  Table: Company_Approval_Authorities  (procs _ins/_upd/_del/_sel)
// ════════════════════════════════════════════════════════════════
using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

public class clsCompanyApprovalAuthorities : cls_Database
{
    private readonly DateTimeFormatInfo InputFormat = new DateTimeFormatInfo();

    public int     AuthoritiesID;
    public int     DepartmentId;
    public string  DepartmentName;   // from JOIN — read only
    public string  DepartmentCode;   // from JOIN — read only
    public int     UserID;
    public decimal ApprovalLimit;
    public string  Unlimited;        // BIT
    public int     IsActive;         // BIT
    public string  AuthorityStatus;
    public int     CreatedBy;
    public string  CreatedDate;
    public int     ModifiedBy;
    public string  ModifiedDate;
    public int     ValidateOnly;
    public string  UserName;
    public int     CompanyId;
    public int     BranchId;

    public clsCompanyApprovalAuthorities()
    {
        InputFormat.ShortDatePattern = modGeneral.SHORTDATEFORMATDISPLAY;
        InputFormat.LongDatePattern = modGeneral.LONGDATEFORMATDISPLAY;
    }

    public bool InsertAuthority()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Company_Approval_Authorities_ins ";
            sSQL += "  @DepartmentId =" + modGeneral.gFixQuotes(DepartmentId);
            sSQL += ", @UserID ="       + modGeneral.gFixQuotes(UserID);
            sSQL += ", @ApprovalLimit =" + modGeneral.gFixQuotes(ApprovalLimit);
            sSQL += ", @Unlimited ="    + modGeneral.gFixQuotes(Unlimited);
            sSQL += ", @IsActive ="     + modGeneral.gFixQuotes(IsActive);
            sSQL += ", @CreatedBy ="    + modGeneral.gFixQuotes(CreatedBy);
            sSQL += ", @ModifiedBy ="   + modGeneral.gFixQuotes(ModifiedBy);

            if (!string.IsNullOrEmpty(CreatedDate))
                sSQL += ", @CreatedDate=" + modGeneral.gFixQuotes(
                    DateTime.Parse(CreatedDate, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT));
            else
                sSQL += ", @CreatedDate=NULL";

            bool rtn = GetData(ref rs, sSQL);
            if (rtn) { if (rs.Read()) AuthoritiesID = DBHelper.SafeInt(rs["NewAuthoritiesID"]); }
            else return false;
            return rtn;
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { rs?.Close(); CloseDatabase(); }
    }

    public bool UpdateAuthority()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Company_Approval_Authorities_upd ";
            sSQL += "  @AuthoritiesID =" + modGeneral.gFixQuotes(AuthoritiesID);
            sSQL += ", @DepartmentId ="  + modGeneral.gFixQuotes(DepartmentId);
            sSQL += ", @UserID ="        + modGeneral.gFixQuotes(UserID);
            sSQL += ", @ApprovalLimit =" + modGeneral.gFixQuotes(ApprovalLimit);
            sSQL += ", @Unlimited ="     + modGeneral.gFixQuotes(Unlimited);
            sSQL += ", @IsActive ="      + modGeneral.gFixQuotes(IsActive);
            sSQL += ", @ModifiedBy ="    + modGeneral.gFixQuotes(ModifiedBy);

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
                    AuthoritiesID = DBHelper.SafeInt(rs["AuthoritiesID"]);
                    DepartmentId  = DBHelper.SafeInt(rs["DepartmentId"]);
                    UserID        = DBHelper.SafeInt(rs["UserID"]);
                    ApprovalLimit = DBHelper.SafeDec(rs["ApprovalLimit"]);
                    Unlimited     = DBHelper.SafeStr(rs["Unlimited"]);
                    IsActive      = DBHelper.SafeInt(rs["IsActive"]);
                    ModifiedBy    = DBHelper.SafeInt(rs["ModifiedBy"]);
                    ModifiedDate  = rs["ModifiedDate"] != DBNull.Value
                        ? Convert.ToDateTime(rs["ModifiedDate"]).ToString(modGeneral.SHORTDATEFORMATDISPLAY) : "";
                }
            }
            else return false;
            return rtn;
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { rs?.Close(); CloseDatabase(); }
    }

    public bool DeleteAuthority()
    {
        try
        {
            string sSQL = "exec Company_Approval_Authorities_del ";
            sSQL += "  @AuthoritiesID =" + modGeneral.gFixQuotes(AuthoritiesID);
            return Execute(sSQL);
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool LoadAuthority()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec Company_Approval_Authorities_sel ";
            strSQL += "  @AuthoritiesID =" + modGeneral.gFixQuotes(AuthoritiesID);
            strSQL += ", @DepartmentID ="  + modGeneral.gFixQuotes(DepartmentId);
            strSQL += ", @ValidateOnly ="  + modGeneral.gFixQuotes(ValidateOnly);

            bool bRtn = GetData(ref rs, strSQL);
            if (bRtn)
            {
                if (rs.Read())
                {
                    AuthoritiesID   = DBHelper.SafeInt(rs["AuthoritiesID"]);
                    DepartmentId    = DBHelper.SafeInt(rs["DepartmentId"]);
                    DepartmentName  = DBHelper.SafeStr(rs["DepartmentName"]);
                    DepartmentCode  = DBHelper.SafeStr(rs["DepartmentCode"]);
                    UserID          = DBHelper.SafeInt(rs["UserID"]);
                    AuthorityStatus = DBHelper.SafeStr(rs["AuthorityStatus"]);
                    ApprovalLimit   = DBHelper.SafeDec(rs["ApprovalLimit"]);
                    Unlimited       = DBHelper.SafeStr(rs["Unlimited"]);
                    IsActive        = DBHelper.SafeInt(rs["IsActive"]);
                    CreatedBy       = DBHelper.SafeInt(rs["CreatedBy"]);
                    ModifiedBy      = DBHelper.SafeInt(rs["ModifiedBy"]);
                    CreatedDate     = rs["CreatedDate"] != DBNull.Value
                        ? Convert.ToDateTime(rs["CreatedDate"]).ToString(modGeneral.SHORTDATEFORMATDISPLAY) : "";
                    ModifiedDate    = rs["ModifiedDate"] != DBNull.Value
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

    public bool LoadAuthorityValidate()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec Company_Approval_Authorities_sel ";
            strSQL += "  @AuthoritiesID =" + modGeneral.gFixQuotes(AuthoritiesID);
            strSQL += ", @DepartmentID ="  + modGeneral.gFixQuotes(DepartmentId);
            strSQL += ", @ValidateOnly ="  + modGeneral.gFixQuotes(ValidateOnly);

            bool bRtn = GetData(ref rs, strSQL);
            if (bRtn)
            {
                if (rs.Read())
                {
                    DepartmentId    = DBHelper.SafeInt(rs["DepartmentId"]);
                    DepartmentName  = DBHelper.SafeStr(rs["DepartmentName"]);
                    DepartmentCode  = DBHelper.SafeStr(rs["DepartmentCode"]);
                    UserID          = DBHelper.SafeInt(rs["UserID"]);
                    UserName        = DBHelper.SafeStr(rs["UserName"]);
                    AuthorityStatus = DBHelper.SafeStr(rs["AuthorityStatus"]);
                    ApprovalLimit   = DBHelper.SafeDec(rs["ApprovalLimit"]);
                    Unlimited       = DBHelper.SafeStr(rs["Unlimited"]);
                    IsActive        = DBHelper.SafeInt(rs["IsActive"]);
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

    public bool LoadAuthorityList(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec Company_Approval_Authorities_sel ";
            strSQL += "  @AuthoritiesID =" + modGeneral.gFixQuotes(0);
            strSQL += ", @DepartmentId =" + modGeneral.gFixQuotes(DepartmentId);
            strSQL += ", @UserID =" + modGeneral.gFixQuotes(UserID);
            strSQL += ", @IsActive =" + modGeneral.gFixQuotes(IsActive);
            strSQL += ", @CompanyId =" + modGeneral.gFixQuotes(CompanyId);
            if (BranchId == 0)
                strSQL += ", @BranchId = NULL";
            else
                strSQL += ", @BranchId =" + modGeneral.gFixQuotes(BranchId);
            strSQL += ", @ValidateOnly =" + modGeneral.gFixQuotes(0);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { CloseDatabase(); }
    }
}
