using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

public class clsInventoryPOs : cls_Database
{
    // InputFormat IS used here (date parsing throughout), so kept.
    private readonly DateTimeFormatInfo InputFormat;

    // ── Properties ──────────────────────────────────────────────
    // FIX: VB public fields converted to C# auto-properties for
    //      consistency with the rest of the codebase.
    public string PONo                  { get; set; }
    public string CreateOn              { get; set; }
    public string CompanyID             { get; set; }
    public string VendorID              { get; set; }
    public string PODate                { get; set; }
    public string DeliveryDate          { get; set; }
    public string DeliveryPoint         { get; set; }
    public string PaymentTerms          { get; set; }
    public string CreditDays            { get; set; }
    public string Currency              { get; set; }
    public string ExchangeRate          { get; set; }
    public string Notes                 { get; set; }
    public string FebricCode            { get; set; }
    public string InvID                 { get; set; }
    public string VendorName            { get; set; }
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
    public string CreateDate            { get; set; }
    public string SaleID                { get; set; }
    public string InvSaleID             { get; set; }
    public string ReturnBatch           { get; set; }
    public string CustomerID            { get; set; }
    public string Location              { get; set; }
    public string Status                { get; set; }
    public string Freight               { get; set; }
    public string TaxAplicable          { get; set; }
    public string Masters               { get; set; }
    public string Ratio                 { get; set; }
    public string BarCode               { get; set; }
    public string ProductColID          { get; set; }
    public string Exported              { get; set; }
    public string Freights              { get; set; }
    public string CashCredit            { get; set; }
    public string PODetID               { get; set; }
    public string JobId                 { get; set; }
    public string ItemDetID             { get; set; }
    public string PaymentMode           { get; set; }
    public string SupplierRequisitionNo { get; set; }
    public string GRNumber              { get; set; }
    public string POorGRN               { get; set; }
    public string POType                { get; set; }
    public string POTypes               { get; set; }
    public string GRNType               { get; set; }

    // ── Constructor ──────────────────────────────────────────────
    public clsInventoryPOs()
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

    /// <summary>Returns "" for DBNull on rs[0], otherwise rs[0] as a string.</summary>
    private static string SafeStr0(SqlDataReader rs)
        => rs[0] == DBNull.Value ? "" : rs[0].ToString();

    /// <summary>
    /// Parses a date string using InputFormat; returns a quoted SQL date
    /// string or the bare literal NULL (not quoted).
    /// FIX: use IsNullOrEmpty — bare != "" passes on null and
    ///      DateTime.Parse(null, InputFormat) throws.
    /// </summary>
    private string DateParam(string value)
    {
        if (string.IsNullOrEmpty(value)) return "NULL";
        return modGeneral.gFixQuotes(
            DateTime.Parse(value, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT));
    }

    // ── LoadPO ───────────────────────────────────────────────────
    public bool LoadPO()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec PO_mst_sel "
                          + " @PoNo="     + modGeneral.gFixQuotes(PONo)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            if (!GetData(ref rs, strSQL)) return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            // FIX: SafeStr throughout — avoids DBNull crash from .GetType()
            PONo         = SafeStr(rs, "PONo");
            CompanyID    = SafeStr(rs, "CompanyID");
            CompanyName  = SafeStr(rs, "CompanyName");
            VendorID     = SafeStr(rs, "VendorID");
            VendorName   = SafeStr(rs, "Name");
            DeliveryPoint = SafeStr(rs, "DeliveryPoint");
            Location     = SafeStr(rs, "Locations");
            Freights     = SafeStr(rs, "Freights");
            Freight      = SafeStr(rs, "Freight");
            Notes        = SafeStr(rs, "Notes");
            PaymentTerms = SafeStr(rs, "PaymentTerms");
            CashCredit   = SafeStr(rs, "CashCredit");
            CreditDays   = SafeStr(rs, "CreditDays");
            Currency     = SafeStr(rs, "Currency");
            CurrencyCode = SafeStr(rs, "CurrencyCode");
            ExchangeRate = SafeStr(rs, "ExchangeRate");
            TaxAplicable = SafeStr(rs, "TaxAplicable");
            POTypes      = SafeStr(rs, "POTypes");
            POType       = SafeStr(rs, "POType");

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

