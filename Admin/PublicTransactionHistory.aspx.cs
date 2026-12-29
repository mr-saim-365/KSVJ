using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Globalization;
using System.IO;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class Admin_PublicTransactionHistory : System.Web.UI.Page
{
    private const int PageSize = 25;

    // ---------------------------------------------------------
    // State
    // ---------------------------------------------------------

    protected string CurrentTab
    {
        get { return Convert.ToString(ViewState["Tab"] ?? "Pending"); }
        set { ViewState["Tab"] = value; }
    }

    protected bool IsPendingTab
    {
        get { return CurrentTab == "Pending"; }
    }

    private int PageNo
    {
        get { return ViewState["PageNo"] == null ? 1 : (int)ViewState["PageNo"]; }
        set { ViewState["PageNo"] = value < 1 ? 1 : value; }
    }

    private string SearchText
    {
        get { return Convert.ToString(ViewState["Search"] ?? ""); }
        set { ViewState["Search"] = value ?? ""; }
    }

    // ---------------------------------------------------------
    // Page
    // ---------------------------------------------------------

    protected void Page_Load(object sender, EventArgs e)
    {
        // Same login key the master page uses. Adjust the redirect to your login page if different.
        if (Session["UserId"] == null || string.IsNullOrWhiteSpace(Convert.ToString(Session["UserId"])))
        {
            Response.Redirect("~/Default.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
            return;
        }

        if (!IsPostBack)
        {
            string tab = Request.QueryString["tab"];
            if (tab == "Acknowledged" || tab == "Declined")
                CurrentTab = tab;

            BindAccounts();
            BindAll();
        }
    }

    private clsVoucherEntry NewVoucherEntry()
    {
        return new clsVoucherEntry
        {
            CompanyId = Convert.ToString(Session["CompanyId"]),
            UserId = Convert.ToString(Session["UserId"]),
            CountryId = Convert.ToString(Session["CountryId"]),
            RoleId = Convert.ToString(Session["RoleId"])
        };
    }

    // Payment Type Accounts (Setup -> Member -> Payment Type Accounts) of the receipt types: R Account = income (credit),
    // Rv Account = cash / bank (debit). The Acknowledge pop-up pre-selects both from the donation's "Payment For".
    protected string PaymentTypeAccountsJson
    {
        get
        {
            var list = new List<Dictionary<string, string>>();

            try
            {
                var obj = new clsSupportAccount { CompanyID = Convert.ToString(Session["CompanyId"]) };
                var ds = new DataSet();

                if (obj.LoadList("3", ref ds) && ds.Tables.Count > 0)
                {
                    foreach (DataRow r in ds.Tables[0].Rows)
                    {
                        list.Add(new Dictionary<string, string>
                        {
                            { "name", Convert.ToString(r["SupportName"]).Trim() },
                            { "r",    Convert.ToString(r["RAccount"]).Trim() },
                            { "rv",   Convert.ToString(r["RvAccount"]).Trim() }
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Payment type accounts: " + ex);
            }

            return new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(list).Replace("</", "<\\/");
        }
    }

    // Bank / cash accounts (1306..., 1307...) for the debit side, revenue accounts (4...) for the credit side - transaction accounts only
    private void BindAccounts()
    {
        ddlBankAccount.Items.Clear();
        ddlRevenueAccount.Items.Clear();
        ddlBankAccount.Items.Add(new ListItem("Select bank account", ""));
        ddlRevenueAccount.Items.Add(new ListItem("Select revenue account", ""));

        DataSet ds = new DataSet();
        clsVoucherEntry v = NewVoucherEntry();

        if (!v.LoadAccounts(ref ds) || ds.Tables.Count == 0)
        {
            Toast("error", "Could not load the account list: " + v.ErrMessage);
            return;
        }

        foreach (DataRow r in ds.Tables[0].Rows)
        {
            string id = Convert.ToString(r["AccountID"]).Trim();
            string text = id + " - " + Convert.ToString(r["AccountTitle"]).Trim();

            if (id.StartsWith("1306") || id.StartsWith("1307"))      // cash in hand / pay order, and bank accounts
                ddlBankAccount.Items.Add(new ListItem(text, id));
            else if (id.StartsWith("4"))
                ddlRevenueAccount.Items.Add(new ListItem(text, id));
        }
    }

    private void BindAll()
    {
        BindCounts();
        BindList();
        SetTabState();
    }

    private void BindCounts()
    {
        cls_PublicDonation obj = new cls_PublicDonation { Search = SearchText, Source = ddlSource.SelectedValue };
        DataSet ds = new DataSet();

        int pending = 0, ack = 0, dec = 0;

        if (obj.AdminCounts(ref ds) && ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0)
        {
            DataRow r = ds.Tables[0].Rows[0];
            pending = Convert.ToInt32(r["PendingCount"]);
            ack = Convert.ToInt32(r["AcknowledgedCount"]);
            dec = Convert.ToInt32(r["DeclinedCount"]);
        }

        ViewState["CntPending"] = pending;
        ViewState["CntAck"] = ack;
        ViewState["CntDec"] = dec;
    }

    private void BindList()
    {
        cls_PublicDonation obj = new cls_PublicDonation
        {
            Status = CurrentTab,
            Search = SearchText,
            Source = ddlSource.SelectedValue,
            PageNo = PageNo,
            PageSize = PageSize
        };

        DataSet ds = new DataSet();
        DataTable dt = null;

        if (obj.AdminList(ref ds) && ds.Tables.Count > 0)
            dt = ds.Tables[0];
        else if (!string.IsNullOrWhiteSpace(obj.ErrMessage))
            Toast("error", "Could not load donations: " + obj.ErrMessage);

        AddVoucherIds(dt);

        int total = dt != null && dt.Rows.Count > 0 ? Convert.ToInt32(dt.Rows[0]["TotalRows"]) : 0;

        // a page past the end (e.g. the last item on the last page was just processed): step back one page
        if (dt != null && dt.Rows.Count == 0 && PageNo > 1)
        {
            PageNo = PageNo - 1;
            BindList();
            return;
        }

        bool any = dt != null && dt.Rows.Count > 0;

        rptDonations.DataSource = any ? dt : null;
        rptDonations.DataBind();

        pnlList.Visible = any;
        pnlEmpty.Visible = !any;

        if (!any)
        {
            litEmpty.Text = !string.IsNullOrWhiteSpace(SearchText)
                ? "No donations match &ldquo;" + HttpUtility.HtmlEncode(SearchText) + "&rdquo; in this tab."
                : IsPendingTab
                    ? "Nothing is waiting for confirmation. All caught up!"
                    : "No " + CurrentTab.ToLowerInvariant() + " donations yet.";
        }

        int pages = Math.Max(1, (int)Math.Ceiling(total / (double)PageSize));
        int from = total == 0 ? 0 : (PageNo - 1) * PageSize + 1;
        int to = Math.Min(PageNo * PageSize, total);

        lblShowing.Text = total == 0 ? "Showing 0 of 0" : string.Format("Showing {0:N0} to {1:N0} of {2:N0}", from, to, total);
        lblPage.Text = string.Format("Page {0} of {1}", PageNo, pages);

        lnkPrev.Enabled = PageNo > 1;
        lnkNext.Enabled = PageNo < pages;
    }

    // the list procedure does not return VoucherId, so add that column from the table
    private void AddVoucherIds(DataTable dt)
    {
        if (dt == null)
            return;

        if (!dt.Columns.Contains("VoucherId"))
            dt.Columns.Add("VoucherId", typeof(string));
        if (!dt.Columns.Contains("Source"))
            dt.Columns.Add("Source", typeof(string));

        if (dt.Rows.Count == 0)
            return;

        List<string> ids = new List<string>();
        foreach (DataRow r in dt.Rows)
        {
            int id;
            if (int.TryParse(Convert.ToString(r["DonationID"]), out id)) ids.Add(id.ToString());
        }

        DataSet ds = new DataSet();
        cls_PublicDonation obj = new cls_PublicDonation();

        if (!obj.LoadVoucherIds(string.Join(",", ids.ToArray()), ref ds) || ds.Tables.Count == 0)
            return;                         // column not created yet (script not run): just show no voucher

        foreach (DataRow v in ds.Tables[0].Rows)
        {
            DataRow[] match = dt.Select("DonationID = " + Convert.ToInt32(v["DonationID"]));
            foreach (DataRow m in match)
            {
                m["Source"] = Convert.ToString(v["Source"]);
                if (v["VoucherId"] != DBNull.Value) m["VoucherId"] = Convert.ToString(v["VoucherId"]);
            }
        }
    }

    protected string VoucherText(object voucherId)
    {
        string v = Convert.ToString(voucherId);
        return v.Length == 0 ? "" : "RV #" + HttpUtility.HtmlEncode(v);
    }

    private void SetTabState()
    {
        SetTab(lnkTabPending, "t-pending", "Pending", "fa-regular fa-clock", "Waiting for Confirmation", "CntPending");
        SetTab(lnkTabAck, "t-ack", "Acknowledged", "fa-regular fa-circle-check", "Acknowledged", "CntAck");
        SetTab(lnkTabDec, "t-dec", "Declined", "fa-regular fa-circle-xmark", "Declined", "CntDec");
    }

    // LinkButton.Text is rendered as-is, so the icon and count badge go in as HTML (all fixed strings + a number)
    private void SetTab(LinkButton tab, string css, string key, string icon, string label, string countKey)
    {
        int count = ViewState[countKey] == null ? 0 : (int)ViewState[countKey];

        tab.CssClass = "pdh-tab " + css + (CurrentTab == key ? " active" : "");
        tab.Text = "<i class=\"" + icon + "\"></i> " + label
                 + " <span class=\"cnt\">" + count.ToString("N0") + "</span>";
    }

    // ---------------------------------------------------------
    // Events
    // ---------------------------------------------------------

    protected void Tab_Command(object sender, CommandEventArgs e)
    {
        string tab = Convert.ToString(e.CommandArgument);
        CurrentTab = tab == "Acknowledged" || tab == "Declined" ? tab : "Pending";
        PageNo = 1;
        BindAll();
    }

    protected void btnSearch_Click(object sender, EventArgs e)
    {
        SearchText = txtSearch.Text.Trim();
        PageNo = 1;
        BindAll();
    }

    protected void btnClear_Click(object sender, EventArgs e)
    {
        txtSearch.Text = "";
        SearchText = "";
        PageNo = 1;
        BindAll();
    }

    protected void ddlSource_Changed(object sender, EventArgs e)
    {
        PageNo = 1;
        BindAll();
    }

    // ---------------------------------------------------------
    // Walk-in donation (given in person at the office)
    // ---------------------------------------------------------

    protected void btnNewWalkIn_Click(object sender, EventArgs e)
    {
        var types = new clsSupportAccount { CompanyID = Convert.ToString(Session["CompanyId"]) };
        var ds = new DataSet();

        ddlWFor.Items.Clear();
        ddlWFor.Items.Add(new ListItem("Select", ""));

        if (types.LoadList("3", ref ds) && ds.Tables.Count > 0)
            foreach (DataRow r in ds.Tables[0].Rows)
                ddlWFor.Items.Add(new ListItem(Convert.ToString(r["SupportName"]).Trim(), Convert.ToString(r["SupportId"])));

        foreach (TextBox box in new[] { txtWName, txtWFather, txtWMobile, txtWEmail, txtWAddress, txtWAmount, txtWNote })
            box.Text = "";

        ddlWMethod.SelectedIndex = 0;
        txtWDate.Text = DateTime.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        pnlWalkIn.Visible = true;
        BindAll();
    }

    protected void btnCancelWalkIn_Click(object sender, EventArgs e)
    {
        pnlWalkIn.Visible = false;
        BindAll();
    }

    protected void btnSaveWalkIn_Click(object sender, EventArgs e)
    {
        string name = txtWName.Text.Trim();
        string email = txtWEmail.Text.Trim();
        decimal amount;
        DateTime date;
        string error = "";

        if (name.Length == 0) error = "Enter the donor\u0027s name.";
        else if (ddlWFor.SelectedValue.Length == 0) error = "Choose what the payment is for.";
        else if (!decimal.TryParse(txtWAmount.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out amount) || amount <= 0)
            error = "Enter a valid amount.";
        else if (!DateTime.TryParseExact(txtWDate.Text.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date) || date > DateTime.Today)
            error = "Enter the payment date; it cannot be in the future.";
        else if (email.Length > 0 && !System.Text.RegularExpressions.Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
            error = "The email address is not valid.";

        string fileName = "";

        if (error.Length == 0 && fuWReceipt.HasFile)
            error = SaveWalkInReceipt(out fileName);

        if (error.Length == 0)
        {
            decimal.TryParse(txtWAmount.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out amount);

            var donation = new cls_PublicDonation
            {
                DonorName = name,
                FatherName = txtWFather.Text.Trim(),
                Email = email,
                Mobile = txtWMobile.Text.Trim(),
                Address = txtWAddress.Text.Trim(),
                PaymentForID = ddlWFor.SelectedValue,
                PaymentForName = ddlWFor.SelectedItem.Text,
                PaymentDate = txtWDate.Text.Trim(),
                PaymentMethod = ddlWMethod.SelectedValue,
                Amount = amount.ToString("0.00", CultureInfo.InvariantCulture),
                Remarks = txtWNote.Text.Trim(),
                ReceiptFile = fileName
            };

            if (donation.AddWalkIn(Convert.ToString(Session["UserId"])))
            {
                pnlWalkIn.Visible = false;
                CurrentTab = "Pending";
                PageNo = 1;
                Toast("success", "Walk-in donation " + donation.ReferenceNo + " saved. It is waiting for confirmation.");
                BindAll();
                return;
            }

            error = "Could not save: " + donation.ErrMessage;
        }

        Toast("error", error);
        BindAll();
    }

    // optional slip or receipt, kept with the online receipts (direct URL access to that folder is blocked)
    private string SaveWalkInReceipt(out string fileName)
    {
        fileName = "";
        string ext = Path.GetExtension(fuWReceipt.FileName).ToLowerInvariant();

        if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".pdf")
            return "Attach a JPG, PNG or PDF file.";
        if (fuWReceipt.PostedFile.ContentLength <= 0 || fuWReceipt.PostedFile.ContentLength > 5 * 1024 * 1024)
            return "The file must be 5 MB or smaller.";

        string folder = Server.MapPath("~/Admin/Documents/PublicDonationReceipts/");
        Directory.CreateDirectory(folder);
        fileName = "walkin-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 6) + ext;
        fuWReceipt.PostedFile.SaveAs(Path.Combine(folder, fileName));
        return "";
    }

    protected void lnkPrev_Click(object sender, EventArgs e)
    {
        PageNo = PageNo - 1;
        BindList();
        SetTabState();
    }

    protected void lnkNext_Click(object sender, EventArgs e)
    {
        PageNo = PageNo + 1;
        BindList();
        SetTabState();
    }

    protected void btnConfirmAction_Click(object sender, EventArgs e)
    {
        string action = hfAction.Value;
        string remarks = (txtAdminRemarks.Text ?? "").Trim();
        int donationID;

        txtAdminRemarks.Text = "";

        if (!int.TryParse(hfDonationID.Value, out donationID) || donationID <= 0 ||
            (action != "Acknowledged" && action != "Declined"))
        {
            Toast("error", "Invalid request. Please try again.");
            BindAll();
            return;
        }

        if (action == "Declined" && remarks.Length == 0)
        {
            Toast("error", "Please give a reason for declining.");
            BindAll();
            return;
        }

        if (remarks.Length > 1000)
            remarks = remarks.Substring(0, 1000);

        // acknowledging = money received: post a Receipt Voucher first (bank debit, revenue credit, dated the payment date)
        string voucherId = "";

        if (action == "Acknowledged")
        {
            if (string.IsNullOrEmpty(ddlBankAccount.SelectedValue) || string.IsNullOrEmpty(ddlRevenueAccount.SelectedValue))
            {
                Toast("error", "Please choose the bank account and the revenue account.");
                BindAll();
                return;
            }

            string voucherError = CreatePostedReceiptVoucher(donationID, ddlBankAccount.SelectedValue, ddlRevenueAccount.SelectedValue, out voucherId);

            if (voucherError.Length > 0)
            {
                Toast("error", voucherError);
                BindAll();
                return;
            }
        }

        cls_PublicDonation obj = new cls_PublicDonation
        {
            DonationID = donationID.ToString(),
            Status = action,
            AdminRemarks = remarks,
            VerifiedBy = CurrentUserLabel()
        };

        DataSet ds = new DataSet();

        if (!obj.UpdateStatus(ref ds))
        {
            DiscardVoucher(voucherId);
            Toast("error", "Could not update the donation: " + obj.ErrMessage);
            BindAll();
            return;
        }

        if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            DiscardVoucher(voucherId);
            Toast("warning", "This donation was already processed by someone else.");
            BindAll();
            return;
        }

        if (voucherId.Length > 0)
        {
            cls_PublicDonation link = new cls_PublicDonation { DonationID = donationID.ToString() };
            if (!link.SetVoucher(voucherId))
                System.Diagnostics.Trace.TraceError("Public donation voucher link: " + link.ErrMessage);
        }

        DataRow r = ds.Tables[0].Rows[0];
        string reference = Convert.ToString(r["ReferenceNo"]);

        bool emailed = SendDecisionEmail(
            Convert.ToString(r["DonorName"]),
            Convert.ToString(r["Email"]),
            reference,
            r["Amount"] == DBNull.Value ? 0m : Convert.ToDecimal(r["Amount"]),
            Convert.ToString(r["PaymentForName"]),
            action,
            remarks);

        string msg = (action == "Acknowledged"
                         ? "Donation " + reference + " acknowledged. Receipt Voucher " + voucherId + " posted"
                           + (_postedForMember ? " and added to the member's contributions." : ".")
                         : "Donation " + reference + " declined.")
                     + (emailed ? " The donor has been emailed."
                         : Convert.ToString(r["Email"]).Trim().Length == 0 ? " No email on record for this donor."
                         : " (The email to the donor could not be sent.)");

        Toast(action == "Acknowledged" ? "success" : "info", msg);
        BindAll();
    }

    // ---------------------------------------------------------
    // Receipt voucher
    // ---------------------------------------------------------

    /// <summary>Creates and posts an RV: debit the bank account, credit the revenue account. Returns "" on success, else the error.</summary>
    private string CreatePostedReceiptVoucher(int donationID, string bankAccountId, string revenueAccountId, out string voucherId)
    {
        voucherId = "";

        // everything about the donation comes from the database, never from the browser
        cls_PublicDonation d = new cls_PublicDonation { DonationID = donationID.ToString() };
        DataSet ds = new DataSet();

        if (!d.LoadForVoucher(ref ds) || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
            return "Could not read the donation: " + d.ErrMessage;

        DataRow r = ds.Tables[0].Rows[0];

        if (!Convert.ToString(r["Status"]).Equals("Pending", StringComparison.OrdinalIgnoreCase))
            return "This donation was already processed.";

        if (r["VoucherId"] != DBNull.Value)
            return "A voucher already exists for this donation (" + Convert.ToString(r["VoucherId"]) + ").";

        string reference = Convert.ToString(r["ReferenceNo"]);
        string donor = Convert.ToString(r["DonorName"]);
        string paymentFor = Convert.ToString(r["PaymentForName"]);
        decimal amount = Convert.ToDecimal(r["Amount"]);
        string date = Convert.ToDateTime(r["PaymentDate"]).ToString(modGeneral.SHORTDATEFORMATDISPLAY, CultureInfo.InvariantCulture);

        string narration = "Public donation " + reference + " - " + donor + " (" + paymentFor + ")";

        // A donor who is a member (one active member with this e-mail): the donation goes into the member's contribution
        // (Other Contributions on Member Fee Receipt) with Save & Lock, and the database posts the receipt voucher itself.
        string email = ds.Tables[0].Columns.Contains("Email") ? Convert.ToString(r["Email"]) : "";
        int paymentForId;
        string memberId = ds.Tables[0].Columns.Contains("PaymentForID") && int.TryParse(Convert.ToString(r["PaymentForID"]), out paymentForId) && paymentForId > 0
            ? d.FindMemberIdByEmail(Convert.ToString(Session["CompanyId"]), email)
            : "";

        if (memberId.Length > 0)
        {
            string error = CreateMemberContribution(memberId, Convert.ToString(r["PaymentForID"]), bankAccountId, amount, date, narration, out voucherId);
            if (error.Length > 0)
                return error;

            return "";
        }

        string lines = new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(new[]
        {
            new { account = revenueAccountId, narration = narration, debit = 0m, credit = amount }
        });

        clsVoucherEntry v = NewVoucherEntry();

        if (!v.Save("", "RV", date, bankAccountId, bankAccountId.StartsWith("1306") ? "Cash" : "Bank", narration, reference, lines, true))
            return "The voucher could not be created: " + (string.IsNullOrEmpty(v.ResultMessage) ? v.ErrMessage : v.ResultMessage);

        voucherId = v.SavedVoucherId;
        return "";
    }

    // Member donor: add the receipt to the member's contribution, locked. sp_tb_member_monthly_fee_ins then creates and posts the
    // receipt voucher: Dr the received-in account (bank), Cr the R Account of the payment type (Payment Type Accounts).
    private string CreateMemberContribution(string memberId, string supportId, string bankAccountId, decimal amount,
                                            string date, string narration, out string voucherId)
    {
        voucherId = "";

        string companyId = Convert.ToString(Session["CompanyId"]);

        // the credit side must be known before anything is written
        var types = new clsSupportAccount { CompanyID = companyId };
        var typeData = new DataSet();
        bool hasR = false;

        if (types.LoadList("3", ref typeData) && typeData.Tables.Count > 0)
        {
            foreach (DataRow t in typeData.Tables[0].Rows)
            {
                if (Convert.ToString(t["SupportId"]) == supportId)
                {
                    hasR = Convert.ToString(t["RAccount"]).Trim().Length > 0;
                    break;
                }
            }
        }

        if (!hasR)
            return "This payment type has no R Account (income). Set it in Setup > Member > Payment Type Accounts, then acknowledge.";

        var fee = new clsmemberContribution
        {
            CompanyID = companyId,
            MemberID = memberId,
            AccountID = bankAccountId,
            SupportId = supportId,
            TransType = "3",
            TransDate = date,
            ChequeNo = "",
            ChequeDate = "",
            Credit = amount.ToString(CultureInfo.InvariantCulture),
            Debit = "0",
            Narration = narration,
            PaymentMode = "1",
            Locked = "1",
            PostDate = DateTime.Now.ToString(modGeneral.SHORTDATEFORMATDISPLAY)
        };

        if (!fee.InsertMemberMonthlyFee())
            return "The member's contribution could not be saved and locked: " + fee.ErrMessage
                 + " (check the member's Other Contributions for an unlocked receipt).";

        // the voucher number the database gave the locked receipt
        var back = new clsmemberContribution { MemberID = memberId, MemberFeeID = fee.MemberFeeID, VoucherID = "" };

        if (back.LoadMemberFeeIDWise())
            voucherId = back.VoucherID;

        if (string.IsNullOrEmpty(voucherId))
            return "The member's contribution was saved but no voucher was created. Open the member's Other Contributions and lock it there.";

        _postedForMember = true;
        return "";
    }

    private bool _postedForMember;

    // takes back a voucher this page just created (the donation status could not be saved)
    private void DiscardVoucher(string voucherId)
    {
        if (string.IsNullOrEmpty(voucherId))
            return;

        // a member's locked contribution owns its voucher: taking only the voucher back would break the member's record
        if (_postedForMember)
        {
            System.Diagnostics.Trace.TraceError("Public donation: member contribution voucher " + voucherId + " kept although the donation status was not saved.");
            return;
        }

        try
        {
            clsVoucherEntry v = NewVoucherEntry();
            v.RoleId = "1";                       // internal rollback of our own voucher
            if (v.Unpost(voucherId))
                v.Delete(voucherId);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("Public donation voucher rollback: " + ex);
        }
    }

    // ---------------------------------------------------------
    // Email to donor
    // ---------------------------------------------------------

    private bool SendDecisionEmail(string donorName, string donorEmail, string reference,
                                   decimal amount, string paymentFor, string action, string remarks)
    {
        if (string.IsNullOrWhiteSpace(donorEmail))
            return false;

        try
        {
            string smtpHost = ConfigurationManager.AppSettings["SMTP_Host"];
            int smtpPort = int.Parse(ConfigurationManager.AppSettings["SMTP_Port"]);
            string smtpUser = ConfigurationManager.AppSettings["SMTP_Username"];
            string smtpPass = ConfigurationManager.AppSettings["SMTP_Password"];
            string smtpFrom = ConfigurationManager.AppSettings["SMTP_From"];
            int maxRetries = int.Parse(ConfigurationManager.AppSettings["SMTP_MaxRetries"] ?? "3");
            bool ignoreCert = bool.Parse(ConfigurationManager.AppSettings["SMTP_IgnoreInvalidCert"] ?? "false");

            bool ack = action == "Acknowledged";

            List<KeyValuePair<string, string>> rows = new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("Reference Number", reference),
                new KeyValuePair<string, string>("Payment For", paymentFor),
                new KeyValuePair<string, string>("Amount", "PKR " + amount.ToString("N2")),
                new KeyValuePair<string, string>("Status", ack ? "Acknowledged" : "Declined")
            };

            if (!string.IsNullOrWhiteSpace(remarks))
                rows.Add(new KeyValuePair<string, string>(ack ? "Remarks" : "Reason", remarks));

            string body = clsEmailTemplate.Build(
                ack ? "Donation Acknowledged" : "Donation Could Not Be Verified",
                donorName,
                ack
                    ? "Your donation has been verified and received by Kathiawar Sunni Vohra Jamat. JazakAllah Khair for your support."
                    : "We were unable to verify the payment for your donation. Please see the reason below. If you believe this is a mistake, contact the Jamat office with your reference number.",
                rows,
                null,
                null,
                "Thank you for supporting Kathiawar Sunni Vohra Jamat."
            );

            clsSendImplicitSslEmail.SendEmail(
                smtpHost, smtpPort, smtpUser, smtpPass, smtpFrom, "KSVJ",
                donorEmail, "",
                ack ? "Donation Acknowledged - " + reference : "Donation Not Verified - " + reference,
                body, null, null, maxRetries, ignoreCert,
                ack ? "Public Donation Acknowledged" : "Public Donation Declined", null
            );

            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.TraceError("Public donation decision email: " + ex);
            return false;
        }
    }

    // ---------------------------------------------------------
    // Helpers used by the markup
    // ---------------------------------------------------------

    protected string FormatDate(object value, string format)
    {
        if (value == null || value == DBNull.Value)
            return "";

        DateTime d;
        if (value is DateTime)
            d = (DateTime)value;
        else if (!DateTime.TryParse(Convert.ToString(value), out d))
            return HttpUtility.HtmlEncode(Convert.ToString(value));

        return d.ToString(format, CultureInfo.InvariantCulture);
    }

    protected string FormatAmount(object value)
    {
        if (value == null || value == DBNull.Value)
            return "0.00";

        decimal amt;
        return decimal.TryParse(Convert.ToString(value), NumberStyles.Any, CultureInfo.InvariantCulture, out amt)
            ? amt.ToString("N2", CultureInfo.InvariantCulture)
            : HttpUtility.HtmlEncode(Convert.ToString(value));
    }

    protected string ReceiptUrl(object donationID, object receiptFile)
    {
        if (receiptFile == null || receiptFile == DBNull.Value || string.IsNullOrWhiteSpace(Convert.ToString(receiptFile)))
            return "";

        return ResolveUrl("~/Admin/PublicDonationReceipt.ashx") + "?id=" + Convert.ToInt32(donationID);
    }

    protected string ReceiptType(object receiptFile)
    {
        string ext = Path.GetExtension(Convert.ToString(receiptFile) ?? "").ToLowerInvariant();
        return ext == ".pdf" ? "pdf" : "image";
    }

    /// <summary>Who processed it. Stored in tb_PublicDonation.VerifiedBy.</summary>
    private string CurrentUserLabel()
    {
        return Convert.ToString(Session["UserId"]);
    }

    private void Toast(string type, string message)
    {
        string js = "document.addEventListener('DOMContentLoaded',function(){"
                  + "var t='" + type + "',m='" + HttpUtility.JavaScriptStringEncode(message) + "';"
                  + "if(window.toastr){toastr.options={closeButton:true,progressBar:true,positionClass:'toast-top-right',timeOut:5000};toastr[t](m);}"
                  + "else{alert(m);}});";

        ScriptManager.RegisterStartupScript(this, GetType(), "pdhToast", js, true);
    }
}
