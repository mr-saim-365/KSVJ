//using System;
//using System.Collections.Generic;
//using System.Data;
//using System.Data.OleDb;
//using System.Data.SqlClient;
//using System.Linq;
//using System.Web;

//public class clsPOs : cls_Database
//{
//    private System.Globalization.DateTimeFormatInfo InputFormat = new System.Globalization.DateTimeFormatInfo();

//    public int PONo { get; set; }
//    public int CompanyID { get; set; }
//    public int VendorID { get; set; }
//    public string VendorRequisitionNo { get; set; }
//    public string PODate { get; set; }
//    public string DeliveryDate { get; set; }
//    public int DeliveryPoint { get; set; }
//    public int PaymentTerms { get; set; }
//    public int PaymentMode { get; set; }
//    public int CreditDays { get; set; }
//    public int CurrencyId { get; set; }
//    public string Currency { get; set; }
//    public double ExchangeRate { get; set; }
//    public string Freights { get; set; }
//    public string CashCredit { get; set; }
//    public string Notes { get; set; }
//    public string VendorName { get; set; }
//    public int CreateUserId { get; set; }
//    public string CreateDate { get; set; }
//    public int ModifyUserId { get; set; }
//    public string ModifyDate { get; set; }
//    public string SearchString { get; set; }
//    public int Locked { get; set; }
//    public string PaymentModes { get; set; }
//    public string GRNo { get; set; }
//    public string ReceivedOn { get; set; }
//    public string ReceivingPlace { get; set; }
//    public string ReceivingPlaceName { get; set; }
//    public string InvDetID { get; set; }
//    public string CategoryId { get; set; }
//    public string Category { get; set; }
//    public string CategoryDetID { get; set; }
//    public string CategoryDetHead { get; set; }
//    public string CategoryDetID2 { get; set; }
//    public string ColorID { get; set; }
//    public string Color { get; set; }
//    public string SizeID { get; set; }
//    public string Size { get; set; }
//    public string SizeDet { get; set; }
//    public string SizeDetID { get; set; }
//    public string UOMID { get; set; }
//    public string UOM { get; set; }
//    public string Qty { get; set; }
//    public string BarCodeID { get; set; }
//    public string ProductSoldID { get; set; }
//    public string ReceiptID { get; set; }
//    public string SoldOn { get; set; }
//    public string SearchText { get; set; }
//    public string PostID { get; set; }
//    public string StyleID { get; set; }
//    public string StyleNo { get; set; }
//    public string InvoiceNo { get; set; }
//    public string InvoiceDate { get; set; }
//    public string Description { get; set; }
//    public string InvOtherExpenseId { get; set; }
//    public string AccountID { get; set; }
//    public string AccountTitle { get; set; }
//    public string Amount { get; set; }
//    public string PaymentDate { get; set; }
//    public string Rate { get; set; }
//    public string LockedCostOn { get; set; }
//    public string LockedCost { get; set; }
//    public string BBNo { get; set; }
//    public string CountryCode { get; set; }
//    public string UserID { get; set; }
//    public string Brand { get; set; }
//    public string VoucherID { get; set; }
//    public string SDate { get; set; }
//    public string CompanyName { get; set; }
//    public string CurrencyCode { get; set; }
//    public string PaymentTerm { get; set; }
//    public string invReturnID { get; set; }
//    public string ReturnDate { get; set; }
//    public string ReturnQty { get; set; }
//    public string REturnRate { get; set; }
//    public string SaleID { get; set; }
//    public string InvSaleID { get; set; }
//    public string ReturnBatch { get; set; }
//    public string CustomerID { get; set; }
//    public string Location { get; set; }
//    public string Status { get; set; }
//    public string Freight { get; set; }
//    public string TaxApplicable { get; set; }
//    public string Masters { get; set; }
//    public string Ratio { get; set; }
//    public string BarCode { get; set; }
//    public string ProductColID { get; set; }
//    public string Exported { get; set; }
//    public string PODetID { get; set; }
//    public string JobId { get; set; }
//    public string ItemDetID { get; set; }
//    public string CusOrderId { get; set; }
//    public string IsImporter { get; set; }
//    public string TransCodeType { get; set; }
//    public string BranchId { get; set; }
//    public string DateFrom { get; set; }
//    public string DateTo { get; set; }
//    public string Tag { get; set; }
//    public string InvoiceType { get; set; }
//    public string AdditionalCost { get; set; }
//    public string TargetDate { get; set; }
//    public string OverAll { get; set; }
//    public string ItemID { get; set; }
//    public string IsFOC { get; set; }
//    public string OnlySummary { get; set; }
//    public string DepartmentId { get; set; }
//    public string DepartmentCode { get; set; }
//    public string DepartmentName { get; set; }
//    public string IsLock { get; set; }
//    public string ApprovalStatus { get; set; }
//    public string ARSubmittedByUserID { get; set; }
//    public string ARSubmissionDateTime { get; set; }
//    public string ApproverUserID { get; set; }
//    public string ActionDateTime { get; set; }

//    public clsPOs()
//    {
//        InputFormat.ShortDatePattern = SHORTDATEFORMATDISPLAY;
//        InputFormat.LongDatePattern = LONGDATEFORMATDISPLAY;
//    }

//    public bool LoadPO()
//    {
//        string strSQL;
//        bool bRtn;
//        SqlDataReader rs = null;

//        try
//        {
//            strSQL = "exec PO_mst_sel ";
//            strSQL += " @PoNo=" + gFixQuotes(PONo);

//            bRtn = GetData(ref rs, strSQL);

//            if (bRtn)
//            {
//                if (rs.Read())
//                {
//                    PONo = gFixADONull(rs["PONo"].GetType(), rs["PONo"] + "");
//                    CompanyID = gFixADONull(rs["CompanyID"].GetType(), rs["CompanyID"] + "");
//                    DepartmentId = gFixADONull(rs["DepartmentId"].GetType(), rs["DepartmentId"] + "");
//                    //DepartmentCode = gFixADONull(rs["DepartmentCode"].GetType(), rs["DepartmentCode"] + "");
//                    DepartmentName = gFixADONull(rs["DepartmentName"].GetType(), rs["DepartmentName"] + "");
//                    VendorID = gFixADONull(rs["VendorID"].GetType(), rs["VendorID"] + "");
//                    VendorRequisitionNo = gFixADONull(rs["VendorRequisitionNo"].GetType(), rs["VendorRequisitionNo"] + "");
//                    DeliveryPoint = gFixADONull(rs["DeliveryPoint"].GetType(), rs["DeliveryPoint"] + "");
//                    Freight = gFixADONull(rs["Freight"].GetType(), rs["Freight"] + "");
//                    Freights = gFixADONull(rs["Freights"].GetType(), rs["Freights"] + "");
//                    CurrencyCode = gFixADONull(rs["CurrencyCode"].GetType(), rs["CurrencyCode"] + "");
//                    CashCredit = gFixADONull(rs["CashCredit"].GetType(), rs["CashCredit"] + "");
//                    Notes = gFixADONull(rs["Notes"].GetType(), rs["Notes"] + "");
//                    PaymentTerms = gFixADONull(rs["PaymentTerms"].GetType(), rs["PaymentTerms"] + "");
//                    PaymentMode = gFixADONull(rs["PaymentMode"].GetType(), rs["PaymentMode"] + "");
//                    PaymentModes = gFixADONull(rs["PaymentModes"].GetType(), rs["PaymentModes"] + "");
//                    Location = gFixADONull(rs["Locations"].GetType(), rs["Locations"] + "");
//                    CreditDays = gFixADONull(rs["CreditDays"].GetType(), rs["CreditDays"] + "");
//                    CurrencyId = gFixADONull(rs["CurrencyId"].GetType(), rs["CurrencyId"] + "");
//                    ExchangeRate = gFixADONull(rs["ExchangeRate"].GetType(), rs["ExchangeRate"] + "");
//                    TaxApplicable = gFixADONull(rs["TaxAplicable"].GetType(), rs["TaxAplicable"] + "");
//                    TransCodeType = gFixADONull(rs["TransCodeType"].GetType(), rs["TransCodeType"] + "");
//                    AdditionalCost = gFixADONull(rs["AdditionalCost"].GetType(), rs["AdditionalCost"] + "");
//                    IsLock = gFixADONull(rs["IsLock"].GetType(), rs["IsLock"] + "");

