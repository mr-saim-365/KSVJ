using System;
using System.Data;
using System.Data.SqlClient;

public class clsInventoryItemDet : cls_Database
{
    public string SearchText { get; set; }
    public string CompanyId { get; set; }
    public string ItemId { get; set; }
    public string GroupItemId { get; set; }
    public string Item { get; set; }
    public string ShowHide { get; set; }
    public string AccountId { get; set; }
    public string TransCodeType { get; set; }
    public string NotEqual { get; set; }
    public string BalanceQty { get; set; }
    public string Greaterthan { get; set; }
    public string Lessthan { get; set; }
    public string DateFrom { get; set; }
    public string DateTo { get; set; }
    public string BranchId { get; set; }
    public string StockLocation { get; set; }
    public string ReportDate { get; set; }
    public string Tag { get; set; }
    public string POID { get; set; }
    public string LastSupplierId { get; set; }
    public string LastGRNId { get; set; }
    public string IsExists { get; set; }

    public clsInventoryItemDet() { }

    // ─── Helper ──────────────────────────────────────────────────────────────────

    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    // ─── Load ────────────────────────────────────────────────────────────────────

    public bool Load()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec sp_Inventory_Item_sel "
                          + " @ItemId=" + modGeneral.gFixQuotes(ItemId)
                          + ", @CompanyId=" + modGeneral.gFixQuotes(CompanyId)
                          + ", @GroupItemId=" + modGeneral.gFixQuotes(GroupItemId)
                          + ", @StockLocation=" + modGeneral.gFixQuotes(StockLocation);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
                return false;

            ItemId = SafeStr(rs, "ItemId");
            CompanyId = SafeStr(rs, "CompanyId");
            Item = SafeStr(rs, "Item");
            GroupItemId = SafeStr(rs, "GroupItemId");
            BalanceQty = SafeStr(rs, "BalanceQty");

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

    // ─── LoadBalanceQty ──────────────────────────────────────────────────────────

    public bool LoadBalanceQty()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec Inventory_Item_sel_balance "
                          + " @ItemId=" + modGeneral.gFixQuotes(ItemId)
                          + ", @CompanyId=" + modGeneral.gFixQuotes(CompanyId)
                          + ", @GroupItemId=" + modGeneral.gFixQuotes(GroupItemId)
                          + ", @StockLocation=" + modGeneral.gFixQuotes(StockLocation);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
                return false;

            BalanceQty = SafeStr(rs, "BalanceQty");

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

    // ─── LoadAllRecords ──────────────────────────────────────────────────────────

