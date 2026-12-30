using System;
using System.Data;
using System.Data.SqlClient;

// The bank account the members pay into (Setup -> Member -> Online Payment Setup),
// one per company. Acknowledging an online payment debits this account.
// Page -> clsOnlinePaymentSetting -> sp_OnlinePaymentSetting_*  (SQL\member_online_payment.sql)
public class clsOnlinePaymentSetting : cls_Database
{
    public string CompanyID { get; set; }

    // AccountID in the chart of accounts; empty until it is set
    public string DebitAccountID { get; set; }

    // title of that account in the chart of accounts, as it is in Account_Master1
    public string DebitAccountTitle { get; set; }

    public string UpdatedOn { get; set; }

    public clsOnlinePaymentSetting() { }


    // Loads the company's setting. True also when none is set yet
    // (DebitAccountID stays empty); false only when the database call failed.
    public bool Load()
    {
        SqlDataReader rs = null;
        try
        {
            DebitAccountID = "";
            DebitAccountTitle = "";
            UpdatedOn = "";

            if (!GetData(ref rs, "exec sp_OnlinePaymentSetting_sel @CompanyID =" + modGeneral.gFixQuotes(CompanyID)))
                return false;

            if (rs.Read())
            {
                DebitAccountID = Convert.ToString(rs["DebitAccountID"]);

                // the procedure not updated yet (SQL\member_online_payment.sql) has no title column
                for (int i = 0; i < rs.FieldCount; i++)
                {
                    if (string.Equals(rs.GetName(i), "DebitAccountTitle", StringComparison.OrdinalIgnoreCase))
                        DebitAccountTitle = Convert.ToString(rs[i]);
                }

                UpdatedOn = rs["UpdatedOn"] == DBNull.Value
                    ? ""
                    : Convert.ToDateTime(rs["UpdatedOn"]).ToString("dd-MMM-yyyy hh:mm tt");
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
            rs?.Close();
            CloseDatabase();
        }
    }

    // Saves the account. The database refuses an account that is not a
    // transaction account of the chart of accounts (ErrMessage says so).
    public bool Save(string updatedByUserId)
    {
        SqlDataReader rs = null;
        try
        {
            int userId;
            string updatedBy = int.TryParse(updatedByUserId, out userId) ? userId.ToString() : "NULL";

            string sSQL = "exec sp_OnlinePaymentSetting_save"
                        + "  @CompanyID =" + modGeneral.gFixQuotes(CompanyID)
                        + ", @DebitAccountID =" + modGeneral.gFixQuotes(DebitAccountID)
                        + ", @UpdatedBy =" + updatedBy;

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
}