//                    if (!Convert.IsDBNull(rs["PODate"]))
//                        PODate = gFixADONull(rs["PODate"].GetType(), string.Format("{0:" + SHORTDATEFORMATDISPLAY + "}", rs["PODate"]) + "");
//                    else
//                        PODate = "";

//                    if (!Convert.IsDBNull(rs["DeliveryDate"]))
//                        DeliveryDate = gFixADONull(rs["DeliveryDate"].GetType(), string.Format("{0:" + SHORTDATEFORMATDISPLAY + "}", rs["DeliveryDate"]) + "");
//                    else
//                        DeliveryDate = "";

//                    return true;
//                }
//                else
//                {
//                    ErrMessage = "There is no data available.";
//                    return false;
//                }
//            }
//            else
//            {
//                ErrMessage = ErrMessage;
//                return false;
//            }
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            if (rs != null) rs.Close();
//            CloseDatabase();
//        }
//    }

//    public bool LoadPOMst(ref DataSet rs)
//    {
//        string strSQL;
//        bool bRtn;

//        try
//        {
//            strSQL = "exec PO_Det_Sel";
//            strSQL += " @PONo=" + gFixQuotes(PONo);
//            strSQL += ", @CompanyID=" + gFixQuotes(CompanyID);

//            bRtn = GetDataSet(ref rs, strSQL);

//            if (!bRtn) ErrMessage = ErrMessage;
//            return bRtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }

//    public bool LoadPOReceiptStatusFabric(ref DataSet rs)
//    {
//        string strSQL;
//        bool bRtn;

//        try
//        {
//            strSQL = "exec PO_Receipt_Status_Fabric";
//            strSQL += " @PONo=" + gFixQuotes(PONo);
//            strSQL += ", @CompanyID=" + gFixQuotes(CompanyID);
//            strSQL += ", @VendorID=" + gFixQuotes(VendorID);
//            strSQL += ", @CusOrderId=" + gFixQuotes(CusOrderId);
//            strSQL += ", @TransCodeType=" + gFixQuotes(TransCodeType);
//            strSQL += ", @ItemDetID=" + gFixQuotes(ItemDetID);
//            strSQL += ", @OverAll=" + gFixQuotes(OverAll);
//            strSQL += ", @OnlySummary=" + gFixQuotes(OnlySummary);

//            if (DateFrom != "")
//                strSQL += " ,@DateFrom= " + gFixQuotes(DateTime.Parse(DateFrom, InputFormat).ToString(SQLLONGDATEFORMAT));
//            else
//                strSQL += ", @DateFrom=NULL";

//            if (DateTo != "")
//                strSQL += " ,@DateTo= " + gFixQuotes(DateTime.Parse(DateTo, InputFormat).ToString(SQLLONGDATEFORMAT));
//            else
//                strSQL += ", @DateTo=NULL";

//            bRtn = GetDataSet(ref rs, strSQL);

//            if (!bRtn) ErrMessage = ErrMessage;
//            return bRtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }

//    public bool LoadPOReceiptStatusItemWise(ref DataSet rs)
//    {
//        string strSQL;
//        bool bRtn;

//        try
//        {
//            strSQL = "exec PO_Receipt_Status_ItemWise ";
//            strSQL += " @ItemID=" + gFixQuotes(ItemID);

//            bRtn = GetDataSet(ref rs, strSQL);

//            if (!bRtn) ErrMessage = ErrMessage;
//            return bRtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }

//    public bool LoadPOStatus(ref DataSet rs)
//    {
//        string strSQL;
//        bool bRtn;

//        try
//        {
//            strSQL = "exec sp_Cus_Order_mst_Cost";
//            strSQL += " @PONo=" + gFixQuotes(PONo);
//            strSQL += ", @CompanyID=" + gFixQuotes(CompanyID);
//            strSQL += ", @BranchId=" + gFixQuotes(BranchId);
//            strSQL += ", @VendorID=" + gFixQuotes(VendorID);
//            strSQL += ", @CusOrderId=" + gFixQuotes(CusOrderId);
//            strSQL += ", @TransCodeType=" + gFixQuotes(TransCodeType);
//            strSQL += ", @ItemID=" + gFixQuotes(ItemDetID);
//            strSQL += ", @OverAll=" + gFixQuotes(OverAll);
//            strSQL += ", @OnlySummary=" + gFixQuotes(OnlySummary);

//            if (DateFrom != "")
//                strSQL += " ,@DateFrom= " + gFixQuotes(DateTime.Parse(DateFrom, InputFormat).ToString(SQLLONGDATEFORMAT));
//            else
//                strSQL += ", @DateFrom=NULL";

//            if (DateTo != "")
//                strSQL += " ,@DateTo= " + gFixQuotes(DateTime.Parse(DateTo, InputFormat).ToString(SQLLONGDATEFORMAT));
//            else
//                strSQL += ", @DateTo=NULL";

//            bRtn = GetDataSet(ref rs, strSQL);

//            if (!bRtn) ErrMessage = ErrMessage;
//            return bRtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }

//    public bool LoadAllRecordsFabricFromPO(ref DataSet rs)
//    {
//        string sSQL;
//        bool rtn;

//        try
//        {
//            sSQL = "exec PO_mst_sel_fabric_dropdown ";
//            sSQL += " @CompanyId=" + gFixQuotes(CompanyID);
//            sSQL += " ,@PONo=" + gFixQuotes(PONo);
//            sSQL += " ,@VendorID=" + gFixQuotes(VendorID);

//            rtn = GetDataSet(ref rs, sSQL);

//            if (!rtn) ErrMessage = ErrMessage;
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }

//    public bool SearchRecordsPOs(ref DataSet rs)
//    {
//        string strSQL;
//        bool rtn;

//        try
//        {
//            strSQL = "exec PO_mst_search ";
//            strSQL += " @SearchText=" + gFixQuotes(SearchText);
//            strSQL += ", @CompanyID=" + gFixQuotes(CompanyID);
//            strSQL += ", @BranchId=" + gFixQuotes(BranchId);
//            strSQL += ", @Tag=" + gFixQuotes(Tag);
//            strSQL += ", @UserID=" + gFixQuotes(UserID);

//            rtn = GetDataSet(ref rs, strSQL);

//            if (!rtn) ErrMessage = ErrMessage;
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }

//    public bool SearchRecordsPOsGeneral(ref DataSet rs)
//    {
//        string strSQL;
//        bool rtn;

//        try
//        {
//            strSQL = "exec PO_mst_search_general ";
//            strSQL += " @SearchText=" + gFixQuotes(SearchText);
//            strSQL += ", @CompanyID=" + gFixQuotes(CompanyID);
//            strSQL += ", @BranchId=" + gFixQuotes(BranchId);

//            rtn = GetDataSet(ref rs, strSQL);

//            if (!rtn) ErrMessage = ErrMessage;
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }

//    public bool SearchRecordsPOsFabric(ref DataSet rs)
//    {
//        string strSQL;
//        bool rtn;

