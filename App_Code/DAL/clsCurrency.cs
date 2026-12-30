using System;
using System.Data;
using System.Data.SqlClient;
using System.Web.UI.WebControls;

public class clsCurrency : cls_Database
{
    public string CurrencyID { get; set; }
    public string CurrencyCode { get; set; }
    public string CurrencyName { get; set; }
    public string Symbol { get; set; }
    public string IsBaseCurrency { get; set; }
    public string IsActive { get; set; }
    public string CreatedDate { get; set; }
    public string CreatedBy { get; set; }
    public string ModifiedDate { get; set; }
    public string ModifiedBy { get; set; }

    public clsCurrency() { }

    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    public bool Load()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec Currency_Mst_sel "
                          + " @CurrencyID=" + modGeneral.gFixQuotes(CurrencyID);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            CurrencyID = SafeStr(rs, "CurrencyID");
            CurrencyCode = SafeStr(rs, "CurrencyCode");
            CurrencyName = SafeStr(rs, "CurrencyName");
            Symbol = SafeStr(rs, "Symbol");
            IsBaseCurrency = SafeStr(rs, "IsBaseCurrency");
            IsActive = SafeStr(rs, "IsActive");
            CreatedBy = SafeStr(rs, "CreatedBy");
            ModifiedBy = SafeStr(rs, "ModifiedBy");

            object createdRaw = rs["CreatedDate"];
            if (createdRaw != DBNull.Value && DateTime.TryParse(createdRaw.ToString(), out DateTime cd))
                CreatedDate = cd.ToString(modGeneral.LONGDATEFORMATDISPLAY);
            else
                CreatedDate = "";

            object modifiedRaw = rs["ModifiedDate"];
            if (modifiedRaw != DBNull.Value && DateTime.TryParse(modifiedRaw.ToString(), out DateTime md))
                ModifiedDate = md.ToString(modGeneral.LONGDATEFORMATDISPLAY);
            else
                ModifiedDate = "";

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

    public bool LoadAllRecords(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Currency_Mst_sel "
                        + " @CurrencyID=" + modGeneral.gFixQuotes(CurrencyID);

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
    /// Populates a DropDownList with ACTIVE currencies only, matching
    /// Currency_Mst_sel_dropdown's own WHERE IsActive = 1 filter.
    ///
    /// useCurrencyIdAsValue controls what the dropdown's Value is bound to:
    ///   false (default) = CurrencyCode text - use this where the target column
    ///                      stores the code itself (e.g. CountryMaster.CurrencyCode, varchar).
    ///   true             = CurrencyID int - use this where the target column is a
    ///                      real numeric FK to Currency_Mst (e.g. Company_mst.CurrencyId, int).
    /// </summary>
    public bool FillDropDownCurrency(ref DropDownList objList, string title = "Select Currency", bool useCurrencyIdAsValue = false)
    {
        DataSet ds = new DataSet();

        try
        {
            string sSQL = "exec Currency_Mst_sel_dropdown";

            if (!GetDataSet(ref ds, sSQL))
                return false;

            if (ds.Tables.Count > 0 && !ds.Tables[0].Columns.Contains("DisplayText"))
            {
                ds.Tables[0].Columns.Add("DisplayText", typeof(string));
                foreach (DataRow row in ds.Tables[0].Rows)
                {
                    row["DisplayText"] = row["CurrencyCode"] + " - " + row["CurrencyName"];
                }
            }

            string valueColumn = useCurrencyIdAsValue ? "CurrencyID" : "CurrencyCode";
            modGeneral.PopulateDropDown(ds, objList, valueColumn, "DisplayText", title, modGeneral.SortMode.ByTextAsc);

            return true;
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

    public bool Add()
    {
        SqlDataReader rs = null;
        try
        {
            // Currency_Mst_ins requires @NewID as a mandatory OUTPUT parameter (no default),
            // so it must be declared in the same batch even though we don't need to read it
            // back separately here - the SP already returns the new ID via its own internal
            // "SELECT @NewID AS CurrencyID;", which is what rs.Read() below picks up.
            string sSQL = "DECLARE @dummyNewID INT; "
                        + "EXEC Currency_Mst_ins "
                        + " @CurrencyCode=" + modGeneral.gFixQuotes(CurrencyCode)
                        + ",@CurrencyName=" + modGeneral.gFixQuotes(CurrencyName)
                        + ",@Symbol=" + modGeneral.gFixQuotes(Symbol)
                        + ",@IsBaseCurrency=" + modGeneral.gFixQuotes(IsBaseCurrency)
                        + ",@CreatedBy=" + modGeneral.gFixQuotes(CreatedBy)
                        + ",@NewID=@dummyNewID OUTPUT;";

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no CurrencyID was returned by the stored procedure.";
                return false;
            }

            CurrencyID = rs[0] == DBNull.Value ? "" : rs[0].ToString();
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
        try
        {
            string sSQL = "exec Currency_Mst_upd "
                        + " @CurrencyID=" + modGeneral.gFixQuotes(CurrencyID)
                        + ",@CurrencyCode=" + modGeneral.gFixQuotes(CurrencyCode)
                        + ",@CurrencyName=" + modGeneral.gFixQuotes(CurrencyName)
                        + ",@Symbol=" + modGeneral.gFixQuotes(Symbol)
                        + ",@IsBaseCurrency=" + modGeneral.gFixQuotes(IsBaseCurrency)
                        + ",@IsActive=" + modGeneral.gFixQuotes(IsActive)
                        + ",@ModifiedBy=" + modGeneral.gFixQuotes(ModifiedBy);

            bool rtn = Execute(sSQL);

            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "Update failed for CurrencyId " + CurrencyID + ".";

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

    /// <summary>Soft delete - sets IsActive = 0, matching Currency_Mst_del's own design.</summary>
    public bool Delete()
    {
        try
        {
            string sSQL = "exec Currency_Mst_del "
                        + " @CurrencyID=" + modGeneral.gFixQuotes(CurrencyID)
                        + ",@ModifiedBy=" + modGeneral.gFixQuotes(ModifiedBy);

            bool rtn = Execute(sSQL);

            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "Delete failed for CurrencyId " + CurrencyID + ".";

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
}
