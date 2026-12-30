// ════════════════════════════════════════════════════════════════
//  clsCustomerOrder.cs  —  App_Code/clsCustomerOrder.cs
//  C# conversion of clsCustomerOrder.vb. Inherits cls_Database.
//  (Dropped the unused Imports Org.BouncyCastle.Utilities.)
//  All loaders return a DataSet — bind them to a GridView with
//  GridPager.Bind(gv, ds) and to a DropDownList with
//  ModGeneral.PopulateComboBox(ds, ddl, "IdCol", "TextCol", "-- Select --").
// ════════════════════════════════════════════════════════════════
using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

public class clsCustomerOrder : cls_Database
{
    public string SearchText;
    public string CusOrderId;
    public string CompanyID;
    public string JobID;
    public string InvoiceType;
    public string JobNo;
    public string CustomerID;
    public string CustomerDeptId;
    public string BrandLabelID;
    public string CustomerPONo;
    public string StyleNo;
    public string CategoryID;
    public string StyleMstID;
    public string CategoryDetID;
    public string PODate;
    public string ShipmentDate;
    public string FebricCode;
    public string FebricSpacs;
    public string Description;
    public string Embroidery;
    public string Printing;
    public string ShippedOn;
    public string CustomerName;
    public string OrderQty;
    public string Category;
    public string SubCategory;
    public string BrandLabelName;
    public string BuyingAgencyID;
    public string FollowUpByID;
    public string BuyingAgencyName;
    public string MerchandiserId;
    public string MonthName;
    public string ShippedQty;
    public string CuttingQty;
    public string PaymentTerm;
    public string CreditDays;
    public string CurrencyId;
    public string ExchangeRate;
    public string FreightTerm;
    public string TransportationMode;
    public string CustomerAddress;
    public string CurrencyCode;
    public string StartingDate;
    public string EndingDate;
    public string InvoiceTypeName;
    public string OrderCancelDt;
    public string InquiryId;
    public string ItemID;
    public string ShippedUnShipped;
    public string CustomerRepresentative;
    public string POReceivedOn;
    public string SampleCommitmentDate;
    public string InquiryStatus;
    public string InquiryDetail;
    public string IsBasic;
    public string Status;
    public string SamplePlanned;
    public string PackingStatus;
    public string BookingRefNo;
    public string BranchId;
    public string RevisedExDate;
    public string ShipmentDateNew;
    public string GroupItemID;
    public string TransTag;
    public string CC;
    public string CompanyName;

    private readonly DateTimeFormatInfo InputFormat = new DateTimeFormatInfo();

    public clsCustomerOrder()
    {
        InputFormat.ShortDatePattern = modGeneral.SHORTDATEFORMATDISPLAY;
        InputFormat.LongDatePattern = modGeneral.LONGDATEFORMATDISPLAY;
    }

    // Helper: format a date column as dd-MM-yyyy or "" if NULL
    private static string FmtDate(object col)
        => col != DBNull.Value
           ? Convert.ToDateTime(col).ToString(modGeneral.SHORTDATEFORMATDISPLAY) : "";

    // Helper: " ,@P= '<sqldate>'" or " ,@P=NULL" for an editable date string
    private string SqlDateParam(string name, string value)
        => value != ""
           ? " ," + name + "= " + modGeneral.gFixQuotes(
                 DateTime.Parse(value, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT))
           : " ," + name + "=NULL";

    // ════════════════════════════════════════════════════════════
    public bool Load()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec sp_Cus_Order_mst_sel ";
            strSQL += " @CusOrderID=" + modGeneral.gFixQuotes(CusOrderId);
            strSQL += " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);
            strSQL += " ,@BranchId=" + modGeneral.gFixQuotes(BranchId);