//        try
//        {
//            strSQL = "exec PO_mst_search_fabric ";
//            strSQL += " @SearchText=" + gFixQuotes(SearchText);
//            strSQL += ", @CompanyID=" + gFixQuotes(CompanyID);
//            strSQL += ", @BranchId=" + gFixQuotes(BranchId);

//            rtn = GetDataSet(ref rs, strSQL);

//            if (!rtn) ErrMessage = ErrMessage;
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }

//    public bool SearchRecordsPOsThread(ref DataSet rs)
//    {
//        string strSQL;
//        bool rtn;

//        try
//        {
//            strSQL = "exec PO_mst_search_thread ";
//            strSQL += " @SearchText=" + gFixQuotes(SearchText);
//            strSQL += ", @CompanyID=" + gFixQuotes(CompanyID);
//            strSQL += ", @BranchId=" + gFixQuotes(BranchId);

//            rtn = GetDataSet(ref rs, strSQL);

//            if (!rtn) ErrMessage = ErrMessage;
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }

//    public bool LoadPONo(ref DataSet rs)
//    {
//        string strSQL;
//        bool rtn;

//        try
//        {
//            strSQL = "exec PO_mst_sel_dropdown ";
//            strSQL += " @PONo=" + gFixQuotes(PONo);
//            strSQL += ", @CompanyID=" + gFixQuotes(CompanyID);
//            strSQL += ", @VendorID=" + gFixQuotes(VendorID);

//            rtn = GetDataSet(ref rs, strSQL);

//            if (!rtn) ErrMessage = ErrMessage;
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }

//    public bool LoadPONoFabric(ref DataSet rs)
//    {
//        string strSQL;
//        bool rtn;

//        try
//        {
//            strSQL = "exec PO_mst_sel_dropdown_fabric ";
//            strSQL += " @PONo=" + gFixQuotes(PONo);
//            strSQL += ", @CompanyID=" + gFixQuotes(CompanyID);
//            strSQL += ", @VendorID=" + gFixQuotes(VendorID);

//            rtn = GetDataSet(ref rs, strSQL);

//            if (!rtn) ErrMessage = ErrMessage;
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }

//    public bool LoadPOWithJobNo(ref DataSet rs)
//    {
//        string strSQL;
//        bool rtn;

//        try
//        {
//            strSQL = "exec PO_mst_sel_dropdownWithJobNo ";
//            strSQL += " @PONo=" + gFixQuotes(PONo);
//            strSQL += ", @CompanyID=" + gFixQuotes(CompanyID);
//            strSQL += ", @VendorID=" + gFixQuotes(VendorID);
//            strSQL += ", @tag=" + gFixQuotes(Tag);
//            strSQL += ", @TransCodeType=" + gFixQuotes(TransCodeType);
//            strSQL += ", @BranchId=" + gFixQuotes(BranchId);

//            rtn = GetDataSet(ref rs, strSQL);

//            if (!rtn) ErrMessage = ErrMessage;
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }

//    public bool UpdatePOSendForApproval()
//    {
//        string sSQL;
//        bool rtn;
//        SqlDataReader rs = null;

//        try
//        {
//            sSQL = "exec PO_mst_upd_SendForApproval ";
//            sSQL += "  @PONo =" + gFixQuotes(PONo);
//            sSQL += ",  @IsLock =" + gFixQuotes(IsLock);
//            sSQL += ",  @ApprovalStatus =" + gFixQuotes(ApprovalStatus);
//            sSQL += ",  @ARSubmittedByUserID =" + gFixQuotes(ARSubmittedByUserID);
//            sSQL += ",  @ARSubmissionDateTime=" + gFixQuotes(ARSubmissionDateTime);

//            rtn = GetData(ref rs, sSQL);

//            if (rtn)
//            {
//                if (rs.Read())
//                    ModifyDate = Convert.ToString(gFixADONull(rs[0].GetType(), rs[0]));
//            }
//            else
//            {
//                ErrMessage = ErrMessage;
//                rtn = false;
//            }
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            if (rs != null) rs.Close();
//            CloseDatabase();
//        }
//    }

//    public bool UpdatePOMst()
//    {
//        string sSQL;
//        bool rtn;
//        SqlDataReader rs = null;

//        try
//        {
//            sSQL = "exec PO_mst_upd ";
//            sSQL += "  @PONo =" + gFixQuotes(PONo);
//            sSQL += ",  @CompanyID =" + gFixQuotes(CompanyID);

//            if (PODate != "")
//                sSQL += ", @PODate= " + gFixQuotes(DateTime.Parse(PODate, InputFormat).ToString(SQLLONGDATEFORMAT));
//            else
//                sSQL += ", @PODate=NULL";

//            if (DeliveryDate != "")
//                sSQL += ", @DeliveryDate= " + gFixQuotes(DateTime.Parse(DeliveryDate, InputFormat).ToString(SQLLONGDATEFORMAT));
//            else
//                sSQL += ", @DeliveryDate=NULL";

//            sSQL += ",  @DepartmentID =" + gFixQuotes(DepartmentId);
//            sSQL += ",  @VendorID =" + gFixQuotes(VendorID);
//            sSQL += ",  @VendorRequisitionNo =" + gFixQuotes(VendorRequisitionNo);
//            sSQL += ",  @PaymentTerms=" + gFixQuotes(PaymentTerms);
//            sSQL += ",  @PaymentMode=" + gFixQuotes(PaymentMode);
//            sSQL += ",  @DeliveryPoint =" + gFixQuotes(DeliveryPoint);
//            sSQL += ",  @CreditDays =" + gFixQuotes(CreditDays);
//            sSQL += ",  @ExchangeRate =" + gFixQuotes(ExchangeRate);
//            sSQL += ",  @Freight =" + gFixQuotes(Freight);
//            sSQL += ",  @Notes =" + gFixQuotes(Notes);
//            sSQL += ",  @CurrencyId =" + gFixQuotes(CurrencyId);
//            sSQL += ",  @Locked=" + gFixQuotes(Locked);
//            sSQL += ",  @AdditionalCost=" + gFixQuotes(AdditionalCost);
//            sSQL += ",  @TransCodeType=" + gFixQuotes(TransCodeType);
//            sSQL += ",  @ModifyUserId =" + gFixQuotes(ModifyUserId.ToString());
//            sSQL += ",  @ModifyDate=" + gFixQuotes(ModifyDate);

//            rtn = GetData(ref rs, sSQL);

//            if (rtn)
//            {
//                if (rs.Read())
//                    ModifyDate = Convert.ToString(gFixADONull(rs[0].GetType(), rs[0]));
//            }
//            else
//            {
//                ErrMessage = ErrMessage;
//                rtn = false;
//            }
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            if (rs != null) rs.Close();
//            CloseDatabase();
//        }
//    }

//    public bool InsertPOMst()
//    {
//        string sSQL;
//        bool rtn;
//        SqlDataReader rs = null;

//        try
//        {
//            sSQL = "exec PO_mst_ins ";
//            sSQL += "  @CompanyID =" + gFixQuotes(CompanyID);

//            if (PODate != "")
//                sSQL += ", @PODate= " + gFixQuotes(DateTime.Parse(PODate, InputFormat).ToString(SQLLONGDATEFORMAT));
//            else
//                sSQL += ", @PODate=NULL";

//            if (DeliveryDate != "")
//                sSQL += ", @DeliveryDate= " + gFixQuotes(DateTime.Parse(DeliveryDate, InputFormat).ToString(SQLLONGDATEFORMAT));
//            else
//                sSQL += ", @DeliveryDate=NULL";

