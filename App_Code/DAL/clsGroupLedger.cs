using System;
using System.Data;

// Group Ledger (Accounts -> Group Ledger). The page calls this class, the class calls the stored procedure:
//   sp_GroupLedger_groups     the group (head) accounts to choose from, main accounts first
//   sp_GroupLedger_accounts   the posting accounts under a group account (any depth) that have an opening balance or a transaction
// The ledger of each account comes from KsvjReportBuilders.Ledger (clsReports.rptAccountLedger -> AccountLedger).
public class clsGroupLedger : cls_Database
{
    public string CompanyId { get; set; }
    public string GroupId { get; set; }
    public string FiscalYearId { get; set; }

    // the group accounts to choose from (sp_GroupLedger_groups): AccountID, AccountTitle, TotLevel
    public bool LoadGroups(ref DataSet ds)
    {
        try
        {
            return GetDataSet(ref ds, "exec sp_GroupLedger_groups @CompanyId=" + modGeneral.gFixQuotes(CompanyId));
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool LoadAccounts(ref DataSet ds)
    {
        try
        {
            return GetDataSet(ref ds, "exec sp_GroupLedger_accounts"
                + " @CompanyId=" + modGeneral.gFixQuotes(CompanyId)
                + ",@GroupId=" + modGeneral.gFixQuotes(GroupId)
                + ",@FiscalYearId=" + modGeneral.gFixQuotes(FiscalYearId));
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }
}
