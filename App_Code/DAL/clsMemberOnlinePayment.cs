using System;
using System.Data;
using System.Data.SqlClient;

// MemberOnlinePayment: the payments a member sends to the office from Pay Now
// (details + the receipt file), and what the office did with them.
//   Waiting -> Acknowledged (a receipt voucher is created and posted) or Declined (with a reason).
// Pages -> clsMemberOnlinePayment -> sp_MemberOnlinePayment_*  (SQL\member_online_payment.sql)
public class clsMemberOnlinePayment : cls_Database
{
    public string PaymentID { get; set; }
    public string CompanyID { get; set; }
    public string MemberID { get; set; }
    public string MembershipNo { get; set; }
    public string MemberName { get; set; }
    public string PaymentDate { get; set; }
    public string PaymentForID { get; set; }
    public string PaymentForName { get; set; }
    public string PaymentMethod { get; set; }
    public string AmountPaid { get; set; }
    public string Remarks { get; set; }

    // path under ~/Uploads/ of the receipt the member attached (image or PDF)
    public string ReceiptFile { get; set; }

    // filled by Acknowledge(): the receipt made from the payment
    public string MemberFeeID { get; set; }
    public string VoucherID { get; set; }

    // filled by Acknowledge(): the two sides of the receipt, "AccountID - Title"
    public string DebitAccountText { get; set; }
    public string CreditAccountText { get; set; }

    // "1307001 - MEEZAN BANK LIMITED (GENERAL FUND)"; just the id when the title is unknown
    public static string AccountText(object accountId, object title)
    {
        string id = Convert.ToString(accountId);
        string name = Convert.ToString(title);

        if (string.IsNullOrEmpty(id))
            return "";

        return string.IsNullOrEmpty(name) ? id : id + " - " + name;
    }

    public clsMemberOnlinePayment() { }


    // Quoted as N'...' so Urdu or other non-English text in an NVARCHAR
    // column is saved as typed instead of "???".
    private static string UnicodeQuotes(string text)
    {
        string quoted = modGeneral.gFixQuotes(text ?? "");

        return quoted == "NULL" ? quoted : "N" + quoted;
    }

    private static string UserIdOrNull(string userId)
    {
        int id;

        return int.TryParse(userId, out id) ? id.ToString() : "NULL";
    }

