
using System;
using System.Data;
using System.Configuration;
using System.Web.UI.WebControls;

// Card-grid view of tb_member_mst_temp rows with NewRegisterationFlag = 1 -
// i.e. the same "pending self-registration" data as the Dashboard's
// "New Registration Requests" grid, but as a full searchable/paged list
// (a copy of MemberListTemp.aspx's layout, bound to
// clsMemberRegistrationTemp instead of clsMemberUpdateRequest).
public partial class MemberListNew : System.Web.UI.Page
{
    // Must match the pageSize used by the client-side pager script in MemberListNew.aspx.
    protected const int PageSize = 24;

    private string CurrentCompanyId => Session["CompanyId"]?.ToString();

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            BindGrid();
        }
    }

    private void BindGrid()
    {
        var reg = new clsMemberRegistrationTemp { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (!reg.LoadPendingRegistrations(ref ds))
        {
            toastrError(reg.ErrMessage);

            pnlEmpty.Visible = true;

            rptMembers.DataSource = null;
            rptMembers.DataBind();

            return;
        }

        if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            pnlEmpty.Visible = true;

            rptMembers.DataSource = null;
            rptMembers.DataBind();

            return;
        }

        pnlEmpty.Visible = false;

        AddFamilyNames(ds.Tables[0]);

        rptMembers.DataSource = ds.Tables[0];
        rptMembers.DataBind();
    }

    // tb_member_mst_temp only carries FamilyID, not the family's display
    // name - resolve it the same way every other family dropdown in the app
    // does (clsmembers.SearchFamilyName with no FamilyID = every family for
    // the company), then merge it into a MemberFamilyName column.
    private void AddFamilyNames(DataTable members)
    {
        members.Columns.Add("MemberFamilyName", typeof(string));

        var familyObj = new clsmembers { CompanyID = Session["CompanyId"]?.ToString() };
        DataSet familyDs = new DataSet();

        if (!familyObj.SearchFamilyName(ref familyDs) || familyDs.Tables.Count == 0)
            return;

        var familyNames = new System.Collections.Generic.Dictionary<string, string>();
        foreach (DataRow familyRow in familyDs.Tables[0].Rows)
        {
            string familyId = familyRow["FamilyID"]?.ToString();
            if (!string.IsNullOrEmpty(familyId) && !familyNames.ContainsKey(familyId))
                familyNames[familyId] = familyRow["FamilyName"]?.ToString();
        }

        foreach (DataRow member in members.Rows)
        {
            string familyId = member["FamilyID"]?.ToString();
            member["MemberFamilyName"] = (!string.IsNullOrEmpty(familyId) && familyNames.TryGetValue(familyId, out var name))
                ? name
                : "";
        }
    }

    // tb_member_mst_temp's PicPath is stored relative to the Admin folder
    // (matches the "~/Admin/" + PicPath convention already used for this
    // same data on Dashboard.aspx's New Registration Requests grid).
    protected string GetAvatarUrl(object picPath)
    {
        var path = picPath as string;
        return ResolveUrl(string.IsNullOrEmpty(path) ? "~/Images/avatar.jpg" : "~/Admin/" + path);
    }

    protected string GetMemberQrUrl(object cnic)
    {
        var value = cnic as string;
        if (string.IsNullOrEmpty(value)) return "";
        return ResolveUrl("~/Admin/MemberQrCode.ashx?v=2&cnic=" + Server.UrlEncode(value));
    }

    protected bool HasValue(object value)
    {
        return value != null && value != DBNull.Value && !string.IsNullOrWhiteSpace(value.ToString());
    }

    protected void rptMembers_ItemCommand(object sender, RepeaterCommandEventArgs e)
    {
        if (Convert.ToString(Session["RoleId"]) == "15")
        {
            toastrError("You are not authorized to review registrations.");
            return;
        }

        string memberId = e.CommandArgument.ToString();

        if (e.CommandName == "PreviewReg")
        {
            Response.Redirect("~/Admin/ApproveRegistration.aspx?memberId=" + Server.UrlEncode(memberId));
        }
        else if (e.CommandName == "RejectReg")
        {
            RejectRegistration(memberId);
        }
    }

    private void RejectRegistration(string memberId)
    {
        // Load name/email BEFORE deleting - once the temp rows are gone,
        // there's nothing left to send a rejection email to.
        var lookup = new clsMemberRegistrationTemp { MemberID = memberId };
        lookup.LoadPendingRegistrationBasicInfo(); // best-effort - deletion below is what actually matters

        var reg = new clsMemberRegistrationTemp { MemberID = memberId };
        if (!reg.DeletePendingRegistration())
        {
            toastrError(string.IsNullOrEmpty(reg.ErrMessage) ? "Failed to remove registration." : reg.ErrMessage);
            BindGrid();
            return;
        }

        toastrSuccess("Registration request removed.");

        // ---- Rejection email - best-effort, same swallow-on-failure pattern
        // as the registration-received email in RegisterMember.aspx. ----
        try
        {
            if (!string.IsNullOrWhiteSpace(lookup.EmailID))
            {
                string smtpHost = ConfigurationManager.AppSettings["SMTP_Host"];
                int smtpPort = int.Parse(ConfigurationManager.AppSettings["SMTP_Port"]);
                string smtpUser = ConfigurationManager.AppSettings["SMTP_Username"];
                string smtpPass = ConfigurationManager.AppSettings["SMTP_Password"];
                string smtpFrom = ConfigurationManager.AppSettings["SMTP_From"];
                int maxRetries = int.Parse(ConfigurationManager.AppSettings["SMTP_MaxRetries"] ?? "3");
                bool ignoreCert = bool.Parse(ConfigurationManager.AppSettings["SMTP_IgnoreInvalidCert"] ?? "false");

                string emailBody = "<p>Dear " + System.Web.HttpUtility.HtmlEncode((lookup.Title + " " + lookup.MemberName).Trim()) + ",</p>"
                                  + "<p>We regret to inform you that your registration request could not be approved at this time.</p>"
                                  + "<p>If you believe this was in error, please contact the admin office.</p>"
                                  + "<p>Thank you.</p>";

                clsSendImplicitSslEmail.SendEmail(
                    smtpHost, smtpPort, smtpUser, smtpPass, smtpFrom, "KSVJ Registration",
                    lookup.EmailID.Trim(), "", "Registration Update",
                    emailBody, null, null, maxRetries, ignoreCert);
            }
        }
        catch
        {
            // Rejection already happened regardless of email outcome.
        }

        BindGrid();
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
