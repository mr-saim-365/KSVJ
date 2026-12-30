using System;
using System.Data;

// Chart of Account (Accounts -> Chart of Account). The page calls this class, the class calls the stored procedure:
//   dbo.Account_Master1_Coa_List - accounts with level, kind (head / transaction), nature, active flag and the
//   opening balance of the working fiscal year (transaction accounts only).
public class clsChartOfAccount : cls_Database
{
    public string CompanyId { get; set; }
    public string FiscalYearId { get; set; }
    public string SearchText { get; set; }
    public string Kind { get; set; }      // H = head, T = transaction, blank = all
    public string Active { get; set; }    // Y / N, blank = all

    public clsChartOfAccount() { }

    public string AccountId { get; set; }
    public string ParentId { get; set; }
    public string AccountTitle { get; set; }
    public string IsHeadAccount { get; set; }   // Y = group account, N = transaction account
    public string IsActive { get; set; }        // Y / N
    public string ResultMessage { get; set; }

    // one account (Account_Master1_Coa_Get)
    public bool LoadAccount(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Account_Master1_Coa_Get"
                        + " @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                        + " ,@AccountID=" + modGeneral.gFixQuotes(AccountId);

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

    // the id the next account under ParentId will get (the same function the save procedure uses); "" when none
    public string NextAccountId(int parentLevel)
    {
        try
        {
            var ds = new DataSet();
            string sSQL = "select dbo.GetNextAccountID(" + modGeneral.gFixQuotes(ParentId)
                        + "," + modGeneral.gFixQuotes(CompanyId) + "," + parentLevel.ToString() + ")";

            if (GetDataSet(ref ds, sSQL) && ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0)
                return Convert.ToString(ds.Tables[0].Rows[0][0]);

            return "";
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return "";
        }
        finally
        {
            CloseDatabase();
        }
    }

    // add (AccountId blank) or change an account (Account_Master1_Coa_Save); AccountId is set to the saved id
    public bool SaveAccount()
    {
        string sSQL = "exec Account_Master1_Coa_Save"
                    + " @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                    + " ,@AccountID=" + modGeneral.gFixQuotes(AccountId)
                    + " ,@ParentID=" + modGeneral.gFixQuotes(ParentId)
                    + " ,@AccountTitle=" + modGeneral.gFixQuotes(AccountTitle)
                    + " ,@IsHeadAccount=" + modGeneral.gFixQuotes(IsHeadAccount)
                    + " ,@IsActive=" + modGeneral.gFixQuotes(IsActive);

        DataTable result = RunForResult(sSQL);

        if (result == null)
            return false;

        string id = Convert.ToString(result.Rows[0][2]);
        if (!string.IsNullOrEmpty(id))
            AccountId = id;

        return Convert.ToString(result.Rows[0][0]) == "OK";
    }

    // Account_Master1_Coa_Delete
    public bool DeleteAccount()
    {
        string sSQL = "exec Account_Master1_Coa_Delete"
                    + " @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                    + " ,@AccountID=" + modGeneral.gFixQuotes(AccountId);

        DataTable result = RunForResult(sSQL);

        return result != null && Convert.ToString(result.Rows[0][0]) == "OK";
    }

    // runs a procedure that answers with one row: (OK / ERR, message, ...). Sets ResultMessage; null when it could not run.
    private DataTable RunForResult(string sSQL)
    {
        try
        {
            var ds = new DataSet();

            if (!GetDataSet(ref ds, sSQL) || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
            {
                ResultMessage = string.IsNullOrEmpty(ErrMessage) ? "No answer from the database." : ErrMessage;
                return null;
            }

            ResultMessage = Convert.ToString(ds.Tables[0].Rows[0][1]);
            return ds.Tables[0];
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            ResultMessage = ex.Message;
            return null;
        }
        finally
        {
            CloseDatabase();
        }
    }


    public bool LoadAccounts(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Account_Master1_Coa_List"
                        + " @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                        + " ,@FiscalYearId=" + modGeneral.gFixQuotes(FiscalYearId)
                        + " ,@Search=" + modGeneral.gFixQuotes(SearchText)
                        + " ,@Kind=" + modGeneral.gFixQuotes(Kind)
                        + " ,@Active=" + modGeneral.gFixQuotes(Active);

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
