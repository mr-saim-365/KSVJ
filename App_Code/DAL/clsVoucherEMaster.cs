using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

public class clsVoucherEMaster : cls_Database
{
    public string VoucherId { get; set; }
    public string SessionID { get; set; }
    public string SessionName { get; set; }
    public string TransDate { get; set; }
    public string VoucherDate { get; set; }
    public string Narration { get; set; }
    public string AccountIdNew { get; set; }
    public string CompanyId { get; set; }
    public string CountryId { get; set; }
    public string VoucherType { get; set; }
    public string IsPost { get; set; }
    public string LastUpdateUser { get; set; }
    public string LastUpdateDate { get; set; }
    public string JobId { get; set; }
    public string HBLId { get; set; }
    public string InvoiceNo { get; set; }
    public string InvoiceDate { get; set; }
    public string USDExchangeRate { get; set; }
    public string DateFrom { get; set; }
    public string DateTo { get; set; }
    public string VoucherName { get; set; }
    public string CurrencyID { get; set; }
    public string PDC { get; set; }
    public string CashBank { get; set; }
    public string Account { get; set; }
    public string VoucherDetailId { get; set; }
    public string ExchangeRate { get; set; }
    public string ChequeNo { get; set; }
    public string TaxVoucher { get; set; }
    public string HoldPayment { get; set; }

    private readonly DateTimeFormatInfo InputFormat = new DateTimeFormatInfo();

    public clsVoucherEMaster()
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

    // Replaces: If IsDBNull(rs("X")) = False Then Format(rs("X"), SHORTDATEFORMATDISPLAY) Else ""
    private static string SafeDate(SqlDataReader rs, string column)
    {
        object raw = rs[column];
        if (raw == DBNull.Value)
            return "";
        return Convert.ToDateTime(raw).ToString(modGeneral.SHORTDATEFORMATDISPLAY);
    }

    // Replaces the repeated: If x <> "" Then gFixQuotes(Format(DateTime.Parse(x, InputFormat), SQLLONGDATEFORMAT)) Else NULL
    private string SqlDateOrNull(string value)
    {
        if (!string.IsNullOrEmpty(value))
            return modGeneral.gFixQuotes(DateTime.Parse(value, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT));
        return "NULL";
    }

    // ---------------------------------------------------------------
    // Load
    // ---------------------------------------------------------------

    public bool Load()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec VoucherEMaster_sel "
                          + "@VoucherId=" + modGeneral.gFixQuotes(VoucherId)
                          + " , @VoucherType=" + modGeneral.gFixQuotes(VoucherType)
                          + " , @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                          + " , @SessionID=" + modGeneral.gFixQuotes(SessionID)
                          + " , @CountryId=" + modGeneral.gFixQuotes(CountryId);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            VoucherId = SafeStr(rs, "VoucherId");
            HoldPayment = SafeStr(rs, "HoldPayment");
            VoucherDate = SafeDate(rs, "VoucherDate");
            AccountIdNew = SafeStr(rs, "AccountIdNew");
            Narration = SafeStr(rs, "Narration");
            CompanyId = SafeStr(rs, "CompanyId");
            CountryId = SafeStr(rs, "CountryId");
            SessionID = SafeStr(rs, "SessionID");
            VoucherType = SafeStr(rs, "VoucherType");
            IsPost = SafeStr(rs, "IsPost");
            Account = SafeStr(rs, "Account");
            InvoiceNo = SafeStr(rs, "InvoiceNo");
            CashBank = SafeStr(rs, "CashBank");
            CurrencyID = SafeStr(rs, "CurrencyID");
            TaxVoucher = SafeStr(rs, "TaxVoucher");
            PDC = SafeStr(rs, "PDC");
            InvoiceDate = SafeDate(rs, "InvoiceDate");
            USDExchangeRate = SafeStr(rs, "USDExchangeRate");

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

    // ---------------------------------------------------------------
    // DataSet loaders
    // ---------------------------------------------------------------