            bool bRtn = GetData(ref rs, strSQL);
            if (bRtn)
            {
                if (rs.Read())
                {
                    JobNo = DBHelper.SafeStr(rs["JobNo"]);
                    InvoiceType = DBHelper.SafeStr(rs["InvoiceType"]);
                    InvoiceTypeName = DBHelper.SafeStr(rs["InvoiceTypeName"]);
                    CusOrderId = DBHelper.SafeStr(rs["CusOrderID"]);
                    InquiryId = DBHelper.SafeStr(rs["InquiryId"]);
                    InquiryDetail = DBHelper.SafeStr(rs["InquiryDetail"]);
                    CompanyID = DBHelper.SafeStr(rs["CompanyID"]);
                    BranchId = DBHelper.SafeStr(rs["BranchId"]);
                    CustomerID = DBHelper.SafeStr(rs["CustomerID"]);
                    CustomerDeptId = DBHelper.SafeStr(rs["CustomerDeptId"]);
                    CustomerName = DBHelper.SafeStr(rs["CustomerName"]);
                    CustomerAddress = DBHelper.SafeStr(rs["CustomerAddress"]);
                    CustomerPONo = DBHelper.SafeStr(rs["CustomerPONo"]);
                    BrandLabelID = DBHelper.SafeStr(rs["BrandLabelID"]);
                    BrandLabelName = DBHelper.SafeStr(rs["BrandLabelName"]);
                    StyleNo = DBHelper.SafeStr(rs["StyleNo"]);
                    OrderQty = DBHelper.SafeStr(rs["OrderQty"]);
                    FebricCode = DBHelper.SafeStr(rs["FebricCode"]);
                    FebricSpacs = DBHelper.SafeStr(rs["FebricSpacs"]);
                    Embroidery = DBHelper.SafeStr(rs["Embroidery"]);
                    Printing = DBHelper.SafeStr(rs["Printing"]);
                    Description = DBHelper.SafeStr(rs["Description"]);
                    BuyingAgencyID = DBHelper.SafeStr(rs["BuyingAgencyID"]);
                    MerchandiserId = DBHelper.SafeStr(rs["MerchandiserId"]);
                    ShippedQty = DBHelper.SafeStr(rs["ShippedQty"]);
                    CuttingQty = DBHelper.SafeStr(rs["CuttingQty"]);
                    PaymentTerm = DBHelper.SafeStr(rs["PaymentTerm"]);
                    CreditDays = DBHelper.SafeStr(rs["CreditDays"]);
                    CurrencyId = DBHelper.SafeStr(rs["CurrencyId"]);
                    CurrencyCode = DBHelper.SafeStr(rs["CurrencyCode"]);
                    ExchangeRate = DBHelper.SafeStr(rs["ExchangeRate"]);
                    FreightTerm = DBHelper.SafeStr(rs["FreightTerm"]);
                    TransportationMode = DBHelper.SafeStr(rs["TransportationMode"]);
                    CustomerRepresentative = DBHelper.SafeStr(rs["CustomerRepresentative"]);
                    IsBasic = DBHelper.SafeStr(rs["IsBasic"]);

                    POReceivedOn = FmtDate(rs["POReceivedOn"]);
                    ShippedOn = FmtDate(rs["ShippedOn"]);
                    RevisedExDate = FmtDate(rs["RevisedExDate"]);
                    ShipmentDateNew = FmtDate(rs["ShipmentDateNew"]);
                    ShipmentDate = FmtDate(rs["ShipmentDate"]);
                    PODate = FmtDate(rs["PODate"]);
                    OrderCancelDt = FmtDate(rs["OrderCancelDt"]);
                    return true;
                }
                ErrMessage = "There is no data available.";
                return false;
            }
            return false;
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { rs?.Close(); CloseDatabase(); }
    }

    public bool GetJobNo()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec sp_Cus_Order_mst_GetNewJobNo ";
            strSQL += " @CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            bool bRtn = GetData(ref rs, strSQL);
            if (bRtn)
            {
                if (rs.Read()) { JobNo = DBHelper.SafeStr(rs["JobNo"]); return true; }
                ErrMessage = "There is no data available.";
                return false;
            }
            return false;
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { rs?.Close(); CloseDatabase(); }
    }

    public bool LoadAllJobDropDown(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec sp_Cus_Order_mst_sel_dropdown ";
            strSQL += " @CusOrderID=" + modGeneral.gFixQuotes(CusOrderId);
            strSQL += " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);
            strSQL += " ,@CustomerID=" + modGeneral.gFixQuotes(CustomerID);
            strSQL += " ,@InquiryId=" + modGeneral.gFixQuotes(InquiryId);
            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool LoadAllBookingRefNo(ref DataSet rs)
    {
        try
        {
            return GetDataSet(ref rs, "exec sp_Cus_Order_Det_Booking ");
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool LoadAllRecords(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec sp_Cus_Order_mst_sel ";
            strSQL += " @CusOrderID=" + modGeneral.gFixQuotes(CusOrderId);
            strSQL += " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);
            strSQL += " ,@CustomerID=" + modGeneral.gFixQuotes(CustomerID);
            strSQL += " ,@MerchandiserId=" + modGeneral.gFixQuotes(MerchandiserId);
            strSQL += " ,@JobID=" + modGeneral.gFixQuotes(JobID);
            strSQL += " ,@BuyerID=" + modGeneral.gFixQuotes(BrandLabelID);
            strSQL += " ,@MonthName=" + modGeneral.gFixQuotes(MonthName);
            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool LoadShipmentAccessShort(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec sp_Cus_Order_mst_AccessShort ";
            strSQL += " @CusOrderID=" + modGeneral.gFixQuotes(CusOrderId);
            strSQL += " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);
            strSQL += " ,@CustomerID=" + modGeneral.gFixQuotes(CustomerID);
            strSQL += " ,@InvoiceType=" + modGeneral.gFixQuotes(InvoiceType);
            strSQL += SqlDateParam("@DateFrom", StartingDate);
            strSQL += SqlDateParam("@DateTo", EndingDate);
            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool LoadShipmentCostPivotTable(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec sp_Cus_Order_mst_Cost_Pivot ";
            strSQL += " @CusOrderID=" + modGeneral.gFixQuotes(CusOrderId);
            strSQL += " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);
            strSQL += " ,@CustomerID=" + modGeneral.gFixQuotes(CustomerID);
            strSQL += " ,@InvoiceType=" + modGeneral.gFixQuotes(InvoiceType);
            strSQL += SqlDateParam("@DateFrom", StartingDate);
            strSQL += SqlDateParam("@DateTo", EndingDate);
            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool CustomerOrderCalendar(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec sp_Cus_Order_mst_sel_Calendar ";
            strSQL += " @CusOrderID=" + modGeneral.gFixQuotes(CusOrderId);
            strSQL += " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);
            strSQL += " ,@CompanyName=" + modGeneral.gFixQuotes(CC);
            strSQL += " ,@CustomerID=" + modGeneral.gFixQuotes(CustomerID);
            strSQL += " ,@CustomerDeptId=" + modGeneral.gFixQuotes(CustomerDeptId);
            strSQL += " ,@FabricID=" + modGeneral.gFixQuotes(ItemID);
            strSQL += " ,@MerchandiserId=" + modGeneral.gFixQuotes(MerchandiserId);
            strSQL += " ,@ShippedUnShipped=" + modGeneral.gFixQuotes(ShippedUnShipped);
            strSQL += " ,@InvoiceType=" + modGeneral.gFixQuotes(InvoiceType);
            strSQL += " ,@Status=" + modGeneral.gFixQuotes(Status);
            strSQL += " ,@PackingStatus=" + modGeneral.gFixQuotes(PackingStatus);
            strSQL += " ,@SamplePlanned=" + modGeneral.gFixQuotes(SamplePlanned);
            strSQL += SqlDateParam("@DateFrom", StartingDate);
            strSQL += SqlDateParam("@DateTo", EndingDate);
            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool CustomerOrderCalendarShipping(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec sp_Cus_Order_mst_sel_Calendar_Shipping ";
            strSQL += " @CusOrderID=" + modGeneral.gFixQuotes(CusOrderId);
            strSQL += " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);
            strSQL += " ,@CustomerID=" + modGeneral.gFixQuotes(CustomerID);
            strSQL += " ,@CustomerDeptId=" + modGeneral.gFixQuotes(CustomerDeptId);
            strSQL += " ,@MerchandiserId=" + modGeneral.gFixQuotes(MerchandiserId);
            strSQL += " ,@ShippedUnShipped=" + modGeneral.gFixQuotes(ShippedUnShipped);
            strSQL += " ,@InvoiceType=" + modGeneral.gFixQuotes(InvoiceType);
            strSQL += " ,@Status=" + modGeneral.gFixQuotes(Status);
            strSQL += " ,@PackingStatus=" + modGeneral.gFixQuotes(PackingStatus);
            strSQL += " ,@SamplePlanned=" + modGeneral.gFixQuotes(SamplePlanned);
            strSQL += " ,@CompanyName=" + modGeneral.gFixQuotes(CompanyName);
            strSQL += SqlDateParam("@DateFrom", StartingDate);
            strSQL += SqlDateParam("@DateTo", EndingDate);
            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool CustomerOrderSample(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec sp_Cus_Order_det_sel_Samples ";
            strSQL += " @CusOrderID=" + modGeneral.gFixQuotes(CusOrderId);
            strSQL += " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);
            strSQL += " ,@CustomerID=" + modGeneral.gFixQuotes(CustomerID);
            strSQL += " ,@MerchandiserId=" + modGeneral.gFixQuotes(MerchandiserId);
            strSQL += " ,@ShippedUnShipped=" + modGeneral.gFixQuotes(ShippedUnShipped);
            strSQL += SqlDateParam("@DateFrom", StartingDate);
            strSQL += SqlDateParam("@DateTo", EndingDate);
            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool CustomerOrderFollowUp(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec sp_Cus_Order_FollowUp ";
            strSQL += " @CusOrderID=" + modGeneral.gFixQuotes(CusOrderId);
            strSQL += " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);
            strSQL += " ,@CustomerID=" + modGeneral.gFixQuotes(CustomerID);
            strSQL += " ,@InvoiceType=" + modGeneral.gFixQuotes(InvoiceType);
            strSQL += " ,@PackingStatus=" + modGeneral.gFixQuotes(PackingStatus);
            strSQL += " ,@BookingNo=" + modGeneral.gFixQuotes(BookingRefNo);
            strSQL += SqlDateParam("@DateFrom", StartingDate);
            strSQL += SqlDateParam("@DateTo", EndingDate);
            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool FabricForSegura(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec sp_Cus_Order_mst_sel_FabricStock_Segura ";
            strSQL += " @ItemID=" + modGeneral.gFixQuotes(ItemID);
            strSQL += " ,@GroupItemID=" + modGeneral.gFixQuotes(GroupItemID);
            strSQL += " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);
            strSQL += " ,@CustomerID=" + modGeneral.gFixQuotes(CustomerID);
            strSQL += " ,@MerchandiserId=" + modGeneral.gFixQuotes(MerchandiserId);
            strSQL += " ,@ShippedUnShipped=" + modGeneral.gFixQuotes(ShippedUnShipped);
            strSQL += " ,@TransTag=" + modGeneral.gFixQuotes(TransTag);
            strSQL += SqlDateParam("@DateFrom", StartingDate);
            strSQL += SqlDateParam("@DateTo", EndingDate);
            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool LoadOrderFabricStock(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec sp_Cus_Order_mst_sel_FabricStock  ";
            strSQL += " @ItemID=" + modGeneral.gFixQuotes(ItemID);
            strSQL += " ,@GroupItemID=" + modGeneral.gFixQuotes(GroupItemID);
            strSQL += " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);
            strSQL += " ,@CustomerID=" + modGeneral.gFixQuotes(CustomerID);
            strSQL += " ,@MerchandiserId=" + modGeneral.gFixQuotes(MerchandiserId);
            strSQL += " ,@ShippedUnShipped=" + modGeneral.gFixQuotes(ShippedUnShipped);
            strSQL += " ,@TransTag=" + modGeneral.gFixQuotes(TransTag);
            strSQL += SqlDateParam("@DateFrom", StartingDate);
            strSQL += SqlDateParam("@DateTo", EndingDate);
            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool JobCost(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec sp_Cus_Order_Cost ";
            strSQL += " @CusOrderID=" + modGeneral.gFixQuotes(CusOrderId);
            strSQL += " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);
            strSQL += " ,@CustomerID=" + modGeneral.gFixQuotes(CustomerID);
            strSQL += " ,@CustomerDeptId=" + modGeneral.gFixQuotes(CustomerDeptId);
            strSQL += SqlDateParam("@DateFrom", StartingDate);
            strSQL += SqlDateParam("@DateTo", EndingDate);
            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool Insert()
    {
        SqlDataReader rs = null;
        InputFormat.ShortDatePattern = modGeneral.SHORTDATEFORMATDISPLAY;
        try
        {
            string sSQL = "exec sp_Cus_Order_mst_ins ";
            sSQL += " @CompanyID = " + modGeneral.gFixQuotes(CompanyID);
            sSQL += ", @InvoiceType= " + modGeneral.gFixQuotes(InvoiceType);
            sSQL += ", @JobNo = " + modGeneral.gFixQuotes(JobNo);
            sSQL += ", @CustomerID = " + modGeneral.gFixQuotes(CustomerID);
            sSQL += ", @CustomerDeptId = " + modGeneral.gFixQuotes(CustomerDeptId);
            sSQL += ", @BrandLabelID = " + modGeneral.gFixQuotes(BrandLabelID);
            sSQL += ", @CustomerPONo = " + modGeneral.gFixQuotes(CustomerPONo);
            sSQL += ", @OrderQty = " + modGeneral.gFixQuotes(OrderQty);
            sSQL += ", @StyleNo = " + modGeneral.gFixQuotes(StyleNo);
            sSQL += ", @CategoryID = " + modGeneral.gFixQuotes(CategoryID);
            sSQL += ", @CategoryDetID = " + modGeneral.gFixQuotes(CategoryDetID);
            sSQL += ", @Description = " + modGeneral.gFixQuotes(Description);
            sSQL += ", @StyleMstID = " + modGeneral.gFixQuotes(StyleMstID);
            sSQL += ", @BuyingAgencyID = " + modGeneral.gFixQuotes(BuyingAgencyID);
            sSQL += ", @MerchandiserId = " + modGeneral.gFixQuotes(MerchandiserId);
            sSQL += ", @ShippedQty = " + modGeneral.gFixQuotes(ShippedQty);
            sSQL += ", @PaymentTerm = " + modGeneral.gFixQuotes(PaymentTerm);
            sSQL += ", @CreditDays = " + modGeneral.gFixQuotes(CreditDays);
            sSQL += ", @CurrencyId = " + modGeneral.gFixQuotes(CurrencyId);
            sSQL += ", @ExchangeRate = " + modGeneral.gFixQuotes(ExchangeRate);
            sSQL += ", @FreightTerm = " + modGeneral.gFixQuotes(FreightTerm);
            sSQL += ", @TransportationMode = " + modGeneral.gFixQuotes(TransportationMode);
            sSQL += ", @CustomerRepresentative= " + modGeneral.gFixQuotes(CustomerRepresentative);
            sSQL += ", @IsBasic= " + modGeneral.gFixQuotes(IsBasic);

            sSQL += SqlDateParam("@POReceivedOn", POReceivedOn);
            sSQL += SqlDateParam("@ShippedOn", ShippedOn);
            sSQL += SqlDateParam("@RevisedExDate", RevisedExDate);
            sSQL += SqlDateParam("@PODate", PODate);
            sSQL += SqlDateParam("@ShipmentDate", ShipmentDate);
            sSQL += SqlDateParam("@OrderCancelDt", OrderCancelDt);

            sSQL += ", @FebricCode = " + modGeneral.gFixQuotes(FebricCode);
            sSQL += ", @FebricSpacs = " + modGeneral.gFixQuotes(FebricSpacs);
            sSQL += ", @Embroidery = " + modGeneral.gFixQuotes(Embroidery);
            sSQL += ", @Printing = " + modGeneral.gFixQuotes(Printing);

            bool rtn = GetData(ref rs, sSQL);
            if (rtn) { if (rs.Read()) CusOrderId = DBHelper.SafeStr(rs[0]); }
            else return false;
            return rtn;
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { rs?.Close(); CloseDatabase(); }
    }

    public bool Update()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_Cus_Order_mst_upd ";
            sSQL += " @CusOrderID = " + modGeneral.gFixQuotes(CusOrderId);
            sSQL += ", @CompanyID = " + modGeneral.gFixQuotes(CompanyID);
            sSQL += ", @InvoiceType= " + modGeneral.gFixQuotes(InvoiceType);
            sSQL += ", @JobNo = " + modGeneral.gFixQuotes(JobNo);
            sSQL += ", @CustomerID = " + modGeneral.gFixQuotes(CustomerID);
            sSQL += ", @CustomerDeptId = " + modGeneral.gFixQuotes(CustomerDeptId);
            sSQL += ", @OrderQty = " + modGeneral.gFixQuotes(OrderQty);
            sSQL += ", @BrandLabelID = " + modGeneral.gFixQuotes(BrandLabelID);
            sSQL += ", @CustomerPONo = " + modGeneral.gFixQuotes(CustomerPONo);
            sSQL += ", @StyleNo = " + modGeneral.gFixQuotes(StyleNo);
            sSQL += ", @CategoryID = " + modGeneral.gFixQuotes(CategoryID);
            sSQL += ", @CategoryDetID = " + modGeneral.gFixQuotes(CategoryDetID);
            sSQL += ", @Description = " + modGeneral.gFixQuotes(Description);
            sSQL += ", @StyleMstID = " + modGeneral.gFixQuotes(StyleMstID);
            sSQL += ", @BuyingAgencyID = " + modGeneral.gFixQuotes(BuyingAgencyID);
            sSQL += ", @MerchandiserId = " + modGeneral.gFixQuotes(MerchandiserId);
            sSQL += ", @ShippedQty = " + modGeneral.gFixQuotes(ShippedQty);
            sSQL += ", @PaymentTerm = " + modGeneral.gFixQuotes(PaymentTerm);
            sSQL += ", @CreditDays = " + modGeneral.gFixQuotes(CreditDays);
            sSQL += ", @CurrencyId = " + modGeneral.gFixQuotes(CurrencyId);
            sSQL += ", @ExchangeRate = " + modGeneral.gFixQuotes(ExchangeRate);
            sSQL += ", @FreightTerm = " + modGeneral.gFixQuotes(FreightTerm);
            sSQL += ", @TransportationMode = " + modGeneral.gFixQuotes(TransportationMode);
            sSQL += ", @CustomerRepresentative= " + modGeneral.gFixQuotes(CustomerRepresentative);
            sSQL += ", @IsBasic= " + modGeneral.gFixQuotes(IsBasic);

            sSQL += SqlDateParam("@POReceivedOn", POReceivedOn);
            sSQL += SqlDateParam("@ShippedOn", ShippedOn);
            sSQL += SqlDateParam("@RevisedExDate", RevisedExDate);
            sSQL += SqlDateParam("@PODate", PODate);
            sSQL += SqlDateParam("@ShipmentDate", ShipmentDate);
            sSQL += SqlDateParam("@OrderCancelDt", OrderCancelDt);

            sSQL += ", @FebricCode = " + modGeneral.gFixQuotes(FebricCode);
            sSQL += ", @FebricSpacs = " + modGeneral.gFixQuotes(FebricSpacs);
            sSQL += ", @Embroidery = " + modGeneral.gFixQuotes(Embroidery);
            sSQL += ", @Printing = " + modGeneral.gFixQuotes(Printing);

            bool rtn = GetData(ref rs, sSQL);
            if (rtn) { if (rs.Read()) CusOrderId = DBHelper.SafeStr(rs[0]); }
            else return false;
            return rtn;
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { rs?.Close(); CloseDatabase(); }
    }

    public bool Delete()
    {
        try
        {
            string sSQL = "exec sp_Cus_Order_mst_del ";
            sSQL += "  @CusOrderID =" + modGeneral.gFixQuotes(CusOrderId);
            sSQL += "  ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);
            return Execute(sSQL);
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool SearchRecords(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec sp_Cus_Order_mst_search ";
            strSQL += " @SearchText=" + modGeneral.gFixQuotes(SearchText);
            strSQL += " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);
            strSQL += " ,@BranchId=" + modGeneral.gFixQuotes(BranchId);
            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e) { ErrMessage = e.Message; return false; }
        finally { CloseDatabase(); }
    }
}