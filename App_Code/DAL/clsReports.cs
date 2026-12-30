using System;
using System.Data;
using System.Globalization;

// Accounting reports of KSVJ. The pages call this class, the class calls the stored procedures:
//   rptAccountLedger  -> dbo.AccountLedger     (opening balance of the fiscal year + the transactions of the period)
//   rptAccountSummary -> dbo.rptAccountSummary (opening / debit / credit / balance per account)
//   LoadVoucherTypes  -> dbo.Account_VoucherType_sel
// Dates come from the pages as dd-MM-yyyy (modGeneral.SHORTDATEFORMATDISPLAY).
public class clsReports : cls_Database
{
    public string CompanyId { get; set; }
    public string AccountId { get; set; }
    public string AccountIDNew { get; set; }
    public string Type { get; set; }
    public string DateFrom { get; set; }
    public string DateTo { get; set; }
    public string CountryId { get; set; }
    public string CurrencyCode { get; set; }
    public string VoucherType { get; set; }
    public string ActiveFiscalYearID { get; set; }
    public string HoldPayment { get; set; }
    public string ChequeNo { get; set; }
    public string SessionID { get; set; }
    public string BrokerID { get; set; }
    public string OpeningMode { get; set; }     // Account Summary: "Y" opening balance of every year, "O" entered one time only

    public clsReports() { }

    // dd-MM-yyyy (or yyyy-MM-dd from a date box) -> 'yyyy-MM-dd' for the SQL text, NULL when empty
    private static string DateParam(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "NULL";

        DateTime dt;

        if (DateTime.TryParseExact(value.Trim(), new[] { modGeneral.SHORTDATEFORMATDISPLAY, "yyyy-MM-dd" },
                                   CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
            return modGeneral.gFixQuotes(dt.ToString(modGeneral.SQLSHORTDATEFORMAT));

        // an invalid date is rejected by the server instead of being swallowed
        return modGeneral.gFixQuotes(value);
    }

    public bool rptAccountLedger(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec AccountLedger"
                        + " @AccountIDNew=" + modGeneral.gFixQuotes(AccountIDNew ?? AccountId)
                        + " ,@ChequeNo=" + modGeneral.gFixQuotes(ChequeNo)
                        + " ,@DateFrom=" + DateParam(DateFrom)
                        + " ,@DateTo=" + DateParam(DateTo)
                        + " ,@CompanyId=" + modGeneral.gFixQuotes(CompanyId)
                        + " ,@CountryId=" + modGeneral.gFixQuotes(CountryId)
                        + " ,@CurrencyCode=" + modGeneral.gFixQuotes(CurrencyCode)
                        + " ,@SessionID=" + modGeneral.gFixQuotes(SessionID)
                        + " ,@VoucherType=" + modGeneral.gFixQuotes(VoucherType)
                        + " ,@ActiveFiscalYearID=" + modGeneral.gFixQuotes(ActiveFiscalYearID)
                        + " ,@BrokerId=" + modGeneral.gFixQuotes(BrokerID)
                        + " ,@HoldPayment=" + modGeneral.gFixQuotes(HoldPayment);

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

    public bool rptAccountSummary(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec rptAccountSummary"
                        + " @Type=" + modGeneral.gFixQuotes(Type)
                        + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                        + " ,@AccountID=" + modGeneral.gFixQuotes(AccountId)
                        + " ,@AccountIDNew=" + modGeneral.gFixQuotes(AccountIDNew)
                        + " ,@DateFrom=" + DateParam(DateFrom)
                        + " ,@DateTo=" + DateParam(DateTo)
                        + " ,@SessionID=" + modGeneral.gFixQuotes(SessionID)
                        + " ,@ActiveFiscalYearID=" + modGeneral.gFixQuotes(ActiveFiscalYearID)
                        + " ,@OpeningMode=" + modGeneral.gFixQuotes(OpeningMode == "O" ? "O" : "Y");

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

    public bool LoadVoucherTypes(ref DataSet rs)
    {
        try
        {
            return GetDataSet(ref rs, "exec Account_VoucherType_sel");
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
