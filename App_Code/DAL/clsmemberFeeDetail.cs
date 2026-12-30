using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

// =================================================================
//  clsmemberFeeDetail
//  Converted from VB. Only LoadFeeHistory has a current caller
//  (the Dues modal on MemberList) - the rest (fee slabs, monthly
//  fee CRUD, fee reports) are converted as requested but their
//  underlying stored procedures have NOT been reviewed. Same
//  caveat as clsmembers: functional translation, not verified
//  against SQL.
// =================================================================
public class clsmemberFeeDetail : cls_Database
{
    private readonly DateTimeFormatInfo InputFormat = new DateTimeFormatInfo();

    public string FeeSlabId { get; set; }
    public string Amount { get; set; }
    public string SDate { get; set; }
    public string EDate { get; set; }
    public string CompanyID { get; set; }
    public string LoanApprovalID { get; set; }
    public string TransDate { get; set; }
    public string MemberID { get; set; }
    public string MemberChildID { get; set; }
    public string LoanApprovedBy { get; set; }
    public string ApprovalDate { get; set; }
    public string LoanFor { get; set; }
    public string EducationID { get; set; }
    public string EducationOrgID { get; set; }
    public string FirstRecomendation { get; set; }
    public string SecondRecomendation { get; set; }
    public string RequestAmount { get; set; }
    public string ApprovedAmount { get; set; }
    public string NoOfSemesters { get; set; }
    public string PerSemesters { get; set; }
    public string CurrentStatus { get; set; }
    public string StartingMonth { get; set; }
    public string ReInstalmentPlan { get; set; }
    public string ReInstalmentAmt { get; set; }
    public string DocID { get; set; }
    public string EuducationSupportID { get; set; }
    public string Locked { get; set; }
    public string EducationName { get; set; }
    public string ReadingFrom { get; set; }
    public string MemberFeeID { get; set; }
    public string AccountID { get; set; }
    public string TransType { get; set; }
    public string MonthID { get; set; }
    public string ChequeDate { get; set; }
    public string ChequeNo { get; set; }
    public string Credit { get; set; }
    public string Debit { get; set; }
    public string Narration { get; set; }
    public string PostDate { get; set; }
    public string VoucherID { get; set; }
    public string PaymentMode { get; set; }
    public string MemberName { get; set; }
    public string MemberFatherName { get; set; }
    public string MembershipNo { get; set; }
    public string AmtInWord { get; set; }
    public string FamilyName { get; set; }
    public string SupportId { get; set; }
    public string MemberShipDate { get; set; }
    public string SupportName { get; set; }
    public string DateFrom { get; set; }
    public string DateTo { get; set; }
    public string SearchText { get; set; }
    public string LateCharges { get; set; }
    public string Category { get; set; }

    public clsmemberFeeDetail()
    {
        InputFormat.ShortDatePattern = modGeneral.SHORTDATEFORMATDISPLAY;
        InputFormat.LongDatePattern = modGeneral.LONGDATEFORMATDISPLAY;
    }

    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    private static string SafeStr(SqlDataReader rs, int index)
    {
        return rs[index] == DBNull.Value ? "" : rs[index].ToString();
    }

    private static string SafeDate(SqlDataReader rs, string column)
    {
        object raw = rs[column];
        if (raw == DBNull.Value) return "";
        return DateTime.TryParse(raw.ToString(), out DateTime dt)
            ? dt.ToString(modGeneral.SHORTDATEFORMATDISPLAY)
            : "";
    }

    /// <summary>
    /// Returns the SQL literal for a date string using InputFormat, or the
    /// literal text NULL (unquoted) when blank. Replaces the repeated
    /// If X &lt;&gt; "" Then ... Else @Y=NULL pattern used throughout the
    /// original VB for every date parameter.
    /// </summary>
    private string DateLit(string dateStr)
    {
        if (string.IsNullOrEmpty(dateStr))
            return "NULL";

        DateTime dt = DateTime.Parse(dateStr, InputFormat);
        return modGeneral.gFixQuotes(dt.ToString(modGeneral.SQLLONGDATEFORMAT));
    }