//            sSQL += ",  @DepartmentID =" + gFixQuotes(DepartmentId);
//            sSQL += ",  @VendorID =" + gFixQuotes(VendorID);
//            sSQL += ",  @VendorRequisitionNo =" + gFixQuotes(VendorRequisitionNo);
//            sSQL += ",  @PaymentTerms=" + gFixQuotes(PaymentTerms);
//            sSQL += ",  @PaymentMode=" + gFixQuotes(PaymentMode);
//            sSQL += ",  @DeliveryPoint =" + gFixQuotes(DeliveryPoint);
//            sSQL += ",  @CreditDays =" + gFixQuotes(CreditDays);
//            sSQL += ",  @ExchangeRate =" + gFixQuotes(ExchangeRate);
//            sSQL += ",  @Freight =" + gFixQuotes(Freight);
//            sSQL += ",  @Notes =" + gFixQuotes(Notes);
//            sSQL += ",  @CurrencyId =" + gFixQuotes(CurrencyId);
//            sSQL += ",  @Locked=" + gFixQuotes(Locked);
//            sSQL += ",  @AdditionalCost=" + gFixQuotes(AdditionalCost);
//            sSQL += ",  @CreateUserId =" + gFixQuotes(CreateUserId.ToString());
//            sSQL += ",  @CreateDate=" + gFixQuotes(CreateDate);
//            sSQL += ",  @ModifyUserId =" + gFixQuotes(ModifyUserId.ToString());
//            sSQL += ",  @ModifyDate=" + gFixQuotes(ModifyDate);
//            sSQL += ",  @TransCodeType=" + gFixQuotes(TransCodeType);

//            rtn = GetData(ref rs, sSQL);

//            if (rtn)
//            {
//                if (rs.Read())
//                    PONo = gFixADONull(rs[0].GetType(), rs[0] + "");
//            }
//            else
//            {
//                ErrMessage = ErrMessage;
//                rtn = false;
//            }
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            if (rs != null) rs.Close();
//            CloseDatabase();
//        }
//    }

//    public bool DeletePOMst()
//    {
//        string sSQL;
//        bool rtn;

//        try
//        {
//            sSQL = "exec PO_mst_del";
//            sSQL += "  @PONo =" + gFixQuotes(PONo);
//            sSQL += "  ,@CompanyID =" + gFixQuotes(CompanyID);

//            rtn = Execute(sSQL);
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }

//    public bool LoadPODet()
//    {
//        string strSQL;
//        bool bRtn;
//        SqlDataReader rs = null;

//        try
//        {
//            strSQL = "exec PO_det_sel ";
//            strSQL += " @PoNo=" + gFixQuotes(PONo);
//            strSQL += ", @CompanyID=" + gFixQuotes(CompanyID);
//            strSQL += ", @PODetID=" + gFixQuotes(PODetID);

//            bRtn = GetData(ref rs, strSQL);

//            if (bRtn)
//            {
//                if (rs.Read())
//                {
//                    PONo = gFixADONull(rs["PONo"].GetType(), rs["PONo"] + "");
//                    PODetID = gFixADONull(rs["PODetID"].GetType(), rs["PODetID"] + "");
//                    JobId = gFixADONull(rs["JobID"].GetType(), rs["JobID"] + "");
//                    UOMID = gFixADONull(rs["UOMID"].GetType(), rs["UOMID"] + "");
//                    ItemDetID = gFixADONull(rs["ItemDetID"].GetType(), rs["ItemDetID"] + "");
//                    Description = gFixADONull(rs["Description"].GetType(), rs["Description"] + "");
//                    Rate = gFixADONull(rs["Rate"].GetType(), rs["Rate"] + "");
//                    Qty = gFixADONull(rs["Qty"].GetType(), rs["Qty"] + "");
//                    TaxApplicable = gFixADONull(rs["TaxApplicable"].GetType(), rs["TaxApplicable"] + "");

//                    if (!Convert.IsDBNull(rs["TargetDate"]))
//                        TargetDate = gFixADONull(rs["TargetDate"].GetType(), string.Format("{0:" + SHORTDATEFORMATDISPLAY + "}", rs["TargetDate"]) + "");
//                    else
//                        TargetDate = "";

//                    return true;
//                }
//                else
//                {
//                    ErrMessage = "There is no data available.";
//                    return false;
//                }
//            }
//            else
//            {
//                ErrMessage = ErrMessage;
//                return false;
//            }
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            if (rs != null) rs.Close();
//            CloseDatabase();
//        }
//    }

//    public bool LoadPODetail(ref DataSet rs)
//    {
//        string strSQL;
//        bool bRtn;

//        try
//        {
//            strSQL = "exec PO_Det_Sel";
//            strSQL += " @PONo=" + gFixQuotes(PONo);
//            strSQL += ", @CompanyID=" + gFixQuotes(CompanyID);

//            bRtn = GetDataSet(ref rs, strSQL);

//            if (!bRtn) ErrMessage = ErrMessage;
//            return bRtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }

//    public bool InsertPODet()
//    {
//        string sSQL;
//        bool rtn;
//        SqlDataReader rs = null;

//        InputFormat.ShortDatePattern = SHORTDATEFORMATDISPLAY;

//        try
//        {
//            sSQL = "exec PO_det_ins ";
//            sSQL += "  @CompanyID =" + gFixQuotes(CompanyID);
//            sSQL += ",  @PONo =" + gFixQuotes(PONo);
//            sSQL += ",  @ProductColID =" + gFixQuotes(ProductColID);
//            sSQL += ",  @Ratio =" + gFixQuotes(Ratio);
//            sSQL += ",  @Qty =" + gFixQuotes(Qty);
//            sSQL += ",  @Masters =" + gFixQuotes(Masters);
//            sSQL += ",  @Rate =" + gFixQuotes(Rate);
//            sSQL += ",  @SizeDetID =" + gFixQuotes(SizeDetID);
//            sSQL += ",  @SizeID =" + gFixQuotes(SizeID);
//            sSQL += ",  @StyleID =" + gFixQuotes(StyleID);
//            sSQL += ",  @JobId=" + gFixQuotes(JobId);
//            sSQL += ",  @ItemDetID=" + gFixQuotes(ItemDetID);
//            sSQL += ",  @UOMID=" + gFixQuotes(UOMID);
//            sSQL += ",  @Description =" + gFixQuotes(Description);
//            sSQL += ",  @TaxApplicable =" + gFixQuotes(TaxApplicable);
//            sSQL += ",  @BranchId=" + gFixQuotes(BranchId);
//            sSQL += ",  @IsFOC=" + gFixQuotes(IsFOC);

//            if (TargetDate != "")
//                sSQL += " ,@TargetDate= " + gFixQuotes(DateTime.Parse(TargetDate, InputFormat).ToString(SQLLONGDATEFORMAT));
//            else
//                sSQL += ", @TargetDate=NULL";

//            rtn = GetData(ref rs, sSQL);

//            if (rtn)
//            {
//                if (rs.Read())
//                    PODetID = gFixADONull(rs[0].GetType(), rs[0]);
//            }
//            else
//            {
//                ErrMessage = ErrMessage;
//                return false;
//            }
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            if (rs != null) rs.Close();
//            CloseDatabase();
//        }
//    }

//    public bool UpdatePODet()
//    {
//        string sSQL;
//        bool rtn;
//        SqlDataReader rs = null;

//        InputFormat.ShortDatePattern = SHORTDATEFORMATDISPLAY;

