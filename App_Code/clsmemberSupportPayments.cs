using System;
using System.Data;
using System.Globalization;

// =================================================================
//  clsmemberSupportPayments - PARTIAL CONVERSION
//  Only SearchSupportPaymentTypes is converted here (used for the
//  "Receipt Nature" dropdown on the Fee Receipt page). The original
//  VB class has ~20 more methods covering Education Support, Loans,
//  and their payment schedules - a much larger, separate module,
//  intentionally left unconverted until its own turn.
//
//  CAVEAT: sp_tb_member_support_mst_sel has not been reviewed -
//  faithful translation only, same caveat pattern used throughout
//  this project for not-yet-reviewed procedures.
// =================================================================
public class clsmemberSupportPayments : cls_Database
{
    public string SupportId { get; set; }
    public string SupportType { get; set; }
    public string NotEqualId { get; set; }
    public string CompanyID { get; set; }

    // filters of the Education Support Detail report (Admin/MemberEducationSupportDetail.aspx)
    public string DateFrom { get; set; }          // dd-MM-yyyy
    public string DateTo { get; set; }            // dd-MM-yyyy
    public string FamilyID { get; set; }
    public string DaughterOfJamat { get; set; }
    public string Gender { get; set; }
    public string SchoolName { get; set; }
    public string memberId { get; set; }
    public string EqualId { get; set; }
    public string OneTimeOrMonthly { get; set; }

    public clsmemberSupportPayments() { }

    public bool SearchSupportPaymentTypes(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_support_mst_sel "
                        + " @SupportId=" + modGeneral.gFixQuotes(SupportId)
                        + " ,@SupportType=" + modGeneral.gFixQuotes(SupportType)
                        + " ,@NotEqualID=" + modGeneral.gFixQuotes(NotEqualId);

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
    // members that have an education support (Membership # drop-down of the report)
    public bool LoadMemberShipNo(ref DataSet rs)
    {
        try
        {
            string sSQL = "select distinct c.memberId as MemberId, c.MemberShipNo from tb_member_education_support b "
                        + "join tb_member_mst c on c.memberId = b.memberID "
                        + "where c.CompanyID = " + modGeneral.gFixQuotes(CompanyID) + " order by c.MemberShipNo";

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

    // schools that have an education support (Education Centre drop-down of the report)
    public bool LoadSchoolNames(ref DataSet rs)
    {
        try
        {
            return GetDataSet(ref rs, "exec sp_tb_member_education_support_sel_schools");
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

    // the payments of the chosen period, member wise (sp_tb_member_education_support_sel_rpt)
    public bool SearchSupportPaymentsMemberWiseRpt(ref DataSet rs)
    {
        try
        {
            DateTime from, to;

            if (!DateTime.TryParseExact(DateFrom, "dd-MM-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out from) ||
                !DateTime.TryParseExact(DateTo, "dd-MM-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out to))
            {
                ErrMessage = "Enter both dates as dd-MM-yyyy.";
                return false;
            }

            string sSQL = "exec sp_tb_member_education_support_sel_rpt "
                        + " @memberID=" + modGeneral.gFixQuotes(memberId)
                        + " ,@SchoolName=" + modGeneral.gFixQuotes(SchoolName)
                        + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + " ,@FamilyID=" + modGeneral.gFixQuotes(FamilyID)
                        + " ,@Gender=" + modGeneral.gFixQuotes(Gender)
                        + " ,@DaughterOfJamat=" + modGeneral.gFixQuotes(DaughterOfJamat)
                        + " ,@SupportID=" + modGeneral.gFixQuotes(SupportId)
                        + " ,@NotEqualId=" + modGeneral.gFixQuotes(NotEqualId)
                        + " ,@EqualID=" + modGeneral.gFixQuotes(EqualId)
                        + " ,@OneTimeOrMonthly=" + modGeneral.gFixQuotes(OneTimeOrMonthly)
                        + " ,@DateFrom='" + from.ToString("yyyy-MM-dd") + "'"
                        + " ,@DateTo='" + to.ToString("yyyy-MM-dd") + "'";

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
