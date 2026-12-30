using System;
using System.Data;
using System.Data.SqlClient;

public class cls_PublicDonation : cls_Database
{
    public string DonationID { get; set; }
    public string ReferenceNo { get; set; }
    public string DonorName { get; set; }
    public string FatherName { get; set; }
    public string Email { get; set; }
    public string Mobile { get; set; }
    public string Address { get; set; }

    public string PaymentForID { get; set; }
    public string PaymentForName { get; set; }

    // Legacy properties retained for compatibility.
    public string DonationPurpose { get; set; }
    public string OtherPurpose { get; set; }

    public string PaymentDate { get; set; }
    public string PaymentMethod { get; set; }
    public string Amount { get; set; }
    public string Remarks { get; set; }
    public string ReceiptFile { get; set; }
    public string Status { get; set; }
    public string AdminRemarks { get; set; }
    public string SubmittedOn { get; set; }
    public string VerifiedOn { get; set; }
    public string VerifiedBy { get; set; }

    // Admin list filters
    public string Search { get; set; }
    public string Source { get; set; }          // "" = all, "Online", "Walk-in"
    public int PageNo { get; set; }
    public int PageSize { get; set; }

    public cls_PublicDonation() { }

    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    private static int ToId(string value)
    {
        int id;
        return int.TryParse(value, out id) ? id : 0;
    }

