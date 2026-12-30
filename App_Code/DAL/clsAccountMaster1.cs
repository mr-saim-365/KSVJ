using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

public class clsAccountMaster1 : cls_Database
{
    public string AccountID { get; set; }
    public string AccountIDNew { get; set; }
    public string AccountIDNew1 { get; set; }
    public string AccountIDNew2 { get; set; }
    public string AccountTitle { get; set; }
    public string IsGroupAccount { get; set; }
    public string IsTaxHoldingAccount { get; set; }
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
    public string TotLevel { get; set; }
    public string Nature { get; set; }
    public string NextAccountID { get; set; }
    public string DateFrom { get; set; }
    public string DateTo { get; set; }
    public string FYFrom { get; set; }
    public string FYTo { get; set; }
    public string CurrencyCode { get; set; }
    public string CurrencyID { get; set; }
    public string SessionID { get; set; }
    public string VoucherCode { get; set; }
    public string VoucherName { get; set; }
    public string VoucherNameOld { get; set; }
    public string PDC { get; set; }
    public string OpDebitDate { get; set; }
    public string OpCreditDate { get; set; }
    public string Level1 { get; set; }
    public string ActiveFiscalYearId { get; set; }
    public string FiscalYearId { get; set; }
    public string StartingDate { get; set; }
    public string EndingDate { get; set; }
    public string YearName { get; set; }
    public string CreatedOn { get; set; }
    public string AccountID1 { get; set; }

    private readonly DateTimeFormatInfo InputFormat = new DateTimeFormatInfo();

    public clsAccountMaster1()
    {
        InputFormat.ShortDatePattern = modGeneral.SHORTDATEFORMATDISPLAY;
        InputFormat.LongDatePattern = modGeneral.LONGDATEFORMATDISPLAY;
    }

    // ---------------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------------

    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    // Replaces: If IsDBNull(rs("X")) = False Then Format(rs("X"), LONGDATEFORMATDISPLAY) Else ""
    private static string SafeLongDate(SqlDataReader rs, string column)
    {
        object raw = rs[column];
        return raw == DBNull.Value
            ? ""
            : Convert.ToDateTime(raw).ToString(modGeneral.LONGDATEFORMATDISPLAY);
    }

    // Replaces: If x <> "" Then gFixQuotes(Format(DateTime.Parse(x, InputFormat), SQLLONGDATEFORMAT)) Else NULL
    private string SqlDateOrNull(string value)
    {
        if (!string.IsNullOrEmpty(value))
            return modGeneral.gFixQuotes(DateTime.Parse(value, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT));
        return "NULL";
    }

    /// <summary>
    /// Shared body for the many "build SQL -> GetDataSet" methods.
    /// openFirst        : call OpenDatabase() before running (VB did this in a few methods)
    /// closeAfter       : CloseDatabase() in finally (VB did this in some methods, not all)
    /// keepExistingError: only set ErrMessage from the exception if it is still empty
    /// </summary>
    private bool RunDataSet(ref DataSet rs, string sSQL, bool openFirst = false, bool closeAfter = false, bool keepExistingError = false)
    {
        try
        {
            if (openFirst && !OpenDatabase())
                return false;

            return GetDataSet(ref rs, sSQL);
        }
        catch (Exception ex)
        {
            if (!keepExistingError || string.IsNullOrEmpty(ErrMessage))
                ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            if (closeAfter)
                CloseDatabase();
        }
    }

    /// <summary>
    /// Shared body for the Save*/Gen* methods: run via GetData, then optionally the
    /// Close -> Open -> Close cycle the VB code performed.
    /// </summary>
    private bool RunGetDataProc(string sSQL, bool reopenCycle)
    {
        SqlDataReader rs = null;
        try
        {
            bool rtn = GetData(ref rs, sSQL);

            if (reopenCycle)
            {
                CloseDatabase();
                if (!OpenDatabase())
                    return false;
                CloseDatabase();
            }

            return rtn;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            if (rs != null)
            {
                rs.Close();
                CloseDatabase();
            }
        }
    }