    public bool LoadAllRecords(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Inventory_Item_sel "
                        + " @ItemId=" + modGeneral.gFixQuotes(ItemId)
                        + ", @CompanyId=" + modGeneral.gFixQuotes(CompanyId)
                        + ", @GroupItemId=" + modGeneral.gFixQuotes(GroupItemId)
                        + ", @ShowHide=" + modGeneral.gFixQuotes(ShowHide);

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

    // ─── LoadAllRecordsDropDownOverAll ───────────────────────────────────────────

    public bool LoadAllRecordsDropDownOverAll(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Inventory_Item_sel_DropDownOverAll "
                        + " @ItemId=" + modGeneral.gFixQuotes(ItemId)
                        + ", @CompanyId=" + modGeneral.gFixQuotes(CompanyId)
                        + ", @GroupItemId=" + modGeneral.gFixQuotes(GroupItemId)
                        + ", @ShowHide=" + modGeneral.gFixQuotes(ShowHide)
                        + ", @TransCodeType=" + modGeneral.gFixQuotes(TransCodeType)
                        + ", @NotEqual=" + modGeneral.gFixQuotes(NotEqual);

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

    // ─── LoadAllRecordsDropDownLastWord ──────────────────────────────────────────

    public bool LoadAllRecordsDropDownLastWord(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Inventory_Item_sel_DropDown_LastWord "
                        + " @GroupItemId=" + modGeneral.gFixQuotes(GroupItemId);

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

    // ─── LoadAllRecordsDropDown ──────────────────────────────────────────────────

    public bool LoadAllRecordsDropDown(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Inventory_Item_sel_DropDown "
                        + " @ItemId=" + modGeneral.gFixQuotes(ItemId)
                        + ", @CompanyId=" + modGeneral.gFixQuotes(CompanyId)
                        + ", @GroupItemId=" + modGeneral.gFixQuotes(GroupItemId)
                        + ", @ShowHide=" + modGeneral.gFixQuotes(ShowHide)
                        + ", @TransCodeType=" + modGeneral.gFixQuotes(TransCodeType)
                        + ", @NotEqual=" + modGeneral.gFixQuotes(NotEqual)
                        + ", @Tag=" + modGeneral.gFixQuotes(Tag);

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

    // ─── LoadAllRecordsFabric ────────────────────────────────────────────────────

    public bool LoadAllRecordsFabric(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Inventory_Item_fabric_dropdown "
                        + " @CompanyId=" + modGeneral.gFixQuotes(CompanyId)
                        + " ,@ShowHide=" + modGeneral.gFixQuotes(ShowHide)
                        + " ,@GroupItemId=" + modGeneral.gFixQuotes(GroupItemId)
                        + " ,@LastSupplierId=" + modGeneral.gFixQuotes(LastSupplierId)
                        + " ,@LastGRNId=" + modGeneral.gFixQuotes(LastGRNId);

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

    // ─── LoadAllRecordsFabricGRN ─────────────────────────────────────────────────

    public bool LoadAllRecordsFabricGRN(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Inventory_Item_fabric_dropdownGRN "
                        + " @CompanyId=" + modGeneral.gFixQuotes(CompanyId)
                        + " ,@ShowHide=" + modGeneral.gFixQuotes(ShowHide)
                        + " ,@GroupItemId=" + modGeneral.gFixQuotes(GroupItemId)
                        + " ,@LastSupplierId=" + modGeneral.gFixQuotes(LastSupplierId)
                        + " ,@LastGRNId=" + modGeneral.gFixQuotes(LastGRNId);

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

    // ─── Add ────────────────────────────────────────────────────────────────────

    public bool Add()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_Inventory_Item_ins "
                        + " @GroupItemId =" + modGeneral.gFixQuotes(GroupItemId)
                        + ", @Item =" + modGeneral.gFixQuotes(Item)
                        + ", @CompanyId =" + modGeneral.gFixQuotes(CompanyId);

            if (!GetData(ref rs, sSQL))
                return false;

            // FIX: assert Read() succeeded before accessing rs[0]
            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no ItemId was returned by the stored procedure.";
                return false;
            }

            ItemId = rs[0] == DBNull.Value ? "" : rs[0].ToString();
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

    // ─── Save ────────────────────────────────────────────────────────────────────

    public bool Save()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_Inventory_Item_upd "
                        + " @ItemId =" + modGeneral.gFixQuotes(ItemId)
                        + ", @GroupItemId=" + modGeneral.gFixQuotes(GroupItemId)
                        + ", @Item =" + modGeneral.gFixQuotes(Item)
                        + ", @CompanyId =" + modGeneral.gFixQuotes(CompanyId);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read() && rs[0] != DBNull.Value)
                ItemId = rs[0].ToString();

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

    // ─── Delete ──────────────────────────────────────────────────────────────────

    public bool Delete()
    {
        try
        {
            string sSQL = "exec sp_Inventory_Item_del "
                        + "  @ItemId =" + modGeneral.gFixQuotes(ItemId);

            bool rtn = Execute(sSQL);

            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "Delete failed for ItemId " + ItemId + ".";

            return rtn;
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

    // ─── LoadGeneralItemStockPosition ────────────────────────────────────────────

    public bool LoadGeneralItemStockPosition(ref DataSet rs)
    {
        try
        {
            string strSQL = "exec sp_Inventory_Item_Stock_Position  "
                          + " @ItemId=" + modGeneral.gFixQuotes(ItemId)
                          + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                          + " ,@GroupItemId=" + modGeneral.gFixQuotes(GroupItemId)
                          + " ,@ShowHide=" + modGeneral.gFixQuotes(ShowHide)
                          + " ,@Greaterthan=" + modGeneral.gFixQuotes(Greaterthan)
                          + " ,@Lessthan=" + modGeneral.gFixQuotes(Lessthan);

            return GetDataSet(ref rs, strSQL);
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