    public bool LoadMemberFeeIDWise()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec sp_tb_member_monthly_fee_sel "
                          + " @MemberID=" + modGeneral.gFixQuotes(MemberID)
                          + ", @MemberFeeID=" + modGeneral.gFixQuotes(MemberFeeID)
                          + ", @VoucherID=" + modGeneral.gFixQuotes(VoucherID);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            MemberFeeID = SafeStr(rs, "memberFeeID");
            AccountID = SafeStr(rs, "AccountID");
            SupportId = SafeStr(rs, "SupportId");
            MemberID = SafeStr(rs, "memberID");
            FeeSlabId = SafeStr(rs, "FeeSlabID");
            MonthID = SafeStr(rs, "MonthID");
            ChequeNo = SafeStr(rs, "ChequeNo");
            Credit = SafeStr(rs, "Credit");
            Debit = SafeStr(rs, "Debit");
            Narration = SafeStr(rs, "Narration");
            VoucherID = SafeStr(rs, "VoucherID");
            PaymentMode = SafeStr(rs, "PaymentMode");
            AmtInWord = SafeStr(rs, "AmtInWord");
            SupportName = SafeStr(rs, "SupportName");
            MemberName = SafeStr(rs, "MemberName");
            MemberFatherName = SafeStr(rs, "MemberFatherName");
            FamilyName = SafeStr(rs, "FamilyName");
            MembershipNo = SafeStr(rs, "MembershipNo");
            LateCharges = SafeStr(rs, "LateCharges");

            MemberShipDate = SafeDate(rs, "MemberShipDate");
            TransDate = SafeDate(rs, "TransDate");
            PostDate = SafeDate(rs, "PostDate");
            ChequeDate = SafeDate(rs, "ChequeDate");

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

    public bool LoadFeeSlab()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec sp_tb_member_monthly_fee_slab_sel "
                          + " @FeeSlabID=" + modGeneral.gFixQuotes(FeeSlabId)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            FeeSlabId = SafeStr(rs, "FeeSlabId");
            Amount = SafeStr(rs, "Amount");
            CompanyID = SafeStr(rs, "CompanyID");
            LateCharges = SafeStr(rs, "LateCharges");
            SupportId = SafeStr(rs, "SupportId");

            SDate = SafeDate(rs, "SDate");
            EDate = SafeDate(rs, "EDate");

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

    public bool LoadFeeSlabDataSet(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_monthly_fee_slab_search "
                        + " @SearchText=" + modGeneral.gFixQuotes(SearchText)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID);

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

