using Org.BouncyCastle.Ocsp;
using System;
using System.Data;
using System.Data.SqlClient;

// =================================================================
//  clsmemberEducationDetail
//  Converted from VB. NOTE: SearchRecordsMemberEducationDet (wrapping
//  sp_tb_member_edu_det_search) was intentionally NOT converted -
//  that SP wasn't reviewed and has no caller in the pages built so
//  far (it looks like a separate general-search/report feature).
//  LoadMemberEducationDetDataSet (the generic, unfiltered-by-context
//  variant) is converted for faithfulness even though neither
//  MemberManage nor MemberChildManage currently calls it - only
//  LoadMemberEducationDetDataSetMember/...Child are actually used.
// =================================================================
public class clsmemberEducationDetail : cls_Database
{
    public string MemberEduID { get; set; }
    public string CompanyID { get; set; }
    public string MemberID { get; set; }
    public string MemberWifeID { get; set; }
    public string MemberChildId { get; set; }
    public string HighestQualificationID { get; set; }
    public string AreaofSpecializationID { get; set; }
    public string Institute { get; set; }
    public string DegreeTitle { get; set; }
    public string DegreeComplete { get; set; }
    public string DegreeCompleteInYear { get; set; }
    public string TotalMarks { get; set; }
    public string ObtainMarks { get; set; }
    public string Percentage { get; set; }
    public string Description { get; set; }
    public string AcademicYear { get; set; }
    public string SearchText { get; set; }

    public string HQID { get; set; }
    public string HighestQualification { get; set; }

    public string HQSPId { get; set; }
    public string AreaofSpecialization { get; set; }

    public clsmemberEducationDetail() { }

    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    private static string SafeStr(SqlDataReader rs, int index)
    {
        return rs[index] == DBNull.Value ? "" : rs[index].ToString();
    }

    public bool LoadMemberEducationDet()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec sp_tb_member_edu_det_sel "
                          + " @MemberID=" + modGeneral.gFixQuotes(MemberID)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                          + ", @MemberEduID=" + modGeneral.gFixQuotes(MemberEduID);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            MemberEduID = SafeStr(rs, "MemberEduID");
            CompanyID = SafeStr(rs, "CompanyID");
            MemberID = SafeStr(rs, "MemberID");
            MemberWifeID = SafeStr(rs, "MemberWifeID");
            MemberChildId = SafeStr(rs, "MemberChildId");
            HighestQualificationID = SafeStr(rs, "HighestQualificationID");
            AreaofSpecializationID = SafeStr(rs, "AreaofSpecializationID");
            Institute = SafeStr(rs, "Institute");
            DegreeTitle = SafeStr(rs, "DegreeTitle");
            DegreeComplete = SafeStr(rs, "DegreeComplete");
            DegreeCompleteInYear = SafeStr(rs, "DegreeCompleteInYear");
            TotalMarks = SafeStr(rs, "TotalMarks");
            ObtainMarks = SafeStr(rs, "ObtainMarks");
            Percentage = SafeStr(rs, "Percentage");
            Description = SafeStr(rs, "Description");
            AcademicYear = SafeStr(rs, "AcademicYear");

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