    public bool LoadAllRecords(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec VoucherEMaster_sel "
                        + "@VoucherId=" + modGeneral.gFixQuotes(VoucherId)
                        + " , @VoucherType=" + modGeneral.gFixQuotes(VoucherType)
                        + " , @JobId=" + modGeneral.gFixQuotes(JobId)
                        + " , @SessionID=" + modGeneral.gFixQuotes(SessionID)
                        + " , @HBLId=" + modGeneral.gFixQuotes(HBLId)
                        + " , @CountryId=" + modGeneral.gFixQuotes(CountryId)
                        + " , @CompanyID=" + modGeneral.gFixQuotes(CompanyId);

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

    public bool LoadForGrid(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec VoucherEMaster_LoadForGrid "
                        + "@VoucherId=" + modGeneral.gFixQuotes(VoucherId)
                        + " , @SessionId=" + modGeneral.gFixQuotes(SessionID)
                        + " , @VoucherType=" + modGeneral.gFixQuotes(VoucherType)
                        + " , @JobId=" + modGeneral.gFixQuotes(JobId)
                        + " , @HBLId=" + modGeneral.gFixQuotes(HBLId)
                        + " , @CountryId=" + modGeneral.gFixQuotes(CountryId)
                        + " , @CompanyID=" + modGeneral.gFixQuotes(CompanyId);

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

    public bool LoadReceiptVoucher(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Voucher_ReceivedReceiptVoucher "
                        + "@VoucherId=" + modGeneral.gFixQuotes(VoucherId)
                        + " , @VoucherType=" + modGeneral.gFixQuotes(VoucherType);
            //+ " , @SessionID=" + modGeneral.gFixQuotes(SessionID);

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

    // ---------------------------------------------------------------
    // Add / Save
    // ---------------------------------------------------------------

    public bool Add()
    {
        SqlDataReader rs = null;

        InputFormat.ShortDatePattern = modGeneral.SHORTDATEFORMATDISPLAY;

        try
        {
            string sSQL = "exec VoucherEMaster_ins"
                        + " @TransDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT))
                        + " ,@VoucherDate= " + SqlDateOrNull(VoucherDate)
                        + ", @Narration =" + modGeneral.gFixQuotes(Narration)
                        + ", @AccountIdNew =" + modGeneral.gFixQuotes(AccountIdNew)
                        + ", @SessionID =" + modGeneral.gFixQuotes(SessionID)
                        + ", @CompanyId =" + modGeneral.gFixQuotes(CompanyId)
                        + ", @CountryId =" + modGeneral.gFixQuotes(CountryId)
                        + ", @VoucherType =" + modGeneral.gFixQuotes(VoucherType)
                        + ", @IsPost =" + modGeneral.gFixQuotes(IsPost)
                        + ", @LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
                        + ", @LastUpdateDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT))
                        + ", @InvoiceNo =" + modGeneral.gFixQuotes(InvoiceNo)
                        + ", @CurrencyID =" + modGeneral.gFixQuotes(CurrencyID)
                        + ", @CashBank =" + modGeneral.gFixQuotes(CashBank)
                        + ", @HoldPayment=" + modGeneral.gFixQuotes(HoldPayment)
                        + " ,@InvoiceDate= " + SqlDateOrNull(InvoiceDate)
                        + ", @USDExchangeRate =" + modGeneral.gFixQuotes(USDExchangeRate)
                        + ", @PDC =" + modGeneral.gFixQuotes(PDC);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read() && rs[0] != DBNull.Value)
                VoucherId = rs[0].ToString();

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

    public bool Save()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec VoucherEMaster_upd"
                        + "  @VoucherId =" + modGeneral.gFixQuotes(VoucherId)
                        + ", @TransDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT))
                        + " ,@VoucherDate= " + SqlDateOrNull(VoucherDate)
                        + ", @Narration =" + modGeneral.gFixQuotes(Narration)
                        + ", @AccountIdNew =" + modGeneral.gFixQuotes(AccountIdNew)
                        + ", @CompanyId =" + modGeneral.gFixQuotes(CompanyId)
                        + ", @SessionID =" + modGeneral.gFixQuotes(SessionID)
                        + ", @VoucherType =" + modGeneral.gFixQuotes(VoucherType)
                        + ", @IsPost =" + modGeneral.gFixQuotes(IsPost)
                        + ", @LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
                        + ", @LastUpdateDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT))
                        + ", @InvoiceNo =" + modGeneral.gFixQuotes(InvoiceNo)
                        + ", @CurrencyID =" + modGeneral.gFixQuotes(CurrencyID)
                        + ", @CashBank =" + modGeneral.gFixQuotes(CashBank)
                        + ", @HoldPayment=" + modGeneral.gFixQuotes(HoldPayment)
                        + " ,@InvoiceDate= " + SqlDateOrNull(InvoiceDate)
                        + ", @USDExchangeRate =" + modGeneral.gFixQuotes(USDExchangeRate)
                        + ", @PDC =" + modGeneral.gFixQuotes(PDC);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read() && rs[0] != DBNull.Value)
                LastUpdateDate = rs[0].ToString();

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

    // ---------------------------------------------------------------
    // Execute-only procedures
    // ---------------------------------------------------------------

    public bool CopyVoucher()
    {
        try
        {
            string sSQL = "exec Voucher_Copy"
                        + "  @VoucherId =" + modGeneral.gFixQuotes(VoucherId);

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

    public bool Delete()
    {
        try
        {
            string sSQL = "exec VoucherEMaster_del"
                        + "  @VoucherId =" + modGeneral.gFixQuotes(VoucherId)
                        + "  ,@CompanyID=" + modGeneral.gFixQuotes(CompanyId);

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

    public bool MakeHeaderTransaction()
    {
        try
        {
            string sSQL = "exec CROExpenseMakeHeaderTransaction"
                        + "  @VoucherId =" + modGeneral.gFixQuotes(VoucherId)
                        + " ,@LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser);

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

    public bool MakePaymentReceivedHeaderTransaction()
    {
        try
        {
            string sSQL = "exec PaymentReceivedMakeHeaderTransaction"
                        + "  @VoucherId =" + modGeneral.gFixQuotes(VoucherId)
                        + " ,@LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
                        + " ,@VoucherType =" + modGeneral.gFixQuotes(VoucherType)
                        + " ,@VoucherDetailId =" + modGeneral.gFixQuotes(VoucherDetailId)
                        + " ,@ExchangeRate =" + modGeneral.gFixQuotes(ExchangeRate)
                        + " ,@CurrencyID=" + modGeneral.gFixQuotes(CurrencyID);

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

    public bool MakePaymentPaidHeaderTransaction()
    {
        try
        {
            string sSQL = "exec PaymentPaidMakeHeaderTransaction"
                        + "  @VoucherId =" + modGeneral.gFixQuotes(VoucherId)
                        + " ,@LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser);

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

    public bool UnpostRecord()
    {
        try
        {
            string sSQL = "exec VoucherEMaster_UnpostRecord"
                        + "  @VoucherId =" + modGeneral.gFixQuotes(VoucherId);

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

    // ---------------------------------------------------------------
    // Search
    // ---------------------------------------------------------------

    public bool SearchVoucher(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec VoucherESearch "
                        + "@VoucherId=" + modGeneral.gFixQuotes(VoucherId)
                        + " , @VoucherType=" + modGeneral.gFixQuotes(VoucherType)
                        + " , @JobId=" + modGeneral.gFixQuotes(JobId)
                        + " , @SessionID=" + modGeneral.gFixQuotes(SessionID)
                        + " , @CountryId=" + modGeneral.gFixQuotes(CountryId)
                        + " , @CompanyID=" + modGeneral.gFixQuotes(CompanyId);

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

    public bool SearchRecords(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec VoucherESearch "
                        + " @VoucherId=" + modGeneral.gFixQuotes(VoucherId)
                        + " , @SessionID=" + modGeneral.gFixQuotes(SessionID)
                        + " , @VoucherType=" + modGeneral.gFixQuotes(VoucherType)
                        + " , @Narration=" + modGeneral.gFixQuotes(Narration)
                        + " , @DateFrom =" + modGeneral.gFixQuotes(DateTime.Parse(DateFrom, InputFormat).ToString(modGeneral.SQLSHORTDATEFORMAT))
                        + " , @DateTo =" + modGeneral.gFixQuotes(DateTime.Parse(DateTo, InputFormat).ToString(modGeneral.SQLSHORTDATEFORMAT))
                        + " , @CountryId=" + modGeneral.gFixQuotes(CountryId)
                        + " , @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                        + " , @IsPost=" + modGeneral.gFixQuotes(IsPost);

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

    public bool SearchRecords1(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Account_Voucher_List "
                        + " @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                        + " , @VoucherId=" + modGeneral.gFixQuotes(VoucherId)
                        + " , @VoucherType=" + modGeneral.gFixQuotes(VoucherType)
                        + " , @ChequeNo=" + modGeneral.gFixQuotes(ChequeNo)
                        + " , @DateFrom=" + modGeneral.gFixQuotes(string.IsNullOrWhiteSpace(DateFrom) ? null : DateTime.Parse(DateFrom, InputFormat).ToString(modGeneral.SQLSHORTDATEFORMAT))
                        + " , @DateTo=" + modGeneral.gFixQuotes(string.IsNullOrWhiteSpace(DateTo) ? null : DateTime.Parse(DateTo, InputFormat).ToString(modGeneral.SQLSHORTDATEFORMAT));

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