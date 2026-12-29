using System;
using System.Data;

// Month Update (Setup -> Member -> Month Update). The page calls this class, the class calls the stored procedures:
//   Month_Detail_List              the months with the number of members charged in each
//   sp_Month_Detail_ensure         adds the months missing up to a date
//   sp_tb_member_fee_gen_auto      creates the monthly fee of every month that has started and is not generated yet
//   sp_tb_member_fee_gen_log_sel   the generation log (tb_member_fee_gen_log)
public class clsMonthDetail : cls_Database
{
    public string CompanyId { get; set; }

    public bool LoadMonths(ref DataSet ds, int months)
    {
        try
        {
            return GetDataSet(ref ds, "exec Month_Detail_List"
                + " @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                + ",@Months=" + months);
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool LoadLog(ref DataSet ds, int top)
    {
        try
        {
            return GetDataSet(ref ds, "exec sp_tb_member_fee_gen_log_sel"
                + " @CompanyId=" + modGeneral.gFixQuotes(CompanyId)
                + ",@Top=" + top);
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }

    // adds every month missing from the one after the newest month up to the month of upTo
    public bool EnsureMonths(DateTime upTo)
    {
        try
        {
            return Execute("exec sp_Month_Detail_ensure"
                + " @ForDate=" + modGeneral.gFixQuotes(upTo.ToString("yyyy-MM-dd"))
                + ",@Source='Manual'");
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }

    // the monthly fee of ONE member from a month up to today (a member who came back from Overseas and was changed to Member late);
    // sp_tb_member_fee_gen_member refuses anyone who is not an active Member-type member
    public bool GenerateMemberFee(string memberId, DateTime fromDate, ref DataSet ds)
    {
        try
        {
            return GetDataSet(ref ds, "exec sp_tb_member_fee_gen_member"
                + " @MemberID=" + modGeneral.gFixQuotes(memberId)
                + ",@FromDate=" + modGeneral.gFixQuotes(fromDate.ToString("yyyy-MM-dd"))
                + ",@CompanyId=" + modGeneral.gFixQuotes(CompanyId)
                + ",@Source='Manual'");
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }

    // creates the monthly fee now (the same procedure the website runs once a day)
    public bool RunMonthlyFee()
    {
        try
        {
            return Execute("exec sp_tb_member_fee_gen_auto"
                + " @CompanyId=" + modGeneral.gFixQuotes(CompanyId)
                + ",@Source='Manual'");
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }
}