//        try
//        {
//            sSQL = "exec PO_det_upd ";
//            sSQL += "  @CompanyID =" + gFixQuotes(CompanyID);
//            sSQL += ",  @PONo =" + gFixQuotes(PONo);
//            sSQL += ",  @ProductColID =" + gFixQuotes(ProductColID);
//            sSQL += ",  @Ratio =" + gFixQuotes(Ratio);
//            sSQL += ",  @Qty =" + gFixQuotes(Qty);
//            sSQL += ",  @Masters =" + gFixQuotes(Masters);
//            sSQL += ",  @Rate =" + gFixQuotes(Rate);
//            sSQL += ",  @SizeDetID =" + gFixQuotes(SizeDetID);
//            sSQL += ",  @SizeID =" + gFixQuotes(SizeID);
//            sSQL += ",  @StyleID =" + gFixQuotes(StyleID);
//            sSQL += ",  @JobId=" + gFixQuotes(JobId);
//            sSQL += ",  @ItemDetID=" + gFixQuotes(ItemDetID);
//            sSQL += ",  @UOMID=" + gFixQuotes(UOMID);
//            sSQL += ",  @Description =" + gFixQuotes(Description);
//            sSQL += ",  @PODetID=" + gFixQuotes(PODetID);
//            sSQL += ",  @TaxApplicable =" + gFixQuotes(TaxApplicable);
//            sSQL += ",  @BranchId=" + gFixQuotes(BranchId);
//            sSQL += ",  @IsFOC=" + gFixQuotes(IsFOC);

//            if (TargetDate != "")
//                sSQL += " ,@TargetDate= " + gFixQuotes(DateTime.Parse(TargetDate, InputFormat).ToString(SQLLONGDATEFORMAT));
//            else
//                sSQL += ", @TargetDate=NULL";

//            rtn = GetData(ref rs, sSQL);

//            if (rtn)
//            {
//                if (rs.Read())
//                    PODetID = gFixADONull(rs[0].GetType(), rs[0]);
//            }
//            else
//            {
//                ErrMessage = ErrMessage;
//                return false;
//            }
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            if (rs != null) rs.Close();
//            CloseDatabase();
//        }
//    }

//    public bool LockPO(ref DataSet rs)
//    {
//        string strSQL;
//        bool bRtn;

//        try
//        {
//            strSQL = "exec PO_mst_upd_lock ";
//            strSQL += " @PONo=" + gFixQuotes(PONo);
//            strSQL += ", @CompanyID=" + gFixQuotes(CompanyID);
//            strSQL += ", @Status=" + gFixQuotes(Status);

//            bRtn = GetDataSet(ref rs, strSQL);

//            if (!bRtn) ErrMessage = ErrMessage;
//            return bRtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }

//    public bool DeletePODet()
//    {
//        string sSQL;
//        bool rtn;

//        try
//        {
//            sSQL = "exec PO_det_del";
//            sSQL += "  @PODetID =" + gFixQuotes(PODetID);

//            rtn = Execute(sSQL);
//            return rtn;
//        }
//        catch (Exception e)
//        {
//            ErrMessage = e.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }
//}


using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

public class clsPOs : cls_Database
{
    // InputFormat IS used here (date parsing), so kept — unlike clsCompany/clsSupplier.
    private readonly DateTimeFormatInfo InputFormat;

    // ── Properties ──────────────────────────────────────────────
    public int    PONo                  { get; set; }
    public int    CompanyID             { get; set; }
    public int    VendorID              { get; set; }
    public string VendorRequisitionNo   { get; set; }
    public string PODate                { get; set; }
    public string DeliveryDate          { get; set; }
    public int    DeliveryPoint         { get; set; }
    public int    PaymentTerms          { get; set; }
    public int    PaymentMode           { get; set; }
    public int    CreditDays            { get; set; }
    public int    CurrencyId            { get; set; }
    public string Currency              { get; set; }
    public double ExchangeRate          { get; set; }
    public string Freights              { get; set; }
    public string CashCredit            { get; set; }
    public string Notes                 { get; set; }
    public string VendorName            { get; set; }
    public int    CreateUserId          { get; set; }
    public string CreateDate            { get; set; }
    public int    ModifyUserId          { get; set; }
    public string ModifyDate            { get; set; }
    public string SearchString          { get; set; }
    public int    Locked                { get; set; }
    public string PaymentModes          { get; set; }
    public string GRNo                  { get; set; }
    public string ReceivedOn            { get; set; }
    public string ReceivingPlace        { get; set; }
    public string ReceivingPlaceName    { get; set; }
    public string InvDetID              { get; set; }
    public string CategoryId            { get; set; }
    public string Category              { get; set; }
    public string CategoryDetID         { get; set; }
    public string CategoryDetHead       { get; set; }
    public string CategoryDetID2        { get; set; }
    public string ColorID               { get; set; }
    public string Color                 { get; set; }
    public string SizeID                { get; set; }
    public string Size                  { get; set; }
    public string SizeDet               { get; set; }
    public string SizeDetID             { get; set; }
    public string UOMID                 { get; set; }
    public string UOM                   { get; set; }
    public string Qty                   { get; set; }
    public string BarCodeID             { get; set; }
    public string ProductSoldID         { get; set; }
    public string ReceiptID             { get; set; }
    public string SoldOn                { get; set; }
    public string SearchText            { get; set; }
    public string PostID                { get; set; }
    public string StyleID               { get; set; }
    public string StyleNo               { get; set; }
    public string InvoiceNo             { get; set; }
    public string InvoiceDate           { get; set; }
    public string Description           { get; set; }
    public string InvOtherExpenseId     { get; set; }
    public string AccountID             { get; set; }
    public string AccountTitle          { get; set; }
    public string Amount                { get; set; }
    public string PaymentDate           { get; set; }
    public string Rate                  { get; set; }
    public string LockedCostOn          { get; set; }
    public string LockedCost            { get; set; }
    public string BBNo                  { get; set; }
    public string CountryCode           { get; set; }
    public string UserID                { get; set; }
    public string Brand                 { get; set; }
    public string VoucherID             { get; set; }
    public string SDate                 { get; set; }
    public string CompanyName           { get; set; }
    public string CurrencyCode          { get; set; }
    public string PaymentTerm           { get; set; }
    public string invReturnID           { get; set; }
    public string ReturnDate            { get; set; }
    public string ReturnQty             { get; set; }
    public string REturnRate            { get; set; }
    public string SaleID                { get; set; }
    public string InvSaleID             { get; set; }
    public string ReturnBatch           { get; set; }
    public string CustomerID            { get; set; }
    public string Location              { get; set; }
    public string Status                { get; set; }
    public string Freight               { get; set; }
    public string TaxApplicable         { get; set; }
    public string Masters               { get; set; }
    public string Ratio                 { get; set; }
    public string BarCode               { get; set; }
    public string ProductColID          { get; set; }
    public string Exported              { get; set; }
    public string PODetID               { get; set; }
    public string JobId                 { get; set; }
    public string ItemDetID             { get; set; }
    public string CusOrderId            { get; set; }
    public string IsImporter            { get; set; }
    public string TransCodeType         { get; set; }
    public string BranchId              { get; set; }
    public string DateFrom              { get; set; }
    public string DateTo                { get; set; }
    public string Tag                   { get; set; }
    public string InvoiceType           { get; set; }
    public string AdditionalCost        { get; set; }
    public string TargetDate            { get; set; }
    public string OverAll               { get; set; }
    public string ItemID                { get; set; }
    public string IsFOC                 { get; set; }
    public string OnlySummary           { get; set; }
    public string DepartmentId          { get; set; }
    public string DepartmentCode        { get; set; }
    public string DepartmentName        { get; set; }
    public string IsLock                { get; set; }
    public string ApprovalStatus        { get; set; }
    public string ARSubmittedByUserID   { get; set; }
    public string ARSubmissionDateTime  { get; set; }
    public string ApproverUserID        { get; set; }
    public string ActionDateTime        { get; set; }

