using System;
using System.Data;
using System.Data.SqlClient;

// Payment Type Accounts (Setup -> Member -> Payment Type Accounts): the accounts each payment
// type of tb_member_support_mst is linked to (RAccount income, PAccount, EAccount, RvAccount).
// Page -> clsSupportAccount -> sp_SupportAccount_*  (SQL\support_account_setup.sql)
public class clsSupportAccount : cls_Database
{
    public string CompanyID { get; set; }

    public clsSupportAccount() { }


    private bool LoadTable(string sSQL, ref DataSet ds)
    {
        SqlDataReader rs = null;
        try
        {
            if (!GetData(ref rs, sSQL))
                return false;

            DataTable dt = new DataTable();
            dt.Load(rs);
            ds.Tables.Add(dt);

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

    // The payment types (SupportType values) with how many each has: SupportType, Cnt
    public bool LoadTypes(ref DataSet ds)
    {
        return LoadTable("exec sp_SupportAccount_types", ref ds);
    }

    // The payment types of one SupportType with their four accounts and the account titles:
    // SupportId, SupportType, SupportName, RAccount, RTitle, PAccount, PTitle, EAccount, ETitle, RvAccount, RvTitle
    public bool LoadList(string supportType, ref DataSet ds)
    {
        return LoadTable(
            "exec sp_SupportAccount_list"
            + "  @CompanyID =" + modGeneral.gFixQuotes(CompanyID)
            + ", @SupportType =" + modGeneral.gFixQuotes(supportType),
            ref ds);
    }

    // The accounts that can be chosen (transaction accounts of the company's chart): AccountID, AccountTitle
    public bool LoadAccounts(ref DataSet ds)
    {
        return LoadTable(
            "exec sp_SupportAccount_accounts @CompanyID =" + modGeneral.gFixQuotes(CompanyID),
            ref ds);
    }

    // Saves the four accounts of one payment type (blank = no account). The database refuses an
    // account that is not a transaction account of the chart (ErrMessage says so) and logs the change.
    public bool Save(string supportId, string supportType,
        string rAccount, string pAccount, string eAccount, string rvAccount, string changedByUserId)
    {
        SqlDataReader rs = null;
        try
        {
            int userId;
            string changedBy = int.TryParse(changedByUserId, out userId) ? userId.ToString() : "NULL";

            string sSQL = "exec sp_SupportAccount_save"
                        + "  @CompanyID =" + modGeneral.gFixQuotes(CompanyID)
                        + ", @SupportId =" + modGeneral.gFixQuotes(supportId)
                        + ", @SupportType =" + modGeneral.gFixQuotes(supportType)
                        + ", @RAccount =" + modGeneral.gFixQuotes(rAccount)
                        + ", @PAccount =" + modGeneral.gFixQuotes(pAccount)
                        + ", @EAccount =" + modGeneral.gFixQuotes(eAccount)
                        + ", @RvAccount =" + modGeneral.gFixQuotes(rvAccount)
                        + ", @ChangedBy =" + changedBy;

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
