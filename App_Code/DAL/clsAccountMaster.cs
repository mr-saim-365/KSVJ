using System;
using System.Data;
using System.Data.SqlClient;

public class clsAccountMaster : cls_Database
{
    public string AccountID { get; set; }
    public string AccountTitle { get; set; }
    public string IsHeadAccount { get; set; }
    public string IsChildOF { get; set; }
    public string IsFixed { get; set; }
    public string IsActive { get; set; }
    public string Type { get; set; }
    public string OpDebitBalance { get; set; }
    public string OpCreditBalance { get; set; }
    public string OpDate { get; set; }
    public string OpTag { get; set; }
    public string AccountOpeningBalanceID { get; set; }
    public long OpeningBalanceAmount { get; set; }
    public long ClosingBalanceAmount { get; set; }
    public string COGSAccountId { get; set; }
    public string InventoryAccountId { get; set; }
    public string IncomeAccountId { get; set; }
    public string ItemId { get; set; }
    public string CustomerId { get; set; }
    public string CustomerAccountId { get; set; }
    public string VendorId { get; set; }
    public string VendorAccountId { get; set; }
    public string AdminExpenseAccountID { get; set; }
    public string CompanyId { get; set; }
    public string CountryId { get; set; }
    public string SearchText { get; set; }
    public string PDC { get; set; }
    public string Nature { get; set; }
    public string IsChildOF1 { get; set; }
    public string NotEqual { get; set; }

    public clsAccountMaster()
    {
    }

    // ============================================================
    // LOAD
    // ============================================================

    public bool Load()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec Account_master_sel "
                        + "@AccountID =" + modGeneral.gFixQuotes(AccountID) + ", "
                        + "@CompanyID=" + modGeneral.gFixQuotes(CompanyId);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
            {
                AccountID = GetString(rs, "AccountID");
                AccountTitle = GetString(rs, "AccountTitle");
                IsHeadAccount = GetString(rs, "IsHeadAccount");
                IsChildOF = GetString(rs, "IsChildOF");
                IsFixed = GetString(rs, "IsFixed");
                IsActive = GetString(rs, "IsActive");
                Type = GetString(rs, "Type");
                OpDebitBalance = GetString(rs, "OpDebitBalance");
                OpCreditBalance = GetString(rs, "OpCreditBalance");
                OpDate = GetString(rs, "OpDate");
                OpTag = GetString(rs, "OpTag");

                return true;
            }

            ErrMessage = "There is no data available";
            return false;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            if (rs != null)
                rs.Close();

