using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

public class clsVoucherEDetail : cls_Database
{
    public string VoucherDetailId { get; set; }
    public string VoucherId { get; set; }
    public string AccountIdNew { get; set; }
    public string PortId { get; set; }
    public string Narration { get; set; }
    public string Debit { get; set; }
    public string Credit { get; set; }
    public string JobId { get; set; }
    public string JobNo { get; set; }
    public string CurrencyCode { get; set; }
    public string ExchangeRate { get; set; }
    public string CompanyId { get; set; }
    public string IsPostDated { get; set; }
    public string PaymentType { get; set; }
    public string ChequeNumber { get; set; }
    public string ChequeDate { get; set; }
    public string LastUpdateUser { get; set; }
    public string LastUpdateDate { get; set; }
    public string VoucherType { get; set; }
    public string HBLId { get; set; }
    public string IsIssued { get; set; }
    public string IssuedDate { get; set; }
    public string IsCleared { get; set; }
    public string ClearedDate { get; set; }
    public string IsBounced { get; set; }
    public string BouncedRemarks { get; set; }
    public string SessionID { get; set; }
    public string tag { get; set; }
    public string TransTag { get; set; }
    public string InvoiceNo { get; set; }
    public string PDC { get; set; }
    public string AccountId { get; set; }
    public string Del { get; set; }
    public string DateFrom { get; set; }
    public string DateEnd { get; set; }
    public string FYFrom { get; set; }
    public string FYTo { get; set; }
    public string BrokerID { get; set; }
    public int HoldPayment { get; set; }

    private readonly DateTimeFormatInfo InputFormat;

    public clsVoucherEDetail()
    {
        InputFormat = new DateTimeFormatInfo
        {
            ShortDatePattern = modGeneral.SHORTDATEFORMATDISPLAY,
            LongDatePattern = modGeneral.LONGDATEFORMATDISPLAY
        };
    }

