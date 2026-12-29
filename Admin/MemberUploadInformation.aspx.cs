using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class Admin_MemberUploadInformation : System.Web.UI.Page
{

    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    protected string MemberIdParam => Request.QueryString["memberId"];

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

        var memberObj = new clsMemberUpdateRequest
        {
            MemberID = MemberIdParam,
            CompanyID = CurrentCompanyId
        };

        if (!memberObj.LoadMemberMst())
        {
            toastrError(
                string.IsNullOrEmpty(memberObj.ErrMessage)
                    ? "Update request record not found."
                    : memberObj.ErrMessage);

            return;
        }

        bool isMarried = memberObj.MartialStatus != "0";

        stepItem4.Visible = isMarried;
        stepItem5.Visible = isMarried;
        btnStep3Next.Visible = isMarried;

        ShowStep(StepFromUrl);
    }

    //protected void Page_Load(object sender, EventArgs e)
    //{
    //    if (IsPostBack) return;

    //    if (string.IsNullOrEmpty(MemberIdParam))
    //    {
    //        Response.Redirect("~/Admin/Dashboard.aspx");
    //        return;
    //    }

    //    var trackitem = new List<System.Web.UI.HtmlControls.HtmlGenericControl> { stepItem4, stepItem5 };

    //    var memberObj = new clsMemberUpdateRequest { MemberID = MemberIdParam, CompanyID = CurrentCompanyId };
    //    if (!memberObj.LoadMemberMst())
    //    {
    //        toastrError(string.IsNullOrEmpty(memberObj.ErrMessage) ? "Registration record not found." : memberObj.ErrMessage);
    //        return;
    //    }

    //    if (memberObj.MartialStatus == "0")
    //    {
    //        foreach (var trackitems in trackitem)
    //        {
    //            trackitems.Visible = false;
    //            btnUpload.Visible = false;
    //            btnUpload3Steps.Visible = true;
    //            btnStep3Next.Visible = false;
    //        }
    //    }
    //    else
    //    {
    //        foreach (var trackitems in trackitem)
    //        {
    //            trackitems.Visible = true;
    //            btnUpload.Visible = true;
    //            btnUpload3Steps.Visible = false;
    //            btnStep3Next.Visible = true;
    //        }

    //    }

    //    ShowStep(StepFromUrl);
    //}
    // ---- Step navigation - same redirect-based pattern as MemberManage's
    // Edit mode: every step is always clickable, no forced sequence. ----

    protected void StepNav_Command(object sender, System.Web.UI.WebControls.CommandEventArgs e)
    {
        int targetStep = int.Parse(e.CommandArgument.ToString());
        RedirectToStep(targetStep);
    }

    private void RedirectToStep(int step)
    {
        string url = "MemberUploadInformation.aspx?memberId=" + Server.UrlEncode(MemberIdParam) + "&step=" + step;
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


    protected void btnBackToList_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/MemberListTemp.aspx");
    }

    // Same shape as MemberManage.aspx.cs's GetMemberPdfData/btnDownloadMemberPdf_Click,
    // sourced from clsMemberUpdateRequest (tb_member_mst_temp) instead of the live
    // clsmembers table - MemberPdfHelper.GeneratePdf itself doesn't care which table
    // the data came from, and GetValue() already handles any temp-table column that
    // doesn't have a live-table equivalent by rendering it blank instead of throwing.
    private MemberPdfData GetMemberPdfData()
    {
        if (string.IsNullOrWhiteSpace(MemberIdParam))
            throw new Exception("Member ID is missing.");

        var memberObj = new clsMemberUpdateRequest
        {
            MemberID = MemberIdParam,
            CompanyID = CurrentCompanyId
        };

        if (!memberObj.LoadMemberMst())
            throw new Exception("Unable to load member information.");

        MemberPdfData pdfData = new MemberPdfData();

        pdfData.PicPath = memberObj.PicPath;
        pdfData.MemberId = memberObj.MemberID;
        pdfData.MembershipNo = memberObj.MemberShipNo;
        pdfData.MembershipDate = ToHtmlDateValue(memberObj.MemberShipDt);
        pdfData.MemberType = MemberPdfHelper.ResolveMemberType(memberObj.DughterOfJamat);
        pdfData.MemberName = (memberObj.Title + " " + memberObj.MemberName).Trim();
        pdfData.FatherName = memberObj.MemberFatherName;
        pdfData.CNIC = memberObj.CNICNo;
        pdfData.CellNo = memberObj.CellNo;
        pdfData.DOB = ToHtmlDateValue(memberObj.DOB);
        pdfData.Gender = memberObj.Gender == "0" ? "Male" : "Female";
        pdfData.Email = memberObj.EmailID;
        pdfData.BloodGroup = MemberPdfHelper.ResolveBloodGroup(memberObj.BloodGroupID);
        pdfData.Family = MemberPdfHelper.ResolveFamilyName(memberObj.FamilyID, CurrentCompanyId);
        pdfData.MaritalStatus = memberObj.MartialStatus == "1" ? "Married" : "Single";
        pdfData.Status = memberObj.Status;
        pdfData.Country = MemberPdfHelper.ResolveCountryName(memberObj.FromCountryID);
        pdfData.City = MemberPdfHelper.ResolveCityName(memberObj.FromCountryID, memberObj.FromCityID);
        pdfData.Address = memberObj.PostalAddress;

        var eduObj = new clsMemberUpdateRequest { MemberID = MemberIdParam, CompanyID = CurrentCompanyId };
        DataSet eduDs = new DataSet();
        if (eduObj.LoadEducationDetDataSet(ref eduDs) && eduDs.Tables.Count > 0)
            pdfData.Education = eduDs.Tables[0];

        var professionalObj = new clsMemberUpdateRequest { MemberID = MemberIdParam, CompanyID = CurrentCompanyId };
        DataSet professionalDs = new DataSet();
        if (professionalObj.LoadProfessionalDetDataSet(ref professionalDs) && professionalDs.Tables.Count > 0)
            pdfData.Professional = professionalDs.Tables[0];

        var wifeObj = new clsMemberUpdateRequest { MemberID = MemberIdParam, CompanyID = CurrentCompanyId };
        DataSet wifeDs = new DataSet();
        if (wifeObj.LoadWifeDetDataSet(ref wifeDs) && wifeDs.Tables.Count > 0)
            pdfData.Wife = wifeDs.Tables[0];

        var childObj = new clsMemberUpdateRequest { MemberID = MemberIdParam, CompanyID = CurrentCompanyId };
        DataSet childDs = new DataSet();
        if (childObj.LoadChildDetDataSet(ref childDs) && childDs.Tables.Count > 0)
            pdfData.Children = childDs.Tables[0];

        return pdfData;
    }

    protected void btnDownloadMemberPdf_Click(object sender, EventArgs e)
    {
        try
        {
            MemberPdfData pdfData = GetMemberPdfData();

            byte[] pdfBytes = MemberPdfHelper.GeneratePdf(pdfData, MemberPdfType.MemberInformation);

            Response.Clear();
            Response.ClearHeaders();
            Response.ClearContent();

            Response.ContentType = "application/pdf";

            string fileNamePart = System.Text.RegularExpressions.Regex.Replace(
                string.IsNullOrWhiteSpace(pdfData.MembershipNo) ? MemberIdParam : pdfData.MembershipNo,
                "[^A-Za-z0-9_-]", "");

            Response.AddHeader("Content-Disposition", "attachment; filename=" + fileNamePart + ".pdf");
            Response.AddHeader("Content-Length", pdfBytes.Length.ToString());

            Response.BinaryWrite(pdfBytes);

            HttpContext.Current.ApplicationInstance.CompleteRequest();
        }
        catch (Exception ex)
        {
            Response.Clear();
            toastrError(string.IsNullOrEmpty(ex.Message) ? "Unable to generate PDF." : ex.Message);
        }
    }

    private static void SetDropdownIfExists(DropDownList ddl, string value)
    {
        if (string.IsNullOrEmpty(value)) return;
        var item = ddl.Items.FindByValue(value);
        if (item != null) ddl.SelectedValue = value;
    }


    private void LoadPersonalInfo()
    {
        var reg = new clsMemberUpdateRequest { MemberID = MemberIdParam, CompanyID = CurrentCompanyId };
        if (!reg.LoadMemberMst())
        {
            toastrError(string.IsNullOrEmpty(reg.ErrMessage) ? "Registration record not found." : reg.ErrMessage);
            return;
        }

        txtMemberType.Text = reg.DughterOfJamat == "1" ? "Daughter of Jamat" : "Member";
        txtName.Text = ((reg.Title ?? "") + " " + (reg.MemberName ?? "")).Trim();
        txtFatherName.Text = reg.MemberFatherName;
        txtGender.Text = reg.Gender == "1" ? "Female" : "Male";
        txtDOB.Text = reg.DOB;
        txtCellNo.Text = reg.CellNo;
        txtFamilyName.Text = reg.FamilyName;
        txtEmailID.Text = reg.EmailID;
        txtCNICNo.Text = reg.CNICNo;
        txtMaritalStatus.Text = reg.MartialStatus == "1" ? "Married" : "Single";
        txtBloodGroup.Text = reg.BloodGroup;
        txtAddress.Text = reg.PostalAddress;

        txtFromCountry.Text = ResolveCountryName(reg.FromCountryID);
        txtFromCity.Text = ResolveCityName(reg.FromCountryID, reg.FromCityID);

        imgMemberPhoto.ImageUrl = ResolveUrl(modGeneral.ResolveAdminPicPath(reg.PicPath) ?? "~/Images/avatar.jpg");
    }

    // Bound as GetFamilyPhotoUrl(Container.DataItem) rather than
    // GetFamilyPhotoUrl(Eval("PicPath")) - unlike MemberPdfHelper's GetValue(),
    // a raw Eval("PicPath") throws if the temp wife/child dataset doesn't
    // actually have that column (unconfirmed - MemberUpdateInformationPrint.aspx
    // never reads it for either), so this checks Columns.Contains first and
    // falls back to the default avatar instead of breaking the page.
    protected string GetFamilyPhotoUrl(object dataItem)
    {
        string path = null;

        if (dataItem is System.Data.DataRowView drv &&
            drv.Row.Table.Columns.Contains("PicPath"))
        {
            path = drv["PicPath"] as string;
        }

        return ResolveUrl(modGeneral.ResolveAdminPicPath(path) ?? "~/Images/avatar.jpg");
    }

    // TODO: Country/City don't get resolved to a display name by
    // sp_tb_member_mst_sel_temp itself (only raw IDs come back) - loading
    // the full lists and matching by ID client-side is a reasonable
    // stand-in, but a dedicated join in the SP would be cleaner long-term.
    private string ResolveCountryName(string countryId)
    {
        if (string.IsNullOrEmpty(countryId)) return "";
        var surveyObj = new clsmemberSurveyAndContact();
        DataSet ds = new DataSet();
        if (surveyObj.LoadCountry(ref ds) && ds.Tables.Count > 0)
        {
            foreach (DataRow row in ds.Tables[0].Rows)
                if (row["CountryID"].ToString() == countryId)
                    return row["CountryName"].ToString();
        }
        return "";
    }

    private string ResolveCityName(string countryId, string cityId)
    {
        if (string.IsNullOrEmpty(cityId)) return "";
        var surveyObj = new clsmemberSurveyAndContact { CountryID = countryId };
        DataSet ds = new DataSet();
        if (surveyObj.LoadCity(ref ds) && ds.Tables.Count > 0)
        {
            foreach (DataRow row in ds.Tables[0].Rows)
                if (row["CityId"].ToString() == cityId)
                    return row["CityName"].ToString();
        }
        return "";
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
        var eduObj = new clsMemberUpdateRequest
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
        var proObj = new clsMemberUpdateRequest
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
        var memberObj = new clsMemberUpdateRequest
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
   
//Child
    private void BindChildRepeater()
    {
        var memberObj = new clsMemberUpdateRequest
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

    protected void btnUpload_Click(object sender, EventArgs e)
    {

        var srcPersonal = new clsMemberUpdateRequest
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


        var upload = new clsMemberUpdateRequest
        {
            MemberID = MemberIdParam,
            CompanyID = CurrentCompanyId,
        };

        if (!upload.UploadReq())
        {
            toastrError(
                string.IsNullOrEmpty(upload.ErrMessage)
                    ? "Failed to save member information."
                    : upload.ErrMessage
            );

            return;
        }



        SendUploadEmail(srcPersonal);

        string script =
            "toastr.success('Udate request approved successfully.');" +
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

    private void SendUploadEmail(clsMemberUpdateRequest srcPersonal)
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

                "<p>Your update request has been approved.</p>";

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

    //protected void btnUpload_Click(object sender, EventArgs e)
    //{


    //    var srcPersonal = new clsMemberUpdateRequest
    //    {
    //        MemberID = MemberIdParam,
    //        CompanyID = CurrentCompanyId
    //    };

    //    if (!srcPersonal.LoadMemberMst())
    //    {
    //        toastrError(
    //            string.IsNullOrEmpty(srcPersonal.ErrMessage)
    //                ? "Update request record not found."
    //                : srcPersonal.ErrMessage);

    //        return;
    //    }

    //    bool isMarried = srcPersonal.MartialStatus != "0";


    //    string realMemberId = FindRealMemberId(srcPersonal.CNICNo);

    //    if (string.IsNullOrEmpty(realMemberId))
    //        return;


    //    if (!UpdatePersonalMember(srcPersonal, realMemberId))
    //        return;


    //    var wifeIdMap = new Dictionary<string, string>();

    //    if (isMarried)
    //    {
    //        if (!ProcessWifeRecords(realMemberId, wifeIdMap))
    //            return;
    //    }



    //    if (!ProcessEducationRecords(realMemberId))
    //        return;


    //    if (!ProcessProfessionalRecords(realMemberId))
    //        return;

    //    if (isMarried)
    //    {
    //        if (!ProcessChildRecords(realMemberId, wifeIdMap))
    //            return;
    //    }


    //    var cleanup = new clsMemberUpdateRequest
    //    {
    //        MemberID = MemberIdParam
    //    };

    //    if (!cleanup.DeleteFromTemp())
    //    {
    //        toastrError(
    //            "Member was updated successfully, but the pending request " +
    //            "could not be cleared: " +
    //            (string.IsNullOrEmpty(cleanup.ErrMessage)
    //                ? "unknown error"
    //                : cleanup.ErrMessage));

    //        return;
    //    }

    //    SendUpdateApprovalEmail(srcPersonal);

    //    string script =
    //        "toastr.success('Update request approved successfully.');" +
    //        "setTimeout(function() {" +
    //        "window.location.href='" +
    //        ResolveUrl("~/Admin/Dashboard.aspx") +
    //        "';" +
    //        "}, 3000);";

    //    ScriptManager.RegisterStartupScript(
    //        this,
    //        GetType(),
    //        "updateSuccess",
    //        script,
    //        true);
    //}

    private string FindRealMemberId(string cnicNo)
    {
        var findMember = new clsmembers
        {
            CompanyID = CurrentCompanyId,
            CNICNo = cnicNo
        };

        DataSet memberDs = new DataSet();

        if (!findMember.SearchRecordsMemberMst(ref memberDs) ||
            memberDs.Tables.Count == 0 ||
            memberDs.Tables[0].Rows.Count == 0)
        {
            toastrError(
                "The existing member could not be found in the real member table.");

            return "";
        }

        string memberId =
            memberDs.Tables[0].Rows[0]["MemberID"].ToString();

        if (string.IsNullOrEmpty(memberId))
        {
            toastrError("The existing member ID could not be determined.");
            return "";
        }

        return memberId;
    }

    //private bool UpdatePersonalMember(clsMemberUpdateRequest srcPersonal, string realMemberId)
    //{
    //    var realMember = new clsmembers
    //    {
    //        MemberID = realMemberId,
    //        CompanyID = CurrentCompanyId,

    //        DughterOfJamat = srcPersonal.DughterOfJamat,
    //        Status = srcPersonal.Status,

    //        MemberShipDt = srcPersonal.MemberShipDt,
    //        Title = srcPersonal.Title,
    //        MemberName = srcPersonal.MemberName,
    //        Gender = srcPersonal.Gender,

    //        MemberFatherName = srcPersonal.MemberFatherName,
    //        MemberFatherID = srcPersonal.MemberFatherID,

    //        FamilyID = srcPersonal.FamilyID,
    //        MartialStatus = srcPersonal.MartialStatus,
    //        DOB = srcPersonal.DOB,

    //        CNICNo = srcPersonal.CNICNo,
    //        CellNo = srcPersonal.CellNo,
    //        EmailID = srcPersonal.EmailID,

    //        BloodGroupID = srcPersonal.BloodGroupID,

    //        FromCountryID = srcPersonal.FromCountryID,
    //        FromCityID = srcPersonal.FromCityID,

    //        PostalAddress = srcPersonal.PostalAddress,
    //        GraveNumber = srcPersonal.GraveNumber,

    //        TransDate =
    //            DateTime.Now.ToString(
    //                modGeneral.SHORTDATEFORMATDISPLAY),

    //        PicPath = srcPersonal.PicPath
    //    };

    //    if (!realMember.UpdateMemberMst())
    //    {
    //        toastrError(
    //            string.IsNullOrEmpty(realMember.ErrMessage)
    //                ? "Failed to update the member record."
    //                : realMember.ErrMessage);

    //        return false;
    //    }

    //    return true;
    //}

    private bool ExistsInRealTable(string tableName, string idColumn, string id, string memberIdColumn, string memberId)
    {
        if (string.IsNullOrEmpty(id) || id == "0") return false;

        var checker = new clsMemberUpdateRequest();
        DataSet ds = new DataSet();
        string sql = "SELECT COUNT(*) AS Cnt FROM " + tableName
                   + " WHERE " + idColumn + " = " + modGeneral.gFixQuotes(id)
                   + " AND " + memberIdColumn + " = " + modGeneral.gFixQuotes(memberId);
        if (!checker.RunCountQuery(sql, ref ds)) return false;
        return ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0
            && Convert.ToInt32(ds.Tables[0].Rows[0]["Cnt"]) > 0;
    }

    //private bool ProcessWifeRecords(
    //string realMemberId,
    //Dictionary<string, string> wifeIdMap)
    //{
    //    var srcWife = new clsMemberUpdateRequest
    //    {
    //        MemberID = MemberIdParam,
    //        CompanyID = CurrentCompanyId
    //    };

    //    DataSet wifeDs = new DataSet();

    //    if (!srcWife.LoadWifeDetDataSet(ref wifeDs) ||
    //        wifeDs.Tables.Count == 0)
    //    {
    //        return true;
    //    }

    //    foreach (DataRow row in wifeDs.Tables[0].Rows)
    //    {
    //        string tempWifeId =
    //            row["MemberWifeID"].ToString();

    //        var realWife = new clsmembers
    //        {
    //            MemberID = realMemberId,
    //            CompanyID = CurrentCompanyId,

    //            WifeName = row["WifeName"].ToString(),
    //            WifeFatherName = row["WifeFatherName"].ToString(),

    //            WifeCellNo = row["CellNo"].ToString(),
    //            WifeCNICNo = row["CNICNo"].ToString(),

    //            WifeDOB =
    //                row["DOB"] == DBNull.Value
    //                    ? ""
    //                    : Convert.ToDateTime(row["DOB"])
    //                        .ToString(
    //                            modGeneral.SHORTDATEFORMATDISPLAY),

    //            WifeEmailID = row["EmailID"].ToString(),

    //            WifeGenderID = row["Gender"].ToString(),
    //            WifeBloodGroupID = row["BloodGroupID"].ToString(),
    //            WifeFamilyID = row["FamilyID"].ToString(),

    //            MartialStatus =
    //                row["MaritalStatus"].ToString(),

    //            MarriageDate =
    //                row["MarriageDt"] == DBNull.Value
    //                    ? ""
    //                    : Convert.ToDateTime(row["MarriageDt"])
    //                        .ToString(
    //                            modGeneral.SHORTDATEFORMATDISPLAY),

    //            WifeDeathOn =
    //                row["DeathOn"] == DBNull.Value
    //                    ? ""
    //                    : Convert.ToDateTime(row["DeathOn"])
    //                        .ToString(
    //                            modGeneral.SHORTDATEFORMATDISPLAY),

    //            GraveNumber =
    //                row["GraveNumber"].ToString(),

    //            IsFatherMember =
    //                row["IsFatherMember"].ToString(),

    //            FatherId =
    //                row["FatherID"].ToString()
    //        };

    //        //bool exists =
    //        //    !string.IsNullOrEmpty(tempWifeId) &&
    //        //    tempWifeId != "0";

    //        bool exists = ExistsInRealTable("tb_member_wife_det", "MemberWifeID", tempWifeId, "memberId", realMemberId);

    //        bool success;

    //        if (exists)
    //        {
    //            realWife.MemberWifeID = tempWifeId;
    //            success = realWife.UpdateWifeDet();
    //        }
    //        else
    //        {
    //            success = realWife.InsertWifeDet();
    //        }

    //        if (!success)
    //        {
    //            toastrError(
    //                "Member was updated, but one of the wife records failed: " +
    //                (string.IsNullOrEmpty(realWife.ErrMessage)
    //                    ? "unknown error"
    //                    : realWife.ErrMessage));

    //            return false;
    //        }

    //        // Save temp -> real wife ID mapping
    //        if (!string.IsNullOrEmpty(tempWifeId))
    //        {
    //            wifeIdMap[tempWifeId] =
    //                realWife.MemberWifeID;
    //        }
    //    }

    //    return true;
    //}

    //private bool ProcessEducationRecords(string realMemberId)
    //{
    //    var srcEdu = new clsMemberUpdateRequest
    //    {
    //        MemberID = MemberIdParam,
    //        CompanyID = CurrentCompanyId
    //    };

    //    DataSet eduDs = new DataSet();

    //    if (!srcEdu.LoadEducationDetDataSet(ref eduDs) ||
    //        eduDs.Tables.Count == 0)
    //    {
    //        return true;
    //    }

    //    foreach (DataRow row in eduDs.Tables[0].Rows)
    //    {
    //        string tempEduId =
    //            row["MemberEduID"].ToString();

    //        var realEdu = new clsmemberEducationDetail
    //        {
    //            MemberID = realMemberId,
    //            CompanyID = CurrentCompanyId,

    //            HighestQualificationID =
    //                row["HighestQualificationID"].ToString(),

    //            AreaofSpecializationID =
    //                row["AreaofSpecializationID"].ToString(),

    //            Institute =
    //                row["Institute"].ToString(),

    //            DegreeTitle =
    //                row["DegreeTitle"].ToString(),

    //            AcademicYear =
    //                row["AcademicYear"].ToString(),

    //            DegreeCompleteInYear =
    //                row["DegreeCompleteInYear"].ToString(),

    //            TotalMarks =
    //                row["TotalMarks"].ToString(),

    //            ObtainMarks =
    //                row["ObtainMarks"].ToString(),

    //            Description =
    //                row["Description"].ToString()
    //        };

    //        //bool exists =
    //        //    !string.IsNullOrEmpty(tempEduId) &&
    //        //    tempEduId != "0";

    //        bool exists = ExistsInRealTable("tb_member_edu_det", "MemberEduID", tempEduId, "MemberID", realMemberId);

    //        bool success;

    //        if (exists)
    //        {
    //            realEdu.MemberEduID = tempEduId;
    //            success = realEdu.UpdateMemberEducationDet();
    //        }
    //        else
    //        {
    //            success = realEdu.InsertMemberEducationDet();
    //        }

    //        if (!success)
    //        {
    //            toastrError(
    //                "Member was updated, but one of the education records failed: " +
    //                (string.IsNullOrEmpty(realEdu.ErrMessage)
    //                    ? "unknown error"
    //                    : realEdu.ErrMessage));

    //            return false;
    //        }
    //    }

    //    return true;
    //}

    //private bool ProcessProfessionalRecords(string realMemberId)
    //{
    //    var srcPro = new clsMemberUpdateRequest
    //    {
    //        MemberID = MemberIdParam,
    //        CompanyID = CurrentCompanyId
    //    };

    //    DataSet proDs = new DataSet();

    //    if (!srcPro.LoadProfessionalDetDataSet(ref proDs) ||
    //        proDs.Tables.Count == 0)
    //    {
    //        return true;
    //    }

    //    foreach (DataRow row in proDs.Tables[0].Rows)
    //    {
    //        string tempProfessionalId =
    //            row["MemberProID"].ToString();

    //        var realPro =
    //            new clsmemberProfessionalDetail
    //            {
    //                MemberID = realMemberId,
    //                CompanyID = CurrentCompanyId,

    //                CurrentProfession =
    //                    row["CurrentProfession"].ToString(),

    //                CompanyName =
    //                    row["CompanyName"].ToString(),

    //                CurrentPosition =
    //                    row["CurrentPosition"].ToString(),

    //                ProfessionalExperience =
    //                    row["ProfessionalExperience"].ToString(),

    //                EmployeeUnEmployeed =
    //                    row["EmployeeUnEmployeed"].ToString()
    //            };

    //        //bool exists =
    //        //    !string.IsNullOrEmpty(tempProfessionalId) &&
    //        //    tempProfessionalId != "0";
    //        bool exists = ExistsInRealTable("tb_member_professional_det", "MemberProID", tempProfessionalId, "MemberID", realMemberId);

    //        bool success;

    //        if (exists)
    //        {
    //            realPro.MemberProID =
    //                tempProfessionalId;

    //            success =
    //                realPro.UpdateMemberProfessionalDet();
    //        }
    //        else
    //        {
    //            success =
    //                realPro.InsertMemberProfessionalDet();
    //        }

    //        if (!success)
    //        {
    //            toastrError(
    //                "Member was updated, but one of the professional records failed: " +
    //                (string.IsNullOrEmpty(realPro.ErrMessage)
    //                    ? "unknown error"
    //                    : realPro.ErrMessage));

    //            return false;
    //        }
    //    }

    //    return true;
    //}


    //private bool ProcessChildRecords(
    //string realMemberId,
    //Dictionary<string, string> wifeIdMap)
    //{
    //    var srcChild = new clsMemberUpdateRequest
    //    {
    //        MemberID = MemberIdParam,
    //        CompanyID = CurrentCompanyId
    //    };

    //    DataSet childDs = new DataSet();

    //    if (!srcChild.LoadChildDetDataSet(ref childDs) ||
    //        childDs.Tables.Count == 0)
    //    {
    //        return true;
    //    }

    //    foreach (DataRow row in childDs.Tables[0].Rows)
    //    {
    //        string tempChildId =
    //            row["MemberChildID"].ToString();

    //        string tempWifeId =
    //            row["MemberWifeID"].ToString();

    //        string realWifeId = tempWifeId;

    //        if (!string.IsNullOrEmpty(tempWifeId) &&
    //            wifeIdMap.ContainsKey(tempWifeId))
    //        {
    //            realWifeId =
    //                wifeIdMap[tempWifeId];
    //        }

    //        var realChild = new clsmembers
    //        {
    //            MemberID = realMemberId,
    //            CompanyID = CurrentCompanyId,

    //            ChildName =
    //                row["ChildName"].ToString(),

    //            ChildGender =
    //                row["Gender"].ToString(),

    //            ChildDOB =
    //                row["DOB"] == DBNull.Value
    //                    ? ""
    //                    : Convert.ToDateTime(row["DOB"])
    //                        .ToString(
    //                            modGeneral.SHORTDATEFORMATDISPLAY),

    //            BFormNo =
    //                row["BFormNo"].ToString(),

    //            MemberWifeID =
    //                realWifeId,

    //            ChildBloodGroupID =
    //                row["BloodGroupID"].ToString(),

    //            MartialStatus =
    //                row["MaritalStatus"].ToString(),

    //            ChildDeathOn =
    //                row["DeathOn"] == DBNull.Value
    //                    ? ""
    //                    : Convert.ToDateTime(row["DeathOn"])
    //                        .ToString(
    //                            modGeneral.SHORTDATEFORMATDISPLAY),

    //            GraveNumber =
    //                row["GraveNumber"].ToString(),

    //            IsHusbandMember =
    //                row["IsHusbandMember"].ToString(),

    //            HusbandId =
    //                row["HusbandId"].ToString()
    //        };

    //        //bool exists =
    //        //    !string.IsNullOrEmpty(tempChildId) &&
    //        //    tempChildId != "0";

    //        bool exists = ExistsInRealTable("tb_member_child_det", "memberChildId", tempChildId, "memberId", realMemberId);

    //        bool success;

    //        if (exists)
    //        {
    //            realChild.MemberChildID =
    //                tempChildId;

    //            success =
    //                realChild.UpdateChildDet();
    //        }
    //        else
    //        {
    //            success =
    //                realChild.InsertChildDet();
    //        }

    //        if (!success)
    //        {
    //            toastrError(
    //                "Member was updated, but one of the child records failed: " +
    //                (string.IsNullOrEmpty(realChild.ErrMessage)
    //                    ? "unknown error"
    //                    : realChild.ErrMessage));

    //            return false;
    //        }
    //    }

    //    return true;
    //}



    //private void SendUpdateApprovalEmail(
    //clsMemberUpdateRequest srcPersonal)
    //{
    //    try
    //    {
    //        if (string.IsNullOrWhiteSpace(srcPersonal.EmailID))
    //            return;

    //        string smtpHost =
    //            ConfigurationManager.AppSettings["SMTP_Host"];

    //        int smtpPort =
    //            int.Parse(
    //                ConfigurationManager.AppSettings["SMTP_Port"]);

    //        string smtpUser =
    //            ConfigurationManager.AppSettings["SMTP_Username"];

    //        string smtpPass =
    //            ConfigurationManager.AppSettings["SMTP_Password"];

    //        string smtpFrom =
    //            ConfigurationManager.AppSettings["SMTP_From"];

    //        int maxRetries =
    //            int.Parse(
    //                ConfigurationManager.AppSettings["SMTP_MaxRetries"]
    //                ?? "3");

    //        bool ignoreCert =
    //            bool.Parse(
    //                ConfigurationManager.AppSettings[
    //                    "SMTP_IgnoreInvalidCert"]
    //                ?? "false");

    //        string memberName =
    //            (srcPersonal.Title + " " +
    //             srcPersonal.MemberName).Trim();

    //        string emailBody =
    //            "<p>Dear " +
    //            HttpUtility.HtmlEncode(memberName) +
    //            ",</p>" +

    //            "<p>Your update request has been approved.</p>";

    //        clsSendImplicitSslEmail.SendEmail(
    //            smtpHost,
    //            smtpPort,
    //            smtpUser,
    //            smtpPass,
    //            smtpFrom,
    //            "KSVJ",
    //            srcPersonal.EmailID.Trim(),
    //            "",
    //            "Request Approved",
    //            emailBody,
    //            null,
    //            null,
    //            maxRetries,
    //            ignoreCert);
    //    }
    //    catch
    //    {
    //        // Email failure should not affect approval.
    //    }
    //}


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