    private static bool HasColumn(SqlDataReader rs, string name)
    {
        for (int i = 0; i < rs.FieldCount; i++)
        {
            if (string.Equals(rs.GetName(i), name, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private bool LoadTable(string sSQL, ref DataSet ds)
    {
        SqlDataReader rs = null;
        try
        {
            if (!GetData(ref rs, sSQL))
                return false;

            DataTable dt = new DataTable();
            dt.Load(rs);
            ds.Tables.Add(dt);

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


    // The member sends a payment. On success PaymentID is the Reference #.
    public bool Add()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_MemberOnlinePayment_ins"
                        + "  @CompanyID =" + modGeneral.gFixQuotes(CompanyID)
                        + ", @MemberID =" + modGeneral.gFixQuotes(MemberID)
                        + ", @MembershipNo =" + modGeneral.gFixQuotes(MembershipNo ?? "")
                        + ", @MemberName =" + UnicodeQuotes(MemberName)
                        + ", @PaymentDate =" + modGeneral.gFixQuotes(PaymentDate)
                        + ", @PaymentForID =" + modGeneral.gFixQuotes(PaymentForID)
                        + ", @PaymentForName =" + UnicodeQuotes(PaymentForName)
                        + ", @PaymentMethod =" + modGeneral.gFixQuotes(PaymentMethod)
                        + ", @AmountPaid =" + modGeneral.gFixQuotes(AmountPaid)
                        + ", @Remarks =" + UnicodeQuotes(Remarks)
                        + ", @ReceiptFile =" + modGeneral.gFixQuotes(ReceiptFile);

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "The payment was saved but no PaymentID was returned by the stored procedure.";
                return false;
            }

            PaymentID = rs[0] == DBNull.Value ? "" : rs[0].ToString();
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

    // One member's payments, newest first, each with its status
    // (Pay Now -> My Payment History). Needs CompanyID and MemberID.
    public bool LoadByMember(ref DataSet ds)
    {
        return LoadTable(
            "exec sp_MemberOnlinePayment_sel"
            + "  @CompanyID =" + modGeneral.gFixQuotes(CompanyID)
            + ", @MemberID =" + modGeneral.gFixQuotes(MemberID),
            ref ds);
    }

    // How many payments each tab holds: one row with WaitingCount,
    // AcknowledgedCount and DeclinedCount (Admin -> Transaction History).
    public bool LoadCounts(ref DataSet ds)
    {
        return LoadTable("exec sp_MemberOnlinePayment_counts", ref ds);
    }

    // One page of the payments of one status ("Waiting", "Acknowledged" or
    // "Declined"), optionally filtered by a search text. Every row carries
    // TotalCount: how many payments match in all pages.
    public bool LoadPage(string status, string search, int pageNo, int pageSize, ref DataSet ds)
    {
        return LoadTable(
            "exec sp_MemberOnlinePayment_list"
            + "  @Status =" + modGeneral.gFixQuotes(status)
            + ", @Search =" + UnicodeQuotes(search)
            + ", @PageNo =" + pageNo
            + ", @PageSize =" + pageSize,
            ref ds);
    }

    // The office acknowledges the waiting payment PaymentID: the procedure
    // creates the receipt voucher, posts it to the ledger (Dr the company's
    // online payment bank account from Online Payment Setup, Cr the income
    // account of the payment's nature) and marks the payment Acknowledged, all
    // or nothing. When it cannot (bank account not set up, no income account for
    // the nature, no fiscal year for the date ...) nothing is changed and
    // ErrMessage says why. On success CompanyID, MemberID, MemberFeeID,
    // VoucherID, AmountPaid and PaymentForName are filled.
    public bool Acknowledge(string acknowledgedByUserId)
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_MemberOnlinePayment_acknowledge"
                        + "  @PaymentID =" + modGeneral.gFixQuotes(PaymentID)
                        + ", @AcknowledgedBy =" + UserIdOrNull(acknowledgedByUserId);

            if (!GetData(ref rs, sSQL))
                return false;

            // the receipt procedure it calls sends back its own result first:
            // the one that has VoucherID is ours
            do
            {
                if (rs.FieldCount > 0 && HasColumn(rs, "VoucherID"))
                {
                    if (!rs.Read())
                        break;

                    CompanyID = Convert.ToString(rs["CompanyID"]);
                    MemberID = Convert.ToString(rs["MemberID"]);
                    MemberFeeID = Convert.ToString(rs["MemberFeeID"]);
                    VoucherID = Convert.ToString(rs["VoucherID"]);
                    AmountPaid = Convert.ToDecimal(rs["AmountPaid"]).ToString(System.Globalization.CultureInfo.InvariantCulture);
                    PaymentForName = Convert.ToString(rs["PaymentForName"]);

                    DebitAccountText = AccountText(rs["DebitAccountID"], rs["DebitAccountTitle"]);
                    CreditAccountText = AccountText(rs["CreditAccountID"], rs["CreditAccountTitle"]);

                    return true;
                }
            }
            while (rs.NextResult());

            ErrMessage = "The payment was not acknowledged: no result came back from the database.";
            return false;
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

    // The office declines the waiting payment PaymentID with a reason the
    // member will see. The row is kept as "Declined". On success CompanyID and
    // MemberID are filled with the row's member.
    public bool Decline(string declinedByUserId, string reason)
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_MemberOnlinePayment_decline"
                        + "  @PaymentID =" + modGeneral.gFixQuotes(PaymentID)
                        + ", @DeclinedBy =" + UserIdOrNull(declinedByUserId)
                        + ", @DeclineReason =" + UnicodeQuotes(reason);

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "This payment is no longer waiting for a decision.";
                return false;
            }

            CompanyID = rs["CompanyID"].ToString();
            MemberID = rs["MemberID"].ToString();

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