    public bool LoadFeeHistory(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_monthly_fee_history "
                        + " @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID);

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

    public bool LoadMemberFeeDataSet(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_fee_sel "
                        + " @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID);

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

    /// <summary>
    /// NOTE: matches the original VB exactly - DateFrom/DateTo are parsed
    /// unconditionally (no blank-check), so passing an empty DateFrom/DateTo
    /// will throw a FormatException here, same as it would have in the VB.
    /// Pre-existing fragility, not introduced by this conversion.
    /// </summary>
    public bool LoadMemberFeeDataSetRpt(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_fee_sel_rpt "
                        + " @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @SupportId=" + modGeneral.gFixQuotes(SupportId)
                        + ", @DateFrom=" + modGeneral.gFixQuotes(DateTime.Parse(DateFrom, InputFormat).ToString(modGeneral.SQLSHORTDATEFORMAT))
                        + ", @DateTo=" + modGeneral.gFixQuotes(DateTime.Parse(DateTo, InputFormat).ToString(modGeneral.SQLSHORTDATEFORMAT));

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

    public bool InsertFeeSlab()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_monthly_fee_slab_ins "
                        + " @Amount=" + modGeneral.gFixQuotes(Amount)
                        + ", @SupportId=" + modGeneral.gFixQuotes(SupportId)
                        + ", @LateCharges=" + modGeneral.gFixQuotes(LateCharges)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @SDate=" + DateLit(SDate)
                        + ", @EDate=" + DateLit(EDate);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                FeeSlabId = SafeStr(rs, 0);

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

    public bool InsertMemberMonthlyFee()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_monthly_fee_ins "
                        + " @AccountID=" + modGeneral.gFixQuotes(AccountID)
                        + ", @TransType=" + modGeneral.gFixQuotes(TransType)
                        + ", @SupportId=" + modGeneral.gFixQuotes(SupportId)
                        + ", @memberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @FeeSlabID=" + modGeneral.gFixQuotes(FeeSlabId)
                        + ", @MonthID=" + modGeneral.gFixQuotes(MonthID)
                        + ", @ChequeNo=" + modGeneral.gFixQuotes(ChequeNo)
                        + ", @Credit=" + modGeneral.gFixQuotes(Credit)
                        + ", @Debit=" + modGeneral.gFixQuotes(Debit)
                        + ", @Narration=" + modGeneral.gFixQuotes(Narration)
                        + ", @VoucherID=" + modGeneral.gFixQuotes(VoucherID)
                        + ", @PaymentMode=" + modGeneral.gFixQuotes(PaymentMode)
                        + ", @Locked=" + modGeneral.gFixQuotes(Locked)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @ChequeDate=" + DateLit(ChequeDate)
                        + ", @TransDate=" + DateLit(TransDate)
                        + ", @PostDate=" + DateLit(PostDate);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                MemberFeeID = SafeStr(rs, 0);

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

    public bool UpdateFeeSlab()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_monthly_fee_slab_upd "
                        + " @FeeSlabID=" + modGeneral.gFixQuotes(FeeSlabId)
                        + ", @Amount=" + modGeneral.gFixQuotes(Amount)
                        + ", @SupportId=" + modGeneral.gFixQuotes(SupportId)
                        + ", @LateCharges=" + modGeneral.gFixQuotes(LateCharges)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @SDate=" + DateLit(SDate)
                        + ", @EDate=" + DateLit(EDate);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                FeeSlabId = SafeStr(rs, 0);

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

    public bool UpdateMemberMonthlyFee()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_monthly_fee_upd "
                        + " @memberFeeID=" + modGeneral.gFixQuotes(MemberFeeID)
                        + ", @AccountID=" + modGeneral.gFixQuotes(AccountID)
                        + ", @SupportId=" + modGeneral.gFixQuotes(SupportId)
                        + ", @TransType=" + modGeneral.gFixQuotes(TransType)
                        + ", @memberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @FeeSlabID=" + modGeneral.gFixQuotes(FeeSlabId)
                        + ", @MonthID=" + modGeneral.gFixQuotes(MonthID)
                        + ", @ChequeNo=" + modGeneral.gFixQuotes(ChequeNo)
                        + ", @Credit=" + modGeneral.gFixQuotes(Credit)
                        + ", @Debit=" + modGeneral.gFixQuotes(Debit)
                        + ", @Narration=" + modGeneral.gFixQuotes(Narration)
                        + ", @VoucherID=" + modGeneral.gFixQuotes(VoucherID)
                        + ", @PaymentMode=" + modGeneral.gFixQuotes(PaymentMode)
                        + ", @Locked=" + modGeneral.gFixQuotes(Locked)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @ChequeDate=" + DateLit(ChequeDate)
                        + ", @TransDate=" + DateLit(TransDate)
                        + ", @PostDate=" + DateLit(PostDate);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                MemberFeeID = SafeStr(rs, 0);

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

    public bool DeleteFeeSlab()
    {
        // refused when used; otherwise moved to the recycle bin (clsRecycleBin)
        var bin = new clsRecycleBin();
        if (bin.Remove("feeslab", FeeSlabId)) return true;
        ErrMessage = bin.ErrMessage;
        return false;
    }

    public bool DeleteMemberFeeID()
    {
        // moved to the recycle bin (clsRecycleBin); refused when posted or in use
        var bin = new clsRecycleBin();
        if (bin.Remove("fee", MemberFeeID)) return true;
        ErrMessage = bin.ErrMessage;
        return false;
    }
}