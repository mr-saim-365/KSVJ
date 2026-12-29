using System;
using System.Data;
using System.Data.SqlClient;

// =================================================================
//  clsmemberProfessionalDetail
//  Converted from VB. NOTE: SearchRecordsMemberProfesionalDet (wrapping
//  sp_tb_member_professional_det_search) was intentionally NOT converted -
//  that SP wasn't reviewed and has no caller in the pages built so far.
//
//  FIX: the original VB's UpdateMemberProfessionalDet() built its SQL
//  string with a stray leading comma right after the procedure name
//  ("exec sp_tb_member_professional_det_upd , @MemberProID = ...") -
//  a genuine T-SQL syntax error that would have failed on every call.
//  Corrected here.
// =================================================================
public class clsmemberProfessionalDetail : cls_Database
{
    public string MemberProID { get; set; }
    public string CompanyID { get; set; }
    public string MemberID { get; set; }
    public string MemberWifeID { get; set; }
    public string MemberChildID { get; set; }
    public string CurrentProfession { get; set; }
    public string CompanyName { get; set; }
    public string CurrentPosition { get; set; }
    public string ProfessionalExperience { get; set; }
    public string EmployeeUnEmployeed { get; set; }
    public string SearchText { get; set; }

    public clsmemberProfessionalDetail() { }

    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    private static string SafeStr(SqlDataReader rs, int index)
    {
        return rs[index] == DBNull.Value ? "" : rs[index].ToString();
    }

    public bool LoadMemberProfessionalDet()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec sp_tb_member_professional_det_sel "
                          + " @MemberID=" + modGeneral.gFixQuotes(MemberID)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                          + ", @MemberProID=" + modGeneral.gFixQuotes(MemberProID);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            MemberProID = SafeStr(rs, "MemberProID");
            CompanyID = SafeStr(rs, "CompanyID");
            MemberID = SafeStr(rs, "MemberID");
            MemberWifeID = SafeStr(rs, "MemberWifeID");
            MemberChildID = SafeStr(rs, "MemberChildID");
            CurrentProfession = SafeStr(rs, "CurrentProfession");
            CompanyName = SafeStr(rs, "CompanyName");
            CurrentPosition = SafeStr(rs, "CurrentPosition");
            ProfessionalExperience = SafeStr(rs, "ProfessionalExperience");
            EmployeeUnEmployeed = SafeStr(rs, "EmployeeUnEmployeed");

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

    public bool LoadMemberProfessionalDetDataSet(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_professional_det_sel "
                        + " @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @MemberProID=" + modGeneral.gFixQuotes(MemberProID);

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

    public bool UpdateMemberProfessionalDet()
    {
        SqlDataReader rs = null;
        try
        {
            // FIX: original had a stray leading comma right after the
            // procedure name (syntax error) - removed here.
            string sSQL = "exec sp_tb_member_professional_det_upd "
                        + " @MemberProID=" + modGeneral.gFixQuotes(MemberProID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @MemberWifeID=" + modGeneral.gFixQuotes(MemberWifeID)
                        + ", @MemberChildID=" + modGeneral.gFixQuotes(MemberChildID)
                        + ", @CurrentProfession=" + modGeneral.gFixQuotes(CurrentProfession)
                        + ", @CompanyName=" + modGeneral.gFixQuotes(CompanyName)
                        + ", @CurrentPosition=" + modGeneral.gFixQuotes(CurrentPosition)
                        + ", @ProfessionalExperience=" + modGeneral.gFixQuotes(ProfessionalExperience)
                        + ", @EmployeeUnEmployeed=" + modGeneral.gFixQuotes(EmployeeUnEmployeed);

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

    public bool InsertMemberProfessionalDet()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_professional_det_ins "
                        + " @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @MemberWifeID=" + modGeneral.gFixQuotes(MemberWifeID)
                        + ", @MemberChildID=" + modGeneral.gFixQuotes(MemberChildID)
                        + ", @CurrentProfession=" + modGeneral.gFixQuotes(CurrentProfession)
                        + ", @CompanyName=" + modGeneral.gFixQuotes(CompanyName)
                        + ", @CurrentPosition=" + modGeneral.gFixQuotes(CurrentPosition)
                        + ", @ProfessionalExperience=" + modGeneral.gFixQuotes(ProfessionalExperience)
                        + ", @EmployeeUnEmployeed=" + modGeneral.gFixQuotes(EmployeeUnEmployeed);

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no MemberProID was returned by the stored procedure.";
                return false;
            }

            MemberProID = SafeStr(rs, 0);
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

    public bool DeleteMemberProfessionalDet()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_professional_det_del "
                        + "  @MemberProID=" + modGeneral.gFixQuotes(MemberProID);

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
}
