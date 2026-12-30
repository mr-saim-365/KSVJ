
using System;
using System.Data;
using System.Data.SqlClient;

public class cls_PublicDonationOtp : cls_Database
{
    public string OtpID { get; set; }
    public string Email { get; set; }
    public string OtpHash { get; set; }

    public string CreatedOn { get; set; }
    public string ExpiresOn { get; set; }

    public string AttemptCount { get; set; }
    public string LastSentOn { get; set; }

    public string IsVerified { get; set; }

    public cls_PublicDonationOtp() { }

    // Create or replace an OTP request
    public bool Add()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec PublicDonationOtp_ins "
                        + " @Email =" + modGeneral.gFixQuotes(Email)
                        + ", @OtpHash =" + modGeneral.gFixQuotes(OtpHash)
                        + ", @ExpiresOn =" + modGeneral.gFixQuotes(ExpiresOn);

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "Unable to create OTP request.";
                return false;
            }

            OtpID = rs[0] == DBNull.Value ? "" : rs[0].ToString();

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

    public string DonorName { get; set; }

    // Save the donor's name against the OTP row created by Add()
    public bool SaveName()
    {
        try
        {
            string sSQL = "exec PublicDonationOtp_updName "
                        + " @OtpID =" + modGeneral.gFixQuotes(OtpID)
                        + ", @DonorName =" + modGeneral.gFixQuotes(DonorName ?? "");

            return Execute(sSQL);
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

    // Load the latest OTP request for an email
    public bool LoadLatest(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec PublicDonationOtp_sel "
                        + " @Email =" + modGeneral.gFixQuotes(Email);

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

    // Record an incorrect attempt
    public bool UpdateAttempt()
    {
        try
        {
            string sSQL = "exec PublicDonationOtp_updAttempt "
                        + " @OtpID =" + modGeneral.gFixQuotes(OtpID);

            return Execute(sSQL);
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

    // Mark the OTP as verified
    public bool Verify()
    {
        try
        {
            string sSQL = "exec PublicDonationOtp_verify "
                        + " @OtpID =" + modGeneral.gFixQuotes(OtpID);

            return Execute(sSQL);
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