            CloseDatabase();
        }
    }

    // ============================================================
    // LOAD TYPE
    // ============================================================

    public bool LoadType(ref DataSet rs)
    {
        try
        {
            if (!OpenDatabase())
                return false;

            string sSQL = "exec Account_master1_Sel "
                        + "@IsHeadAccount =" + modGeneral.gFixQuotes(IsHeadAccount) + ", "
                        + "@IsChildOf =" + modGeneral.gFixQuotes(IsChildOF) + ", "
                        + "@IsChildOf1 =" + modGeneral.gFixQuotes(IsChildOF1) + ", "
                        + "@CompanyID =" + modGeneral.gFixQuotes(CompanyId) + ", "
                        + "@AccountID = " + modGeneral.gFixQuotes(AccountID) + ", "
                        + "@Nature = " + modGeneral.gFixQuotes(Nature) + ", "
                        + "@Type = " + modGeneral.gFixQuotes(Type) + ", "
                        + "@NotEqual = " + modGeneral.gFixQuotes(NotEqual);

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

    // ============================================================
    // LOAD ACCOUNT DROPDOWN
    // ============================================================

    public bool LoadAccountDropDown(ref DataSet rs)
    {
        try
        {
            if (!OpenDatabase())
                return false;

            string sSQL = "exec Account_master1_Sel_dropdown "
                        + "@IsHeadAccount =" + modGeneral.gFixQuotes(IsHeadAccount) + ", "
                        + "@IsChildOf =" + modGeneral.gFixQuotes(IsChildOF) + ", "
                        + "@IsChildOf1 =" + modGeneral.gFixQuotes(IsChildOF1) + ", "
                        + "@CompanyID =" + modGeneral.gFixQuotes(CompanyId) + ", "
                        + "@AccountID = " + modGeneral.gFixQuotes(AccountID) + ", "
                        + "@Nature = " + modGeneral.gFixQuotes(Nature) + ", "
                        + "@Type = " + modGeneral.gFixQuotes(Type) + ", "
                        + "@NotEqual = " + modGeneral.gFixQuotes(NotEqual);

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

    // ============================================================
    // LOAD TRANSACTION ACCOUNT
    // ============================================================

    public bool LoadTranscationAccount(ref DataSet rs)
    {
        try
        {
            if (!OpenDatabase())
                return false;

            string sSQL = "exec Account_Transaction_horizontally "
                        + "@CompanyID =" + modGeneral.gFixQuotes(CompanyId) + ", "
                        + "@AccountID = " + modGeneral.gFixQuotes(AccountID);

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

    // ============================================================
    // AC PAYABLE VENDOR WISE
    // ============================================================

    public bool ACPayableVendorWise(ref DataSet rs)
    {
        try
        {
            if (!OpenDatabase())
                return false;

            string sSQL = "exec rptAccountPayableSummaryVendorWise "
                        + "@Type =" + modGeneral.gFixQuotes(Type) + ", "
                        + "@CompanyID =" + modGeneral.gFixQuotes(CompanyId);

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

    // ============================================================
    // TRAIL BALANCE
    // ============================================================

    public bool LoadTypeTrailBalance(ref DataSet rs)
    {
        try
        {
            if (!OpenDatabase())
                return false;

            string sSQL =
                "Select * from Account_Master1 " +
                "Where TotLevel = 1 and CompanyID=" +
                modGeneral.gFixQuotes(CompanyId);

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

    // ============================================================
    // LOAD ALL RECORDS
    // ============================================================

    public bool LoadAllRecords(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Account_master_all";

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

    // ============================================================
    // LOAD BY ACCOUNT ID
    // ============================================================

    public bool LoadByAccountId(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Account_master_sel "
                        + "@AccountID =" +
                        modGeneral.gFixQuotes(AccountID);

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

    // ============================================================
    // LOAD BY TYPE
    // ============================================================

    public bool LoadByType(ref DataSet rs)
    {
        try
        {
            if (!OpenDatabase())
                return false;

            string sSQL = "exec Account_master_Sel "
                        + "@IsFixed =" + modGeneral.gFixQuotes(IsFixed) + ", "
                        + "@CompanyID =" + modGeneral.gFixQuotes(CompanyId) + ", "
                        + "@Type =" + modGeneral.gFixQuotes(Type);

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

    // ============================================================
    // ADD
    // ============================================================

    public bool Add()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec AccountMaster_ins "
                        + "@AccountID =" + modGeneral.gFixQuotes(AccountID) + ", "
                        + "@AccountTitle =" + modGeneral.gFixQuotes(AccountTitle) + ", "
                        + "@CompanyID =" + modGeneral.gFixQuotes(CompanyId) + ", "
                        + "@IsHeadAccount =" + modGeneral.gFixQuotes(IsHeadAccount) + ", "
                        + "@IsChildOF =" + modGeneral.gFixQuotes(IsChildOF) + ", "
                        + "@IsFixed =" + modGeneral.gFixQuotes(IsFixed) + ", "
                        + "@IsActive =" + modGeneral.gFixQuotes(IsActive) + ", "
                        + "@Type =" + modGeneral.gFixQuotes(Type) + ", "
                        + "@OpDebitBalance =" + modGeneral.gFixQuotes(OpDebitBalance) + ", "
                        + "@OpCreditBalance =" + modGeneral.gFixQuotes(OpCreditBalance) + ", ";

            if (!string.IsNullOrEmpty(OpDate))
            {
                sSQL += "@OpDate =" +
                        modGeneral.gFixQuotes(
                            DateTime.Now.ToString(
                                modGeneral.SQLLONGDATEFORMAT
                            )
                        ) + ", ";
            }
            else
            {
                sSQL += "@OpDate=NULL, ";
            }

            sSQL += "@OpTag =" +
                    modGeneral.gFixQuotes(OpTag);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                AccountID = GetString(rs, 0);

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            if (rs != null)
                rs.Close();

            CloseDatabase();
        }
    }

    // ============================================================
    // SAVE
    // ============================================================

    public bool Save()
    {
        try
        {
            string sSQL = "exec AccountMaster_upd "
                        + "@AccountID =" + modGeneral.gFixQuotes(AccountID) + ", "
                        + "@CompanyID =" + modGeneral.gFixQuotes(CompanyId) + ", "
                        + "@AccountTitle =" + modGeneral.gFixQuotes(AccountTitle) + ", "
                        + "@IsHeadAccount =" + modGeneral.gFixQuotes(IsHeadAccount) + ", "
                        + "@IsChildOF =" + modGeneral.gFixQuotes(IsChildOF) + ", "
                        + "@IsFixed =" + modGeneral.gFixQuotes(IsFixed) + ", "
                        + "@IsActive =" + modGeneral.gFixQuotes(IsActive) + ", "
                        + "@Type =" + modGeneral.gFixQuotes(Type) + ", "
                        + "@OpDebitBalance =" + modGeneral.gFixQuotes(OpDebitBalance) + ", "
                        + "@OpCreditBalance =" + modGeneral.gFixQuotes(OpCreditBalance) + ", ";

            if (!string.IsNullOrEmpty(OpDate))
            {
                sSQL += "@OpDate =" +
                        modGeneral.gFixQuotes(
                            DateTime.Now.ToString(
                                modGeneral.SQLLONGDATEFORMAT
                            )
                        ) + ", ";
            }
            else
            {
                sSQL += "@OpDate=NULL, ";
            }

            sSQL += "@OpTag =" +
                    modGeneral.gFixQuotes(OpTag);

            return Execute(sSQL);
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

    // ============================================================
    // DELETE
    // ============================================================

    public bool Delete()
    {
        try
        {
            string sSQL = "exec AccountMaster_del "
                        + "@AccountID =" +
                        modGeneral.gFixQuotes(AccountID);

            return Execute(sSQL);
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

    // ============================================================
    // GET ONE VALUE
    // ============================================================

    public string GetOneValue(
        SqlConnection mCnn,
        string mString,
        int mFieldNumber)
    {
        SqlDataReader dr = null;

        try
        {
            if (mCnn.State == ConnectionState.Closed)
                mCnn.Open();

            using (SqlCommand cmdDetail =
                   new SqlCommand(mString, mCnn))
            {
                dr = cmdDetail.ExecuteReader();

                if (dr.Read() &&
                    dr[mFieldNumber] != DBNull.Value)
                {
                    return dr[mFieldNumber].ToString();
                }

                return "";
            }
        }
        catch (SqlException ex)
        {
            ErrMessage = ex.Message;
            return "";
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return "";
        }
        finally
        {
            if (dr != null)
                dr.Close();
        }
    }

    // ============================================================
    // SEARCH RECORDS
    // ============================================================

    public bool SearchRecords(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Account_Master_Search "
                        + "@SearchText =" +
                        modGeneral.gFixQuotes(SearchText)
                        + " ,@CompanyID =" +
                        modGeneral.gFixQuotes(CompanyId);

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

    // ============================================================
    // GENERATE ACCOUNT CODE
    // ============================================================

    public bool GenAccountCode(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec GenAccountCode "
                        + "@ischildof =" +
                        modGeneral.gFixQuotes(IsChildOF);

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

    // ============================================================
    // CREATE COGS ACCOUNT
    // ============================================================

    public bool CreateCOGSAccount()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec AccountMaster_ins "
                        + "@CompanyID =" + modGeneral.gFixQuotes(CompanyId) + ", "
                        + "@AccountID =" + modGeneral.gFixQuotes(AccountID) + ", "
                        + "@AccountTitle =" + modGeneral.gFixQuotes(AccountTitle) + ", "
                        + "@IsHeadAccount =Y, "
                        + "@IsChildOF=0, "
                        + "@IsFixed=N, "
                        + "@IsActive=0, "
                        + "@Type=10";

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                AccountID = GetString(rs, 0);

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            if (rs != null)
                rs.Close();

            CloseDatabase();
        }
    }

    // ============================================================
    // CREATE INCOME ACCOUNT
    // ============================================================

    public bool CreateIncomeAccount()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec AccountMaster_ins "
                        + "@CompanyID =" + modGeneral.gFixQuotes(CompanyId) + ", "
                        + "@AccountID =" + modGeneral.gFixQuotes(AccountID) + ", "
                        + "@AccountTitle =" + modGeneral.gFixQuotes(AccountTitle) + ", "
                        + "@IsHeadAccount =Y, "
                        + "@IsChildOF=0, "
                        + "@IsFixed=N, "
                        + "@IsActive=0, "
                        + "@Type=9";

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                AccountID = GetString(rs, 0);

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            if (rs != null)
                rs.Close();

            CloseDatabase();
        }
    }

    // ============================================================
    // CREATE INVENTORY ACCOUNT
    // ============================================================

    public bool CreateInventoryAccount()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec AccountMaster_ins "
                        + "@CompanyID =" + modGeneral.gFixQuotes(CompanyId) + ", "
                        + "@AccountID =" + modGeneral.gFixQuotes(AccountID) + ", "
                        + "@AccountTitle =" + modGeneral.gFixQuotes(AccountTitle) + ", "
                        + "@IsHeadAccount =Y, "
                        + "@IsChildOF=0, "
                        + "@IsFixed=N, "
                        + "@IsActive=0, "
                        + "@Type=15";

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                AccountID = GetString(rs, 0);

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            if (rs != null)
                rs.Close();

            CloseDatabase();
        }
    }

    // ============================================================
    // CREATE ADMINISTRATIVE EXPENSE ACCOUNT
    // ============================================================

    public bool CreateAdministrativeExpenseAccount()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec AccountMaster_ins "
                        + "@CompanyID =" + modGeneral.gFixQuotes(CompanyId) + ", "
                        + "@AccountID =" + modGeneral.gFixQuotes(AccountID) + ", "
                        + "@AccountTitle =" + modGeneral.gFixQuotes(AccountTitle) + ", "
                        + "@IsHeadAccount =Y, "
                        + "@IsChildOF=0, "
                        + "@IsFixed=N, "
                        + "@IsActive=0, "
                        + "@Type=7";

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                AccountID = GetString(rs, 0);

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            if (rs != null)
                rs.Close();

            CloseDatabase();
        }
    }

    // ============================================================
    // SAVE COGS ACCOUNT
    // ============================================================

    public bool SaveCOGSAccount()
    {
        return SaveSpecialAccount("10");
    }

    // ============================================================
    // SAVE INCOME ACCOUNT
    // ============================================================

    public bool SaveIncomeAccount()
    {
        return SaveSpecialAccount("9");
    }

    // ============================================================
    // SAVE INVENTORY ACCOUNT
    // ============================================================

    public bool SaveInventoryAccount()
    {
        return SaveSpecialAccount("15");
    }

    // ============================================================
    // SAVE ADMINISTRATIVE EXPENSE ACCOUNT
    // ============================================================

    public bool SaveAdministrativeExpenseAccount()
    {
        return SaveSpecialAccount("7");
    }

    private bool SaveSpecialAccount(string accountType)
    {
        try
        {
            string sSQL = "exec AccountMaster_upd "
                        + "@CompanyID =" + modGeneral.gFixQuotes(CompanyId) + ", "
                        + "@AccountID =" + modGeneral.gFixQuotes(AccountID) + ", "
                        + "@AccountTitle =" + modGeneral.gFixQuotes(AccountTitle) + ", "
                        + "@IsHeadAccount =Y, "
                        + "@IsChildOF=0, "
                        + "@IsFixed=N, "
                        + "@IsActive=0, "
                        + "@Type=" + accountType;

            return Execute(sSQL);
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

    // ============================================================
    // GENERATE ITEM INVENTORY ACCOUNT ID
    // ============================================================

    public bool GenItemInventoryAccountId()
    {
        try
        {
            string sSQL = "exec ItemInventoryAccountId_upd "
                        + "@ItemId =" + modGeneral.gFixQuotes(ItemId) + ", "
                        + "@InventoryAccountId =" +
                        modGeneral.gFixQuotes(InventoryAccountId);

            return Execute(sSQL);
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

    // ============================================================
    // GENERATE ITEM COGS ACCOUNT ID
    // ============================================================

    public bool GenItemCOGSAccountId()
    {
        try
        {
            string sSQL = "exec ItemCOGSAccountId_upd "
                        + "@ItemId =" + modGeneral.gFixQuotes(ItemId) + ", "
                        + "@COGSAccountId =" +
                        modGeneral.gFixQuotes(COGSAccountId);

            return Execute(sSQL);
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

    // ============================================================
    // GENERATE ITEM ADMIN EXPENSE ACCOUNT ID
    // ============================================================

    public bool GenItemAdminExpenseAccountID()
    {
        try
        {
            string sSQL = "exec ItemAdminExpenseAccountID_upd "
                        + "@ItemId =" + modGeneral.gFixQuotes(ItemId) + ", "
                        + "@AdminExpenseAccountID =" +
                        modGeneral.gFixQuotes(AdminExpenseAccountID);

            return Execute(sSQL);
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

    // ============================================================
    // GENERATE ITEM INCOME ACCOUNT ID
    // ============================================================

    public bool GenItemIncomeAccountId()
    {
        try
        {
            string sSQL = "exec ItemIncomeAccountId_upd "
                        + "@ItemId =" + modGeneral.gFixQuotes(ItemId) + ", "
                        + "@IncomeAccountId =" +
                        modGeneral.gFixQuotes(IncomeAccountId);

            return Execute(sSQL);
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

    // ============================================================
    // CREATE CUSTOMER ACCOUNT
    // ============================================================

    public bool CreateCustomerAccount()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec AccountMaster_ins "
                        + "@CompanyID =" + modGeneral.gFixQuotes(CompanyId) + ", "
                        + "@AccountID =" + modGeneral.gFixQuotes(AccountID) + ", "
                        + "@AccountTitle =" + modGeneral.gFixQuotes(AccountTitle) + ", "
                        + "@IsHeadAccount =Y, "
                        + "@IsChildOF=0, "
                        + "@IsFixed=N, "
                        + "@IsActive=0, "
                        + "@Type=1";

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                AccountID = GetString(rs, 0);

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            if (rs != null)
                rs.Close();

            CloseDatabase();
        }
    }

    // ============================================================
    // SAVE CUSTOMER ACCOUNT
    // ============================================================

    public bool SaveCustomerAccount()
    {
        return SaveSpecialAccount("1");
    }

    // ============================================================
    // GENERATE CUSTOMER ACCOUNT ID
    // ============================================================

    public bool GenCustomerAccountId()
    {
        try
        {
            string sSQL = "exec CustomerAccountId_upd "
                        + "@CustomerId =" + modGeneral.gFixQuotes(CustomerId) + ", "
                        + "@CustomerAccountId =" +
                        modGeneral.gFixQuotes(CustomerAccountId);

            return Execute(sSQL);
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

    // ============================================================
    // CREATE VENDOR ACCOUNT
    // ============================================================

    public bool CreateVendorAccount()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec AccountMaster_ins "
                        + "@CompanyID =" + modGeneral.gFixQuotes(CompanyId) + ", "
                        + "@AccountID =" + modGeneral.gFixQuotes(AccountID) + ", "
                        + "@AccountTitle =" + modGeneral.gFixQuotes(AccountTitle) + ", "
                        + "@IsHeadAccount =Y, "
                        + "@IsChildOF=0, "
                        + "@IsFixed=N, "
                        + "@IsActive=0, "
                        + "@Type=5";

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                AccountID = GetString(rs, 0);

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            if (rs != null)
                rs.Close();

            CloseDatabase();
        }
    }

    // ============================================================
    // SAVE VENDOR ACCOUNT
    // ============================================================

    public bool SaveVendorAccount()
    {
        return SaveSpecialAccount("5");
    }

    // ============================================================
    // GENERATE VENDOR ACCOUNT ID
    // ============================================================

    public bool GenVendorAccountId()
    {
        try
        {
            string sSQL = "exec VendorAccountId_upd "
                        + "@VendorId =" + modGeneral.gFixQuotes(VendorId) + ", "
                        + "@VendorAccountId =" +
                        modGeneral.gFixQuotes(VendorAccountId);

            return Execute(sSQL);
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

    // ============================================================
    // LOAD PAYMENT ACCOUNTS
    // ============================================================

    public bool LoadPaymentAccounts(ref DataSet rs)
    {
        try
        {
            string sSQL =
                "exec LoadPaymentAccounts @Type=" +
                modGeneral.gFixQuotes(Type);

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

    // ============================================================
    // LOAD CASH BANK ACCOUNTS
    // ============================================================

    public bool LoadCashBankAccounts(ref DataSet rs)
    {
        try
        {
            string sSQL =
                "exec LoadCashBankAccounts " +
                "@CompanyID = " +
                modGeneral.gFixQuotes(CompanyId);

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

    // ============================================================
    // ACCOUNT FOR OPENING BALANCE
    // ============================================================

    public bool AccountForOpeningBalance(ref DataSet rs)
    {
        try
        {
            if (!OpenDatabase())
                return false;

            string sSQL = "exec LoadAccountForOpeningBalance "
                        + "@IsFixed =" + modGeneral.gFixQuotes(IsFixed) + ", "
                        + "@Type =" + modGeneral.gFixQuotes(Type);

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

    // ============================================================
    // ACCOUNT FOR INVENTORY OPENING BALANCE
    // ============================================================

    public bool AccountForInventoryOpeningBalance(ref DataSet rs)
    {
        try
        {
            if (!OpenDatabase())
                return false;

            string sSQL = "exec LoadAccountForInventoryOpeningBalance "
                        + "@IsFixed =" + modGeneral.gFixQuotes(IsFixed) + ", "
                        + "@Type =" + modGeneral.gFixQuotes(Type);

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

    // ============================================================
    // SALES INVOICE ACCOUNTS
    // ============================================================

    public bool LoadAccountsForSalesInvoice(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec LoadAccountsForSalesInvoice";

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

    // ============================================================
    // PURCHASE INVOICE ACCOUNTS
    // ============================================================

    public bool LoadAccountsForPurchaseInvoice(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec LoadAccountsForPurchaseInvoice";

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

    // ============================================================
    // ACCOUNT FOR PAYMENT PAID
    // ============================================================

    public bool LoadAccountForPaymentPaid(ref DataSet rs)
    {
        try
        {
            if (!OpenDatabase())
                return false;

            string sSQL =
                "exec AccountForPaymentPaid "
                + "@CompanyId =" +
                modGeneral.gFixQuotes(CompanyId)
                + ", @CountryId =" +
                modGeneral.gFixQuotes(CountryId);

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

    // ============================================================
    // LOAD VENDOR WITH LPD
    // ============================================================

    public bool LoadVendorWithLPD(ref DataSet rs)
    {
        try
        {
            string sSQL =
                "exec LoadVendorWithLPD " +
                "@CountryId =" +
                modGeneral.gFixQuotes(CountryId);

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

    // ============================================================
    // AC SUMMARY
    // ============================================================

    public bool ACSummary(ref DataSet rs)
    {
        try
        {
            string sSQL =
                "exec rptAccountPayableSummaryVendorWise "
                + "@Type=" +
                modGeneral.gFixQuotes(Type)
                + ", @CompanyID=" +
                modGeneral.gFixQuotes(CompanyId);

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

    // ============================================================
    // HELPERS
    // ============================================================

    private string GetString(SqlDataReader reader, string column)
    {
        return reader[column] == DBNull.Value
            ? ""
            : reader[column].ToString();
    }

    private string GetString(SqlDataReader reader, int index)
    {
        return reader[index] == DBNull.Value
            ? ""
            : reader[index].ToString();
    }
}