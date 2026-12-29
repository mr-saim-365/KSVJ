using Spire.Pdf;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Globalization;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using SelectPdf;

/// <summary>
/// Read-only step-wizard view of one pending self-registration, reached from
/// the Dashboard's "New Registration Requests" panel. Step track behaves
/// like MemberManage.aspx's Edit mode - every step is clickable from the
/// start, since this is reviewing an already-complete registration, not
/// building one sequentially. Step 1 is disabled Personal Info fields;
/// Steps 2-5 are plain read-only GridViews, no per-row actions. Nothing on
/// this page writes to the database. Approve/Print Details are deliberately
/// unwired stubs.
/// </summary>
public partial class ApproveRegistration : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string MemberIdParam => Request.QueryString["memberId"];

    private int CurrentStep
    {
        get { int.TryParse(hdnCurrentStep.Value, out int s); return s == 0 ? 1 : s; }
        set { hdnCurrentStep.Value = value.ToString(); }
    }

    private int StepFromUrl
    {
        get { return int.TryParse(Request.QueryString["step"], out int s) && s >= 1 && s <= 5 ? s : 1; }
    }


    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsPostBack) return;

        if (string.IsNullOrEmpty(MemberIdParam))
        {
            Response.Redirect("~/Admin/Dashboard.aspx");
            return;
        }

        var memberObj = new clsMemberRegistrationTemp
        {
            MemberID = MemberIdParam,
            CompanyID = CurrentCompanyId
        };

        if (!memberObj.LoadMemberMst())
        {
            toastrError(
                string.IsNullOrEmpty(memberObj.ErrMessage)
                    ? "Registration record not found."
                    : memberObj.ErrMessage
            );
            return;
        }

        bool isMarried = memberObj.MartialStatus != "0";

        stepItem4.Visible = isMarried;
        stepItem5.Visible = isMarried;
        btnStep3Next.Visible = isMarried;

        ShowStep(StepFromUrl);
    }


    // ---- Step navigation - same redirect-based pattern as MemberManage's
    // Edit mode: every step is always clickable, no forced sequence. ----

    protected void StepNav_Command(object sender, System.Web.UI.WebControls.CommandEventArgs e)
    {
        int targetStep = int.Parse(e.CommandArgument.ToString());
        RedirectToStep(targetStep);
    }

    private void RedirectToStep(int step)
    {
        string url = "ApproveRegistration.aspx?memberId=" + Server.UrlEncode(MemberIdParam) + "&step=" + step;
        System.Web.UI.ScriptManager.RegisterStartupScript(
            this, GetType(), "stepRedirect_" + Guid.NewGuid(), $"window.location.href='{url}';", true);
    }

    private void ShowStep(int step)
    {
        CurrentStep = step;

        pnlStep1.Visible = step == 1;
        pnlStep2.Visible = step == 2;
        pnlStep3.Visible = step == 3;
        pnlStep4.Visible = step == 4;
        pnlStep5.Visible = step == 5;

        UpdateStepTrackVisual(step);

        switch (step)
        {
            case 1: LoadPersonalInfo(); break;
            case 2: BindEducationRepeater(); break;
            case 3: BindProfessionalRepeater(); break;
            case 4: BindWifeRepeater(); break;
            case 5: BindChildRepeater(); break;
        }
    }

    private void UpdateStepTrackVisual(int activeStep)
    {
        SetStepItemClass(stepItem1, 1, activeStep);
        SetStepItemClass(stepItem2, 2, activeStep);
        SetStepItemClass(stepItem3, 3, activeStep);
        SetStepItemClass(stepItem4, 4, activeStep);
        SetStepItemClass(stepItem5, 5, activeStep);
    }

    /// <summary>Every step is always enabled/clickable on this page - only the active one is ever filled, matching MemberManage's Edit-mode styling.</summary>
    private void SetStepItemClass(System.Web.UI.HtmlControls.HtmlGenericControl item, int stepNumber, int activeStep)
    {
        string cls = "step-track-item";
        if (stepNumber == activeStep) cls += " active";
        item.Attributes["class"] = cls;
    }

    protected void btnStep1Next_Click(object sender, EventArgs e) => RedirectToStep(2);
    protected void btnStep2Back_Click(object sender, EventArgs e) => RedirectToStep(1);
    protected void btnStep2Next_Click(object sender, EventArgs e) => RedirectToStep(3);
    protected void btnStep3Back_Click(object sender, EventArgs e) => RedirectToStep(2);
    protected void btnStep3Next_Click(object sender, EventArgs e) => RedirectToStep(4);
    protected void btnStep4Back_Click(object sender, EventArgs e) => RedirectToStep(3);
    protected void btnStep4Next_Click(object sender, EventArgs e) => RedirectToStep(5);
    protected void btnStep5Back_Click(object sender, EventArgs e) => RedirectToStep(4);

    // ---- Data loading, one method per step ----

    private void LoadPersonalInfo()
    {
        var reg = new clsMemberRegistrationTemp { MemberID = MemberIdParam, CompanyID = CurrentCompanyId };
        if (!reg.LoadMemberMst())
        {
            toastrError(string.IsNullOrEmpty(reg.ErrMessage) ? "Registration record not found." : reg.ErrMessage);
            return;
        }

        txtMemberType.Text = reg.DughterOfJamat == "1" ? "Daughter of Jamat" : "Member";
        txtName.Text = ((reg.Title ?? "") + " " + (reg.MemberName ?? "")).Trim();
        txtFatherName.Text = reg.MemberFatherName;
        txtGender.Text = MemberGenderRule.Text(reg.DughterOfJamat);   // member type decides gender
        txtDOB.Text = reg.DOB;
        txtCellNo.Text = reg.CellNo;
        txtEmergencyContactNo.Text = MemberEmergencyContact.GetTemp(MemberIdParam);
        txtFamilyName.Text = reg.FamilyName;
        txtEmailID.Text = reg.EmailID;
        txtCNICNo.Text = reg.CNICNo;
        txtMaritalStatus.Text = reg.MartialStatus == "1" ? "Married" : "Single";
        txtBloodGroup.Text = reg.BloodGroup;
        txtAddress.Text = reg.PostalAddress;

        txtFromCountry.Text = MemberPdfHelper.ResolveCountryName(reg.FromCountryID);
        txtFromCity.Text = MemberPdfHelper.ResolveCityName(reg.FromCountryID, reg.FromCityID);

        imgMemberPhoto.ImageUrl = ResolveUrl(modGeneral.ResolveAdminPicPath(reg.PicPath) ?? "~/Images/avatar.jpg");
    }

    private static string ToShortDateDisplay(string htmlDateValue)
    {
        if (string.IsNullOrEmpty(htmlDateValue)) return "";
        return DateTime.TryParseExact(htmlDateValue, "dd-MM-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt)
            ? dt.ToString(modGeneral.SHORTDATEFORMATDISPLAY) : "";
    }

    protected string ToHtmlDateValue(string displayDate)
    {
        if (string.IsNullOrWhiteSpace(displayDate))
            return "";

        DateTime dt;

        // First try the application's display format
        if (DateTime.TryParseExact(
            displayDate,
            modGeneral.SHORTDATEFORMATDISPLAY,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out dt))
        {
            return dt.ToString("dd-MM-yyyy");
        }

        // Then handle a raw DateTime.ToString() value
        if (DateTime.TryParse(displayDate, CultureInfo.InvariantCulture,
            DateTimeStyles.None, out dt))
        {
            return dt.ToString("dd-MM-yyyy");
        }

        return "";
    }

    private void BindEducationRepeater()
    {
        var eduObj = new clsMemberRegistrationTemp
        {
            MemberID = MemberIdParam,
            CompanyID = CurrentCompanyId
        };

        DataSet ds = new DataSet();

        if (!eduObj.LoadEducationDetDataSet(ref ds))
        {
            toastrError(eduObj.ErrMessage);
            return;
        }

        if (ds.Tables.Count == 0)
        {
            rptEducation.DataSource = null;
            rptEducation.DataBind();
            return;
        }

        rptEducation.DataSource = ds.Tables[0];
        rptEducation.DataBind();
    }



    //Professional 

    private void BindProfessionalRepeater()
    {
        var proObj = new clsMemberRegistrationTemp
        {
            MemberID = MemberIdParam,
            CompanyID = CurrentCompanyId
        };

        DataSet ds = new DataSet();

        if (!proObj.LoadProfessionalDetDataSet(ref ds))
        {
            toastrError(proObj.ErrMessage);
            return;
        }

        if (ds.Tables.Count == 0)
        {
            rptProfessional.DataSource = null;
            rptProfessional.DataBind();
            return;
        }

        rptProfessional.DataSource = ds.Tables[0];
        rptProfessional.DataBind();
    }


    //Wife

    private void BindWifeRepeater()
    {
        var memberObj = new clsMemberRegistrationTemp
        {
            MemberID = MemberIdParam,
            CompanyID = CurrentCompanyId
        };

        DataSet ds = new DataSet();

        if (!memberObj.LoadWifeDetDataSet(ref ds))
        {
            toastrError(memberObj.ErrMessage);
            return;
        }

        if (ds.Tables.Count == 0)
        {
            rptWife.DataSource = null;
            rptWife.DataBind();
            return;
        }

        rptWife.DataSource = ds.Tables[0];
        rptWife.DataBind();
    }

    protected void rptWife_ItemDataBound(object sender, RepeaterItemEventArgs e)
    {
        if (e.Item.ItemType != ListItemType.Item &&
            e.Item.ItemType != ListItemType.AlternatingItem)
            return;


        TextBox txtFatherIsMember =
            (TextBox)e.Item.FindControl("txtFatherIsMember");

        TextBox txtWifeFather =
            (TextBox)e.Item.FindControl("txtWifeFather");


        string fatherIsMember = DataBinder.Eval(
            e.Item.DataItem,
            "IsFatherMember"
        )?.ToString();

        string fatherName = DataBinder.Eval(
            e.Item.DataItem,
            "WifeFatherName"
        )?.ToString();

        txtWifeFather.Text = fatherName;
    }


    private void BindChildRepeater()
    {
        var memberObj = new clsMemberRegistrationTemp
        {
            MemberID = MemberIdParam,
            CompanyID = CurrentCompanyId
        };

        DataSet ds = new DataSet();

        if (!memberObj.LoadChildDetDataSet(ref ds))
        {
            toastrError(memberObj.ErrMessage);
            return;
        }

        DataTable table = ds.Tables.Count > 0
            ? ds.Tables[0]
            : new DataTable();

        rptChild.DataSource = table;
        rptChild.DataBind();
    }

    protected void btnClose_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/Dashboard.aspx");
    }

    protected void btnApprove_Click(object sender, EventArgs e)
    {
        if (Convert.ToString(Session["RoleId"]) == "15")
        {
            toastrError("You are not authorized to approve registrations.");
            return;
        }



        var srcPersonal = new clsMemberRegistrationTemp
        {
            MemberID = MemberIdParam,
            CompanyID = CurrentCompanyId
        };

        if (!srcPersonal.LoadMemberMst())
        {
            toastrError(
                string.IsNullOrEmpty(srcPersonal.ErrMessage)
                    ? "Registration record not found."
                    : srcPersonal.ErrMessage
            );

            return;
        }


        // Member type decides gender: Member = Male, Daughter of Jamat = Female. Correct the pending row first.
        bool genderFixed = MemberGenderRule.FixTemp(MemberIdParam, srcPersonal.DughterOfJamat, srcPersonal.Gender);

        // The approval procedure does not know the emergency contact column: read it first, copy it after
        string emergencyContact = MemberEmergencyContact.GetTemp(MemberIdParam);

        var approval = new clsMemberRegistrationTemp
        {
            CNICNo = srcPersonal.CNICNo,
            CompanyID = CurrentCompanyId
        };

        if (!approval.ApproveRegistration())
        {
            toastrError(
                string.IsNullOrEmpty(approval.ErrMessage)
                    ? "Failed to approve registration."
                    : approval.ErrMessage
            );

            return;
        }


        MemberEmergencyContact.SetMasterByCnic(srcPersonal.CNICNo, emergencyContact);

        SendApprovalEmail(srcPersonal);

        string script =
            "toastr.success('Registration approved successfully." +
            (genderFixed ? " Gender was set to " + MemberGenderRule.Text(srcPersonal.DughterOfJamat) + " to match the member type." : "") +
            "');" +
            "setTimeout(function() { window.location.href='" +
            ResolveUrl("~/Admin/Dashboard.aspx") +
            "'; }, 3000);";

        ScriptManager.RegisterStartupScript(
            this,
            GetType(),
            "registrationSuccess",
            script,
            true
        );
    }

    private void SendApprovalEmail(clsMemberRegistrationTemp srcPersonal)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(srcPersonal.EmailID))
                return;

            string smtpHost =
                ConfigurationManager.AppSettings["SMTP_Host"];

            int smtpPort =
                int.Parse(ConfigurationManager.AppSettings["SMTP_Port"]);

            string smtpUser =
                ConfigurationManager.AppSettings["SMTP_Username"];

            string smtpPass =
                ConfigurationManager.AppSettings["SMTP_Password"];

            string smtpFrom =
                ConfigurationManager.AppSettings["SMTP_From"];

            int maxRetries =
                int.Parse(
                    ConfigurationManager.AppSettings["SMTP_MaxRetries"]
                    ?? "3"
                );

            bool ignoreCert =
                bool.Parse(
                    ConfigurationManager.AppSettings["SMTP_IgnoreInvalidCert"]
                    ?? "false"
                );

            string memberName =
                (srcPersonal.Title + " " + srcPersonal.MemberName).Trim();

            string emailBody =
                "<p>Dear " +
                HttpUtility.HtmlEncode(memberName) +
                ",</p>" +

                "<p>Your registration has been approved.</p>" +

                "<p>Now you can create your account.</p>";

            clsSendImplicitSslEmail.SendEmail(
                smtpHost,
                smtpPort,
                smtpUser,
                smtpPass,
                smtpFrom,
                "KSVJ",
                srcPersonal.EmailID.Trim(),
                "",
                "Registration Approved",
                emailBody,
                null,
                null,
                maxRetries,
                ignoreCert
            );
        }
        catch
        {
            // Email failure should not affect approval.
        }
    }



    protected void btnDownloadPdf_Click(object sender, EventArgs e)
    {
        if (Convert.ToString(Session["RoleId"]) == "15")
            return;

        try
        {
            MemberPdfData data = GetRegistrationPdfData();

            byte[] pdfBytes =
                MemberPdfHelper.GeneratePdf(
                    data,
                    MemberPdfType.RegistrationApproval
                );

            Response.Clear();
            Response.ClearHeaders();
            Response.ClearContent();

            Response.ContentType = "application/pdf";

            Response.AddHeader(
                "Content-Disposition",
                "attachment; filename=MemberRegistration_" + MemberIdParam + ".pdf"
            );

            Response.AddHeader(
                "Content-Length",
                pdfBytes.Length.ToString()
            );

            Response.BinaryWrite(pdfBytes);

            HttpContext.Current.ApplicationInstance.CompleteRequest();
        }
        catch (Exception ex)
        {
            Response.Clear();
            toastrError(
                string.IsNullOrEmpty(ex.Message)
                    ? "Unable to generate PDF."
                    : ex.Message
            );
        }
    }


    private MemberPdfData GetRegistrationPdfData()
    {
        var reg = new clsMemberRegistrationTemp
        {
            MemberID = MemberIdParam,
            CompanyID = CurrentCompanyId
        };

        if (!reg.LoadMemberMst())
            throw new Exception("Unable to load member information.");

        MemberPdfData data = new MemberPdfData();


        data.MemberId = reg.MemberID;

        data.MemberType =
            reg.DughterOfJamat == "1"
                ? "Daughter of Jamat"
                : "Member";

        data.MemberName =
            ((reg.Title ?? "") + " " +
             (reg.MemberName ?? "")).Trim();

        data.FatherName =
            reg.MemberFatherName;

        data.Gender =
            reg.Gender == "1"
                ? "Female"
                : "Male";

        data.DOB =
            ToHtmlDateValue(reg.DOB);

        data.CellNo =
            reg.CellNo;

        data.Family =
            MemberPdfHelper.ResolveFamilyName(reg.FamilyID, CurrentCompanyId);

        data.Email =
            reg.EmailID;

        data.CNIC =
            reg.CNICNo;

        data.Country =
            MemberPdfHelper.ResolveCountryName(reg.FromCountryID);

        data.City =
            MemberPdfHelper.ResolveCityName(
                reg.FromCountryID,
                reg.FromCityID
            );

        data.MaritalStatus =
            reg.MartialStatus == "1"
                ? "Married"
                : "Single";

        data.BloodGroup =
            MemberPdfHelper.ResolveBloodGroup(reg.BloodGroupID);

        data.Address =
            reg.PostalAddress;



        DataSet proDs = new DataSet();

        var proObj = new clsMemberRegistrationTemp
        {
            MemberID = MemberIdParam,
            CompanyID = CurrentCompanyId
        };

        proObj.LoadProfessionalDetDataSet(ref proDs);

        if (proDs.Tables.Count > 0)
            data.Professional = proDs.Tables[0];


        DataSet eduDs = new DataSet();

        var eduObj = new clsMemberRegistrationTemp
        {
            MemberID = MemberIdParam,
            CompanyID = CurrentCompanyId
        };

        eduObj.LoadEducationDetDataSet(ref eduDs);

        if (eduDs.Tables.Count > 0)
            data.Education = eduDs.Tables[0];


        DataSet wifeDs = new DataSet();

        var wifeObj = new clsMemberRegistrationTemp
        {
            MemberID = MemberIdParam,
            CompanyID = CurrentCompanyId
        };

        wifeObj.LoadWifeDetDataSet(ref wifeDs);

        if (wifeDs.Tables.Count > 0)
            data.Wife = wifeDs.Tables[0];


        DataSet childDs = new DataSet();

        var childObj = new clsMemberRegistrationTemp
        {
            MemberID = MemberIdParam,
            CompanyID = CurrentCompanyId
        };

        childObj.LoadChildDetDataSet(ref childDs);

        if (childDs.Tables.Count > 0)
            data.Children = childDs.Tables[0];


        return data;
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