    // ---------------------------------------------------------
    // Helpers
    // ---------------------------------------------------------

    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value
            ? ""
            : rs[column].ToString();
    }

    private string FormatInputDate(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        DateTime parsedDate;

        if (!DateTime.TryParse(value, InputFormat, DateTimeStyles.None, out parsedDate))
        {
            throw new FormatException(
                "Invalid date format: " + value
            );
        }

        return parsedDate.ToString(modGeneral.SQLLONGDATEFORMAT);
    }

    // ---------------------------------------------------------
    // Load
    // ---------------------------------------------------------

    public bool Load()
    {
        SqlDataReader rs = null;

        try
        {
            string strSQL =
                "exec VoucherEDetail_sel "
                + "@VoucherDetailId=" + modGeneral.gFixQuotes(VoucherDetailId)
                + " , @VoucherId=" + modGeneral.gFixQuotes(VoucherId)
                + " , @Del=" + modGeneral.gFixQuotes(Del)
                + " , @CompanyID=" + modGeneral.gFixQuotes(CompanyId);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            VoucherDetailId = SafeStr(rs, "VoucherDetailId");
            VoucherId = SafeStr(rs, "VoucherId");
            AccountIdNew = SafeStr(rs, "AccountIdNew");
            PortId = SafeStr(rs, "PortId");
            Narration = SafeStr(rs, "Narration");
            Debit = SafeStr(rs, "Debit");
            Credit = SafeStr(rs, "Credit");
            JobId = SafeStr(rs, "JobId");
            JobNo = SafeStr(rs, "JobNo");
            CurrencyCode = SafeStr(rs, "CurrencyCode");
            ExchangeRate = SafeStr(rs, "ExchangeRate");
            CompanyId = SafeStr(rs, "CompanyId");
            IsPostDated = SafeStr(rs, "IsPostDated");
            PaymentType = SafeStr(rs, "PaymentType");
            ChequeNumber = SafeStr(rs, "ChequeNumber");

            if (rs["ChequeDate"] != DBNull.Value)
            {
                DateTime chequeDate;

                if (DateTime.TryParse(
                    rs["ChequeDate"].ToString(),
                    out chequeDate))
                {
                    ChequeDate =
                        chequeDate.ToString(modGeneral.SHORTDATEFORMATDISPLAY);
                }
                else
                {
                    ChequeDate = "";
                }
            }
            else
            {
                ChequeDate = "";
            }

            if (rs["ClearedDate"] != DBNull.Value)
            {
                DateTime clearedDate;

                if (DateTime.TryParse(
                    rs["ClearedDate"].ToString(),
                    out clearedDate))
                {
                    ClearedDate =
                        clearedDate.ToString(modGeneral.SHORTDATEFORMATDISPLAY);
                }
                else
                {
                    ClearedDate = "";
                }
            }
            else
            {
                ClearedDate = "";
            }

            IsIssued = SafeStr(rs, "IsIssued");
            IsCleared = SafeStr(rs, "IsCleared");
            IsBounced = SafeStr(rs, "IsBounced");
            BrokerID = SafeStr(rs, "BrokerID");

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

    // ---------------------------------------------------------
    // Load PDC Cheques
    // ---------------------------------------------------------

    public bool LoadPDCCheques(ref DataSet rs)
    {
        try
        {
            string sSQL =
                "exec Cheque_PDC_sel "
                + " @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                + " ,@AccountIdNew=" + modGeneral.gFixQuotes(AccountIdNew)
                + " ,@VoucherID=" + modGeneral.gFixQuotes(VoucherId)
                + " ,@ChequeNumber=" + modGeneral.gFixQuotes(ChequeNumber);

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

    // ---------------------------------------------------------
    // Load All Records
    // ---------------------------------------------------------

    public bool LoadAllRecords(ref DataSet rs)
    {
        try
        {
            string sSQL =
                "exec VoucherEDetail_sel "
                + "@VoucherDetailId=" + modGeneral.gFixQuotes(VoucherDetailId)
                + " , @VoucherId=" + modGeneral.gFixQuotes(VoucherId)
                + " , @VoucherType=" + modGeneral.gFixQuotes(VoucherType)
                + " , @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                + " , @Del=" + modGeneral.gFixQuotes(Del);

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

    // ---------------------------------------------------------
    // Load All Records RV
    // ---------------------------------------------------------

    public bool LoadAllRecordsRV(ref DataSet rs)
    {
        try
        {
            string sSQL =
                "exec VoucherEDetail_sel_RV "
                + "@VoucherDetailId=" + modGeneral.gFixQuotes(VoucherDetailId)
                + " , @VoucherId=" + modGeneral.gFixQuotes(VoucherId)
                + " , @VoucherType=" + modGeneral.gFixQuotes(VoucherType)
                + " , @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                + " , @Del=" + modGeneral.gFixQuotes(Del);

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

    // ---------------------------------------------------------
    // Load All Records PV
    // ---------------------------------------------------------

    public bool LoadAllRecordsPV(ref DataSet rs)
    {
        try
        {
            string sSQL =
                "exec VoucherEDetail_sel_PV "
                + "@VoucherDetailId=" + modGeneral.gFixQuotes(VoucherDetailId)
                + " , @VoucherId=" + modGeneral.gFixQuotes(VoucherId)
                + " , @VoucherType=" + modGeneral.gFixQuotes(VoucherType)
                + " , @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                + " , @Del=" + modGeneral.gFixQuotes(Del);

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

    // ---------------------------------------------------------
    // Load All Records JV
    // ---------------------------------------------------------

    public bool LoadAllRecordsJV(ref DataSet rs)
    {
        try
        {
            string sSQL =
                "exec VoucherEDetail_sel_JV "
                + "@VoucherDetailId=" + modGeneral.gFixQuotes(VoucherDetailId)
                + " , @VoucherId=" + modGeneral.gFixQuotes(VoucherId)
                + " , @VoucherType=" + modGeneral.gFixQuotes(VoucherType)
                + " , @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                + " , @Del=" + modGeneral.gFixQuotes(Del);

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

    // ---------------------------------------------------------
    // Add
    // ---------------------------------------------------------

    public bool Add()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL =
                "exec VoucherEDetail_ins"
                + " @VoucherId =" + modGeneral.gFixQuotes(VoucherId)
                + ", @AccountIdNew =" + modGeneral.gFixQuotes(AccountIdNew)
                + ", @BrokerID =" + modGeneral.gFixQuotes(BrokerID)
                + ", @PortId =" + modGeneral.gFixQuotes(PortId)
                + ", @Narration =" + modGeneral.gFixQuotes(Narration)
                + ", @Debit =" + modGeneral.gFixQuotes(Debit)
                + ", @Credit =" + modGeneral.gFixQuotes(Credit)
                + ", @JobId =" + modGeneral.gFixQuotes(JobId)
                + ", @JobNo =" + modGeneral.gFixQuotes(JobNo)
                + ", @CurrencyCode =" + modGeneral.gFixQuotes(CurrencyCode)
                + ", @ExchangeRate =" + modGeneral.gFixQuotes(ExchangeRate)
                + ", @CompanyId =" + modGeneral.gFixQuotes(CompanyId)
                + ", @IsPostDated =" + modGeneral.gFixQuotes(IsPostDated)
                + ", @PaymentType =" + modGeneral.gFixQuotes(PaymentType)
                + ", @ChequeNumber =" + modGeneral.gFixQuotes(ChequeNumber);

            if (!string.IsNullOrWhiteSpace(ChequeDate))
            {
                sSQL +=
                    " ,@ChequeDate= " +
                    modGeneral.gFixQuotes(
                        FormatInputDate(ChequeDate)
                    );
            }
            else
            {
                sSQL += " ,@ChequeDate=NULL";
            }

            sSQL +=
                ", @LastUpdateUser =" +
                modGeneral.gFixQuotes(LastUpdateUser);

            sSQL +=
                ", @LastUpdateDate =" +
                modGeneral.gFixQuotes(
                    DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT)
                );

            sSQL +=
                ", @HBLId =" +
                modGeneral.gFixQuotes(HBLId);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs != null && rs.Read())
            {
                VoucherId =
                    rs[0] == DBNull.Value
                        ? ""
                        : rs[0].ToString();
            }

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

    // ---------------------------------------------------------
    // Save
    // ---------------------------------------------------------

    public bool Save()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL =
                "exec VoucherEDetail_upd"
                + "  @VoucherDetailId =" + modGeneral.gFixQuotes(VoucherDetailId)
                + ", @VoucherId =" + modGeneral.gFixQuotes(VoucherId)
                + ", @AccountIdNew =" + modGeneral.gFixQuotes(AccountIdNew)
                + ", @BrokerID =" + modGeneral.gFixQuotes(BrokerID)
                + ", @PortId =" + modGeneral.gFixQuotes(PortId)
                + ", @Narration =" + modGeneral.gFixQuotes(Narration)
                + ", @Debit =" + modGeneral.gFixQuotes(Debit)
                + ", @Credit =" + modGeneral.gFixQuotes(Credit)
                + ", @JobId =" + modGeneral.gFixQuotes(JobId)
                + ", @JobNo =" + modGeneral.gFixQuotes(JobNo)
                + ", @CurrencyCode =" + modGeneral.gFixQuotes(CurrencyCode)
                + ", @ExchangeRate =" + modGeneral.gFixQuotes(ExchangeRate)
                + ", @CompanyId =" + modGeneral.gFixQuotes(CompanyId)
                + ", @IsPostDated =" + modGeneral.gFixQuotes(IsPostDated)
                + ", @PaymentType =" + modGeneral.gFixQuotes(PaymentType)
                + ", @ChequeNumber =" + modGeneral.gFixQuotes(ChequeNumber);

            if (!string.IsNullOrWhiteSpace(ChequeDate))
            {
                sSQL +=
                    " ,@ChequeDate= " +
                    modGeneral.gFixQuotes(
                        FormatInputDate(ChequeDate)
                    );
            }
            else
            {
                sSQL += " ,@ChequeDate=NULL";
            }

            sSQL +=
                ", @LastUpdateUser =" +
                modGeneral.gFixQuotes(LastUpdateUser);

            sSQL +=
                ", @LastUpdateDate =" +
                modGeneral.gFixQuotes(
                    DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT)
                );

            sSQL +=
                ", @HBLId =" +
                modGeneral.gFixQuotes(HBLId);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs != null && rs.Read())
            {
                LastUpdateDate =
                    rs[0] == DBNull.Value
                        ? ""
                        : rs[0].ToString();
            }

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

    // ---------------------------------------------------------
    // Delete
    // ---------------------------------------------------------

    public bool Delete()
    {
        try
        {
            string sSQL =
                "exec VoucherEDetail_del"
                + "  @VoucherDetailId =" +
                modGeneral.gFixQuotes(VoucherDetailId);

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

    // ---------------------------------------------------------
    // Make Detail Transaction
    // ---------------------------------------------------------

    public bool MakeDetailTransaction()
    {
        try
        {
            string sSQL =
                "exec CROExpenseMakeDetailTransaction"
                + "  @VoucherId =" + modGeneral.gFixQuotes(VoucherId)
                + " ,@VoucherDetailId =" + modGeneral.gFixQuotes(VoucherDetailId)
                + " ,@AccountIdNew =" + modGeneral.gFixQuotes(AccountIdNew)
                + " ,@JobId =" + modGeneral.gFixQuotes(JobId)
                + " ,@Debit =" + modGeneral.gFixQuotes(Debit)
                + " ,@CompanyId =" + modGeneral.gFixQuotes(CompanyId)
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

    // ---------------------------------------------------------
    // Load Voucher Detail
    // ---------------------------------------------------------

    public bool LoadVoucherDetail(ref DataSet rs)
    {
        try
        {
            string sSQL =
                "exec Voucher_VoucherEDetail "
                + "@VoucherId=" + modGeneral.gFixQuotes(VoucherId)
                + " , @VoucherType=" + modGeneral.gFixQuotes(VoucherType);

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

    // ---------------------------------------------------------
    // Payment Received Make Detail Transaction
    // ---------------------------------------------------------

    public bool PaymentReceivedMakeDetailTransaction()
    {
        try
        {
            string sSQL =
                "exec PaymentReceivedMakeDetailTransaction"
                + "  @VoucherId =" + modGeneral.gFixQuotes(VoucherId)
                + " ,@VoucherDetailId =" + modGeneral.gFixQuotes(VoucherDetailId)
                + " ,@AccountIdNew =" + modGeneral.gFixQuotes(AccountIdNew)
                + " ,@JobId =" + modGeneral.gFixQuotes(JobId)
                + " ,@JobNo =" + modGeneral.gFixQuotes(JobNo)
                + " ,@Credit =" + modGeneral.gFixQuotes(Credit)
                + " ,@ExchangeRate =" + modGeneral.gFixQuotes(ExchangeRate)
                + " ,@CompanyId =" + modGeneral.gFixQuotes(CompanyId)
                + " ,@LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
                + " ,@SessionID=" + modGeneral.gFixQuotes(SessionID);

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

    // ---------------------------------------------------------
    // Payment Paid Make Detail Transaction
    // ---------------------------------------------------------

    public bool PaymentPaidMakeDetailTransaction()
    {
        try
        {
            string sSQL =
                "exec PaymentPaidMakeDetailTransaction"
                + "  @VoucherId =" + modGeneral.gFixQuotes(VoucherId)
                + " ,@VoucherDetailId =" + modGeneral.gFixQuotes(VoucherDetailId)
                + " ,@AccountIdNew =" + modGeneral.gFixQuotes(AccountIdNew)
                + " ,@Narration =" + modGeneral.gFixQuotes(Narration)
                + " ,@Debit =" + modGeneral.gFixQuotes(Debit)
                + " ,@ExchangeRate =" + modGeneral.gFixQuotes(ExchangeRate)
                + " ,@CompanyId =" + modGeneral.gFixQuotes(CompanyId)
                + " ,@JobNo =" + modGeneral.gFixQuotes(JobNo)
                + " ,@LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
                + " ,@sessionID =" + modGeneral.gFixQuotes(SessionID);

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

    // ---------------------------------------------------------
    // Account Transaction Voucher Details
    // ---------------------------------------------------------

    public bool AccountTransaction_VoucherDetails()
    {
        try
        {
            string sSQL =
                "exec AccountTransaction_VoucherDetails"
                + "  @VoucherId =" + modGeneral.gFixQuotes(VoucherId)
                + " ,@JobId=" + modGeneral.gFixQuotes(JobId)
                + " ,@VoucherDetailId =" + modGeneral.gFixQuotes(VoucherDetailId)
                + " ,@AccountIdNew =" + modGeneral.gFixQuotes(AccountIdNew)
                + " ,@Narration =" + modGeneral.gFixQuotes(Narration)
                + " ,@Debit =" + modGeneral.gFixQuotes(Debit)
                + " ,@Credit =" + modGeneral.gFixQuotes(Credit)
                + " ,@ExchangeRate =" + modGeneral.gFixQuotes(ExchangeRate)
                + " ,@CompanyId =" + modGeneral.gFixQuotes(CompanyId)
                + " ,@LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
                + " ,@SessionID =" + modGeneral.gFixQuotes(SessionID)
                + " ,@TRansTag =" + modGeneral.gFixQuotes(TransTag)
                + " ,@CurrencyCode=" + modGeneral.gFixQuotes(CurrencyCode)
                + " ,@InvoiceNo=" + modGeneral.gFixQuotes(InvoiceNo)
                + " ,@PDC=" + modGeneral.gFixQuotes(PDC)
                + " ,@HoldPayment=" + modGeneral.gFixQuotes(HoldPayment);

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

    // ---------------------------------------------------------
    // Load Cheque Manage
    // ---------------------------------------------------------

    public bool LoadChequeManage()
    {
        SqlDataReader rs = null;

        try
        {
            string strSQL =
                "exec ChequesManage_sel "
                + "@VoucherDetailId=" +
                modGeneral.gFixQuotes(VoucherDetailId)
                + " , @VoucherId=" +
                modGeneral.gFixQuotes(VoucherId)
                + " , @CompanyID=" +
                modGeneral.gFixQuotes(CompanyId)
                + " ,@AccountIdNew=" +
                modGeneral.gFixQuotes(AccountIdNew);

            if (!string.IsNullOrWhiteSpace(DateFrom))
            {
                strSQL +=
                    " ,@DateFrom= " +
                    modGeneral.gFixQuotes(
                        FormatInputDate(DateFrom)
                    );
            }
            else
            {
                strSQL += " ,@DateFrom=NULL";
            }

            if (!string.IsNullOrWhiteSpace(DateEnd))
            {
                strSQL +=
                    " ,@DateEnd= " +
                    modGeneral.gFixQuotes(
                        FormatInputDate(DateEnd)
                    );
            }
            else
            {
                strSQL += " ,@DateEnd=NULL";
            }

            if (!string.IsNullOrWhiteSpace(FYFrom))
            {
                strSQL +=
                    " ,@FYFrom= " +
                    modGeneral.gFixQuotes(
                        FormatInputDate(FYFrom)
                    );
            }
            else
            {
                strSQL += " ,@FYFrom=NULL";
            }

            if (!string.IsNullOrWhiteSpace(FYTo))
            {
                strSQL +=
                    " ,@FYTo= " +
                    modGeneral.gFixQuotes(
                        FormatInputDate(FYTo)
                    );
            }
            else
            {
                strSQL += " ,@FYTo=NULL";
            }

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            VoucherDetailId = SafeStr(rs, "VoucherDetailId");
            VoucherId = SafeStr(rs, "VoucherId");
            ChequeNumber = SafeStr(rs, "ChequeNumber");

            if (rs["ClearedDate"] != DBNull.Value)
            {
                DateTime clearedDate;

                if (DateTime.TryParse(
                    rs["ClearedDate"].ToString(),
                    out clearedDate))
                {
                    ClearedDate =
                        clearedDate.ToString(modGeneral.SHORTDATEFORMATDISPLAY);
                }
                else
                {
                    ClearedDate = "";
                }
            }
            else
            {
                ClearedDate = "";
            }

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

    // ---------------------------------------------------------
    // Cheques Manage
    // ---------------------------------------------------------

    public bool ChequesManage(ref DataSet rs)
    {
        try
        {
            string sSQL =
                "exec ChequesManage_sel "
                + " @CompanyId=" +
                modGeneral.gFixQuotes(CompanyId)
                + " ,@ChequeNumber=" +
                modGeneral.gFixQuotes(ChequeNumber)
                + " ,@AccountIdNew=" +
                modGeneral.gFixQuotes(AccountIdNew);

            if (!string.IsNullOrWhiteSpace(DateFrom))
            {
                sSQL +=
                    " ,@DateFrom= " +
                    modGeneral.gFixQuotes(
                        FormatInputDate(DateFrom)
                    );
            }
            else
            {
                sSQL += " ,@DateFrom=NULL";
            }

            if (!string.IsNullOrWhiteSpace(DateEnd))
            {
                sSQL +=
                    " ,@DateEnd= " +
                    modGeneral.gFixQuotes(
                        FormatInputDate(DateEnd)
                    );
            }
            else
            {
                sSQL += " ,@DateEnd=NULL";
            }

            if (!string.IsNullOrWhiteSpace(FYFrom))
            {
                sSQL +=
                    " ,@FYFrom= " +
                    modGeneral.gFixQuotes(
                        FormatInputDate(FYFrom)
                    );
            }
            else
            {
                sSQL += " ,@FYFrom=NULL";
            }

            if (!string.IsNullOrWhiteSpace(FYTo))
            {
                sSQL +=
                    " ,@FYTo= " +
                    modGeneral.gFixQuotes(
                        FormatInputDate(FYTo)
                    );
            }
            else
            {
                sSQL += " ,@FYTo=NULL";
            }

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

    // ---------------------------------------------------------
    // Cheques Manage Update Status
    // ---------------------------------------------------------

    public bool ChequesManage_UpdateStatus()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL =
                "exec ChequesManage_UpdateStatus"
                + "  @Voucherid =" +
                modGeneral.gFixQuotes(VoucherId);

            if (!string.IsNullOrWhiteSpace(ClearedDate))
            {
                sSQL +=
                    " ,@ClearedDate= " +
                    modGeneral.gFixQuotes(
                        FormatInputDate(ClearedDate)
                    );
            }
            else
            {
                sSQL += " ,@ClearedDate=NULL";
            }

            sSQL +=
                " ,@tag =" +
                modGeneral.gFixQuotes(tag);

            sSQL +=
                " ,@CompanyId =" +
                modGeneral.gFixQuotes(CompanyId);

            sSQL +=
                " ,@ChequeNumber =" +
                modGeneral.gFixQuotes(ChequeNumber);

            return GetData(ref rs, sSQL);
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

    // ---------------------------------------------------------
    // Update Exchange Rate
    // ---------------------------------------------------------

    public bool UpdateExchangeRate()
    {
        try
        {
            string sSQL =
                "exec VoucherEDetail_UpdateExchangeRate "
                + "@VoucherDetailId=" +
                modGeneral.gFixQuotes(VoucherDetailId)
                + " , @ExchangeRate=" +
                modGeneral.gFixQuotes(ExchangeRate);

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
}