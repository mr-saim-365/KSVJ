using System;
using System.Data;
using System.Data.SqlClient;

// =================================================================
//  clsmemberCategory - full CRUD, now that a management page needs it.
// =================================================================
public class clsmemberCategory : cls_Database
{
    public string CategoryID { get; set; }
    public string Category { get; set; }
    public string IsFeeStructure { get; set; }
    public string CreatedBy { get; set; }
    public string LastUpdateBy { get; set; }

    public clsmemberCategory() { }

    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    private static string SafeStr(SqlDataReader rs, int index)
    {
        return rs[index] == DBNull.Value ? "" : rs[index].ToString();
    }

    /// <summary>IsFeeStructure is a SQL bit column - ADO.NET returns bit
    /// columns as a C# bool, not a string, so a plain .ToString() would
    /// produce "True"/"False" instead of "1"/"0" (the same class of bug
    /// found and fixed in IsFatherMember/IsHusbandMember earlier).</summary>
    private static string SafeBit(SqlDataReader rs, string column)
    {
        object raw = rs[column];
        if (raw == DBNull.Value) return "0";
        if (raw is bool b) return b ? "1" : "0";
        return raw.ToString();
    }

    public bool LoadCategories(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_category_sel "
                        + " @CategoryID=" + modGeneral.gFixQuotes(CategoryID);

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

    public bool LoadCategory()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec sp_tb_member_category_sel "
                          + " @CategoryID=" + modGeneral.gFixQuotes(CategoryID);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            CategoryID = SafeStr(rs, "CategoryID");
            Category = SafeStr(rs, "Category");
            IsFeeStructure = SafeBit(rs, "IsFeeStructure");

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

    public bool InsertCategory()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_category_ins "
                        + " @Category=" + modGeneral.gFixQuotes(Category)
                        + ", @IsFeeStructure=" + modGeneral.gFixQuotes(IsFeeStructure)
                        + ", @CreatedBy=" + modGeneral.gFixQuotes(CreatedBy);

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no CategoryID was returned by the stored procedure.";
                return false;
            }

            CategoryID = SafeStr(rs, 0);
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

    public bool UpdateCategory()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_category_upd "
                        + " @CategoryID=" + modGeneral.gFixQuotes(CategoryID)
                        + ", @Category=" + modGeneral.gFixQuotes(Category)
                        + ", @IsFeeStructure=" + modGeneral.gFixQuotes(IsFeeStructure)
                        + ", @LastUpdateBy=" + modGeneral.gFixQuotes(LastUpdateBy);

            if (!GetData(ref rs, sSQL))
                return false;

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

    public bool DeleteCategory()
    {
        // refused when used; otherwise moved to the recycle bin (clsRecycleBin)
        var bin = new clsRecycleBin();
        if (bin.Remove("category", CategoryID)) return true;
        ErrMessage = bin.ErrMessage;
        return false;
    }
}