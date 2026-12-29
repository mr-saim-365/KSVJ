using SelectPdf;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Xml.Linq;

public partial class Admin_FinancialStatistics : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string MemberId => Session["MemberId"]?.ToString();

    protected void Page_Load(object sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(MemberId))
        {
            Response.Redirect("~/Admin/Dashboard.aspx");
            return;
        }

        if (!IsPostBack)
        {
            LoadMemberContext();

            // Pay Now opens with ?pay=1. The address carries no amount: the dues
            // shown on the page are always worked out here from the ledger.
            // (?balance=... is the old form of the link, still accepted so
            // saved links keep working; its value was never used.)
            bool payNow =
                Request.QueryString["pay"] == "1" ||
                !string.IsNullOrEmpty(Request.QueryString["balance"]);

            if (payNow)
            {
                // Pay Now mode
                ShowPayNowSection();

                // message left by the payment just sent (the form itself comes back blank)
                string flash = Session["PayNowFlash"] as string;

                if (!string.IsNullOrEmpty(flash))
                {
                    Session.Remove("PayNowFlash");

                    ScriptManager.RegisterStartupScript(this, GetType(), "paySent",
                        "toastr.success('" + HttpUtility.JavaScriptStringEncode(flash) + "', 'Success');", true);
                }
            }
            else
            {
                // Normal financial statistics mode
                ShowFinancialStatistics();
            }
        }
    }

    private void LoadMemberContext()
    {
        var memberObj = new clsmembers
        {
            MemberID = MemberId,
            CompanyID = CurrentCompanyId
        };

        if (!memberObj.LoadMemberMst())
        {
            toastrError(memberObj.ErrMessage);
            return;
        }

        // Financial Statistics - Member Information

        litMembershipNo.Text = memberObj.MemberShipNo;
        litMemberName.Text = memberObj.MemberName;


        // Pay Now - Member Information

        litMembershipNo1.Text = memberObj.MemberShipNo;
        litMemberName1.Text = memberObj.MemberName;
        litFatherName.Text = memberObj.MemberFatherName;
        litFamilyName.Text = ResolveFamilyName(memberObj.FamilyID);

        imgMember.ImageUrl = string.IsNullOrWhiteSpace(memberObj.PicPath)
            ? "~/Images/avatar.png"
            : memberObj.PicPath;

    }

    // Total dues = sum of Debit (amount due) - sum of Credit (amount received), same as the summary chart
    private decimal GetTotalDues()
    {
        var feeObj = new clsmemberContribution
        {
            MemberID = MemberId,
            CompanyID = CurrentCompanyId
        };

        DataSet ds = new DataSet();

        if (!feeObj.LoadMemberFeeDataSet(ref ds) || ds.Tables.Count == 0)
            return 0;

        decimal totalDebit = 0, totalCredit = 0;

        foreach (DataRow row in ds.Tables[0].Rows)
        {
            decimal debit = 0, credit = 0;

            if (row["Debit"] != DBNull.Value)
                decimal.TryParse(row["Debit"].ToString(), out debit);

            if (row["Credit"] != DBNull.Value)
                decimal.TryParse(row["Credit"].ToString(), out credit);

            totalDebit += debit;
            totalCredit += credit;
        }

        return totalDebit - totalCredit;
    }
    private void ShowFinancialStatistics()
    {
        financialStatisticsSection.Visible = true;
        payNowSection.Visible = false;

        BindGrids();
    }

    private void ShowPayNowSection()
    {
        financialStatisticsSection.Visible = false;
        payNowSection.Visible = true;

        // LoadMemberContext() is already called in Page_Load, no need to call it again here
        BindPaymentForDropdown();

        decimal dues = GetTotalDues();

        // Negative dues = the member has paid more than was due; shown as an
        // advance that will cover the coming months.
        if (dues > 0)
        {
            litTotalDues.Text =
                "<span class='donation-amount'>Rs. " + dues.ToString("N2") + "</span>";
        }
        else if (dues < 0)
        {
            litTotalDues.Text =
                "<span class='received-amount'>Rs. 0.00 (All cleared)</span>" +
                "<div class='advance-amount'>Advance paid: Rs. " +
                Math.Abs(dues).ToString("N2") + "</div>";
        }
        else
        {
            litTotalDues.Text =
                "<span class='received-amount'>Rs. 0.00 (All cleared)</span>";
        }

        // Draft by default; becomes Under Review once the member submits.
        SetPaymentStatus("Draft");

        // One-time token for this form: lets the server refuse the same
        // payment being posted twice (e.g. the page refreshed after sending).
        string formToken = Guid.NewGuid().ToString("N");

        hdnFormToken.Value = formToken;
        Session["PayNowFormToken"] = formToken;

        BindPaymentHistory();
    }

    // My Payment History: every payment this member has sent to the office,
    // newest first, with its current status.
    private void BindPaymentHistory()
    {
        var history = new clsMemberOnlinePayment
        {
            CompanyID = CurrentCompanyId,
            MemberID = MemberId
        };

        DataSet ds = new DataSet();

        bool hasRows = history.LoadByMember(ref ds)
            && ds.Tables.Count > 0
            && ds.Tables[0].Rows.Count > 0;

        rptPaymentHistory.DataSource = hasRows ? ds.Tables[0] : null;
        rptPaymentHistory.DataBind();

        rptPaymentHistory.Visible = hasRows;
        pnlNoPaymentHistory.Visible = !hasRows;
    }

    // Draft -> Under Review -> Transaction Acknowledged
    private void SetPaymentStatus(string status)
    {
        string css = "status-draft";
        string hint = "Not submitted yet.";

        if (status == "Under Review")
        {
            css = "status-review";
            hint = "Submitted. Waiting for confirmation by the administration.";
        }
        else if (status == "Transaction Acknowledged")
        {
            css = "status-acknowledged";
            hint = "Confirmed by the administration.";
        }

        lblPaymentStatus.Text = status;
        lblPaymentStatus.CssClass = "payment-status-badge " + css;
        lblPaymentStatusHint.Text = hint;
    }

    private void BindPaymentForDropdown()
    {
        var supportObj = new clsmemberSupportPayments { SupportType = "3", CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (supportObj.SearchSupportPaymentTypes(ref ds))
            modGeneral.PopulateComboBox(ds, ddlPaymentFor, "SupportId", "SupportName", "Select Payment For");
    }

    private void BindGrids()
    {
        var feeObj = new clsmemberContribution
        {
            MemberID = MemberId,
            CompanyID = CurrentCompanyId
        };

        DataSet ds = new DataSet();

        if (!feeObj.LoadMemberFeeDataSet(ref ds))
        {
            toastrError(feeObj.ErrMessage);
            return;
        }

        if (ds.Tables.Count > 0)
        {
            DataTable dtPayment = ds.Tables[0];

            CalculateRunningBalance(dtPayment);

            CalculateFinancialSummary(dtPayment);

            DataView dvPayment = dtPayment.DefaultView;

            dvPayment.Sort = "TransDate DESC";


            gvPaymentHistory.DataSource = dvPayment;
            gvPaymentHistory.DataBind();


            if (gvPaymentHistory.HeaderRow != null)
            {
                gvPaymentHistory.HeaderRow.TableSection =
                    TableRowSection.TableHeader;
            }
        }
        else
        {
            gvPaymentHistory.DataSource = null;
            gvPaymentHistory.DataBind();
        }


        if (ds.Tables.Count > 1)
        {
            DataTable dtDonation = ds.Tables[1];

            // Display other contributions New -> Old as well
            DataView dvDonation = dtDonation.DefaultView;

            dvDonation.Sort = "TransDate DESC";


            gvDonation.DataSource = dvDonation;
            gvDonation.DataBind();


            if (gvDonation.HeaderRow != null)
            {
                gvDonation.HeaderRow.TableSection =
                    TableRowSection.TableHeader;
            }
        }
        else
        {
            gvDonation.DataSource = null;
            gvDonation.DataBind();
        }
    }

    private void CalculateFinancialSummary(DataTable dt)
    {
        decimal totalDebit = 0;
        decimal totalCredit = 0;


        foreach (DataRow row in dt.Rows)
        {
            decimal debit = 0;
            decimal credit = 0;


            if (row["Debit"] != DBNull.Value)
            {
                decimal.TryParse(
                    row["Debit"].ToString(),
                    out debit
                );
            }


            if (row["Credit"] != DBNull.Value)
            {
                decimal.TryParse(
                    row["Credit"].ToString(),
                    out credit
                );
            }


            totalDebit += debit;
            totalCredit += credit;
        }


        decimal percentage = 0;


        if (totalDebit > 0)
        {
            percentage =
                (totalCredit / totalDebit) * 100;
        }


        if (percentage > 100)
            percentage = 100;


        decimal balance =
            totalDebit - totalCredit;

        string script = $@"
        renderPaymentChart(
            {totalDebit.ToString(System.Globalization.CultureInfo.InvariantCulture)},
            {totalCredit.ToString(System.Globalization.CultureInfo.InvariantCulture)}
        );

        document.getElementById('paidPercentage').innerText =
            '{percentage:0}%';

        document.getElementById('paymentText').innerText =
            'Received {totalCredit:n0} of {totalDebit:n0}';

        var statusText =
            document.getElementById('paymentStatusText');

        var statusBox =
            document.getElementById('paymentStatus');

        if ({balance.ToString(System.Globalization.CultureInfo.InvariantCulture)} <= 0)
        {{
            statusText.innerText =
                {balance.ToString(System.Globalization.CultureInfo.InvariantCulture)} < 0
                    ? 'Your Dues are all cleared. Advance paid: Rs. {Math.Abs(balance):n2}'
                    : 'Your Dues are all cleared';

            statusBox.className =
                'alert alert-success mb-3 text-center';
        }}
        else
        {{
            statusText.innerText =
                'You have {balance:n2} remaining dues';

            statusBox.className =
                'alert alert-warning mb-2';
        }}

    window.currentBalance =
        {balance.ToString(
            System.Globalization.CultureInfo.InvariantCulture
        )};

    renderPaymentChart(
        {totalDebit.ToString(
            System.Globalization.CultureInfo.InvariantCulture
        )},
        {totalCredit.ToString(
            System.Globalization.CultureInfo.InvariantCulture
        )}
    );

    ";


        ScriptManager.RegisterStartupScript(
            this,
            GetType(),
            "financialSummary",
            script,
            true
        );
    }

    private void CalculateRunningBalance(DataTable dt)
    {
        if (dt == null || dt.Rows.Count == 0)
            return;

        if (!dt.Columns.Contains("Balance"))
        {
            dt.Columns.Add("Balance", typeof(decimal));
        }

        decimal balance = 0;

        // Data is already oldest -> newest
        for (int i = 0; i < dt.Rows.Count; i++)
        {
            decimal debit = 0;
            decimal credit = 0;

            if (dt.Rows[i]["Debit"] != DBNull.Value)
            {
                decimal.TryParse(
                    dt.Rows[i]["Debit"].ToString(),
                    out debit
                );
            }

            if (dt.Rows[i]["Credit"] != DBNull.Value)
            {
                decimal.TryParse(
                    dt.Rows[i]["Credit"].ToString(),
                    out credit
                );
            }

            // Debit = amount due
            // Credit = amount received
            balance = balance + debit - credit;

            dt.Rows[i]["Balance"] = balance;
        }
    }

    //protected void gvPaymentHistory_RowDataBound(
    //object sender,
    //GridViewRowEventArgs e)
    //{
    //    if (e.Row.RowType == DataControlRowType.DataRow)
    //    {
    //        e.Row.Cells[3].CssClass = "donation-amount";
    //        e.Row.Cells[4].CssClass = "received-amount";
    //    }
    //}
    protected void gvPaymentHistory_RowDataBound(
      object sender,
      GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow)
            return;

        e.Row.Cells[3].CssClass = "donation-amount";
        e.Row.Cells[4].CssClass = "received-amount";

        LinkButton btnPdf =
            e.Row.FindControl("btnDownloadPaymentPdf") as LinkButton;

        if (btnPdf == null)
            return;

        string voucherId =
            DataBinder.Eval(e.Row.DataItem, "VoucherID")?.ToString();

        btnPdf.Visible =
            !string.IsNullOrWhiteSpace(voucherId);

        ScriptManager.GetCurrent(Page)
            .RegisterPostBackControl(btnPdf);
    }

    protected void gvDonation_RowDataBound(
        object sender,
        GridViewRowEventArgs e)
    {
        if (e.Row.RowType != DataControlRowType.DataRow)
            return;

        e.Row.Cells[2].CssClass = "received-amount";

        LinkButton btnPdf =
            e.Row.FindControl("btnDownloadDonationPdf") as LinkButton;

        if (btnPdf == null)
            return;

        string voucherId =
            DataBinder.Eval(e.Row.DataItem, "VoucherID")?.ToString();

        btnPdf.Visible =
            !string.IsNullOrWhiteSpace(voucherId);

        // PDF must be a normal postback, not UpdatePanel AJAX
        ScriptManager.GetCurrent(Page)
            .RegisterPostBackControl(btnPdf);
    }

    // Replace the whole btnUploadScreenshot_Click in FinancialStatistics.aspx.cs with this.
    // Order: validate the form -> save the file -> insert into MemberOnlinePayment (Status = Waiting) -> email.
    protected void btnUploadScreenshot_Click(object sender, EventArgs e)
    {
        // ---------------- 0. refuse a repeat of a payment already sent ----------------

        // The token is used up when the payment is saved, so the same form
        // posted again (page refreshed after sending) is not saved twice.
        string formToken = Session["PayNowFormToken"] as string;

        if (string.IsNullOrEmpty(formToken) || hdnFormToken.Value != formToken)
        {
            toastrError("This payment was already sent. Use New Payment to send another one.");
            return;
        }

        // ---------------- 1. validate the form ----------------

        DateTime paymentDate;
        string dateText = txtReceiptDate.Text.Trim();

        if (!DateTime.TryParseExact(dateText, modGeneral.SHORTDATEFORMATDISPLAY,
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out paymentDate)
            && !DateTime.TryParse(dateText, out paymentDate))
        {
            toastrError("Please enter a valid payment date.");
            return;
        }

        if (paymentDate.Date > DateTime.Today)
        {
            toastrError("Payment date cannot be in the future.");
            return;
        }

        if (string.IsNullOrEmpty(ddlPaymentFor.SelectedValue) || ddlPaymentFor.SelectedValue == "0")
        {
            toastrError("Please select what the payment is for.");
            return;
        }

        // read-only textbox ("Online"); ReadOnly controls keep their server value, so it can't be changed from the browser
        string paymentMethod = string.IsNullOrWhiteSpace(txtPaymentMethod.Text) ? "Online" : txtPaymentMethod.Text.Trim();

        decimal amountPaid;

        if (!decimal.TryParse(txtCredit.Text.Replace(",", "").Trim(), out amountPaid) || amountPaid <= 0)
        {
            toastrError("Please enter a valid amount.");
            return;
        }

        if (!fuTransactionScreenshot.HasFile)
        {
            toastrError("Please attach the payment receipt.");
            return;
        }

        string extension = System.IO.Path.GetExtension(fuTransactionScreenshot.FileName).ToLower();
        string[] allowedExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".pdf" };

        if (!allowedExtensions.Contains(extension))
        {
            toastrError("Only images (JPG, PNG, GIF) and PDF files are allowed.");
            return;
        }

        if (fuTransactionScreenshot.PostedFile.ContentLength > 5 * 1024 * 1024)
        {
            toastrError("File size must not exceed 5 MB.");
            return;
        }

        var memberObj = new clsmembers { CompanyID = CurrentCompanyId, MemberID = MemberId };

        if (!memberObj.LoadMemberMst())
        {
            toastrError(string.IsNullOrEmpty(memberObj.ErrMessage) ? "Member record not found." : memberObj.ErrMessage);
            return;
        }

        // ---------------- 2. save the screenshot ----------------

        string folder = Server.MapPath("~/Uploads/TransactionScreenshots/");

        if (!System.IO.Directory.Exists(folder))
            System.IO.Directory.CreateDirectory(folder);

        string fileName = MemberId + "_" + DateTime.Now.ToString("yyyyMMddHHmmss") + extension;
        string filePath = System.IO.Path.Combine(folder, fileName);

        fuTransactionScreenshot.SaveAs(filePath);

        // ---------------- 3. insert into MemberOnlinePayment ----------------

        var temp = new clsMemberOnlinePayment
        {
            CompanyID = CurrentCompanyId,
            MemberID = MemberId,
            MembershipNo = memberObj.MemberShipNo,
            MemberName = memberObj.MemberName,
            PaymentDate = paymentDate.ToString("yyyy-MM-dd"),     
            PaymentForID = ddlPaymentFor.SelectedValue,
            PaymentForName = ddlPaymentFor.SelectedItem.Text,
            PaymentMethod = paymentMethod,
            AmountPaid = amountPaid.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Remarks = txtNarration.Text.Trim(),

            ReceiptFile = "TransactionScreenshots/" + fileName
        };

        if (!temp.Add())
        {
            // don't leave an orphan file when the row was not saved
            try { System.IO.File.Delete(filePath); } catch { }

            toastrError(string.IsNullOrEmpty(temp.ErrMessage) ? "Failed to save the transaction." : temp.ErrMessage);
            return;
        }

        // saved: this form cannot be posted again
        Session.Remove("PayNowFormToken");

        SetPaymentStatus("Under Review");

        // the payment just sent appears at the top of the history
        BindPaymentHistory();

        // ---------------- 4. email the member (unchanged) ----------------

        try
        {
            string smtpHost = ConfigurationManager.AppSettings["SMTP_Host"];
            int smtpPort = int.Parse(ConfigurationManager.AppSettings["SMTP_Port"]);
            string smtpUser = ConfigurationManager.AppSettings["SMTP_Username"];
            string smtpPass = ConfigurationManager.AppSettings["SMTP_Password"];
            string smtpFrom = ConfigurationManager.AppSettings["SMTP_From"];
            int maxRetries = int.Parse(ConfigurationManager.AppSettings["SMTP_MaxRetries"] ?? "3");
            bool ignoreCert = bool.Parse(ConfigurationManager.AppSettings["SMTP_IgnoreInvalidCert"] ?? "false");

            string memberName = memberObj.MemberName;

            string emailBody = clsEmailTemplate.Build(
                "Transaction Received",
                memberName,
                "Your transaction screenshot has been received and sent to the administration for verification. You will get another email when it is approved.",
                new List<KeyValuePair<string, string>>
                {
                    new KeyValuePair<string, string>("Reference #", temp.PaymentID),
                    new KeyValuePair<string, string>("Membership #", memberObj.MemberShipNo ?? ""),
                    new KeyValuePair<string, string>("Member name", memberName),
                    new KeyValuePair<string, string>("Payment for", temp.PaymentForName),
                    new KeyValuePair<string, string>("Payment method", paymentMethod),
                    new KeyValuePair<string, string>("Amount", "Rs. " + amountPaid.ToString("N2")),
                    new KeyValuePair<string, string>("Payment date", paymentDate.ToString("dd-MMM-yyyy")),
                    new KeyValuePair<string, string>("Submitted on", DateTime.Now.ToString("dd-MMM-yyyy HH:mm")),
                    new KeyValuePair<string, string>("Status", "Pending verification")
                },
                null, null,
                "Thank you for your contribution.");

            if (!string.IsNullOrWhiteSpace(emailBody))
            {
                clsSendImplicitSslEmail.SendEmail(
                    smtpHost, smtpPort, smtpUser, smtpPass, smtpFrom, "KSVJ Transaction",
                    memberObj.EmailID, "", "Transaction Received - Pending Verification",
                    emailBody, null, null, maxRetries, ignoreCert, "Transaction Received", MemberId);
            }
        }
        catch
        {
            // the transaction is saved; a failed email must not stop the member
        }

        // Sent: come back to a blank Pay Now form (Post/Redirect/Get - a refresh cannot send it again).
        // The slip of this payment is printed from the "My Payment History" grid below.
        Session["PayNowFlash"] = "Payment receipt sent to the office. Reference # " + (temp.PaymentID ?? "");
        Response.Redirect("~/Admin/FinancialStatistics.aspx?pay=1", false);
        Context.ApplicationInstance.CompleteRequest();
    }



    protected void btnBack_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/Dashboard.aspx");
    }

    private string ResolveFamilyName(string familyId)
    {
        if (string.IsNullOrEmpty(familyId)) return "";
        var familyNameObj = new clsmembers { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();
        if (familyNameObj.SearchFamilyName(ref ds) && ds.Tables.Count > 0)
        {
            foreach (DataRow row in ds.Tables[0].Rows)
                if (row["FamilyID"].ToString() == familyId)
                    return row["FamilyName"].ToString();
        }
        return "";
    }
    protected void btnDownloadPaymentPdf_Click(object sender, EventArgs e)
    {
        LinkButton btn = sender as LinkButton;

        if (btn == null)
            return;

        string memberFeeId = btn.CommandArgument;

        if (string.IsNullOrWhiteSpace(memberFeeId))
        {
            toastrError("Payment record not found.");
            return;
        }

        DataSet ds = new DataSet();

        var feeObj = new clsmemberContribution
        {
            MemberID = MemberId,
            CompanyID = CurrentCompanyId
        };

        if (!feeObj.LoadMemberFeeDataSet(ref ds))
        {
            toastrError(
                string.IsNullOrEmpty(feeObj.ErrMessage)
                    ? "Unable to load payment information."
                    : feeObj.ErrMessage
            );
            return;
        }

        if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            toastrError("Payment record not found.");
            return;
        }

        DataRow paymentRow = null;

        foreach (DataRow row in ds.Tables[0].Rows)
        {
            if (row["MemberFeeID"].ToString() == memberFeeId)
            {
                paymentRow = row;
                break;
            }
        }
        if (paymentRow == null)
        {
            toastrError("Payment record not found.");
            return;
        }

        string note = "";

        if (paymentRow.Table.Columns.Contains("MonthName"))
            note = paymentRow["MonthName"]?.ToString();

        string html = BuildPaymentPdfHtml(paymentRow, note);

        byte[] pdfBytes = GeneratePaymentPdf(html);

        string fileName =
            "MonthlyDonation_" +
            memberFeeId +
            ".pdf";

        Response.Clear();
        Response.ClearHeaders();
        Response.ClearContent();

        Response.ContentType = "application/pdf";

        Response.AddHeader(
            "Content-Disposition",
            "attachment; filename=\"" + fileName + "\""
        );

        Response.BinaryWrite(pdfBytes);
        Response.Flush();

        HttpContext.Current.ApplicationInstance.CompleteRequest();
    }

    protected void btnDownloadDonationPdf_Click(object sender, EventArgs e)
    {
        LinkButton btn = sender as LinkButton;

        if (btn == null)
            return;

        string voucherId = btn.CommandArgument;

        if (string.IsNullOrWhiteSpace(voucherId))
            return;

        DataSet ds = new DataSet();

        var contributionObj = new clsmemberContribution
        {
            MemberID = MemberId,
            CompanyID = CurrentCompanyId
        };

        if (!contributionObj.LoadMemberFeeDataSet(ref ds))
        {
            toastrError(
                string.IsNullOrEmpty(contributionObj.ErrMessage)
                    ? "Unable to load contribution information."
                    : contributionObj.ErrMessage
            );
            return;
        }

        if (ds.Tables.Count < 2 ||
            ds.Tables[1].Rows.Count == 0)
        {
            toastrError("Contribution record not found.");
            return;
        }

        DataRow contributionRow = null;

        foreach (DataRow row in ds.Tables[1].Rows)
        {
            if (row["VoucherID"].ToString() == voucherId)
            {
                contributionRow = row;
                break;
            }
        }

        if (contributionRow == null)
        {
            toastrError("Contribution record not found.");
            return;
        }

        string note = "";

        if (contributionRow.Table.Columns.Contains("TransTypeName"))
            note = contributionRow["TransTypeName"]?.ToString();

        string html = BuildPaymentPdfHtml(contributionRow, note);

        byte[] pdfBytes = GeneratePaymentPdf(html);

        string fileName =
            "Other Contribution_" +
            voucherId +
            ".pdf";

        Response.Clear();
        Response.ClearHeaders();
        Response.ClearContent();

        Response.ContentType = "application/pdf";

        Response.AddHeader(
            "Content-Disposition",
            "attachment; filename=\"" + fileName + "\""
        );

        Response.BinaryWrite(pdfBytes);

        Response.Flush();

        HttpContext.Current.ApplicationInstance.CompleteRequest();
    }

    private string BuildPaymentPdfHtml(DataRow row, string note)
    {
        var memberObj = new clsmembers
        {
            MemberID = MemberId,
            CompanyID = CurrentCompanyId
        };

        if (!memberObj.LoadMemberMst())
        {
            throw new Exception(
                string.IsNullOrEmpty(memberObj.ErrMessage)
                    ? "Member record not found."
                    : memberObj.ErrMessage
            );
        }

        string memberFeeId =
            row.Table.Columns.Contains("MemberFeeID") &&
            row["MemberFeeID"] != DBNull.Value
                ? row["MemberFeeID"].ToString()
                : "";

        string voucherId =
            row.Table.Columns.Contains("VoucherID") &&
            row["VoucherID"] != DBNull.Value
                ? row["VoucherID"].ToString()
                : "";

        string referenceNo = "";

        if (!string.IsNullOrWhiteSpace(memberFeeId) &&
            !string.IsNullOrWhiteSpace(voucherId))
        {
            referenceNo = memberFeeId + " / " + voucherId;
        }
        else if (!string.IsNullOrWhiteSpace(memberFeeId))
        {
            referenceNo = memberFeeId;
        }
        else
        {
            referenceNo = voucherId;
        }

        decimal amount = 0;

        if (row.Table.Columns.Contains("Credit") &&
            row["Credit"] != DBNull.Value)
        {
            decimal.TryParse(
                row["Credit"].ToString(),
                out amount
            );
        }

        string paymentDate = "";

        if (row.Table.Columns.Contains("TransDate") &&
            row["TransDate"] != DBNull.Value)
        {
            DateTime date;

            if (DateTime.TryParse(
                row["TransDate"].ToString(),
                out date))
            {
                paymentDate = date.ToString("dd-MM-yyyy");
            }
            else
            {
                paymentDate = row["TransDate"].ToString();
            }
        }

        string membershipDate = "";

        if (!string.IsNullOrWhiteSpace(memberObj.MemberShipDt))
        {
            DateTime date;

            if (DateTime.TryParse(
                memberObj.MemberShipDt,
                out date))
            {
                membershipDate = date.ToString("dd-MM-yyyy");
            }
            else
            {
                membershipDate = memberObj.MemberShipDt;
            }
        }

        string amountInWords =
            AmountToWords(amount);

        string memberName =
            ((memberObj.Title ?? "") + " " +
             (memberObj.MemberName ?? "")).Trim();

        string familyName =
            ResolveFamilyName(memberObj.FamilyID);

        var sb = new System.Text.StringBuilder();

        sb.Append(@"
<html>
<head>

<style>

    body {
        font-family: Arial;
        font-size: 12px;
        margin: 0;
        padding: 0;
    }

    .container {
        width: 100%;
    }

    .header {
        text-align: center;
        margin-bottom: 25px;
    }

    .logo {
        font-size: 28px;
        font-weight: bold;
    }

    .jamat-name {
        font-size: 20px;
        font-weight: bold;
        margin-top: 4px;
    }

    .address {
        font-size: 11px;
        margin-top: 5px;
    }

    .contact {
        font-size: 11px;
        margin-top: 3px;
    }

    .title {
        text-align: center;
        font-size: 18px;
        font-weight: bold;
        margin: 20px 0;
        padding-bottom: 8px;
        border-bottom: 2px solid #333;
    }

    .payment-table {
        width: 100%;
        border-collapse: collapse;
        table-layout: fixed;
    }

    .payment-table td {
        border: 1px solid #999;
        padding: 9px;
        vertical-align: top;
    }

    .label {
        width: 18%;
        font-weight: bold;
        background: #f3f3f3;
    }

    .value {
        width: 32%;
    }

    .note-row {
        height: 100px;
    }

    .amount {
        font-weight: bold;
        font-size: 14px;
    }

.signature-section {
    width: 100%;
    margin-top: 90px;
    border-collapse: collapse;
}

.signature-section td {
  width: 50%;
    text-align: center;
    vertical-align: bottom;
}

.signature-line {
    border-top: 1px solid #333;
    width: 180px;
    margin: 0 auto 8px auto;
}

.signature-name {
    font-weight: bold;
    font-size: 14px;
}


    .footer {
        margin-top: 40px;
        text-align: center;
        font-size: 10px;
        color: #666;
    }

</style>

</head>

<body>

<div class='container'>

    <div class='header'>

        <div class='logo'>KSVJ</div>

        <div class='jamat-name'>
            Kathiawar Sunni Vohra Jamat
        </div>

        <div class='address'>
            553/C, Haji Suleman Haji Omer Street,
            Adamjee Nagar, K.C.H.S. Karachi-75350
        </div>

        <div class='contact'>
            Email: ksvj_karachi@yahoo.com
            &nbsp;&nbsp;
            Phone: 021-34931434
        </div>

    </div>

    <div class='title'>
        Payment Receipt
    </div>

    <table class='payment-table'>

        <tr>
            <td class='label'>MemberID:</td>
            <td class='value'>" + Server.HtmlEncode(MemberId) + @"</td>

            <td class='label'>Reference #:</td>
            <td class='value'>" + Server.HtmlEncode(referenceNo) + @"</td>
        </tr>

        <tr>
            <td class='label'>Membership #:</td>
            <td class='value'>" + Server.HtmlEncode(memberObj.MemberShipNo) + @"</td>

            <td class='label'>Membership Date:</td>
            <td class='value'>" + Server.HtmlEncode(membershipDate) + @"</td>
        </tr>

        <tr>
            <td class='label'>Name:</td>
            <td class='value'>" + Server.HtmlEncode(memberName) + @"</td>

            <td class='label'>Payment Date:</td>
            <td class='value'>" + Server.HtmlEncode(paymentDate) + @"</td>
        </tr>

        <tr>
            <td class='label'>Father Name:</td>
            <td class='value'>" + Server.HtmlEncode(memberObj.MemberFatherName) + @"</td>

            <td class='label'>Amount:</td>
            <td class='value amount'>" + amount.ToString("N0") + @"</td>
        </tr>

        <tr>
            <td class='label'>Family Name:</td>
            <td class='value'>" + Server.HtmlEncode(familyName) + @"</td>

            <td class='label'>Amount in word:</td>
            <td class='value'>" + Server.HtmlEncode(amountInWords) + @"</td>
        </tr>

        <tr class='note-row'>

            <td class='label'>Note:</td>

            <td colspan='3'>" +
                    Server.HtmlEncode(note ?? "") +
                @"</td>

        </tr>

    </table>

    <table class='signature-section'>
        <tr>
            <td>
                <div class='signature-line'></div>
                <div class='signature-name'>Accountant</div>
            </td>

            <td>
                <div class='signature-line'></div>
                <div class='signature-name'>Secretary</div>
            </td>
        </tr>
    </table>




</div>

</body>
</html>");

        return sb.ToString();
    }

    private string AmountToWords(decimal amount)
    {
        long number = (long)Math.Floor(amount);

        if (number == 0)
            return "Rupees. Zero only.";

        string words = NumberToWords(number);

        return "Rupees. " + words + " only.";
    }

    private string NumberToWords(long number)
    {
        if (number == 0)
            return "Zero";

        if (number < 0)
            return "Minus " + NumberToWords(Math.Abs(number));

        string words = "";

        if (number / 10000000 > 0)
        {
            words += NumberToWords(number / 10000000) + " Crore ";
            number %= 10000000;
        }

        if (number / 100000 > 0)
        {
            words += NumberToWords(number / 100000) + " Lakh ";
            number %= 100000;
        }

        if (number / 1000 > 0)
        {
            words += NumberToWords(number / 1000) + " Thousand ";
            number %= 1000;
        }

        if (number / 100 > 0)
        {
            words += NumberToWords(number / 100) + " Hundred ";
            number %= 100;
        }

        if (number > 0)
        {
            if (words != "")
                words += "and ";

            string[] units =
            {
            "Zero",
            "One",
            "Two",
            "Three",
            "Four",
            "Five",
            "Six",
            "Seven",
            "Eight",
            "Nine",
            "Ten",
            "Eleven",
            "Twelve",
            "Thirteen",
            "Fourteen",
            "Fifteen",
            "Sixteen",
            "Seventeen",
            "Eighteen",
            "Nineteen"
        };

            string[] tens =
            {
            "",
            "",
            "Twenty",
            "Thirty",
            "Forty",
            "Fifty",
            "Sixty",
            "Seventy",
            "Eighty",
            "Ninety"
        };

            if (number < 20)
            {
                words += units[number];
            }
            else
            {
                words += tens[number / 10];

                if (number % 10 > 0)
                    words += " " + units[number % 10];
            }
        }

        return words.Trim();
    }

    private byte[] GeneratePaymentPdf(string html)
    {
        HtmlToPdf converter = new HtmlToPdf();

        converter.Options.PdfPageSize = SelectPdf.PdfPageSize.A4;
        converter.Options.PdfPageOrientation = SelectPdf.PdfPageOrientation.Portrait;

        converter.Options.MarginTop = 20;
        converter.Options.MarginBottom = 20;
        converter.Options.MarginLeft = 20;
        converter.Options.MarginRight = 20;

        SelectPdf.PdfDocument doc =
            converter.ConvertHtmlString(html);

        byte[] pdfBytes = doc.Save();

        doc.Close();

        return pdfBytes;
    }

    private void toastrSuccess(string message)
    {
        string script = $"toastr.success('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        System.Web.UI.ScriptManager.RegisterStartupScript(this, GetType(), "toastrSuccess_" + Guid.NewGuid(), script, true);
    }

    private void toastrError(string message)
    {
        string script = $"toastr.error('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        System.Web.UI.ScriptManager.RegisterStartupScript(this, GetType(), "toastrError_" + Guid.NewGuid(), script, true);
    }
}