using System;
using System.Collections.Generic;
using System.Data;

// Double Posted Vouchers (Admin/VoucherDoublePostCheck.aspx): PV / RV / JV whose ledger (Account_Transaction) holds the
// same line more than once (Post / Save & Lock clicked twice). The page calls this class, the class calls the stored
// procedures (SQL/voucher_double_post.sql):
//   sp_Voucher_DoublePost_List     vouchers of a period with repeated ledger lines + vouchers posted without ledger lines
//   sp_Voucher_DoublePost_Preview  the ledger lines of the chosen vouchers: Keep / Remove (repeated copy)
//   sp_Voucher_DoublePost_Fix      removes the repeated copies (saved in Account_Transaction_DoublePost_Bak first)
public class clsVoucherDoublePost : cls_Database
{
    public string CompanyID { get; set; }
    public string DateFrom { get; set; }         // yyyy-MM-dd
    public string DateTo { get; set; }           // yyyy-MM-dd
    public string VoucherType { get; set; }      // PV | RV | JV, empty = all
    public string UserId { get; set; }

    // "1,2,3" - only whole numbers are kept
    public static string IdList(IEnumerable<string> ids)
    {
        var list = new List<string>();
        foreach (string id in ids)
        {
            long n;
            if (long.TryParse((id ?? "").Trim(), out n) && n > 0)
                list.Add(n.ToString());
        }
        return string.Join(",", list.ToArray());
    }

    private bool Run(ref DataSet ds, string sql)
    {
        try { return GetDataSet(ref ds, sql); }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool List(ref DataSet ds)
    {
        return Run(ref ds, "exec sp_Voucher_DoublePost_List"
            + " @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
            + ",@DateFrom=" + modGeneral.gFixQuotes(DateFrom)
            + ",@DateTo=" + modGeneral.gFixQuotes(DateTo)
            + ",@VoucherType=" + modGeneral.gFixQuotes(VoucherType));
    }

    public bool Preview(string voucherIds, ref DataSet ds)
    {
        return Run(ref ds, "exec sp_Voucher_DoublePost_Preview"
            + " @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
            + ",@VoucherIds=" + modGeneral.gFixQuotes(voucherIds));
    }

    public bool Fix(string voucherIds, ref DataSet ds)
    {
        return Run(ref ds, "exec sp_Voucher_DoublePost_Fix"
            + " @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
            + ",@VoucherIds=" + modGeneral.gFixQuotes(voucherIds)
            + ",@UserId=" + modGeneral.gFixQuotes(UserId));
    }
}