            PONo        = SafeStr(rs, "PONo");
            PODetID     = SafeStr(rs, "PODetID");
            JobId       = SafeStr(rs, "JobID");
            UOMID       = SafeStr(rs, "UOMID");
            ItemDetID   = SafeStr(rs, "ItemDetID");
            Description = SafeStr(rs, "Description");
            Rate        = SafeStr(rs, "Rate");
            Qty         = SafeStr(rs, "Qty");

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

    // ── LoadInventoryDet ─────────────────────────────────────────
    public bool LoadInventoryDet()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec Inventory_Det_Sel "
                          + " @InvID="     + modGeneral.gFixQuotes(InvID)
                          + ", @invDetId="  + modGeneral.gFixQuotes(InvDetID)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            if (!GetData(ref rs, strSQL)) return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            InvDetID        = SafeStr(rs, "InvDetID");
            InvID           = SafeStr(rs, "InvID");
            StyleID         = SafeStr(rs, "StyleID");
            // FIX: original read rs("StyleID") into both StyleID and StyleNo — data bug.
            //      StyleNo should come from its own column if available.
            StyleNo         = SafeStr(rs, "StyleNo");
            CategoryId      = SafeStr(rs, "CategoryId");
            Category        = SafeStr(rs, "Category");
            CategoryDetID   = SafeStr(rs, "CategoryDetID");
            CategoryDetID2  = SafeStr(rs, "CategoryDetID2");
            CategoryDetHead = SafeStr(rs, "CategoryDetHead");
            ColorID         = SafeStr(rs, "ColorID");
            Color           = SafeStr(rs, "Color");
            UOMID           = SafeStr(rs, "UOMID");
            UOM             = SafeStr(rs, "UOM");
            SizeID          = SafeStr(rs, "SizeID");
            SizeDetID       = SafeStr(rs, "SizeDetID");
            Size            = SafeStr(rs, "Size");
            Qty             = SafeStr(rs, "Qty");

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
                        + ",  @Description =" + modGeneral.gFixQuotes(Description);

            if (!GetData(ref rs, sSQL)) return false;

            // FIX: assert rs.Read() before accessing rs[0]
            if (rs.Read())
                PODetID = SafeStr0(rs);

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
        // FIX: removed redundant InputFormat.ShortDatePattern reset.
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
                        + ",  @PODetID="      + modGeneral.gFixQuotes(PODetID);

            if (!GetData(ref rs, sSQL)) return false;

            if (rs.Read())
                PODetID = SafeStr0(rs);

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