    // ── Constructor ─────────────────────────────────────────────
    public clsPOs()
    {
        InputFormat = new DateTimeFormatInfo
        {
            ShortDatePattern = modGeneral.SHORTDATEFORMATDISPLAY,
            LongDatePattern  = modGeneral.LONGDATEFORMATDISPLAY
        };
    }

    // ── Safe-read helpers ────────────────────────────────────────
    // FIX: replaces gFixADONull(rs[col].GetType(), rs[col]+"") throughout.
    //      Calling .GetType() on a DBNull column returns System.DBNull,
    //      which the switch in gFixADONull doesn't handle cleanly.

    /// <summary>Returns "" for DBNull, otherwise the column as a string.</summary>
    private static string SafeStr(SqlDataReader rs, string col)
        => rs[col] == DBNull.Value ? "" : rs[col].ToString();

    /// <summary>Returns 0 for DBNull/invalid, otherwise the column as an int.</summary>
    private static int SafeInt(SqlDataReader rs, string col)
        => rs[col] == DBNull.Value ? 0 : (int.TryParse(rs[col].ToString(), out int v) ? v : 0);

    /// <summary>Returns 0.0 for DBNull/invalid, otherwise the column as a double.</summary>
    private static double SafeDouble(SqlDataReader rs, string col)
        => rs[col] == DBNull.Value ? 0.0 : (double.TryParse(rs[col].ToString(),
               NumberStyles.Any, CultureInfo.InvariantCulture, out double v) ? v : 0.0);

    /// <summary>Parses a date string using InputFormat; returns SQL-formatted string or NULL token.</summary>
    private string DateParam(string value)
    {
        // FIX: use IsNullOrEmpty — bare != "" passes on null and DateTime.Parse(null) throws.
        if (string.IsNullOrEmpty(value)) return "NULL";
        return modGeneral.gFixQuotes(DateTime.Parse(value, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT));
    }

    // ── LoadPO ───────────────────────────────────────────────────
    public bool LoadPO()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec PO_mst_sel "
                          + " @PoNo=" + modGeneral.gFixQuotes(PONo);

            if (!GetData(ref rs, strSQL)) return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            // FIX: int properties use SafeInt, double uses SafeDouble, strings use SafeStr.
            PONo            = SafeInt(rs, "PONo");
            CompanyID       = SafeInt(rs, "CompanyID");
            DepartmentId    = SafeStr(rs, "DepartmentId");
            DepartmentName  = SafeStr(rs, "DepartmentName");
            VendorID        = SafeInt(rs, "VendorID");
            VendorRequisitionNo = SafeStr(rs, "VendorRequisitionNo");
            DeliveryPoint   = SafeInt(rs, "DeliveryPoint");
            Freight         = SafeStr(rs, "Freight");
            Freights        = SafeStr(rs, "Freights");
            CurrencyCode    = SafeStr(rs, "CurrencyCode");
            CashCredit      = SafeStr(rs, "CashCredit");
            Notes           = SafeStr(rs, "Notes");
            PaymentTerms    = SafeInt(rs, "PaymentTerms");
            PaymentMode     = SafeInt(rs, "PaymentMode");
            PaymentModes    = SafeStr(rs, "PaymentModes");
            Location        = SafeStr(rs, "Locations");
            CreditDays      = SafeInt(rs, "CreditDays");
            CurrencyId      = SafeInt(rs, "CurrencyId");
            ExchangeRate    = SafeDouble(rs, "ExchangeRate");
            TaxApplicable   = SafeStr(rs, "TaxAplicable");   // SP column name has typo — preserved
            TransCodeType   = SafeStr(rs, "TransCodeType");
            AdditionalCost  = SafeStr(rs, "AdditionalCost");
            IsLock          = SafeStr(rs, "IsLock");

            PODate       = rs["PODate"]       == DBNull.Value ? "" : string.Format("{0:" + modGeneral.SHORTDATEFORMATDISPLAY + "}", rs["PODate"]);
            DeliveryDate = rs["DeliveryDate"] == DBNull.Value ? "" : string.Format("{0:" + modGeneral.SHORTDATEFORMATDISPLAY + "}", rs["DeliveryDate"]);

