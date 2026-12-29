using SelectPdf;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class PublicDonation : Page
{
    private string VerifiedEmail
    {
        get { return Convert.ToString(Session["PublicDonationVerifiedEmail"]); }
    }

    private string VerifiedName
    {
        get { return Convert.ToString(Session["PublicDonationVerifiedName"]); }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        // keep-alive ping from the donation form: touching the session is all it needs to do
        if (!IsPostBack && Request.QueryString["ping"] == "1")
        {
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.StatusCode = 204;
            Response.SuppressContent = true;
            Context.ApplicationInstance.CompleteRequest();
            return;
        }

        // never serve this page from the browser cache (stops Back showing a stale OTP/details step)
        Response.Cache.SetCacheability(HttpCacheability.NoCache);
        Response.Cache.SetNoStore();
        Response.Cache.SetExpires(DateTime.UtcNow.AddDays(-1));

        if (!IsPostBack)
        {
            pnlIdentity.Visible = true;
            pnlOtp.Visible = false;
            pnlDonorDashboard.Visible = false;

            txtPaymentDate.Text = DateTime.Today.ToString("dd-MM-yyyy");

            string verifiedEmail = VerifiedEmail;

            if (!string.IsNullOrWhiteSpace(verifiedEmail))
            {
                ShowDashboard();
            }
            else
            {
                string pendingEmail = Convert.ToString(Session["PublicDonationPendingEmail"]);

                if (IsValidEmail(pendingEmail) && Session["PublicDonationOtpSent"] != null)
                {
                    pnlIdentity.Visible = false;
                    pnlOtp.Visible = true;
                    lblOtpEmail.Text = Server.HtmlEncode(pendingEmail);
                }
            }

            // message carried over a redirect (Post/Redirect/Get keeps Back from hitting old POST pages)
            string flash = Convert.ToString(Session["PublicDonationFlash"]);
            if (flash.Length > 0)
            {
                Session.Remove("PublicDonationFlash");
                if (flash.StartsWith("E|")) ShowError(flash.Substring(2));
                else ShowInfo(flash.Substring(2));
            }

            if (pnlDonorDashboard.Visible && rblPaymentFor.Items.Count == 0)
                ShowError("Payment options are not set up yet. Please run SQL\\public_donation_payment_for.sql on the database.");

            if (Session["PublicDonationCooldown"] != null)
            {
                Session.Remove("PublicDonationCooldown");
                StartResendCooldown();
            }
        }
    }

    private void RedirectSelf(string flash, bool cooldown)
    {
        if (!string.IsNullOrEmpty(flash)) Session["PublicDonationFlash"] = flash;
        if (cooldown) Session["PublicDonationCooldown"] = "1";
        Response.Redirect("PublicDonation.aspx", false);
        Context.ApplicationInstance.CompleteRequest();
    }

    // =========================================================
    // UI HELPERS (used by the .aspx markup)
    // =========================================================

    protected int CurrentStep
    {
        get
        {
            if (pnlDonorDashboard.Visible) return 3;
            if (pnlOtp.Visible) return 2;
            return 1;
        }
    }

    protected string StepClass(int step)
    {
        int current = CurrentStep;

        if (step < current)
            return "done";

        return step == current ? "active" : "";
    }

    // what the donor sees for each status value stored in tb_PublicDonation
    protected string StatusText(object status)
    {
        string s = Convert.ToString(status);

        return s.Equals("Pending", StringComparison.OrdinalIgnoreCase)
            ? "Awaiting acknowledgement"
            : s;
    }

    protected string StatusCss(object status)
    {
        string s = Convert.ToString(status).ToLowerInvariant();

        if (s.Contains("under") || s.Contains("pending") || s.Contains("review"))
            return "status-pill status-pending";

        if (s.Contains("reject") || s.Contains("cancel") || s.Contains("declin"))
            return "status-pill status-rejected";

        if (s.Contains("acknowledg") || s.Contains("verif") || s.Contains("approv") || s.Contains("confirm") || s.Contains("receiv"))
            return "status-pill status-verified";

        return "status-pill status-pending";
    }

    // =========================================================
    // STEP 1 - SEND OTP
    // =========================================================

    protected void btnSendOtp_Click(object sender, EventArgs e)
    {
        lblMessage.Text = "";

        string name = txtIdentityName.Text.Trim();
        string email = txtIdentityEmail.Text.Trim().ToLowerInvariant();

        if (string.IsNullOrWhiteSpace(name))
        {
            ShowError("Please enter your full name.");
            return;
        }

        if (!IsValidEmail(email))
        {
            ShowError("Please enter a valid email address.");
            return;
        }

        Session["PublicDonationPendingName"] = name;
        Session["PublicDonationPendingEmail"] = email;

        if (CreateAndSendOtp(email, name))
        {
            Session["PublicDonationOtpSent"] = "1";
            RedirectSelf("I|Verification code sent successfully. Please check your email.", true);
        }
    }

    // Starts the 30-second "Resend in Xs" countdown on the next render
    private void StartResendCooldown()
    {
        btnResendOtp.Attributes["data-cooldown"] = "30";
    }

    protected void btnResendOtp_Click(object sender, EventArgs e)
    {
        lblMessage.Text = "";

        string email = Convert.ToString(Session["PublicDonationPendingEmail"]);
        string name = Convert.ToString(Session["PublicDonationPendingName"]);

        if (!IsValidEmail(email))
        {
            ShowError("Your verification session has expired. Please enter your email again.");
            ResetVerification();
            return;
        }

        if (CreateAndSendOtp(email, name))
            RedirectSelf("I|A new verification code has been sent.", true);
    }

    // ---------- server-side limits on verification emails (the browser countdown is only cosmetic) ----------
    private const int OtpMinSecondsBetween = 30;   // per email
    private const int OtpMaxPerEmailPerHour = 5;
    private const int OtpMaxPerIpPerHour = 20;

    private static readonly Dictionary<string, List<DateTime>> OtpSendLog = new Dictionary<string, List<DateTime>>();
    private static readonly object OtpSendLock = new object();

    /// <summary>Returns "" if a code may be sent now (and records the send); otherwise the message to show.</summary>
    private string CheckOtpRateLimit(string email)
    {
        string emailKey = "e:" + email.Trim().ToLowerInvariant();
        string ipKey = "i:" + (Request.UserHostAddress ?? "");
        DateTime now = DateTime.UtcNow;
        DateTime hourAgo = now.AddHours(-1);

        lock (OtpSendLock)
        {
            // drop stale entries so the log can't grow without limit
            if (OtpSendLog.Count > 5000)
            {
                foreach (string k in new List<string>(OtpSendLog.Keys))
                {
                    OtpSendLog[k].RemoveAll(t => t < hourAgo);
                    if (OtpSendLog[k].Count == 0) OtpSendLog.Remove(k);
                }
            }

            List<DateTime> byEmail, byIp;
            if (!OtpSendLog.TryGetValue(emailKey, out byEmail)) OtpSendLog[emailKey] = byEmail = new List<DateTime>();
            if (!OtpSendLog.TryGetValue(ipKey, out byIp)) OtpSendLog[ipKey] = byIp = new List<DateTime>();

            byEmail.RemoveAll(t => t < hourAgo);
            byIp.RemoveAll(t => t < hourAgo);

            if (byEmail.Count > 0)
            {
                int wait = OtpMinSecondsBetween - (int)(now - byEmail[byEmail.Count - 1]).TotalSeconds;
                if (wait > 0)
                    return "Please wait " + wait + " seconds before requesting another code.";
            }

            if (byEmail.Count >= OtpMaxPerEmailPerHour || byIp.Count >= OtpMaxPerIpPerHour)
                return "Too many verification codes requested. Please try again in an hour.";

            byEmail.Add(now);
            byIp.Add(now);
            return "";
        }
    }

    private bool CreateAndSendOtp(string email, string name)
    {
        string limitMessage = CheckOtpRateLimit(email);
        if (limitMessage.Length > 0)
        {
            ShowError(limitMessage);
            return false;
        }

        try
        {
            string otp = GenerateOtp();
            string hash = HashOtp(email, otp);

            cls_PublicDonationOtp otpDAL = new cls_PublicDonationOtp();
            otpDAL.Email = email;
            otpDAL.OtpHash = hash;
            otpDAL.ExpiresOn = DateTime.Now.AddMinutes(5).ToString("yyyy-MM-dd HH:mm:ss");

            if (!otpDAL.Add())
            {
                ShowError(string.IsNullOrWhiteSpace(otpDAL.ErrMessage)
                    ? "Unable to generate your verification code. Please try again."
                    : otpDAL.ErrMessage);

                return false;
            }

            otpDAL.DonorName = name;
            if (!otpDAL.SaveName())
            {
                ShowError("Unable to save your details. Please try again.");
                return false;
            }

            string smtpHost = ConfigurationManager.AppSettings["SMTP_Host"];
            int smtpPort = int.Parse(ConfigurationManager.AppSettings["SMTP_Port"]);
            string smtpUser = ConfigurationManager.AppSettings["SMTP_Username"];
            string smtpPass = ConfigurationManager.AppSettings["SMTP_Password"];
            string smtpFrom = ConfigurationManager.AppSettings["SMTP_From"];
            int maxRetries = int.Parse(ConfigurationManager.AppSettings["SMTP_MaxRetries"] ?? "3");
            bool ignoreCert = bool.Parse(ConfigurationManager.AppSettings["SMTP_IgnoreInvalidCert"] ?? "false");

            string emailBody = clsEmailTemplate.Build(
                "Email Verification",
                name,
                "Use the following verification code to continue with your KSVJ public donation.",
                new List<KeyValuePair<string, string>>
                {
                    new KeyValuePair<string, string>("Verification Code", otp),
                    new KeyValuePair<string, string>("Valid For", "5 minutes")
                },
                null,
                null,
                "If you did not request this code, you can safely ignore this email."
            );

            clsSendImplicitSslEmail.SendEmail(
                smtpHost, smtpPort, smtpUser, smtpPass, smtpFrom, "KSVJ",
                email, "", "KSVJ Email Verification Code",
                emailBody, null, null, maxRetries, ignoreCert,
                "Public Donation OTP", null
            );

            StartResendCooldown();
            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("Public donation OTP send: " + ex);
            ShowError("Unable to send the verification email. Please try again later.");
            return false;
        }
    }

    private string GenerateOtp()
    {
        byte[] bytes = new byte[4];

        using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
            rng.GetBytes(bytes);

        uint value = BitConverter.ToUInt32(bytes, 0) % 1000000;

        return value.ToString("D6", CultureInfo.InvariantCulture);
    }

    private string HashOtp(string email, string otp)
    {
        string secret = ConfigurationManager.AppSettings["PublicDonationOtpSecret"];

        if (string.IsNullOrWhiteSpace(secret) || secret.Length < 32)
            throw new ConfigurationErrorsException(
                "PublicDonationOtpSecret must be configured with a strong secret of at least 32 characters.");

        using (HMACSHA256 hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret)))
        {
            byte[] hash = hmac.ComputeHash(
                Encoding.UTF8.GetBytes(email.Trim().ToLowerInvariant() + "|" + otp));

            StringBuilder result = new StringBuilder();

            foreach (byte b in hash)
                result.Append(b.ToString("x2"));

            return result.ToString();
        }
    }

    // =========================================================
    // STEP 2 - VERIFY OTP
    // =========================================================

    protected void btnVerifyOtp_Click(object sender, EventArgs e)
    {
        lblMessage.Text = "";
        btnResendOtp.Attributes.Remove("data-cooldown");

        string email = Convert.ToString(Session["PublicDonationPendingEmail"]);
        string name = Convert.ToString(Session["PublicDonationPendingName"]);
        string enteredOtp = txtOtp.Text.Trim();

        if (!IsValidEmail(email))
        {
            ShowError("Your verification session has expired. Please start again.");
            ResetVerification();
            return;
        }

        if (enteredOtp.Length != 6 ||
            !IsNumeric(enteredOtp))
        {
            ShowError("Please enter the six-digit verification code.");
            return;
        }

        try
        {
            cls_PublicDonationOtp otpDAL = new cls_PublicDonationOtp();
            otpDAL.Email = email;

            DataSet ds = new DataSet();

            if (!otpDAL.LoadLatest(ref ds) ||
                ds.Tables.Count == 0 ||
                ds.Tables[0].Rows.Count == 0)
            {
                ShowError("Verification code not found. Please request a new code.");
                return;
            }

            DataRow row = ds.Tables[0].Rows[0];

            int otpID = Convert.ToInt32(row["OtpID"]);
            string storedHash = Convert.ToString(row["OtpHash"]);

            DateTime expiresOn = Convert.ToDateTime(row["ExpiresOn"]);
            int attempts = Convert.ToInt32(row["AttemptCount"]);
            bool alreadyVerified = Convert.ToBoolean(row["IsVerified"]);

            if (alreadyVerified)
            {
                ShowError("This verification code has already been used. Please request a new code.");
                return;
            }

            if (expiresOn <= DateTime.Now)
            {
                ShowError("Your verification code has expired. Please request a new code.");
                return;
            }

            if (attempts >= 5)
            {
                ShowError("Maximum verification attempts reached. Please request a new code later.");
                return;
            }

            string enteredHash = HashOtp(email, enteredOtp);

            if (!ConstantTimeEquals(storedHash, enteredHash))
            {
                otpDAL.OtpID = otpID.ToString();
                otpDAL.UpdateAttempt();

                ShowError("Incorrect verification code. Please try again.");
                return;
            }

            otpDAL.OtpID = otpID.ToString();

            if (!otpDAL.Verify())
            {
                ShowError("Unable to verify your code. It may have expired. Please request a new one.");
                return;
            }

            Session["PublicDonationVerifiedEmail"] = email;
            Session["PublicDonationVerifiedName"] = name;

            Session.Remove("PublicDonationPendingEmail");
            Session.Remove("PublicDonationPendingName");

            Session.Remove("PublicDonationOtpSent");
            RedirectSelf("I|Your email has been verified successfully.", false);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("Public donation OTP verification: " + ex);
            ShowError("An error occurred while verifying your email. Please try again.");
        }
    }

    private bool ConstantTimeEquals(string a, string b)
    {
        if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b))
            return false;

        byte[] x = Encoding.UTF8.GetBytes(a);
        byte[] y = Encoding.UTF8.GetBytes(b);

        int difference = x.Length ^ y.Length;
        int length = Math.Min(x.Length, y.Length);

        for (int i = 0; i < length; i++)
            difference |= x[i] ^ y[i];

        return difference == 0;
    }

    private bool IsNumeric(string value)
    {
        foreach (char c in value)
        {
            if (c < '0' || c > '9')
                return false;
        }

        return true;
    }

    protected void btnChangeEmail_Click(object sender, EventArgs e)
    {
        ResetVerification();
        RedirectSelf("I|Please enter your name and email address again.", false);
    }

    private void ResetVerification()
    {
        Session.Remove("PublicDonationOtpSent");
        Session.Remove("PublicDonationPendingEmail");
        Session.Remove("PublicDonationPendingName");

        pnlIdentity.Visible = true;
        pnlOtp.Visible = false;
        pnlDonorDashboard.Visible = false;
    }

    protected void btnSignOut_Click(object sender, EventArgs e)
    {
        Session.Remove("PublicDonationVerifiedEmail");
        Session.Remove("PublicDonationVerifiedName");
        Session.Remove("PublicDonationSubmittedID");
        Session.Remove("PublicDonationSubmittedEmail");
        Session.Remove("PublicDonationPendingEmail");
        Session.Remove("PublicDonationPendingName");

        Response.Redirect("PublicDonation.aspx", false);
        Context.ApplicationInstance.CompleteRequest();
    }

    // =========================================================
    // VERIFIED DONOR DASHBOARD
    // =========================================================

    private void ShowDashboard()
    {
        string email = VerifiedEmail;
        string name = VerifiedName;

        if (!IsValidEmail(email))
        {
            ResetVerification();
            return;
        }

        pnlIdentity.Visible = false;
        pnlOtp.Visible = false;
        pnlDonorDashboard.Visible = true;

        lblVerifiedEmail.Text = Server.HtmlEncode(email);
        lblVerifiedName.Text = Server.HtmlEncode(name);

        // keep the verified session alive while the donor is still filling in the form (every 10 min, for at most 2 hours)
        ClientScript.RegisterStartupScript(GetType(), "keepAlive",
            "(function(){var n=0,t=setInterval(function(){if(++n>12){clearInterval(t);return;}" +
            "fetch('PublicDonation.aspx?ping=1',{credentials:'same-origin',cache:'no-store'}).catch(function(){});}," +
            "600000);})();",
            true);

        // once verified, the browser Back button must not return to the OTP / details steps
        ClientScript.RegisterStartupScript(GetType(), "lockBack",
            "(function(){var armed=false;" +
            "function arm(){if(armed)return;armed=true;history.pushState({ksvj:1},'',location.href);}" +
            // Chrome ignores history entries added without a user action, so add it on the first click/key/touch
            "['pointerdown','keydown','touchstart','scroll'].forEach(function(t){window.addEventListener(t,arm,{once:true,passive:true});});" +
            "window.addEventListener('popstate',function(){history.pushState({ksvj:1},'',location.href);});" +
            "window.addEventListener('pageshow',function(e){if(e.persisted)location.reload();});})();",
            true);

        BindPaymentForDropdown();
        BindDonationHistory(email);
    }

    // Donor-facing option -> the existing receipt type it posts to. Their accounts are set in
    // Setup > Member > Payment Type Accounts (R Account = income, Rv Account = cash / bank).
    private static readonly KeyValuePair<string, string>[] PaymentForOptions =
    {
        new KeyValuePair<string, string>("General Donation",     "Donation"),
        new KeyValuePair<string, string>("Educational Donation", "Donation (Education)"),
        new KeyValuePair<string, string>("Zakat Donation",       "Zakat")
    };

    private void BindPaymentForDropdown()
    {
        string selectedValue = rblPaymentFor.SelectedValue;

        clsmemberSupportPayments supportObj = new clsmemberSupportPayments
        {
            SupportType = "3"
        };

        DataSet ds = new DataSet();

        rblPaymentFor.Items.Clear();

        if (supportObj.SearchSupportPaymentTypes(ref ds) &&
            ds.Tables.Count > 0)
        {
            // what the donor sees -> the existing receipt type (tb_member_support_mst, SupportType 3) it is posted as
            foreach (KeyValuePair<string, string> option in PaymentForOptions)
            {
                foreach (DataRow row in ds.Tables[0].Rows)
                {
                    string name = Convert.ToString(row["SupportName"]).Trim();

                    if (string.Equals(name, option.Value, StringComparison.OrdinalIgnoreCase))
                    {
                        rblPaymentFor.Items.Add(new ListItem(option.Key, Convert.ToString(row["SupportId"])));
                        break;
                    }
                }
            }

            if (!string.IsNullOrWhiteSpace(selectedValue) &&
                rblPaymentFor.Items.FindByValue(selectedValue) != null)
            {
                rblPaymentFor.SelectedValue = selectedValue;
            }
        }

        if (rblPaymentFor.Items.Count == 0)
            ShowError("Payment options are not available right now. Please try again later.");
    }

    private void BindDonationHistory(string email)
    {
        cls_PublicDonation donation = new cls_PublicDonation();
        donation.Email = email;

        DataSet ds = new DataSet();

        if (!donation.LoadByEmail(ref ds) ||
            ds.Tables.Count == 0)
        {
            pnlDonationHistory.Visible = false;
            pnlNoDonationHistory.Visible = true;
            lblHistoryCount.Visible = false;
            return;
        }

        DataTable dt = ds.Tables[0];

        if (!dt.Columns.Contains("PaymentForName"))
        {
            dt.Columns.Add("PaymentForName", typeof(string));

            foreach (DataRow row in dt.Rows)
            {
                row["PaymentForName"] =
                    dt.Columns.Contains("DonationPurpose")
                        ? Convert.ToString(row["DonationPurpose"])
                        : "";
            }
        }

        pnlDonationHistory.Visible = dt.Rows.Count > 0;
        pnlNoDonationHistory.Visible = dt.Rows.Count == 0;

        gvDonationHistory.DataSource = dt;
        gvDonationHistory.DataBind();

        // render a proper <thead> so the header row is styled and accessible
        if (gvDonationHistory.HeaderRow != null)
            gvDonationHistory.HeaderRow.TableSection = TableRowSection.TableHeader;

        lblHistoryCount.Visible = dt.Rows.Count > 0;
        lblHistoryCount.Text = dt.Rows.Count == 1 ? "1 donation" : dt.Rows.Count + " donations";
    }

    // =========================================================
    // STEP 3 - SUBMIT DONATION
    // =========================================================

    protected void btnSubmit_Click(object sender, EventArgs e)
    {
        lblMessage.Text = "";

        string email = VerifiedEmail;

        if (!IsValidEmail(email))
        {
            ResetVerification();
            ShowError("Please verify your email before submitting a donation.");
            return;
        }

        string donorName = VerifiedName;
        string paymentForID = rblPaymentFor.SelectedValue;
        // saved under the real receipt type name ("Donation", "Donation (Education)", "Zakat"): the office posts by that name
        string paymentForName = "";
        foreach (KeyValuePair<string, string> option in PaymentForOptions)
        {
            if (rblPaymentFor.SelectedItem != null && option.Key == rblPaymentFor.SelectedItem.Text)
                paymentForName = option.Value;
        }

        decimal amount;
        DateTime paymentDate;

        if (string.IsNullOrWhiteSpace(donorName))
        {
            ResetVerification();
            ShowError("Your session has expired. Please verify your email again.");
            return;
        }

        int parsedPaymentForID;

        if (!int.TryParse(paymentForID, out parsedPaymentForID) ||
            parsedPaymentForID <= 0 ||
            rblPaymentFor.SelectedItem == null)
        {
            ShowError("Please select a valid Payment For option.");
            return;
        }

        if (!decimal.TryParse(txtAmount.Text.Trim(),
            NumberStyles.Number, CultureInfo.InvariantCulture, out amount) ||
            amount <= 0)
        {
            ShowError("Please enter a valid donation amount.");
            return;
        }

        if (amount > MaxDonationAmount)
        {
            ShowError("The amount is too large for online submission. Please contact the Jamat office.");
            return;
        }

        string mobile = txtMobile.Text.Trim();

        if (mobile.Length > 0)
        {
            mobile = NormalizeMobile(mobile);

            if (mobile == null)
            {
                ShowError("Please enter the mobile number with country code, e.g. +92 321 2427626.");
                return;
            }
        }

        if (!DateTime.TryParseExact(
            txtPaymentDate.Text.Trim(),
            "dd-MM-yyyy",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out paymentDate))
        {
            ShowError("Please enter the payment date in dd-MM-yyyy format.");
            return;
        }

        if (paymentDate.Date > DateTime.Today)
        {
            ShowError("Payment date cannot be in the future.");
            return;
        }

        if (!chkDeclaration.Checked)
        {
            ShowError("Please confirm that your payment details are correct.");
            return;
        }

        if (!fuReceipt.HasFile)
        {
            ShowError("Please upload your payment receipt.");
            return;
        }

        string extension = Path.GetExtension(fuReceipt.FileName).ToLowerInvariant();

        string[] allowedExtensions = { ".jpg", ".jpeg", ".png", ".pdf" };

        if (Array.IndexOf(allowedExtensions, extension) < 0)
        {
            ShowError("Only JPG, JPEG, PNG and PDF files are allowed.");
            return;
        }

        if (fuReceipt.PostedFile.ContentLength <= 0 ||
            fuReceipt.PostedFile.ContentLength > 5 * 1024 * 1024)
        {
            ShowError("Receipt file must be less than or equal to 5 MB.");
            return;
        }

        // same payment submitted twice (double click, second tab, resubmitting after a slow page)
        string duplicateRef = FindRecentDuplicate(email, parsedPaymentForID, amount, paymentDate);
        if (duplicateRef.Length > 0)
        {
            ShowError("A donation with the same payment type, amount and date was already submitted recently (reference "
                + duplicateRef + "). If this is a different payment, please contact the Jamat office.");
            return;
        }

        if (!ReceiptContentMatchesExtension(fuReceipt.PostedFile, extension))
        {
            ShowError("The receipt file is not a valid JPG, PNG or PDF. Please attach the original image or PDF.");
            return;
        }

        string receiptFolder = Server.MapPath("~/Admin/Documents/PublicDonationReceipts/");   // direct URL access is blocked by that folder's web.config

        if (!Directory.Exists(receiptFolder))
            Directory.CreateDirectory(receiptFolder);

        string receiptFileName = "";
        string receiptPath = "";

        bool savedToDatabase = false;

        try
        {
            // saved under the donor's own file name; "receipt (2).jpg" etc. if that name is already taken
            receiptFileName = SaveReceiptWithOriginalName(fuReceipt.PostedFile, receiptFolder, extension);
            receiptPath = Path.Combine(receiptFolder, receiptFileName);

            cls_PublicDonation donation = new cls_PublicDonation
            {
                DonorName = donorName,
                FatherName = "",
                Email = email,
                Mobile = mobile,
                Address = "",
                PaymentForID = paymentForID,
                PaymentForName = paymentForName,
                PaymentDate = paymentDate.ToString("yyyy-MM-dd"),
                PaymentMethod = "Bank Transfer",
                Amount = amount.ToString(CultureInfo.InvariantCulture),
                Remarks = txtRemarks.Text.Trim(),
                ReceiptFile = receiptFileName
            };

            if (!donation.Add())
            {
                TryDeleteFile(receiptPath);
                ShowError("Donation Error: " + donation.ErrMessage);
                return;
            }

            savedToDatabase = true;

            SendDonationEmail(
                donorName,
                email,
                donation.ReferenceNo,
                amount,
                paymentForName
            );

            // Post/Redirect/Get: a browser refresh can no longer re-submit the donation.
            // The form comes back blank; the slip is downloaded from the history grid.
            RedirectSelf("I|Your donation (" + donation.ReferenceNo + ") has been submitted and is awaiting acknowledgement. A confirmation email is on its way. You can download the slip from your donation history below.", false);
            return;
        }
        catch (Exception ex)
        {
            if (!savedToDatabase && receiptPath.Length > 0)
                TryDeleteFile(receiptPath);

            System.Diagnostics.Trace.TraceError(
                "Public donation submission: " + ex);

            ShowError(savedToDatabase
                ? "Your donation was saved, but an additional operation failed. Please check your donation history."
                : "An error occurred while submitting your donation. Please try again.");
        }
    }

    // =========================================================
    // RECEIPT FILE NAME
    // =========================================================

    private const decimal MaxDonationAmount = 100000000m;   // PKR 10 crore

    /// <summary>
    /// Returns the mobile number with country code ("+92 321 2427626" for Pakistan, "+&lt;digits&gt;" otherwise),
    /// or null if it cannot be valid. Local 03XX numbers are taken as Pakistan (+92); other countries need a + or 00 prefix.
    /// </summary>
    private static string NormalizeMobile(string value)
    {
        value = (value ?? "").Trim();

        if (value.Length == 0)
            return "";

        bool plus = value[0] == '+';
        StringBuilder sb = new StringBuilder();

        foreach (char c in value)
        {
            if (c >= '0' && c <= '9') sb.Append(c);
            else if ((c == '+' && sb.Length == 0 && value[0] == '+') || c == ' ' || c == '-' || c == '(' || c == ')') continue;
            else return null;
        }

        string d = sb.ToString();

        if (!plus)
        {
            if (d.StartsWith("00")) d = d.Substring(2);
            else if (d.StartsWith("0")) d = "92" + d.Substring(1);
            else if (d.Length == 10 && d[0] == '3') d = "92" + d;
            else if (!(d.StartsWith("92") && d.Length == 12)) return null;
        }

        if (d.Length < 8 || d.Length > 15)
            return null;

        if (d.StartsWith("92"))
            return d.Length == 12 ? "+92 " + d.Substring(2, 3) + " " + d.Substring(5) : null;

        return "+" + d;
    }

    private const int DuplicateWindowHours = 24;

    /// <summary>Reference of an earlier, non-declined donation by this donor with the same type, amount and date; "" if none.</summary>
    private string FindRecentDuplicate(string email, int paymentForID, decimal amount, DateTime paymentDate)
    {
        try
        {
            cls_PublicDonation history = new cls_PublicDonation { Email = email };
            DataSet ds = new DataSet();

            if (!history.LoadByEmail(ref ds) || ds.Tables.Count == 0)
                return "";

            DateTime since = DateTime.Now.AddHours(-DuplicateWindowHours);

            foreach (DataRow r in ds.Tables[0].Rows)
            {
                if (Convert.ToString(r["Status"]).Equals("Declined", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (Convert.ToDateTime(r["SubmittedOn"]) < since)
                    continue;

                if (Convert.ToInt32(r["PaymentForID"]) == paymentForID &&
                    Convert.ToDecimal(r["Amount"]) == amount &&
                    Convert.ToDateTime(r["PaymentDate"]).Date == paymentDate.Date)
                {
                    return Convert.ToString(r["ReferenceNo"]);
                }
            }
        }
        catch (Exception ex)
        {
            // never block a donation because the duplicate check itself failed
            System.Diagnostics.Trace.TraceError("Public donation duplicate check: " + ex);
        }

        return "";
    }

    /// <summary>Checks the first bytes of the upload against the signature of the type its extension claims.</summary>
    private static bool ReceiptContentMatchesExtension(HttpPostedFile file, string extension)
    {
        byte[] head = new byte[8];
        int read;

        try
        {
            file.InputStream.Position = 0;
            read = file.InputStream.Read(head, 0, head.Length);
            file.InputStream.Position = 0;
        }
        catch
        {
            return false;
        }

        if (read < 4)
            return false;

        switch (extension)
        {
            case ".jpg":
            case ".jpeg":
                return head[0] == 0xFF && head[1] == 0xD8 && head[2] == 0xFF;

            case ".png":
                return read >= 8 && head[0] == 0x89 && head[1] == 0x50 && head[2] == 0x4E && head[3] == 0x47
                    && head[4] == 0x0D && head[5] == 0x0A && head[6] == 0x1A && head[7] == 0x0A;

            case ".pdf":
                return head[0] == 0x25 && head[1] == 0x50 && head[2] == 0x44 && head[3] == 0x46;   // "%PDF"

            default:
                return false;
        }
    }

    private static readonly string[] ReservedFileNames =
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    };

    /// <summary>
    /// Saves the upload under its original name (cleaned up). If a file with that name already
    /// exists, " (2)", " (3)" ... is added, so one donor can never overwrite another donor's receipt.
    /// Returns the file name that was saved (this is what goes in tb_PublicDonation.ReceiptFile).
    /// </summary>
    private static string SaveReceiptWithOriginalName(HttpPostedFile file, string folder, string extension)
    {
        string baseName = CleanFileName(Path.GetFileNameWithoutExtension(Path.GetFileName(file.FileName)));

        for (int i = 1; i <= 1000; i++)
        {
            string name = (i == 1 ? baseName : baseName + " (" + i + ")") + extension;
            string path = Path.Combine(folder, name);

            try
            {
                // CreateNew fails if the file exists, so two uploads at the same moment can't take the same name
                using (FileStream fs = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    file.InputStream.Position = 0;
                    file.InputStream.CopyTo(fs);
                }

                return name;
            }
            catch (IOException)
            {
                if (!File.Exists(path))
                    throw;          // a real disk error, not a name clash

                // name taken: try the next number
            }
        }

        // extremely unlikely: fall back to a unique name that still shows the original
        string fallback = baseName + "-" + Guid.NewGuid().ToString("N").Substring(0, 8) + extension;
        file.SaveAs(Path.Combine(folder, fallback));
        return fallback;
    }

    /// <summary>Keeps letters, digits, spaces and - _ . ( ); removes anything unsafe for a file name or URL.</summary>
    private static string CleanFileName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "receipt";

        StringBuilder sb = new StringBuilder(name.Length);

        foreach (char c in name)
        {
            if (char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_' || c == '.' || c == '(' || c == ')')
                sb.Append(c);
            else
                sb.Append('_');
        }

        string clean = System.Text.RegularExpressions.Regex.Replace(sb.ToString(), @"\s+", " ")
                                                           .Trim(' ', '.', '_');

        if (clean.Length > 80)
            clean = clean.Substring(0, 80).TrimEnd(' ', '.', '_');

        if (clean.Length == 0)
            clean = "receipt";

        if (Array.IndexOf(ReservedFileNames, clean.ToUpperInvariant()) >= 0)
            clean = "receipt-" + clean;

        return clean;
    }

    // =========================================================
    // SLIP (PDF, downloaded from the donation history grid)
    // =========================================================

    // "Download Slip" link in the donation history grid
    protected void gvDonationHistory_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        if (e.CommandName != "slip")
            return;

        string email = VerifiedEmail;
        int id;

        if (!IsValidEmail(email) || !int.TryParse(Convert.ToString(e.CommandArgument), out id))
        {
            ShowError("Please verify your email to download a slip.");
            return;
        }

        cls_PublicDonation donation = new cls_PublicDonation
        {
            DonationID = id.ToString(),
            Email = email
        };

        DataSet ds = new DataSet();

        if (!donation.LoadByID(ref ds) || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            ShowError("Donation record could not be found.");
            return;
        }

        DataRow row = ds.Tables[0].Rows[0];

        DownloadSlipPdf(
            Convert.ToString(row["ReferenceNo"]),
            Convert.ToString(row["DonorName"]),
            email,
            Convert.ToString(row["PaymentForName"]),
            Convert.ToDecimal(row["Amount"]),
            Convert.ToDateTime(row["PaymentDate"]),
            Convert.ToDateTime(row["SubmittedOn"]),
            Convert.ToString(row["Status"])
        );
    }

    private static string Enc(string value)
    {
        return HttpUtility.HtmlEncode(value ?? "");
    }

    private void DownloadSlipPdf(
        string reference,
        string name,
        string email,
        string paymentFor,
        decimal amount,
        DateTime paymentDate,
        DateTime submittedOn,
        string status)
    {
        string html = @"
        <html><head><style>
        body{font-family:Arial,sans-serif;font-size:12px;color:#1c2738;padding:20px}
        .head{text-align:center;border-bottom:3px solid #b32132;padding-bottom:14px;margin-bottom:18px}
        h2{margin:0 0 4px;color:#0f1d33;letter-spacing:.5px}
        .sub{color:#6b778c}
        .status{border:1px solid #f3dca8;background:#fff7e6;color:#7a5414;padding:12px;text-align:center;font-weight:bold;margin:18px 0;border-radius:6px}
        table{width:100%;border-collapse:collapse}
        td{padding:11px 6px;border-bottom:1px solid #e4e9f1}
        td:first-child{color:#6b778c;width:38%}
        td:last-child{font-weight:bold;color:#0f1d33}
        .note{margin-top:22px;color:#6b778c;font-size:11px;text-align:center}
        </style></head><body>
        <div class='head'><h2>KATHIAWAR SUNNI VOHRA JAMAT</h2>
        <div class='sub'>Public Donation Submission Slip</div></div>
        <div class='status'>PAYMENT SUBMITTED &ndash; AWAITING ACKNOWLEDGEMENT<br/>
        <small style='font-weight:normal'>This is not an official confirmed donation receipt.</small></div>
        <table>
        <tr><td>Reference Number</td><td>" + Enc(reference) + @"</td></tr>
        <tr><td>Payment Date</td><td>" + paymentDate.ToString("dd-MM-yyyy") + @"</td></tr>
        <tr><td>Donor Name</td><td>" + Enc(name) + @"</td></tr>
        <tr><td>Email</td><td>" + Enc(email) + @"</td></tr>
        <tr><td>Payment For</td><td>" + Enc(paymentFor) + @"</td></tr>
        <tr><td>Amount</td><td>PKR " + amount.ToString("N2") + @"</td></tr>
        <tr><td>Submitted On</td><td>" + submittedOn.ToString("dd-MM-yyyy hh:mm tt") + @"</td></tr>
        <tr><td>Status</td><td>" + Enc(StatusText(status)) + @"</td></tr>
        </table>
        <div class='note'>This slip confirms submission of donation information only. The donation will be treated as received after acknowledgement by KSVJ.</div>
        </body></html>";

        byte[] bytes;

        try
        {
            HtmlToPdf converter = new HtmlToPdf();
            converter.Options.PdfPageSize = PdfPageSize.A4;
            converter.Options.PdfPageOrientation = PdfPageOrientation.Portrait;
            converter.Options.MarginTop = 25;
            converter.Options.MarginBottom = 25;
            converter.Options.MarginLeft = 25;
            converter.Options.MarginRight = 25;

            PdfDocument pdf = converter.ConvertHtmlString(html);
            bytes = pdf.Save();
            pdf.Close();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("Public donation slip PDF: " + ex);
            ShowError("Unable to create the PDF right now: " + ex.Message);
            return;
        }

        string fileRef = reference ?? "";
        foreach (char c in Path.GetInvalidFileNameChars())
            fileRef = fileRef.Replace(c, '-');

        Response.Clear();
        Response.ClearHeaders();
        Response.Buffer = true;
        Response.ContentType = "application/pdf";
        Response.AddHeader("Content-Disposition", "attachment; filename=\"KSVJ-Donation-Slip-" + fileRef + ".pdf\"");
        Response.AddHeader("Content-Length", bytes.Length.ToString());
        Response.BinaryWrite(bytes);
        Response.Flush();

        // without this the page's own HTML is rendered after the PDF bytes (corrupt/oversized file)
        Response.SuppressContent = true;
        HttpContext.Current.ApplicationInstance.CompleteRequest();
    }

    // =========================================================
    // DONATION EMAIL
    // =========================================================

    private void SendDonationEmail(
        string donorName,
        string donorEmail,
        string reference,
        decimal amount,
        string paymentFor)
    {
        try
        {
            string smtpHost = ConfigurationManager.AppSettings["SMTP_Host"];
            int smtpPort = int.Parse(ConfigurationManager.AppSettings["SMTP_Port"]);
            string smtpUser = ConfigurationManager.AppSettings["SMTP_Username"];
            string smtpPass = ConfigurationManager.AppSettings["SMTP_Password"];
            string smtpFrom = ConfigurationManager.AppSettings["SMTP_From"];
            int maxRetries = int.Parse(ConfigurationManager.AppSettings["SMTP_MaxRetries"] ?? "3");
            bool ignoreCert = bool.Parse(ConfigurationManager.AppSettings["SMTP_IgnoreInvalidCert"] ?? "false");

            string emailBody = clsEmailTemplate.Build(
                "Donation Received",
                donorName,
                "Your donation details have been submitted successfully. Your payment is awaiting acknowledgement.",
                new List<KeyValuePair<string, string>>
                {
                    new KeyValuePair<string, string>("Reference Number", reference),
                    new KeyValuePair<string, string>("Payment For", paymentFor),
                    new KeyValuePair<string, string>("Amount", "PKR " + amount.ToString("N2")),
                    new KeyValuePair<string, string>("Status", "Under Review")
                },
                null,
                null,
                "Thank you for supporting Kathiawar Sunni Vohra Jamat."
            );

            clsSendImplicitSslEmail.SendEmail(
                smtpHost, smtpPort, smtpUser, smtpPass, smtpFrom, "KSVJ",
                donorEmail, "", "Donation Received - Pending Verification",
                emailBody, null, null, maxRetries, ignoreCert,
                "Donation Received", null
            );
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError(
                "Public donation email: " + ex);
        }
    }

    // =========================================================
    // HELPERS
    // =========================================================

    private bool IsValidEmail(string email)
    {
        try
        {
            return !string.IsNullOrWhiteSpace(email) &&
                new System.Net.Mail.MailAddress(email).Address
                    .Equals(email, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    private void ShowError(string message)
    {
        lblMessage.CssClass = "ksvj-alert ksvj-alert-error";
        lblMessage.Attributes["role"] = "alert";
        lblMessage.Text = Server.HtmlEncode(message);
    }

    private void ShowInfo(string message)
    {
        lblMessage.CssClass = "ksvj-alert ksvj-alert-success";
        lblMessage.Attributes["role"] = "status";
        lblMessage.Text = Server.HtmlEncode(message);
    }

    private void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch { }
    }
}