    public bool Add()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec dbo.PublicDonation_ins "
                + " @DonorName=" + modGeneral.gFixQuotes(DonorName)
                + ", @FatherName=" + modGeneral.gFixQuotes(FatherName ?? "")
                + ", @Email=" + modGeneral.gFixQuotes(Email)
                + ", @Mobile=" + modGeneral.gFixQuotes(Mobile ?? "")
                + ", @Address=" + modGeneral.gFixQuotes(Address ?? "")
                + ", @PaymentForID=" + modGeneral.gFixQuotes(PaymentForID)
                + ", @PaymentForName=" + modGeneral.gFixQuotes(PaymentForName)
                + ", @PaymentDate=" + modGeneral.gFixQuotes(PaymentDate)
                + ", @PaymentMethod=" + modGeneral.gFixQuotes(PaymentMethod ?? "Bank Transfer")
                + ", @Amount=" + modGeneral.gFixQuotes(Amount)
                + ", @Remarks=" + modGeneral.gFixQuotes(Remarks ?? "")
                + ", @ReceiptFile=" + modGeneral.gFixQuotes(ReceiptFile);

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "No donation reference was returned.";
                return false;
            }

            DonationID = SafeStr(rs, "DonationID");
            ReferenceNo = SafeStr(rs, "ReferenceNo");

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            if (rs != null && !rs.IsClosed)
                rs.Close();

            CloseDatabase();
        }
    }

    /// <summary>A donation given in person, entered by office staff. Email and receipt file may be empty.</summary>
    public bool AddWalkIn(string enteredBy)
    {
        try
        {
            var p = new System.Collections.Hashtable
            {
                { "@DonorName", DonorName ?? "" }, { "@FatherName", FatherName ?? "" }, { "@Email", Email ?? "" },
                { "@Mobile", Mobile ?? "" }, { "@Address", Address ?? "" }, { "@PaymentForID", ToId(PaymentForID) },
                { "@PaymentForName", PaymentForName ?? "" }, { "@PaymentDate", PaymentDate },
                { "@PaymentMethod", PaymentMethod ?? "Cash" }, { "@Amount", Amount }, { "@Remarks", Remarks ?? "" },
                { "@ReceiptFile", ReceiptFile ?? "" }, { "@EnteredBy", enteredBy ?? "" }
            };

            DataSet ds = new DataSet();

            if (!GetDataSet(ref ds, "exec dbo.PublicDonation_insWalkIn @DonorName, @FatherName, @Email, @Mobile, @Address, "
                    + "@PaymentForID, @PaymentForName, @PaymentDate, @PaymentMethod, @Amount, @Remarks, @ReceiptFile, @EnteredBy", p)
                || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
                return false;

            DonationID = Convert.ToString(ds.Tables[0].Rows[0]["DonationID"]);
            ReferenceNo = Convert.ToString(ds.Tables[0].Rows[0]["ReferenceNo"]);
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

    public bool LoadByEmail(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec dbo.PublicDonation_selByEmail "
                + " @Email=" + modGeneral.gFixQuotes(Email);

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

    public bool LoadByID(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec dbo.PublicDonation_selByID "
                + " @DonationID=" + modGeneral.gFixQuotes(DonationID)
                + ", @Email=" + modGeneral.gFixQuotes(Email);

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

    // =========================================================
    // ADMIN
    // =========================================================

    /// <summary>One tab of the admin list. Status = Pending | Acknowledged | Declined.</summary>
    public bool AdminList(ref DataSet rs)
    {
        try
        {
            string status = Status == "Acknowledged" || Status == "Declined" ? Status : "Pending";

            string sSQL = "exec dbo.PublicDonation_adminList "
                + " @Status=" + modGeneral.gFixQuotes(status)
                + ", @Search=" + modGeneral.gFixQuotes(Search ?? "")
                + ", @PageNo=" + Math.Max(1, PageNo)
                + ", @PageSize=" + (PageSize <= 0 ? 25 : PageSize)
                + ", @Source=" + modGeneral.gFixQuotes(Source ?? "");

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

    /// <summary>Counts for the three tabs (same search filter).</summary>
    public bool AdminCounts(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec dbo.PublicDonation_adminCounts "
                + " @Search=" + modGeneral.gFixQuotes(Search ?? "")
                + ", @Source=" + modGeneral.gFixQuotes(Source ?? "");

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
    /// Acknowledge or decline. Returns the updated row in rs; an empty result means
    /// the donation was already processed by someone else.
    /// </summary>
    public bool UpdateStatus(ref DataSet rs)
    {
        try
        {
            if (Status != "Acknowledged" && Status != "Declined")
            {
                ErrMessage = "Invalid status.";
                return false;
            }

            int id = ToId(DonationID);
            if (id <= 0)
            {
                ErrMessage = "Invalid donation.";
                return false;
            }

            string sSQL = "exec dbo.PublicDonation_updStatus "
                + " @DonationID=" + id
                + ", @Status=" + modGeneral.gFixQuotes(Status)
                + ", @AdminRemarks=" + modGeneral.gFixQuotes(AdminRemarks ?? "")
                + ", @VerifiedBy=" + modGeneral.gFixQuotes(VerifiedBy ?? "");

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

    /// <summary>ReferenceNo, DonorName, Amount, PaymentDate, Status, VoucherId, PaymentForName of one donation (for the voucher).</summary>
    public bool LoadForVoucher(ref DataSet rs)
    {
        try
        {
            int id = ToId(DonationID);
            if (id <= 0)
            {
                ErrMessage = "Invalid donation.";
                return false;
            }

            return GetDataSet(ref rs, "exec dbo.PublicDonation_selForVoucher @DonationID=" + id);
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

    /// <summary>DonationID, VoucherId for a list of donation ids (comma separated integers).</summary>
    public bool LoadVoucherIds(string idsCsv, ref DataSet rs)
    {
        try
        {
            System.Collections.Generic.List<string> clean = new System.Collections.Generic.List<string>();

            foreach (string part in (idsCsv ?? "").Split(','))
            {
                int id = ToId(part.Trim());
                if (id > 0) clean.Add(id.ToString());
            }

            if (clean.Count == 0)
                return false;

            return GetDataSet(ref rs, "select DonationID, VoucherId, Source from dbo.tb_PublicDonation where DonationID in (" + string.Join(",", clean.ToArray()) + ")");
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
    /// The MemberID of the one active member whose e-mail is this address, or "" when there is none or more than one
    /// (a shared family address is never guessed at).
    /// </summary>
    public string FindMemberIdByEmail(string companyId, string email)
    {
        try
        {
            DataSet ds = new DataSet();

            string sSQL = "select memberId from dbo.tb_member_mst"
                        + " where CompanyID = " + modGeneral.gFixQuotes(companyId)
                        + " and LOWER(LTRIM(RTRIM(EmailID))) = " + modGeneral.gFixQuotes((email ?? "").Trim().ToLowerInvariant())
                        + " and ISNULL(Del, 0) = 0";

            if (!GetDataSet(ref ds, sSQL) || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count != 1)
                return "";

            return Convert.ToString(ds.Tables[0].Rows[0][0]);
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return "";
        }
        finally
        {
            CloseDatabase();
        }
    }

    /// <summary>Remembers the voucher created for this donation.</summary>
    public bool SetVoucher(string voucherId)
    {
        try
        {
            int id = ToId(DonationID);
            long v;
            if (id <= 0 || !long.TryParse(voucherId, out v))
            {
                ErrMessage = "Invalid donation or voucher.";
                return false;
            }

            return Execute("exec dbo.PublicDonation_setVoucher @DonationID=" + id + ", @VoucherId=" + v);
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

    /// <summary>Receipt file name for the admin receipt viewer.</summary>
    public bool LoadReceipt(ref DataSet rs)
    {
        try
        {
            int id = ToId(DonationID);
            if (id <= 0)
            {
                ErrMessage = "Invalid donation.";
                return false;
            }

            string sSQL = "exec dbo.PublicDonation_selReceipt @DonationID=" + id;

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
}