            return true;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    // ── LoadPOMst ────────────────────────────────────────────────
    // NOTE: LoadPOMst and LoadPODetail call the same SP (PO_Det_Sel)
    //       with identical parameters. One is likely redundant.
    //       Both preserved here since different callers may use them.
    public bool LoadPOMst(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec PO_Det_Sel"
                          + " @PONo="      + modGeneral.gFixQuotes(PONo)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── LoadPOReceiptStatusFabric ────────────────────────────────
    public bool LoadPOReceiptStatusFabric(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec PO_Receipt_Status_Fabric"
                          + " @PONo="          + modGeneral.gFixQuotes(PONo)
                          + ", @CompanyID="    + modGeneral.gFixQuotes(CompanyID)
                          + ", @VendorID="     + modGeneral.gFixQuotes(VendorID)
                          + ", @CusOrderId="   + modGeneral.gFixQuotes(CusOrderId)
                          + ", @TransCodeType=" + modGeneral.gFixQuotes(TransCodeType)
                          + ", @ItemDetID="    + modGeneral.gFixQuotes(ItemDetID)
                          + ", @OverAll="      + modGeneral.gFixQuotes(OverAll)
                          + ", @OnlySummary="  + modGeneral.gFixQuotes(OnlySummary)
                          // FIX: use DateParam() — bare != "" passes on null, causing DateTime.Parse(null) to throw
                          + ", @DateFrom="     + DateParam(DateFrom)
                          + ", @DateTo="       + DateParam(DateTo);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── LoadPOReceiptStatusItemWise ──────────────────────────────
    public bool LoadPOReceiptStatusItemWise(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec PO_Receipt_Status_ItemWise "
                          + " @ItemID=" + modGeneral.gFixQuotes(ItemID);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── LoadPOStatus ─────────────────────────────────────────────
    public bool LoadPOStatus(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec sp_Cus_Order_mst_Cost"
                          + " @PONo="          + modGeneral.gFixQuotes(PONo)
                          + ", @CompanyID="    + modGeneral.gFixQuotes(CompanyID)
                          + ", @BranchId="     + modGeneral.gFixQuotes(BranchId)
                          + ", @VendorID="     + modGeneral.gFixQuotes(VendorID)
                          + ", @CusOrderId="   + modGeneral.gFixQuotes(CusOrderId)
                          + ", @TransCodeType=" + modGeneral.gFixQuotes(TransCodeType)
                          + ", @ItemID="       + modGeneral.gFixQuotes(ItemDetID)
                          + ", @OverAll="      + modGeneral.gFixQuotes(OverAll)
                          + ", @OnlySummary="  + modGeneral.gFixQuotes(OnlySummary)
                          + ", @DateFrom="     + DateParam(DateFrom)
                          + ", @DateTo="       + DateParam(DateTo);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── LoadAllRecordsFabricFromPO ───────────────────────────────
    public bool LoadAllRecordsFabricFromPO(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec PO_mst_sel_fabric_dropdown "
                        + " @CompanyId=" + modGeneral.gFixQuotes(CompanyID)
                        + " ,@PONo="     + modGeneral.gFixQuotes(PONo)
                        + " ,@VendorID=" + modGeneral.gFixQuotes(VendorID);

            return GetDataSet(ref rs, sSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── SearchRecordsPOs ─────────────────────────────────────────
    // FIX: SearchText ?? "" in all four search methods —
    //      null passed to gFixQuotes produces the SQL literal NULL.
    public bool SearchRecordsPOs(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec PO_mst_search "
                          + " @SearchText=" + modGeneral.gFixQuotes(SearchText ?? "")
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                          + ", @BranchId="  + modGeneral.gFixQuotes(BranchId)
                          + ", @Tag="       + modGeneral.gFixQuotes(Tag)
                          + ", @UserID="    + modGeneral.gFixQuotes(UserID);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── SearchRecordsPOsGeneral ──────────────────────────────────
    public bool SearchRecordsPOsGeneral(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec PO_mst_search_general "
                          + " @SearchText=" + modGeneral.gFixQuotes(SearchText ?? "")
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                          + ", @BranchId="  + modGeneral.gFixQuotes(BranchId);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── SearchRecordsPOsFabric ───────────────────────────────────
    public bool SearchRecordsPOsFabric(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec PO_mst_search_fabric "
                          + " @SearchText=" + modGeneral.gFixQuotes(SearchText ?? "")
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                          + ", @BranchId="  + modGeneral.gFixQuotes(BranchId);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── SearchRecordsPOsThread ───────────────────────────────────
    public bool SearchRecordsPOsThread(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec PO_mst_search_thread "
                          + " @SearchText=" + modGeneral.gFixQuotes(SearchText ?? "")
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                          + ", @BranchId="  + modGeneral.gFixQuotes(BranchId);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── LoadPONo ─────────────────────────────────────────────────
    public bool LoadPONo(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec PO_mst_sel_dropdown "
                          + " @PONo="      + modGeneral.gFixQuotes(PONo)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                          + ", @VendorID=" + modGeneral.gFixQuotes(VendorID);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── LoadPONoFabric ───────────────────────────────────────────
    public bool LoadPONoFabric(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec PO_mst_sel_dropdown_fabric "
                          + " @PONo="      + modGeneral.gFixQuotes(PONo)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                          + ", @VendorID=" + modGeneral.gFixQuotes(VendorID);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── LoadPOWithJobNo ──────────────────────────────────────────
    public bool LoadPOWithJobNo(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec PO_mst_sel_dropdownWithJobNo "
                          + " @PONo="          + modGeneral.gFixQuotes(PONo)
                          + ", @CompanyID="    + modGeneral.gFixQuotes(CompanyID)
                          + ", @VendorID="     + modGeneral.gFixQuotes(VendorID)
                          + ", @tag="          + modGeneral.gFixQuotes(Tag)
                          + ", @TransCodeType=" + modGeneral.gFixQuotes(TransCodeType)
                          + ", @BranchId="     + modGeneral.gFixQuotes(BranchId);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── UpdatePOSendForApproval ──────────────────────────────────
    public bool UpdatePOSendForApproval()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec PO_mst_upd_SendForApproval "
                        + "  @PONo ="                 + modGeneral.gFixQuotes(PONo)
                        + ",  @IsLock ="              + modGeneral.gFixQuotes(IsLock)
                        + ",  @ApprovalStatus ="      + modGeneral.gFixQuotes(ApprovalStatus)
                        + ",  @ARSubmittedByUserID =" + modGeneral.gFixQuotes(ARSubmittedByUserID)
                        + ",  @ARSubmissionDateTime=" + modGeneral.gFixQuotes(ARSubmissionDateTime);

            bool rtn = GetData(ref rs, sSQL);

            if (!rtn) return false;

            // FIX: SafeStr instead of gFixADONull(rs[0].GetType(), rs[0])
            if (rs.Read())
                ModifyDate = rs[0] == DBNull.Value ? "" : rs[0].ToString();

            return true;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    // ── UpdatePOMst ──────────────────────────────────────────────
    public bool UpdatePOMst()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec PO_mst_upd "
                        + "  @PONo ="             + modGeneral.gFixQuotes(PONo)
                        + ",  @CompanyID ="        + modGeneral.gFixQuotes(CompanyID)
                        + ", @PODate="             + DateParam(PODate)
                        + ", @DeliveryDate="       + DateParam(DeliveryDate)
                        + ",  @DepartmentID ="     + modGeneral.gFixQuotes(DepartmentId)
                        + ",  @VendorID ="         + modGeneral.gFixQuotes(VendorID)
                        + ",  @VendorRequisitionNo =" + modGeneral.gFixQuotes(VendorRequisitionNo)
                        + ",  @PaymentTerms="      + modGeneral.gFixQuotes(PaymentTerms)
                        + ",  @PaymentMode="       + modGeneral.gFixQuotes(PaymentMode)
                        + ",  @DeliveryPoint ="    + modGeneral.gFixQuotes(DeliveryPoint)
                        + ",  @CreditDays ="       + modGeneral.gFixQuotes(CreditDays)
                        + ",  @ExchangeRate ="     + modGeneral.gFixQuotes(ExchangeRate)
                        + ",  @Freight ="          + modGeneral.gFixQuotes(Freight)
                        + ",  @Notes ="            + modGeneral.gFixQuotes(Notes)
                        + ",  @CurrencyId ="       + modGeneral.gFixQuotes(CurrencyId)
                        + ",  @Locked="            + modGeneral.gFixQuotes(Locked)
                        + ",  @AdditionalCost="    + modGeneral.gFixQuotes(AdditionalCost)
                        + ",  @TransCodeType="     + modGeneral.gFixQuotes(TransCodeType)
                        + ",  @ModifyUserId ="     + modGeneral.gFixQuotes(ModifyUserId.ToString())
                        + ",  @ModifyDate="        + modGeneral.gFixQuotes(ModifyDate);

            bool rtn = GetData(ref rs, sSQL);

            if (!rtn) return false;

            if (rs.Read())
                ModifyDate = rs[0] == DBNull.Value ? "" : rs[0].ToString();

            return true;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    // ── InsertPOMst ──────────────────────────────────────────────
    public bool InsertPOMst()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec PO_mst_ins "
                        + "  @CompanyID ="         + modGeneral.gFixQuotes(CompanyID)
                        + ", @PODate="             + DateParam(PODate)
                        + ", @DeliveryDate="       + DateParam(DeliveryDate)
                        + ",  @DepartmentID ="     + modGeneral.gFixQuotes(DepartmentId)
                        + ",  @VendorID ="         + modGeneral.gFixQuotes(VendorID)
                        + ",  @VendorRequisitionNo =" + modGeneral.gFixQuotes(VendorRequisitionNo)
                        + ",  @PaymentTerms="      + modGeneral.gFixQuotes(PaymentTerms)
                        + ",  @PaymentMode="       + modGeneral.gFixQuotes(PaymentMode)
                        + ",  @DeliveryPoint ="    + modGeneral.gFixQuotes(DeliveryPoint)
                        + ",  @CreditDays ="       + modGeneral.gFixQuotes(CreditDays)
                        + ",  @ExchangeRate ="     + modGeneral.gFixQuotes(ExchangeRate)
                        + ",  @Freight ="          + modGeneral.gFixQuotes(Freight)
                        + ",  @Notes ="            + modGeneral.gFixQuotes(Notes)
                        + ",  @CurrencyId ="       + modGeneral.gFixQuotes(CurrencyId)
                        + ",  @Locked="            + modGeneral.gFixQuotes(Locked)
                        + ",  @AdditionalCost="    + modGeneral.gFixQuotes(AdditionalCost)
                        + ",  @CreateUserId ="     + modGeneral.gFixQuotes(CreateUserId.ToString())
                        + ",  @CreateDate="        + modGeneral.gFixQuotes(CreateDate)
                        + ",  @ModifyUserId ="     + modGeneral.gFixQuotes(ModifyUserId.ToString())
                        + ",  @ModifyDate="        + modGeneral.gFixQuotes(ModifyDate)
                        + ",  @TransCodeType="     + modGeneral.gFixQuotes(TransCodeType);

            bool rtn = GetData(ref rs, sSQL);

            if (!rtn) return false;

            // FIX: PONo is int — use SafeInt instead of gFixADONull(rs[0].GetType(), rs[0]+"")
            //      which returns an object string and can't be implicitly cast to int on DBNull.
            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no PONo was returned by the stored procedure.";
                return false;
            }

            PONo = rs[0] == DBNull.Value ? 0 : Convert.ToInt32(rs[0]);
            return true;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    // ── DeletePOMst ──────────────────────────────────────────────
    public bool DeletePOMst()
    {
        try
        {
            string sSQL = "exec PO_mst_del"
                        + "  @PONo ="     + modGeneral.gFixQuotes(PONo)
                        + "  ,@CompanyID =" + modGeneral.gFixQuotes(CompanyID);

            bool rtn = Execute(sSQL);

            // FIX: surface an error message when Execute returns false
            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "DeletePOMst failed for PONo " + PONo + ".";

            return rtn;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── LoadPODet ────────────────────────────────────────────────
    public bool LoadPODet()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec PO_det_sel "
                          + " @PoNo="      + modGeneral.gFixQuotes(PONo)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                          + ", @PODetID="   + modGeneral.gFixQuotes(PODetID);

            if (!GetData(ref rs, strSQL)) return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            // FIX: SafeInt for PONo (int property), SafeStr for everything else
            PONo        = SafeInt(rs, "PONo");
            PODetID     = SafeStr(rs, "PODetID");
            JobId       = SafeStr(rs, "JobID");
            UOMID       = SafeStr(rs, "UOMID");
            ItemDetID   = SafeStr(rs, "ItemDetID");
            Description = SafeStr(rs, "Description");
            Rate        = SafeStr(rs, "Rate");
            Qty         = SafeStr(rs, "Qty");
            TaxApplicable = SafeStr(rs, "TaxApplicable");

            TargetDate = rs["TargetDate"] == DBNull.Value
                ? ""
                : string.Format("{0:" + modGeneral.SHORTDATEFORMATDISPLAY + "}", rs["TargetDate"]);

            return true;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    // ── LoadPODetail ─────────────────────────────────────────────
    // NOTE: calls the same SP as LoadPOMst — see note above.
    public bool LoadPODetail(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec PO_Det_Sel"
                          + " @PONo="      + modGeneral.gFixQuotes(PONo)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── InsertPODet ──────────────────────────────────────────────
    public bool InsertPODet()
    {
        SqlDataReader rs = null;
        // FIX: removed redundant InputFormat.ShortDatePattern reset — already set in constructor.
        try
        {
            string sSQL = "exec PO_det_ins "
                        + "  @CompanyID ="    + modGeneral.gFixQuotes(CompanyID)
                        + ",  @PONo ="        + modGeneral.gFixQuotes(PONo)
                        + ",  @ProductColID =" + modGeneral.gFixQuotes(ProductColID)
                        + ",  @Ratio ="       + modGeneral.gFixQuotes(Ratio)
                        + ",  @Qty ="         + modGeneral.gFixQuotes(Qty)
                        + ",  @Masters ="     + modGeneral.gFixQuotes(Masters)
                        + ",  @Rate ="        + modGeneral.gFixQuotes(Rate)
                        + ",  @SizeDetID ="   + modGeneral.gFixQuotes(SizeDetID)
                        + ",  @SizeID ="      + modGeneral.gFixQuotes(SizeID)
                        + ",  @StyleID ="     + modGeneral.gFixQuotes(StyleID)
                        + ",  @JobId="        + modGeneral.gFixQuotes(JobId)
                        + ",  @ItemDetID="    + modGeneral.gFixQuotes(ItemDetID)
                        + ",  @UOMID="        + modGeneral.gFixQuotes(UOMID)
                        + ",  @Description =" + modGeneral.gFixQuotes(Description)
                        + ",  @TaxApplicable =" + modGeneral.gFixQuotes(TaxApplicable)
                        + ",  @BranchId="     + modGeneral.gFixQuotes(BranchId)
                        + ",  @IsFOC="        + modGeneral.gFixQuotes(IsFOC)
                        + ", @TargetDate="    + DateParam(TargetDate);

            bool rtn = GetData(ref rs, sSQL);

            if (!rtn) return false;

            // FIX: original was gFixADONull(rs[0].GetType(), rs[0]) — no +"", so object
            //      was assigned to string PODetID without a ToString() call.
            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no PODetID was returned by the stored procedure.";
                return false;
            }

            PODetID = rs[0] == DBNull.Value ? "" : rs[0].ToString();
            return true;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    // ── UpdatePODet ──────────────────────────────────────────────
    public bool UpdatePODet()
    {
        SqlDataReader rs = null;
        // FIX: removed redundant InputFormat.ShortDatePattern reset — already set in constructor.
        try
        {
            string sSQL = "exec PO_det_upd "
                        + "  @CompanyID ="    + modGeneral.gFixQuotes(CompanyID)
                        + ",  @PONo ="        + modGeneral.gFixQuotes(PONo)
                        + ",  @ProductColID =" + modGeneral.gFixQuotes(ProductColID)
                        + ",  @Ratio ="       + modGeneral.gFixQuotes(Ratio)
                        + ",  @Qty ="         + modGeneral.gFixQuotes(Qty)
                        + ",  @Masters ="     + modGeneral.gFixQuotes(Masters)
                        + ",  @Rate ="        + modGeneral.gFixQuotes(Rate)
                        + ",  @SizeDetID ="   + modGeneral.gFixQuotes(SizeDetID)
                        + ",  @SizeID ="      + modGeneral.gFixQuotes(SizeID)
                        + ",  @StyleID ="     + modGeneral.gFixQuotes(StyleID)
                        + ",  @JobId="        + modGeneral.gFixQuotes(JobId)
                        + ",  @ItemDetID="    + modGeneral.gFixQuotes(ItemDetID)
                        + ",  @UOMID="        + modGeneral.gFixQuotes(UOMID)
                        + ",  @Description =" + modGeneral.gFixQuotes(Description)
                        + ",  @PODetID="      + modGeneral.gFixQuotes(PODetID)
                        + ",  @TaxApplicable =" + modGeneral.gFixQuotes(TaxApplicable)
                        + ",  @BranchId="     + modGeneral.gFixQuotes(BranchId)
                        + ",  @IsFOC="        + modGeneral.gFixQuotes(IsFOC)
                        + ", @TargetDate="    + DateParam(TargetDate);

            bool rtn = GetData(ref rs, sSQL);

            if (!rtn) return false;

            // FIX: same missing ToString() as InsertPODet
            if (rs.Read())
                PODetID = rs[0] == DBNull.Value ? "" : rs[0].ToString();

            return true;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    // ── LockPO ───────────────────────────────────────────────────
    public bool LockPO(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec PO_mst_upd_lock "
                          + " @PONo="      + modGeneral.gFixQuotes(PONo)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                          + ", @Status="    + modGeneral.gFixQuotes(Status);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── DeletePODet ──────────────────────────────────────────────
    public bool DeletePODet()
    {
        try
        {
            string sSQL = "exec PO_det_del"
                        + "  @PODetID =" + modGeneral.gFixQuotes(PODetID);

            bool rtn = Execute(sSQL);

            // FIX: surface an error message when Execute returns false
            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "DeletePODet failed for PODetID " + PODetID + ".";

            return rtn;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }
}