    public bool LoadMemberEducationDetDataSetChild(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_edu_det_sel_child "
                        + " @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @MemberEduID=" + modGeneral.gFixQuotes(MemberEduID)
                        + ", @MemberChildID=" + modGeneral.gFixQuotes(MemberChildId)
                        + ", @AcademicYear=" + modGeneral.gFixQuotes(AcademicYear);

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

    /// <summary>Generic/unfiltered-by-context variant - no current caller (see class remarks).</summary>
    public bool LoadMemberEducationDetDataSet(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_edu_det_sel "
                        + " @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @MemberEduID=" + modGeneral.gFixQuotes(MemberEduID)
                        + ", @AcademicYear=" + modGeneral.gFixQuotes(AcademicYear);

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

    public bool LoadMemberEducationDetDataSetMember(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_edu_det_sel_member "
                        + " @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @MemberEduID=" + modGeneral.gFixQuotes(MemberEduID)
                        + ", @AcademicYear=" + modGeneral.gFixQuotes(AcademicYear);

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

    public bool SearchAreaOfSpecialization(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_education_HQSP_sel "
                        + " @HQSPId=" + modGeneral.gFixQuotes(HQSPId)
                        + " ,@HQID=" + modGeneral.gFixQuotes(HQID)
                        + " ,@AreaofSpecialization=" + modGeneral.gFixQuotes(AreaofSpecialization);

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
    public bool SearchHighestQualification(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_education_HQ_sel "
                        + " @HQID=" + modGeneral.gFixQuotes(HQID)
                        + " ,@HighestQualification=" + modGeneral.gFixQuotes(HighestQualification);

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

    public bool UpdateMemberEducationDet()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_edu_det_upd "
                        + " @MemberEduID=" + modGeneral.gFixQuotes(MemberEduID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @MemberWifeID=" + modGeneral.gFixQuotes(MemberWifeID)
                        + ", @MemberChildId=" + modGeneral.gFixQuotes(MemberChildId)
                        + ", @HighestQualificationID=" + modGeneral.gFixQuotes(HighestQualificationID)
                        + ", @AreaofSpecializationID=" + modGeneral.gFixQuotes(AreaofSpecializationID)
                        + ", @Institute=" + modGeneral.gFixQuotes(Institute)
                        + ", @DegreeTitle=" + modGeneral.gFixQuotes(DegreeTitle)
                        + ", @DegreeComplete=" + modGeneral.gFixQuotes(DegreeComplete)
                        + ", @DegreeCompleteInYear=" + modGeneral.gFixQuotes(DegreeCompleteInYear)
                        + ", @TotalMarks=" + modGeneral.gFixQuotes(TotalMarks)
                        + ", @ObtainMarks=" + modGeneral.gFixQuotes(ObtainMarks)
                        + ", @Percentage=" + modGeneral.gFixQuotes(Percentage)
                        + ", @Description=" + modGeneral.gFixQuotes(Description)
                        + ", @AcademicYear=" + modGeneral.gFixQuotes(AcademicYear);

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

    public bool InsertMemberEducationDet()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_edu_det_ins "
                        + " @MemberEduID=" + modGeneral.gFixQuotes(MemberEduID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @MemberWifeID=" + modGeneral.gFixQuotes(MemberWifeID)
                        + ", @MemberChildId=" + modGeneral.gFixQuotes(MemberChildId)
                        + ", @HighestQualificationID=" + modGeneral.gFixQuotes(HighestQualificationID)
                        + ", @AreaofSpecializationID=" + modGeneral.gFixQuotes(AreaofSpecializationID)
                        + ", @Institute=" + modGeneral.gFixQuotes(Institute)
                        + ", @DegreeTitle=" + modGeneral.gFixQuotes(DegreeTitle)
                        + ", @DegreeComplete=" + modGeneral.gFixQuotes(DegreeComplete)
                        + ", @DegreeCompleteInYear=" + modGeneral.gFixQuotes(DegreeCompleteInYear)
                        + ", @TotalMarks=" + modGeneral.gFixQuotes(TotalMarks)
                        + ", @ObtainMarks=" + modGeneral.gFixQuotes(ObtainMarks)
                        + ", @Percentage=" + modGeneral.gFixQuotes(Percentage)
                        + ", @Description=" + modGeneral.gFixQuotes(Description)
                        + ", @AcademicYear=" + modGeneral.gFixQuotes(AcademicYear);

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no MemberEduID was returned by the stored procedure.";
                return false;
            }

            MemberEduID = SafeStr(rs, 0);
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

    public bool DeleteMemberEducationDet()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_edu_det_del "
                        + "  @MemberEduID=" + modGeneral.gFixQuotes(MemberEduID);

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