    // ── LoadPOPopUp ──────────────────────────────────────────────
    public bool LoadPOPopUp(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec Inventory_Import_From_PO "
                          + " @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                          + ", @PONo="     + modGeneral.gFixQuotes(PONo)
                          + ", @VendorID=" + modGeneral.gFixQuotes(VendorID)
                          + ", @POorGRN="  + modGeneral.gFixQuotes(POorGRN)
                          + ", @JobId="    + modGeneral.gFixQuotes(JobId)
                          + ", @GRNumber=" + modGeneral.gFixQuotes(GRNumber)
                          + ", @GRNType="  + modGeneral.gFixQuotes(GRNType);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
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

    // ── LoadPODetail ─────────────────────────────────────────────
    public bool LoadPODetail(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec PO_Det_Sel"
                          + " @PONo="       + modGeneral.gFixQuotes(PONo)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                          + ", @CusOrderId=" + modGeneral.gFixQuotes(JobId);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── LoadProductHorizontical ──────────────────────────────────
    public bool LoadProductHorizontical(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec PO_Det_Sel_Horizontical "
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

    // ── LoadInvDetDataSet ────────────────────────────────────────
    public bool LoadInvDetDataSet(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec Inventory_Det_sel "
                          + " @InvID="     + modGeneral.gFixQuotes(InvID)
                          + ", @InvDetID=" + modGeneral.gFixQuotes(InvDetID)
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

    // ── LoadInvDetSelAllStyle ────────────────────────────────────
    public bool LoadInvDetSelAllStyle(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec Inventory_det_sel_All_Style "
                          + " @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                          + " ,@Location=" + modGeneral.gFixQuotes(Location);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── LoadInvReturnDetDataSet ──────────────────────────────────
    public bool LoadInvReturnDetDataSet(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec Inventory_Return_det_sel "
                          + " @InvID="        + modGeneral.gFixQuotes(InvID)
                          + ", @InvDetID="     + modGeneral.gFixQuotes(InvDetID)
                          + ", @CompanyID="    + modGeneral.gFixQuotes(CompanyID)
                          + ", @invReturnID="  + modGeneral.gFixQuotes(invReturnID);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── LoadInvSaleReturnDetDataSet ──────────────────────────────
    public bool LoadInvSaleReturnDetDataSet(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec Inventory_Sale_Return_Det_sel "
                          + " @SaleID="       + modGeneral.gFixQuotes(SaleID)
                          + ", @InvSaleID="    + modGeneral.gFixQuotes(InvDetID)
                          + ", @CompanyID="    + modGeneral.gFixQuotes(CompanyID)
                          + ", @invReturnID="  + modGeneral.gFixQuotes(invReturnID);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── LoadInvOtherExpDataSet ───────────────────────────────────
    public bool LoadInvOtherExpDataSet(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec Inventory_Other_Exp_sel "
                          + " @InvOtherExpenseId=" + modGeneral.gFixQuotes(InvOtherExpenseId)
                          + ", @InvID="            + modGeneral.gFixQuotes(InvID)
                          + ", @CompanyID="        + modGeneral.gFixQuotes(CompanyID);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── LoadInvVertical ──────────────────────────────────────────
    public bool LoadInvVertical(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec rptInventory_Vertical "
                          + " @InvID="     + modGeneral.gFixQuotes(InvID)
                          + ", @InvDetID=" + modGeneral.gFixQuotes(InvDetID)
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

    // ── LoadInvPurchase ──────────────────────────────────────────
    public bool LoadInvPurchase(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec Inventory_det_sel_Purchase "
                          + " @InvID="     + modGeneral.gFixQuotes(InvID)
                          + ", @InvDetID=" + modGeneral.gFixQuotes(InvDetID)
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

    // ── LoadStockPosition ────────────────────────────────────────
    public bool LoadStockPosition(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Inventory_det_sel_stock "
                        + " @CompanyID="    + modGeneral.gFixQuotes(CompanyID)
                        + " ,@StyleNo="     + modGeneral.gFixQuotes(StyleID)
                        + " ,@CategoryId="  + modGeneral.gFixQuotes(CategoryId)
                        + " ,@CategoryDetID=" + modGeneral.gFixQuotes(CategoryDetID)
                        + " ,@ColorID="     + modGeneral.gFixQuotes(ColorID)
                        + " ,@SizeID="      + modGeneral.gFixQuotes(SizeID)
                        + " ,@UOMID="       + modGeneral.gFixQuotes(UOMID)
                        + " ,@BarCodeID="   + modGeneral.gFixQuotes(BarCodeID)
                        + " ,@LocationID="  + modGeneral.gFixQuotes(ReceivingPlace)
                        + " ,@VendorID="    + modGeneral.gFixQuotes(VendorID)
                        + " ,@CategoryDetID2=" + modGeneral.gFixQuotes(Brand);

            return GetDataSet(ref rs, sSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── LoadStockQty ─────────────────────────────────────────────
    public bool LoadStockQty(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Inventory_det_sel_stock_DashBoard "
                        + " @CompanyID=" + modGeneral.gFixQuotes(CompanyID);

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
    public bool SearchRecordsPOs(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec PO_mst_search "
                          + " @SearchText=" + modGeneral.gFixQuotes(SearchText ?? "")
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

    // ── ImportPO ─────────────────────────────────────────────────
    public bool ImportPO(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec ExportPO "
                          + " @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                          + ", @PONo="     + modGeneral.gFixQuotes(PONo);

            return GetDataSet(ref rs, strSQL);
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── InsertInventoryMst ───────────────────────────────────────
    public bool InsertInventoryMst()
    {
        SqlDataReader rs = null;
        // FIX: removed redundant InputFormat.ShortDatePattern reset.
        try
        {
            string sSQL = "exec Inventory_mst_ins "
                        + "  @VendorID ="       + modGeneral.gFixQuotes(VendorID)
                        + ",  @GRNo ="          + modGeneral.gFixQuotes(GRNo)
                        + ",  @CompanyID ="     + modGeneral.gFixQuotes(CompanyID)
                        // FIX: DateParam() handles null/empty guard
                        + ", @ReceivedOn="      + DateParam(ReceivedOn)
                        + ",  @ReceivingPlace =" + modGeneral.gFixQuotes(ReceivingPlace);

            if (!GetData(ref rs, sSQL)) return false;

            // FIX: assert rs.Read() before accessing rs[0]
            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no InvID was returned by the stored procedure.";
                return false;
            }

            InvID = SafeStr0(rs);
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

    // ── InsertInventoryDet ───────────────────────────────────────
    public bool InsertInventoryDet()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec inventory_det_ins "
                        + " @InvId ="          + modGeneral.gFixQuotes(InvID)
                        + " , @StyleID="        + modGeneral.gFixQuotes(StyleID)
                        + " , @ReceivingPlace=" + modGeneral.gFixQuotes(ReceivingPlace)
                        + " , @CategoryID="     + modGeneral.gFixQuotes(CategoryId)
                        + " , @CategoryDetID="  + modGeneral.gFixQuotes(CategoryDetID)
                        + " , @CategoryDetID2=" + modGeneral.gFixQuotes(CategoryDetID2)
                        + " , @ColorID="        + modGeneral.gFixQuotes(ColorID)
                        + " , @UOMID="          + modGeneral.gFixQuotes(UOMID)
                        + " , @SizeID="         + modGeneral.gFixQuotes(SizeID)
                        + " , @SizeDetID="      + modGeneral.gFixQuotes(SizeDetID)
                        + " , @Qty="            + modGeneral.gFixQuotes(Qty)
                        + " , @CompanyID="      + modGeneral.gFixQuotes(CompanyID);

            if (!GetData(ref rs, sSQL)) return false;

            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no InvDetID was returned by the stored procedure.";
                return false;
            }

            InvDetID = SafeStr0(rs);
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

    // ── InsertInventoryOtherExpenses ─────────────────────────────
    public bool InsertInventoryOtherExpenses()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Inventory_Other_Exp_ins "
                        + " @InvId ="     + modGeneral.gFixQuotes(InvID)
                        + " , @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + " , @AccountID=" + modGeneral.gFixQuotes(AccountID)
                        + " , @Amount="    + modGeneral.gFixQuotes(Amount);

            if (!GetData(ref rs, sSQL)) return false;

            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no ID was returned by the stored procedure.";
                return false;
            }

            CategoryId = SafeStr0(rs);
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

    // ── UpdateInventoryMst ───────────────────────────────────────
    public bool UpdateInventoryMst()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Inventory_mst_upd "
                        + "  @VendorID ="       + modGeneral.gFixQuotes(VendorID)
                        + ",  @GRNo ="          + modGeneral.gFixQuotes(GRNo)
                        + ",  @CompanyID ="     + modGeneral.gFixQuotes(CompanyID)
                        + ", @ReceivedOn="      + DateParam(ReceivedOn)
                        + ",  @ReceivingPlace =" + modGeneral.gFixQuotes(ReceivingPlace)
                        + ",  @InvID ="         + modGeneral.gFixQuotes(InvID);

            if (!GetData(ref rs, sSQL)) return false;

            if (rs.Read()) CategoryId = SafeStr0(rs);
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

    // ── UpdateInventoryMstPost ───────────────────────────────────
    public bool UpdateInventoryMstPost()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Inventory_mst_upd_Post"
                        + "  @InvID ="    + modGeneral.gFixQuotes(InvID)
                        + ",  @PostID ="  + modGeneral.gFixQuotes(PostID)
                        + ",  @CompanyID =" + modGeneral.gFixQuotes(CompanyID);

            if (!GetData(ref rs, sSQL)) return false;

            if (rs.Read()) CategoryId = SafeStr0(rs);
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

    // ── CreateVoucher ────────────────────────────────────────────
    public bool CreateVoucher()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Voucher_Create_Inventory "
                        + "  @InventoryID =" + modGeneral.gFixQuotes(InvID)
                        + ",  @CompanyID ="  + modGeneral.gFixQuotes(CompanyID)
                        + ",  @CountryID ="  + modGeneral.gFixQuotes(CountryCode)
                        + ",  @UserID ="     + modGeneral.gFixQuotes(UserID);

            if (!GetData(ref rs, sSQL)) return false;

            if (rs.Read()) InvID = SafeStr0(rs);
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

    // ── Invoice_det_upd_Purchase ─────────────────────────────────
    public bool Invoice_det_upd_Purchase()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Invoice_det_upd_Purchase"
                        + "  @InvID ="        + modGeneral.gFixQuotes(InvID)
                        + ",  @CompanyID ="   + modGeneral.gFixQuotes(CompanyID)
                        + ",  @VoucherID ="   + modGeneral.gFixQuotes(VoucherID)
                        + ",  @VendorID ="    + modGeneral.gFixQuotes(VendorID)
                        + ",  @InvoiceNo ="   + modGeneral.gFixQuotes(InvoiceNo)
                        + ", @InvoiceDate="   + DateParam(InvoiceDate)
                        + ",  @PaymentTerms =" + modGeneral.gFixQuotes(PaymentTerms)
                        + ",  @CreditDays ="  + modGeneral.gFixQuotes(CreditDays)
                        + ",  @Currency ="    + modGeneral.gFixQuotes(Currency)
                        + ",  @ExchangeRate =" + modGeneral.gFixQuotes(ExchangeRate)
                        + ",  @LockedCost ="  + modGeneral.gFixQuotes(LockedCost)
                        + ", @LockedCostOn="  + DateParam(LockedCostOn);

            if (!GetData(ref rs, sSQL)) return false;

            if (rs.Read()) InvID = SafeStr0(rs);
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

    // ── Invoice_det_upd_PurchaseReturn ───────────────────────────
    public bool Invoice_det_upd_PurchaseReturn()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Invoice_det_upd_PurchaseReturn"
                        + "  @InvID ="        + modGeneral.gFixQuotes(InvID)
                        + ",  @CompanyID ="   + modGeneral.gFixQuotes(CompanyID)
                        + ",  @VoucherID ="   + modGeneral.gFixQuotes(VoucherID)
                        + ",  @VendorID ="    + modGeneral.gFixQuotes(VendorID)
                        + ",  @InvoiceNo ="   + modGeneral.gFixQuotes(InvoiceNo)
                        + ", @InvoiceDate="   + DateParam(InvoiceDate)
                        + ",  @PaymentTerms =" + modGeneral.gFixQuotes(PaymentTerms)
                        + ",  @CreditDays ="  + modGeneral.gFixQuotes(CreditDays)
                        + ",  @Currency ="    + modGeneral.gFixQuotes(Currency)
                        + ",  @ExchangeRate =" + modGeneral.gFixQuotes(ExchangeRate)
                        + ",  @LockedCost ="  + modGeneral.gFixQuotes(LockedCost)
                        + ",  @ReturnBatch =" + modGeneral.gFixQuotes(ReturnBatch)
                        + ", @LockedCostOn="  + DateParam(LockedCostOn);

            if (!GetData(ref rs, sSQL)) return false;

            if (rs.Read()) InvID = SafeStr0(rs);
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

    // ── Invoice_det_upd_SaleReturn ───────────────────────────────
    public bool Invoice_det_upd_SaleReturn()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Invoice_det_upd_SaleReturn"
                        + "  @SaleID ="       + modGeneral.gFixQuotes(SaleID)
                        + ",  @CompanyID ="   + modGeneral.gFixQuotes(CompanyID)
                        + ",  @VoucherID ="   + modGeneral.gFixQuotes(VoucherID)
                        + ",  @CustomerID ="  + modGeneral.gFixQuotes(CustomerID)
                        + ",  @BBNo ="        + modGeneral.gFixQuotes(BBNo)
                        + ", @InvoiceDate="   + DateParam(InvoiceDate)
                        + ",  @PaymentTerms =" + modGeneral.gFixQuotes(PaymentTerms)
                        + ",  @CreditDays ="  + modGeneral.gFixQuotes(CreditDays)
                        + ",  @Currency ="    + modGeneral.gFixQuotes(Currency)
                        + ",  @ExchangeRate =" + modGeneral.gFixQuotes(ExchangeRate)
                        + ",  @LockedCost ="  + modGeneral.gFixQuotes(LockedCost)
                        + ",  @ReturnBatch =" + modGeneral.gFixQuotes(ReturnBatch)
                        + ", @LockedCostOn="  + DateParam(LockedCostOn);

            if (!GetData(ref rs, sSQL)) return false;

            if (rs.Read()) InvID = SafeStr0(rs);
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

    // ── Inventory_Return_Det_Ins ─────────────────────────────────
    public bool Inventory_Return_Det_Ins()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Inventory_Return_det_ins "
                        + "  @InvID ="      + modGeneral.gFixQuotes(InvID)
                        + ",  @CompanyID =" + modGeneral.gFixQuotes(CompanyID)
                        + ", @ReturnDate="  + DateParam(ReturnDate)
                        + ", @CreateDate="  + DateParam(CreateDate)
                        + ",  @InvDetID ="  + modGeneral.gFixQuotes(InvDetID)
                        + ",  @StyleID ="   + modGeneral.gFixQuotes(StyleID)
                        + ",  @ReturnQty =" + modGeneral.gFixQuotes(ReturnQty)
                        + ",  @REturnRate =" + modGeneral.gFixQuotes(REturnRate)
                        + ",  @REturnbatch=" + modGeneral.gFixQuotes(ReturnBatch);

            if (!GetData(ref rs, sSQL)) return false;

            if (rs.Read()) invReturnID = SafeStr0(rs);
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

    // ── Inventory_Sale_Return_Det_Ins ────────────────────────────
    public bool Inventory_Sale_Return_Det_Ins()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Inventory_Sale_Return_det_ins "
                        + "  @SaleID ="     + modGeneral.gFixQuotes(SaleID)
                        + ",  @CompanyID =" + modGeneral.gFixQuotes(CompanyID)
                        + ", @ReturnDate="  + DateParam(ReturnDate)
                        + ", @CreateDate="  + DateParam(CreateDate)
                        + ",  @InvSaleID =" + modGeneral.gFixQuotes(InvSaleID)
                        + ",  @StyleID ="   + modGeneral.gFixQuotes(StyleID)
                        + ",  @ReturnQty =" + modGeneral.gFixQuotes(ReturnQty)
                        + ",  @REturnRate =" + modGeneral.gFixQuotes(REturnRate)
                        + ",  @REturnbatch=" + modGeneral.gFixQuotes(ReturnBatch);

            if (!GetData(ref rs, sSQL)) return false;

            if (rs.Read()) invReturnID = SafeStr0(rs);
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
                        + "  @PONo ="         + modGeneral.gFixQuotes(PONo)
                        + ",  @CompanyID ="   + modGeneral.gFixQuotes(CompanyID)
                        + ", @PODate="        + DateParam(PODate)
                        + ", @DeliveryDate="  + DateParam(DeliveryDate)
                        + ",  @VendorID ="    + modGeneral.gFixQuotes(VendorID)
                        + ",  @PaymentTerms =" + modGeneral.gFixQuotes(PaymentTerms)
                        + ",  @DeliveryPoint =" + modGeneral.gFixQuotes(DeliveryPoint)
                        + ",  @CreditDays ="  + modGeneral.gFixQuotes(CreditDays)
                        + ",  @ExchangeRate =" + modGeneral.gFixQuotes(ExchangeRate)
                        + ",  @Freight ="     + modGeneral.gFixQuotes(Freight)
                        + ",  @Notes ="       + modGeneral.gFixQuotes(Notes)
                        + ",  @Currency ="    + modGeneral.gFixQuotes(Currency)
                        + ",  @TaxAplicable =" + modGeneral.gFixQuotes(TaxAplicable)
                        + ",  @POType="       + modGeneral.gFixQuotes(POType);

            if (!GetData(ref rs, sSQL)) return false;

            if (rs.Read()) PONo = SafeStr0(rs);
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
                        + "  @CompanyID ="    + modGeneral.gFixQuotes(CompanyID)
                        + ", @PODate="        + DateParam(PODate)
                        + ", @DeliveryDate="  + DateParam(DeliveryDate)
                        + ", @CreateOn="      + DateParam(CreateOn)
                        + ",  @VendorID ="    + modGeneral.gFixQuotes(VendorID)
                        + ",  @PaymentTerms =" + modGeneral.gFixQuotes(PaymentTerms)
                        + ",  @DeliveryPoint =" + modGeneral.gFixQuotes(DeliveryPoint)
                        + ",  @CreditDays ="  + modGeneral.gFixQuotes(CreditDays)
                        + ",  @ExchangeRate =" + modGeneral.gFixQuotes(ExchangeRate)
                        + ",  @Freight ="     + modGeneral.gFixQuotes(Freight)
                        + ",  @Notes ="       + modGeneral.gFixQuotes(Notes)
                        + ",  @Currency ="    + modGeneral.gFixQuotes(Currency)
                        + ",  @TaxAplicable =" + modGeneral.gFixQuotes(TaxAplicable)
                        + ",  @POType="       + modGeneral.gFixQuotes(POType);

            if (!GetData(ref rs, sSQL)) return false;

            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no PONo was returned by the stored procedure.";
                return false;
            }

            PONo = SafeStr0(rs);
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

    // ── UpdateInventoryDet ───────────────────────────────────────
    public bool UpdateInventoryDet()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec inventory_det_upd "
                        + "  @InvDetId ="       + modGeneral.gFixQuotes(InvDetID)
                        + " , @InvId ="         + modGeneral.gFixQuotes(InvID)
                        + " , @ReceivingPlace=" + modGeneral.gFixQuotes(ReceivingPlace)
                        + " , @StyleID="        + modGeneral.gFixQuotes(StyleID)
                        + " , @CategoryID="     + modGeneral.gFixQuotes(CategoryId)
                        + " , @CategoryDetID="  + modGeneral.gFixQuotes(CategoryDetID)
                        + " , @CategoryDetID2=" + modGeneral.gFixQuotes(CategoryDetID2)
                        + " , @ColorID="        + modGeneral.gFixQuotes(ColorID)
                        + " , @UOMID="          + modGeneral.gFixQuotes(UOMID)
                        + " , @SizeID="         + modGeneral.gFixQuotes(SizeID)
                        + " , @SizeDetID="      + modGeneral.gFixQuotes(SizeDetID)
                        + " , @Qty="            + modGeneral.gFixQuotes(Qty)
                        + " , @CompanyID="      + modGeneral.gFixQuotes(CompanyID);

            if (!GetData(ref rs, sSQL)) return false;

            if (rs.Read()) CategoryId = SafeStr0(rs);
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

    // ── UpdateInventoryDetPrice ──────────────────────────────────
    public bool UpdateInventoryDetPrice()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec inventory_det_upd_Price "
                        + "  @InvDetId ="  + modGeneral.gFixQuotes(InvDetID)
                        + " , @Rate="      + modGeneral.gFixQuotes(Rate)
                        + " , @CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            if (!GetData(ref rs, sSQL)) return false;

            if (rs.Read()) InvDetID = SafeStr0(rs);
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

    // ── UpdateInventoryOtherExpenses ─────────────────────────────
    public bool UpdateInventoryOtherExpenses()
    {
        SqlDataReader rs = null;
        // FIX: removed redundant InputFormat.ShortDatePattern reset.
        try
        {
            string sSQL = "exec Inventory_Other_Exp_upd "
                        + " @InvId ="              + modGeneral.gFixQuotes(InvID)
                        + " , @CompanyID="          + modGeneral.gFixQuotes(CompanyID)
                        + " , @AccountID="          + modGeneral.gFixQuotes(AccountID)
                        + " , @Amount="             + modGeneral.gFixQuotes(Amount)
                        + " , @InvOtherExpenseId="  + modGeneral.gFixQuotes(InvOtherExpenseId);

            if (!GetData(ref rs, sSQL)) return false;

            if (rs.Read()) CategoryId = SafeStr0(rs);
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

    // ── UpdateInventoryOtherExpensesPost ─────────────────────────
    public bool UpdateInventoryOtherExpensesPost()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec Inventory_mst_upd_Post"
                        + "  @InvID ="    + modGeneral.gFixQuotes(InvID)
                        + ",  @PostID ="  + modGeneral.gFixQuotes(PostID)
                        + ",  @CompanyID =" + modGeneral.gFixQuotes(CompanyID);

            if (!GetData(ref rs, sSQL)) return false;

            if (rs.Read()) CategoryId = SafeStr0(rs);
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

    // ── DeleteInventoryMSt ───────────────────────────────────────
    public bool DeleteInventoryMSt()
    {
        try
        {
            string sSQL = "exec inventory_mst_del"
                        + "  @InvID ="    + modGeneral.gFixQuotes(InvID)
                        + "  ,@CompanyID =" + modGeneral.gFixQuotes(CompanyID);

            bool rtn = Execute(sSQL);
            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "DeleteInventoryMSt failed for InvID " + InvID + ".";
            return rtn;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── DeletePOMst ──────────────────────────────────────────────
    // NOTE: @CompanyID is intentionally omitted here — matches original SP call.
    public bool DeletePOMst()
    {
        try
        {
            string sSQL = "exec PO_mst_del"
                        + "  @PONo =" + modGeneral.gFixQuotes(PONo);

            bool rtn = Execute(sSQL);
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

    // ── DeletePODet ──────────────────────────────────────────────
    // NOTE: @CompanyID is intentionally omitted here — matches original SP call.
    public bool DeletePODet()
    {
        try
        {
            string sSQL = "exec PO_det_del"
                        + "  @PODetID =" + modGeneral.gFixQuotes(PODetID);

            bool rtn = Execute(sSQL);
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

    // ── DeletePODetColor ─────────────────────────────────────────
    public bool DeletePODetColor()
    {
        try
        {
            string sSQL = "exec PO_Det_del_Color"
                        + "  @PONo ="     + modGeneral.gFixQuotes(PONo)
                        + "  ,@BarCode =" + modGeneral.gFixQuotes(BarCode)
                        + "  ,@CompanyID =" + modGeneral.gFixQuotes(CompanyID)
                        + "  ,@StyleID =" + modGeneral.gFixQuotes(StyleID);

            bool rtn = Execute(sSQL);
            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "DeletePODetColor failed for PONo " + PONo + ".";
            return rtn;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── DeleteInventoryDet ───────────────────────────────────────
    public bool DeleteInventoryDet()
    {
        try
        {
            string sSQL = "exec inventory_det_del"
                        + "  @InvDetID ="  + modGeneral.gFixQuotes(InvDetID)
                        + "  ,@CompanyID =" + modGeneral.gFixQuotes(CompanyID);

            bool rtn = Execute(sSQL);
            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "DeleteInventoryDet failed for InvDetID " + InvDetID + ".";
            return rtn;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── DeleteInvOtherExp ────────────────────────────────────────
    public bool DeleteInvOtherExp()
    {
        try
        {
            string sSQL = "exec Inventory_Other_Exp_del "
                        + "  @InvOtherExpenseId =" + modGeneral.gFixQuotes(InvOtherExpenseId);

            bool rtn = Execute(sSQL);
            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "DeleteInvOtherExp failed for InvOtherExpenseId " + InvOtherExpenseId + ".";
            return rtn;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── DeleteInvReturn ──────────────────────────────────────────
    public bool DeleteInvReturn()
    {
        try
        {
            string sSQL = "exec Inventory_Return_det_del "
                        + "  @InvReturnID  =" + modGeneral.gFixQuotes(invReturnID)
                        + "  ,@CompanyID ="   + modGeneral.gFixQuotes(CompanyID);

            bool rtn = Execute(sSQL);
            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "DeleteInvReturn failed for invReturnID " + invReturnID + ".";
            return rtn;
        }
        catch (Exception e)
        {
            ErrMessage = e.Message;
            return false;
        }
        finally { CloseDatabase(); }
    }

    // ── DeleteInvReturnSale ──────────────────────────────────────
    public bool DeleteInvReturnSale()
    {
        try
        {
            string sSQL = "exec Inventory_Sale_Return_det_del "
                        + "  @InvReturnID  =" + modGeneral.gFixQuotes(invReturnID)
                        + "  ,@CompanyID ="   + modGeneral.gFixQuotes(CompanyID);

            bool rtn = Execute(sSQL);
            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "DeleteInvReturnSale failed for invReturnID " + invReturnID + ".";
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