    // exec AccountMaster_ins / AccountMaster_upd for the fixed "type" accounts
    private string AccountMasterSql(string procName, string type)
    {
        return "exec " + procName + " "
             + "@CompanyID =" + modGeneral.gFixQuotes(CompanyId) + ", "
             + "@AccountID =" + modGeneral.gFixQuotes(AccountID) + ", "
             + "@AccountTitle =" + modGeneral.gFixQuotes(AccountTitle) + ", "
             + "@IsGroupAccount =Y, "
             + "@IsChildOF = 0, "
             + "@IsFixed =N, "
             + "@IsActive =0, "
             + "@Type =" + type + " ";
    }

    private bool CreateTypedAccount(string type)
    {
        SqlDataReader rs = null;
        try
        {
            if (!GetData(ref rs, AccountMasterSql("AccountMaster_ins", type)))
                return false;

            if (rs.Read())
                AccountID = rs[0] == DBNull.Value ? "" : rs[0].ToString();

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
            {
                rs.Close();
                CloseDatabase();
            }
        }
    }

    // ---------------------------------------------------------------
    // Single-record loaders
    // ---------------------------------------------------------------

    public bool Load()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec Account_Master1_Sel "
                          + "@CompanyId =" + modGeneral.gFixQuotes(CompanyId) + " "
                          + " ,@AccountID =" + modGeneral.gFixQuotes(AccountID) + " ";

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available in table.";
                return false;
            }

            CompanyId = SafeStr(rs, "CompanyId");
            AccountID = SafeStr(rs, "TransactionAccID");
            AccountTitle = SafeStr(rs, "transactionAcc");
            Level1 = SafeStr(rs, "Level1");
            IsChildOF = SafeStr(rs, "IsChildOF");
            IsGroupAccount = SafeStr(rs, "IsHeadAccount");
            IsTaxHoldingAccount = SafeStr(rs, "IsTaxAccount");
            IsActive = SafeStr(rs, "IsActive");
            OpDebitBalance = SafeStr(rs, "OpDebitBalance");
            OpCreditBalance = SafeStr(rs, "OpCreditBalance");
            CurrencyCode = SafeStr(rs, "CurrencyCode");
            CurrencyID = SafeStr(rs, "CurrencyID");
            CreatedOn = SafeLongDate(rs, "CreatedOn");
            OpDebitDate = SafeLongDate(rs, "OpDebitDate");
            OpCreditDate = SafeLongDate(rs, "OpCreditDate");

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
        }
    }

    public bool LoadEdit()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec Account_Master1_Sel_Edit "
                          + "@CompanyId =" + modGeneral.gFixQuotes(CompanyId) + " "
                          + " ,@AccountID =" + modGeneral.gFixQuotes(AccountID) + " ";

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available in table.";
                return false;
            }

            CompanyId = SafeStr(rs, "CompanyId");
            AccountID = SafeStr(rs, "TransactionAccID");
            AccountTitle = SafeStr(rs, "transactionAcc");
            Level1 = SafeStr(rs, "Level1");
            IsChildOF = SafeStr(rs, "IsChildOF");
            IsGroupAccount = SafeStr(rs, "IsHeadAccount");
            IsTaxHoldingAccount = SafeStr(rs, "IsTaxAccount");
            IsActive = SafeStr(rs, "IsActive");
            OpDebitBalance = SafeStr(rs, "OpDebitBalance");
            OpCreditBalance = SafeStr(rs, "OpCreditBalance");
            OpDebitDate = SafeLongDate(rs, "OpDebitDate");
            OpCreditDate = SafeLongDate(rs, "OpCreditDate");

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
        }
    }

    // Private in VB and not called anywhere inside the class - kept for completeness.
    private bool LoadFromRecord(ref SqlDataReader rs)
    {
        if (!OpenDatabase())
            return false;

        try
        {
            if (!rs.Read())
            {
                ErrMessage = "There is no data available";
                return false;
            }

            CompanyId = SafeStr(rs, "CompanyID");
            AccountID = SafeStr(rs, "AccountID");
            AccountTitle = SafeStr(rs, "AccountTitle");
            IsGroupAccount = SafeStr(rs, "IsGroupAccount");
            IsChildOF = SafeStr(rs, "IsChildOF");
            TotLevel = SafeStr(rs, "TotLevel");
            IsActive = SafeStr(rs, "IsActive");
            Nature = SafeStr(rs, "Nature");
            Type = SafeStr(rs, "type");
            OpDebitBalance = SafeStr(rs, "OpDebitBalance");
            OpCreditBalance = SafeStr(rs, "OpCreditBalance");

            return true;
        }
        catch (Exception ex)
        {
            if (string.IsNullOrEmpty(ErrMessage))
                ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            CloseDatabase();
        }
    }

    // ---------------------------------------------------------------
    // DataSet loaders - account lists / trees
    // ---------------------------------------------------------------

    public bool LoadRecordInDS(ref DataSet rs)
    {
        string sSQL = "exec Account_Master1_Sel "
                    + "@CompanyId =" + modGeneral.gFixQuotes(CompanyId) + " "
                    + " ,@AccountID =" + modGeneral.gFixQuotes(AccountID) + " "
                    + " ,@IsHeadAccount =" + modGeneral.gFixQuotes(IsGroupAccount) + " ";

        return RunDataSet(ref rs, sSQL, closeAfter: true);
    }

    public bool LoadRecordInDSList(ref DataSet rs)
    {
        string sSQL = "exec Account_Master1_Sel_List "
                    + "@CompanyId =" + modGeneral.gFixQuotes(CompanyId) + " "
                    + " ,@AccountID =" + modGeneral.gFixQuotes(AccountID) + " "
                    + " ,@IsHeadAccount =" + modGeneral.gFixQuotes(IsGroupAccount) + " ";

        return RunDataSet(ref rs, sSQL, closeAfter: true);
    }

    public bool LoadVoucherType(ref DataSet rs)
    {
        string sSQL = "exec Account_VoucherType_sel "
                    + "@VoucherCode=" + modGeneral.gFixQuotes(VoucherCode);

        return RunDataSet(ref rs, sSQL, closeAfter: true);
    }

    public bool LoadAccountSummary(ref DataSet rs)
    {
        string sSQL = "Select AccountID, AccountTitle=AccountID+'  |  '+Upper(AccountTitle),CompanyID,IsChildOf,IsHeadAccount,Nature,IsActive,TotLevel from Account_Master1 Where CompanyId="
                    + modGeneral.gFixQuotes(CompanyId) + " and IsChildOf is null";

        return RunDataSet(ref rs, sSQL, openFirst: true);
    }

    public bool LoadMainAccDS(ref DataSet rs)
    {
        string sSQL = "Select AccountID, AccountTitle=AccountID+' | '+Upper(AccountTitle),CompanyID,IsChildOf,IsGroupAccount=IsHeadAccount,Nature,IsActive,TotLevel from Account_Master1 Where Len(accountID)=1 and CompanyID= "
                    + modGeneral.gFixQuotes(CompanyId) + "";

        return RunDataSet(ref rs, sSQL, openFirst: true);
    }

    public bool LoadTypeSub(ref DataSet rs)
    {
        string sSQL = "Select AccountID, AccountTitle=AccountID+' | '+Upper(AccountTitle),CompanyID,IsChildOf,IsGroupAccount=IsHeadAccount,Nature,IsActive,TotLevel from Account_Master1 Where Level1="
                    + modGeneral.gFixQuotes(Level1) + " and CompanyID= " + modGeneral.gFixQuotes(CompanyId)
                    + " and IsHeadAccount ='Y' and IsChildOf is not null";

        return RunDataSet(ref rs, sSQL, openFirst: true);
    }

    public bool LoadAccountNodes(ref DataSet rs)
    {
        string sSQL = "exec Account_master1_Path "
                    + "@AccountId =" + modGeneral.gFixQuotes(AccountID) + ", "
                    + "@TotLevel =" + modGeneral.gFixQuotes(TotLevel) + ", "
                    + "@CompanyID =" + modGeneral.gFixQuotes(CompanyId) + " ";

        return RunDataSet(ref rs, sSQL, openFirst: true);
    }

    public bool LoadAccountLevel(ref DataSet rs)
    {
        string sSQL = "Select * from Account_Master1 Where AccountID=" + modGeneral.gFixQuotes(AccountID)
                    + " and CompanyID= " + modGeneral.gFixQuotes(CompanyId) + "";

        return RunDataSet(ref rs, sSQL, openFirst: true);
    }

    public bool LoadAllRecords(ref DataSet rs)
    {
        string sSQL = "exec Account_master_all ";

        return RunDataSet(ref rs, sSQL, closeAfter: true, keepExistingError: true);
    }

    public bool LoadByAccountId(ref DataSet rs)
    {
        string sSQL = "exec Account_master_sel "
                    + "@AccountID =" + modGeneral.gFixQuotes(AccountID) + " , "
                    + "@CompanyID =" + modGeneral.gFixQuotes(CompanyId) + " ";

        return RunDataSet(ref rs, sSQL, closeAfter: true, keepExistingError: true);
    }

    public bool LoadByType(ref DataSet rs)
    {
        string sSQL = "Select * from Account_Master1 Where IsHeadAccount='Y' and CompanyId ="
                    + modGeneral.gFixQuotes(CompanyId) + " and isChildOf is null";

        return RunDataSet(ref rs, sSQL, openFirst: true);
    }

    public bool LoadListViewAccounts(ref DataSet rs)
    {
        string sSQL = "exec Account_Master1_ListView "
                    + " @CompanyID =" + modGeneral.gFixQuotes(CompanyId);

        return RunDataSet(ref rs, sSQL, closeAfter: true);
    }

    public bool LoadMainTreeAccounts(ref DataSet rs)
    {
        string sSQL = "Select AccountID, AccountTitle=AccountID+' | '+Upper(AccountTitle),CompanyID,IsChildOf,IsGroupAccount=IsHeadAccount,TotLevel from Account_Master1 Where Len(accountID)=1 and CompanyID= "
                    + modGeneral.gFixQuotes(CompanyId) + "";

        return RunDataSet(ref rs, sSQL, closeAfter: true);
    }

    public bool LoadChildTreeAccounts(ref DataSet rs)
    {
        string sSQL = "Select AccountID, AccountTitle=AccountID+' | '+Upper(AccountTitle),CompanyID,IsChildOf,IsGroupAccount=IsHeadAccount,TotLevel,ChildRows=(Select Count(IsChildOf) FROM Account_Master1 xx WHERE Len(xx.accountID)>1 and xx.CompanyId="
                    + modGeneral.gFixQuotes(CompanyId) + " and xx.IsChildOF=a.AccountID )"
                    + "from Account_Master1 a Where Len(a.accountID) > 1 And CompanyId = "
                    + modGeneral.gFixQuotes(CompanyId) + " and IsChildOf=" + modGeneral.gFixQuotes(IsChildOF) + "";

        return RunDataSet(ref rs, sSQL, closeAfter: true);
    }

    public bool CheckTranscation(ref DataSet rs)
    {
        string sSQL = "Select 1 as accountID from (Select Top 1 AccountIDNew  from Account_Transaction Where AccountIDNew="
                    + modGeneral.gFixQuotes(AccountIDNew) + " and CompanyId=" + modGeneral.gFixQuotes(CompanyId) + ""
                    + " Union All Select Top 1 AccountIDNew  from VoucherEMaster Where AccountIDNew="
                    + modGeneral.gFixQuotes(AccountIDNew) + " and CompanyId=" + modGeneral.gFixQuotes(CompanyId) + ""
                    + " Union All Select Top 1 AccountIDNew  from VoucherEDetail Where AccountIDNew="
                    + modGeneral.gFixQuotes(AccountIDNew) + " and CompanyId=" + modGeneral.gFixQuotes(CompanyId) + ")x";

        return RunDataSet(ref rs, sSQL, openFirst: true);
    }

    public bool SearchRecords(ref DataSet rs)
    {
        string sSQL = "exec Account_Master_Search "
                    + " @SearchText =" + modGeneral.gFixQuotes(SearchText)
                    + " ,@CompanyID =" + modGeneral.gFixQuotes(CompanyId);

        return RunDataSet(ref rs, sSQL);
    }

    // FIX: the VB version emitted "@ischildof = x @ischildof = x" (parameter duplicated, no comma),
    // which is invalid T-SQL. Passed once here.
    public bool GenAccountCode(ref DataSet rs)
    {
        string sSQL = "exec GenAccountCode "
                    + "@ischildof =" + modGeneral.gFixQuotes(IsChildOF) + " ";

        return RunDataSet(ref rs, sSQL);
    }

    // ---------------------------------------------------------------
    // Dashboards / reports
    // ---------------------------------------------------------------

    public bool dbAccountReceivable(ref DataSet rs)
    {
        string sSQL = "exec dbAccountReceivable"
                    + " @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                    + " ,@AccountID=" + modGeneral.gFixQuotes(AccountID)
                    + " ,@AccountID1=" + modGeneral.gFixQuotes(AccountID1)
                    + " ,@AccountIDNew=" + modGeneral.gFixQuotes(AccountIDNew)
                    + " ,@AccountIDNew1=" + modGeneral.gFixQuotes(AccountIDNew1)
                    + " ,@AccountIDNew2=" + modGeneral.gFixQuotes(AccountIDNew2)
                    + " ,@ActiveFiscalYearId=" + modGeneral.gFixQuotes(FiscalYearId);

        return RunDataSet(ref rs, sSQL, closeAfter: true);
    }

    public bool dbAccountReceivableMLC(ref DataSet rs)
    {
        string sSQL = "exec dbAccountReceivableMLC"
                    + " @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                    + " ,@AccountID=" + modGeneral.gFixQuotes(AccountID)
                    + " ,@AccountIDNew=" + modGeneral.gFixQuotes(AccountIDNew)
                    + " ,@AccountIDNew1=" + modGeneral.gFixQuotes(AccountIDNew1);

        return RunDataSet(ref rs, sSQL, closeAfter: true);
    }

    public bool dbAccountReceivableMLCDriver(ref DataSet rs)
    {
        string sSQL = "exec dbAccountReceivableMLCDriver"
                    + " @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                    + " ,@AccountID=" + modGeneral.gFixQuotes(AccountID)
                    + " ,@AccountIDNew=" + modGeneral.gFixQuotes(AccountIDNew)
                    + " ,@AccountIDNew1=" + modGeneral.gFixQuotes(AccountIDNew1);

        return RunDataSet(ref rs, sSQL, closeAfter: true);
    }

    public bool dbAccountPayable(ref DataSet rs)
    {
        string sSQL = "exec dbAccountPayable"
                    + " @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                    + " ,@AccountID=" + modGeneral.gFixQuotes(AccountID)
                    + " ,@ActiveFiscalYearID=" + modGeneral.gFixQuotes(FiscalYearId);

        return RunDataSet(ref rs, sSQL, closeAfter: true);
    }

    public bool dbAccountBankorCash(ref DataSet rs)
    {
        string sSQL = "exec dbAccountBankorCash"
                    + " @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                    + " ,@AccountID=" + modGeneral.gFixQuotes(AccountID)
                    + " ,@AccountIDNew=" + modGeneral.gFixQuotes(AccountIDNew)
                    + " ,@ActiveFiscalYearId=" + modGeneral.gFixQuotes(ActiveFiscalYearId);

        return RunDataSet(ref rs, sSQL, closeAfter: true);
    }

    public bool ACSummary(ref DataSet rs)
    {
        try
        {
            InputFormat.ShortDatePattern = modGeneral.SHORTDATEFORMATDISPLAY;

            string sSQL = "exec rptAccountSummary "
                        + " @DateFrom =" + modGeneral.gFixQuotes(DateTime.Parse(DateFrom, InputFormat).ToString(modGeneral.SQLSHORTDATEFORMAT)) + ", "
                        + " @DateTo =" + modGeneral.gFixQuotes(DateTime.Parse(DateTo, InputFormat).ToString(modGeneral.SQLSHORTDATEFORMAT)) + ", "
                        + " @Type=" + modGeneral.gFixQuotes(Type)
                        + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                        + " ,@AccountID=" + modGeneral.gFixQuotes(AccountID)
                        + " ,@AccountIDNew=" + modGeneral.gFixQuotes(AccountIDNew)
                        + " ,@SessionID=" + modGeneral.gFixQuotes(SessionID)
                        + " ,@ActiveFiscalYearId=" + modGeneral.gFixQuotes(ActiveFiscalYearId);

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

    public bool ACSummaryWorkingTB(ref DataSet rs)
    {
        try
        {
            InputFormat.ShortDatePattern = modGeneral.SHORTDATEFORMATDISPLAY;

            string sSQL = "exec rptAccountSummaryWorkingTB "
                        + " @DateFrom =" + modGeneral.gFixQuotes(DateTime.Parse(DateFrom, InputFormat).ToString(modGeneral.SQLSHORTDATEFORMAT)) + ", "
                        + " @DateTo =" + modGeneral.gFixQuotes(DateTime.Parse(DateTo, InputFormat).ToString(modGeneral.SQLSHORTDATEFORMAT)) + ", "
                        + " @Type=" + modGeneral.gFixQuotes(Type)
                        + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                        + " ,@AccountID=" + modGeneral.gFixQuotes(AccountID)
                        + " ,@AccountIDNew=" + modGeneral.gFixQuotes(AccountIDNew)
                        + " ,@SessionID=" + modGeneral.gFixQuotes(SessionID)
                        + " ,@ActiveFiscalYearId=" + modGeneral.gFixQuotes(ActiveFiscalYearId);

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

    public bool ACPayableVendorWise(ref DataSet rs)
    {
        string sSQL = "exec rptAccountPayableSummaryVendorWise "
                    + " @Type=" + modGeneral.gFixQuotes(Type) + ", "
                    + " @CompanyID=" + modGeneral.gFixQuotes(CompanyId);

        return RunDataSet(ref rs, sSQL, closeAfter: true);
    }

    // ---------------------------------------------------------------
    // Add / Save / Delete
    // ---------------------------------------------------------------

    public bool Add()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Account_Master1_ins "
                        + "@AccountID =" + modGeneral.gFixQuotes(AccountID) + ", "
                        + "@AccountTitle =" + modGeneral.gFixQuotes(AccountTitle) + ", "
                        + "@CompanyID =" + modGeneral.gFixQuotes(CompanyId) + ", "
                        + "@IsHeadAccount =" + modGeneral.gFixQuotes(IsGroupAccount) + ", "
                        + "@IsTaxAccount =" + modGeneral.gFixQuotes(IsTaxHoldingAccount) + ", "
                        + "@IsChildOF = " + modGeneral.gFixQuotes(IsChildOF) + ", "
                        + "@IsActive =" + modGeneral.gFixQuotes(IsActive) + ", "
                        + "@Type =" + modGeneral.gFixQuotes(Type) + ", "
                        + "@ActiveFiscalYearId =" + modGeneral.gFixQuotes(ActiveFiscalYearId) + ", "
                        + "@CurrencyID =" + modGeneral.gFixQuotes(CurrencyID) + " "
                        + ", @CreatedOn= " + SqlDateOrNull(CreatedOn)
                        + ", @OpDebitDate= " + SqlDateOrNull(OpDebitDate)
                        + ", @OpCreditDate= " + SqlDateOrNull(OpCreditDate)
                        + " , @OpDebitBalance =" + modGeneral.gFixQuotes(OpDebitBalance) + ", "
                        + "@OpCreditBalance =" + modGeneral.gFixQuotes(OpCreditBalance) + " ";

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                AccountID = rs[0] == DBNull.Value ? "" : rs[0].ToString();

            // Same close / re-open / close cycle as the VB version
            CloseDatabase();
            if (!OpenDatabase())
                return false;
            CloseDatabase();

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
        }
    }

    public bool Save()
    {
        try
        {
            string sSQL = "exec Account_Master1_upd "
                        + "@AccountID =" + modGeneral.gFixQuotes(AccountID) + ", "
                        + "@CompanyID =" + modGeneral.gFixQuotes(CompanyId) + ", "
                        + "@Type =" + modGeneral.gFixQuotes(Type) + ", "
                        + "@IsChildOF = " + modGeneral.gFixQuotes(IsChildOF) + ", "
                        + "@IsHeadAccount =" + modGeneral.gFixQuotes(IsGroupAccount) + ", "
                        + "@IsTaxAccount =" + modGeneral.gFixQuotes(IsTaxHoldingAccount) + ", "
                        + "@IsActive =" + modGeneral.gFixQuotes(IsActive) + ", "
                        + "@AccountTitle =" + modGeneral.gFixQuotes(AccountTitle) + ", "
                        + "@OpDebitBalance =" + modGeneral.gFixQuotes(OpDebitBalance) + ", "
                        + "@OpCreditBalance =" + modGeneral.gFixQuotes(OpCreditBalance) + ", "
                        + "@ActiveFiscalYearId =" + modGeneral.gFixQuotes(ActiveFiscalYearId) + ", "
                        + "@CurrencyID =" + modGeneral.gFixQuotes(CurrencyID) + " "
                        + ", @OpDebitDate= " + SqlDateOrNull(OpDebitDate)
                        + ", @OpCreditDate= " + SqlDateOrNull(OpCreditDate);

            bool rtn = Execute(sSQL);

            CloseDatabase();
            return rtn;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
    }

    public bool Delete()
    {
        try
        {
            string sSQL = "exec Account_Master1_del "
                        + "@AccountID =" + modGeneral.gFixQuotes(AccountID) + " ,"
                        + "@CompanyID=" + modGeneral.gFixQuotes(CompanyId) + " ";

            bool rtn = Execute(sSQL);

            CloseDatabase();
            return rtn;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
    }

    // ---------------------------------------------------------------
    // Fixed-type accounts: Create* (insert) / Save* (update)
    // Type codes: COGS=10, Income=9, Inventory=15, AdminExpense=7, Customer=1, Vendor=5
    // ---------------------------------------------------------------

    public bool CreateCOGSAccount() { return CreateTypedAccount("10"); }
    public bool CreateIncomeAccount() { return CreateTypedAccount("9"); }
    public bool CreateInventoryAccount() { return CreateTypedAccount("15"); }
    public bool CreateAdministrativeExpenseAccount() { return CreateTypedAccount("7"); }
    public bool CreateCustomerAccount() { return CreateTypedAccount("1"); }
    public bool CreateVendorAccount() { return CreateTypedAccount("5"); }

    public bool SaveCOGSAccount() { return RunGetDataProc(AccountMasterSql("AccountMaster_upd", "10"), true); }
    public bool SaveIncomeAccount() { return RunGetDataProc(AccountMasterSql("AccountMaster_upd", "9"), true); }
    public bool SaveInventoryAccount() { return RunGetDataProc(AccountMasterSql("AccountMaster_upd", "15"), true); }
    public bool SaveAdministrativeExpenseAccount() { return RunGetDataProc(AccountMasterSql("AccountMaster_upd", "7"), true); }
    public bool SaveCustomerAccount() { return RunGetDataProc(AccountMasterSql("AccountMaster_upd", "1"), true); }
    public bool SaveVendorAccount() { return RunGetDataProc(AccountMasterSql("AccountMaster_upd", "5"), true); }

    // ---------------------------------------------------------------
    // Link item / customer / vendor to their generated accounts
    // ---------------------------------------------------------------

    public bool GenItemInventoryAccountId()
    {
        string sSQL = "exec ItemInventoryAccountId_upd "
                    + "@ItemId =" + modGeneral.gFixQuotes(ItemId) + ", "
                    + "@InventoryAccountId =" + modGeneral.gFixQuotes(InventoryAccountId) + " ";

        return RunGetDataProc(sSQL, true);
    }

    public bool GenItemCOGSAccountId()
    {
        string sSQL = "exec ItemCOGSAccountId_upd "
                    + "@ItemId =" + modGeneral.gFixQuotes(ItemId) + ", "
                    + "@COGSAccountId =" + modGeneral.gFixQuotes(COGSAccountId) + " ";

        return RunGetDataProc(sSQL, false);
    }

    public bool GenItemAdminExpenseAccountID()
    {
        string sSQL = "exec ItemAdminExpenseAccountID_upd "
                    + "@ItemId =" + modGeneral.gFixQuotes(ItemId) + ", "
                    + "@AdminExpenseAccountID =" + modGeneral.gFixQuotes(AdminExpenseAccountID) + " ";

        return RunGetDataProc(sSQL, true);
    }

    public bool GenItemIncomeAccountId()
    {
        string sSQL = "exec ItemIncomeAccountId_upd "
                    + "@ItemId =" + modGeneral.gFixQuotes(ItemId) + ", "
                    + "@IncomeAccountId =" + modGeneral.gFixQuotes(IncomeAccountId) + " ";

        return RunGetDataProc(sSQL, true);
    }

    public bool GenCustomerAccountId()
    {
        string sSQL = "exec CustomerAccountId_upd "
                    + "@CustomerId =" + modGeneral.gFixQuotes(CustomerId) + ", "
                    + "@CustomerAccountId =" + modGeneral.gFixQuotes(CustomerAccountId) + " ";

        return RunGetDataProc(sSQL, false);
    }

    public bool GenVendorAccountId()
    {
        string sSQL = "exec VendorAccountId_upd "
                    + "@VendorId =" + modGeneral.gFixQuotes(VendorId) + ", "
                    + "@VendorAccountId =" + modGeneral.gFixQuotes(VendorAccountId) + " ";

        return RunGetDataProc(sSQL, false);
    }

    // ---------------------------------------------------------------
    // Account pickers for other modules
    // ---------------------------------------------------------------

    public bool LoadPaymentAccounts(ref DataSet rs)
    {
        string sSQL = "exec LoadPaymentAccounts @Type=" + modGeneral.gFixQuotes(Type);

        return RunDataSet(ref rs, sSQL);
    }

    public bool LoadCashBankAccounts(ref DataSet rs)
    {
        string sSQL = "exec LoadCashBankAccounts "
                    + "  @CompanyID = " + modGeneral.gFixQuotes(CompanyId) + " ";

        return RunDataSet(ref rs, sSQL);
    }

    public bool AccountForOpeningBalance(ref DataSet rs)
    {
        string sSQL = "exec LoadAccountForOpeningBalance "
                    + "@IsFixed =" + modGeneral.gFixQuotes(IsFixed) + ", "
                    + "@Type =" + modGeneral.gFixQuotes(Type) + " ";

        return RunDataSet(ref rs, sSQL, openFirst: true);
    }

    public bool AccountForInventoryOpeningBalance(ref DataSet rs)
    {
        string sSQL = "exec LoadAccountForInventoryOpeningBalance "
                    + "@IsFixed =" + modGeneral.gFixQuotes(IsFixed) + ", "
                    + "@Type =" + modGeneral.gFixQuotes(Type) + " ";

        return RunDataSet(ref rs, sSQL, openFirst: true);
    }

    public bool LoadAccountsForSalesInvoice(ref DataSet rs)
    {
        return RunDataSet(ref rs, "exec LoadAccountsForSalesInvoice ");
    }

    public bool LoadAccountsForPurchaseInvoice(ref DataSet rs)
    {
        return RunDataSet(ref rs, "exec LoadAccountsForPurchaseInvoice ");
    }

    public bool LoadAccountForPaymentPaid(ref DataSet rs)
    {
        string sSQL = "exec AccountForPaymentPaid "
                    + " @CompanyId =" + modGeneral.gFixQuotes(CompanyId) + " "
                    + "  ,@CountryId =" + modGeneral.gFixQuotes(CountryId) + " ";

        return RunDataSet(ref rs, sSQL, openFirst: true);
    }

    public bool LoadVendorWithLPD(ref DataSet rs)
    {
        string sSQL = "exec LoadVendorWithLPD "
                    + " @CountryId =" + modGeneral.gFixQuotes(CountryId) + " ";

        return RunDataSet(ref rs, sSQL, closeAfter: true, keepExistingError: true);
    }

    // ---------------------------------------------------------------
    // Misc
    // ---------------------------------------------------------------

    public string GetOneValue(SqlConnection mCnn, string mString, int mFieldNumber)
    {
        SqlDataReader dr = null;
        try
        {
            if (mCnn.State == ConnectionState.Closed)
                mCnn.Open();

            var cmdDetail = new SqlCommand(mString, mCnn);
            dr = cmdDetail.ExecuteReader();

            if (dr.Read() && dr[mFieldNumber] != DBNull.Value)
                return dr[mFieldNumber].ToString();

            return "";
        }
        catch (SqlException ex)
        {
            ErrMessage = "SQL Error: " + ex.Message;
            return "";
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return "";
        }
        finally
        {
            dr?.Close();
        }
    }
}