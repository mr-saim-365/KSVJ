using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;


public partial class MemberUpdateInformation : System.Web.UI.Page
{

    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string CurrentUserId => Session["UserId"]?.ToString();
    protected string CurrentMemberId => Session["MemberId"]?.ToString();

    private bool IsEditMode => !string.IsNullOrEmpty(CurrentMemberId);
    // The member being updated is the logged-in member (session). The hidden field is only a fallback
    // for staff, because a hidden field can be changed in the browser.
    private string ActiveMemberId => !string.IsNullOrEmpty(CurrentMemberId) ? CurrentMemberId : hdnMemberId.Value;
    private bool HasSavedMember => !string.IsNullOrEmpty(ActiveMemberId);

    private int CurrentStep
    {
        get
        {
            int.TryParse(hdnCurrentStep.Value, out int s);
            return s == 0 ? 1 : s;
        }
        set
        {
            hdnCurrentStep.Value = value.ToString();
        }
    }

    private int StepFromUrl
    {
        get
        {
            return int.TryParse(Request.QueryString["step"], out int s)
                   && s >= 1 && s <= 5
                ? s
                : 1;
        }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            BindMemberTypeDropdown();
            BindFamilyDropdown();
            BindBloodGroupDropdown();
            BindFromCountryDropdown();

            if (!IsEditMode)
            {
                toastrError("Invalid member request.");
                return;
            }

            var memberObj = new clsMemberUpdateRequest
            {
                MemberID = CurrentMemberId,
                CompanyID = CurrentCompanyId
            };

            if (!memberObj.LoadMemberMst())
            {
                toastrError(
                    string.IsNullOrEmpty(memberObj.ErrMessage)
                        ? "Member record not found."
                        : memberObj.ErrMessage
                );
                return;
            }

            if (memberObj.IsUpdatedFlag == "1")
            {
                ShowPendingRequestState();
                return;
            }

            hdnMemberId.Value = CurrentMemberId;

            LoadMemberForEdit(CurrentMemberId);

            ShowStep(StepFromUrl);

            ToggleMaritalFields();

            if (Session["MemberUpdateSuccess"] != null)
            {
                toastrSuccess(Session["MemberUpdateSuccess"].ToString());
                Session.Remove("MemberUpdateSuccess");
            }
        }
    }

    private void ShowPendingRequestState()
    {
        pnlPendingRequest.Visible = true;

        heading.Visible = false;
        divStepTrack.Visible = false;
        pnlStep1.Visible = false;
        pnlStep2.Visible = false;
        pnlStep3.Visible = false;
        pnlStep4.Visible = false;
        pnlStep5.Visible = false;

        btnSubmit.Visible = false;
    }

    protected void ddlMaritalStatus_SelectedIndexChanged(object sender, EventArgs e)
    {
        ToggleMaritalFields();
    }

    /// <summary>A single member has no Wife / Children steps, so the Professional
    /// step's button becomes "Finish".</summary>
    private void ToggleMaritalFields()
    {
        bool single = ddlMaritalStatus.SelectedValue == "0";

        stepItem4.Visible = !single;
        stepItem5.Visible = !single;

        btnProNext.Text = single
            ? "<i class=\"fa-solid fa-check me-1\"></i> Finish"
            : "Next <i class=\"fa-solid fa-arrow-right ms-1\"></i>";
    }

    // ---- Shared snapshot helper ----
    // Keeps the ORIGINAL DB snapshot when a repeater rebinds after Add/Remove,
    // so edited rows stay "dirty". A brand-new row gets the empty snapshot.
    private static string PickSnapshot(DataRowView row, string idCol, string snapCol, string currentDbSnapshot, string emptySnapshot)
    {
        string id = row[idCol] == DBNull.Value ? "" : row[idCol].ToString().Trim();
        if (string.IsNullOrEmpty(id)) return emptySnapshot;
        string saved = row[snapCol] == DBNull.Value ? "" : row[snapCol].ToString();
        return string.IsNullOrEmpty(saved) ? currentDbSnapshot : saved;
    }

    // ---- Step navigation ----

    protected void StepNav_Command(object sender, CommandEventArgs e)
    {
        int targetStep = int.Parse(e.CommandArgument.ToString());

        if (targetStep != CurrentStep && CurrentStepHasUnsavedChanges())
        {
            toastrError("Please click Next to save your changes first.");
            return;
        }

        RedirectToStep(targetStep);
    }

    /// <summary>Routes to the right dirty-check for whichever step is currently open.</summary>
    private bool CurrentStepHasUnsavedChanges()
    {
        switch (CurrentStep)
        {
            case 1: return BuildPersonalSnapshot() != hdnPersonalSnapshot.Value;
            case 2: return HasUnsavedEducationChanges();
            case 3: return HasUnsavedProfessionalChanges();
            case 4: return HasUnsavedWifeChanges();
            case 5: return HasUnsavedChildChanges();
            default: return false;
        }
    }

    private void RedirectToStep(int step)
    {
        string url = "MemberUpdateInformation.aspx?step=" + step + "&mode=edit";

        ScriptManager.RegisterStartupScript(
            this,
            GetType(),
            "stepRedirect_" + Guid.NewGuid(),
            $"window.location.href='{url}';",
            true);
    }

    private void ShowStep(int step)
    {
        CurrentStep = step;

        pnlStep1.Visible = step == 1;
        pnlStep2.Visible = step == 2;
        pnlStep3.Visible = step == 3;
        pnlStep4.Visible = step == 4;
        pnlStep5.Visible = step == 5;

        // "+" buttons live in the shared top toolbar; only the current step's one shows.
        btnAddEducation.Visible = step == 2;
        btnAddProfessional.Visible = step == 3;
        btnAddWife.Visible = step == 4;
        btnAddChild.Visible = step == 5;

        UpdateStepTrackVisual(step);

        switch (step)
        {
            case 2:
                BindEducationRepeater(pendingNewCount: 0);
                break;
            case 3:
                BindProfessionalRepeater(pendingNewCount: 0);
                break;
            case 4:
                BindWifeRepeater(pendingNewCount: 0);
                break;
            case 5:
                BindChildRepeater(pendingNewCount: 0);
                break;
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

    /// <summary>Only the ACTIVE step gets the filled circle.</summary>
    private void SetStepItemClass(
        System.Web.UI.HtmlControls.HtmlGenericControl item,
        int stepNumber,
        int activeStep)
    {
        string cls = "step-track-item";

        if (stepNumber == activeStep)
            cls += " active";

        item.Attributes["class"] = cls;
    }

    protected void btnClose_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/Dashboard.aspx");
    }

    protected void btnSubmit_Click(object sender, EventArgs e)
    {
        var memberObj = new clsMemberUpdateRequest
        {
            MemberID = CurrentMemberId,
            CompanyID = CurrentCompanyId
        };

        if (!memberObj.LoadMemberMst())
        {
            toastrError(
                string.IsNullOrEmpty(memberObj.ErrMessage)
                    ? "Member record not found."
                    : memberObj.ErrMessage
            );
            return;
        }

        memberObj.IsUpdatedFlag = "1";

        if (!memberObj.UpdateFlagColumn())
        {
            toastrError(
                string.IsNullOrEmpty(memberObj.ErrMessage)
                    ? "Failed to submit update request."
                    : memberObj.ErrMessage
            );
            return;
        }

        SendUpdateRequestEmail(memberObj);

        string script =
            "toastr.success('Your update request has been submitted successfully.');" +
            "setTimeout(function() {" +
            "    window.location.href='" +
            ResolveUrl("~/Admin/Dashboard.aspx") +
            "';" +
            "}, 3000);";

        ScriptManager.RegisterStartupScript(
            this,
            GetType(),
            "updateRequestSuccess",
            script,
            true
        );
    }

    private void SendUpdateRequestEmail(clsMemberUpdateRequest memberObj)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(memberObj.EmailID))
                return;

            string smtpHost = ConfigurationManager.AppSettings["SMTP_Host"];
            int smtpPort = int.Parse(ConfigurationManager.AppSettings["SMTP_Port"]);
            string smtpUser = ConfigurationManager.AppSettings["SMTP_Username"];
            string smtpPass = ConfigurationManager.AppSettings["SMTP_Password"];
            string smtpFrom = ConfigurationManager.AppSettings["SMTP_From"];

            int maxRetries =
                int.Parse(ConfigurationManager.AppSettings["SMTP_MaxRetries"] ?? "3");

            bool ignoreCert =
                bool.Parse(ConfigurationManager.AppSettings["SMTP_IgnoreInvalidCert"] ?? "false");

            string memberName = (memberObj.Title + " " + memberObj.MemberName).Trim();

            string emailBody =
                "<p>Dear " +
                System.Web.HttpUtility.HtmlEncode(memberName) +
                ",</p>" +
                "<p>Your profile update request has been submitted successfully.</p>" +
                "<p>Our administration team will review your request and " +
                "update your membership record accordingly.</p>" +
                "<p>Thank you.</p>";

            clsSendImplicitSslEmail.SendEmail(
                smtpHost,
                smtpPort,
                smtpUser,
                smtpPass,
                smtpFrom,
                "KSVJ",
                memberObj.EmailID.Trim(),
                "",
                "Profile Update Request Submitted",
                emailBody,
                null,
                null,
                maxRetries,
                ignoreCert,
                "Profile Update Request",
                memberObj.MemberID);
        }
        catch
        {
            // Request was already submitted successfully.
            // Email failure should not prevent the redirect.
        }
    }

    // ---- Step Back/Next navigation (Next saves, Back just goes back) ----

    protected void btnEduBack_Click(object sender, EventArgs e)
    {
        Session.Remove("MemberUpdateSuccess");
        RedirectToStep(1);
    }
    protected void btnEduNext_Click(object sender, EventArgs e)
    {
        if (!SaveEducation()) return;
        RedirectToStep(3);
    }

    protected void btnProBack_Click(object sender, EventArgs e)
    {
        Session.Remove("MemberUpdateSuccess");
        RedirectToStep(2);
    }
    protected void btnProNext_Click(object sender, EventArgs e)
    {
        if (!SaveProfessional()) return;
        // Single members have no steps 4/5 - this button is "Finish": stay on step 3.
        RedirectToStep(stepItem4.Visible ? 4 : 3);
    }

    protected void btnWifeBack_Click(object sender, EventArgs e)
    {
        Session.Remove("MemberUpdateSuccess");
        RedirectToStep(3);
    }
    protected void btnWifeNext_Click(object sender, EventArgs e)
    {
        if (!SaveWife()) return;
        RedirectToStep(5);
    }

    protected void btnChildBack_Click(object sender, EventArgs e)
    {
        Session.Remove("MemberUpdateSuccess");
        RedirectToStep(4);
    }
    protected void btnFinish_Click(object sender, EventArgs e)
    {
        if (!SaveChild()) return;
        // Reload to show the saved toast. The top "Submit" button sends it to admin.
        RedirectToStep(5);
    }

    // ---- Silent (in-place) row saves, used before an AJAX photo upload can
    // attach to a brand-new wife/child row that has no ID yet. They stay on the
    // current step and only rebind from the database when the save succeeds. ----

    protected void btnSilentSaveWife_Click(object sender, EventArgs e)
    {
        if (!SaveWife()) return;
        BindWifeRepeater(pendingNewCount: 0);
    }

    protected void btnSilentSaveChild_Click(object sender, EventArgs e)
    {
        if (!SaveChild()) return;
        BindChildRepeater(pendingNewCount: 0);
    }

    // ================================================================
    //  STEP 1: PERSONAL INFO
    // ================================================================

    private void BindMemberTypeDropdown()
    {
        var categoryObj = new clsmemberCategory();
        DataSet ds = new DataSet();
        if (categoryObj.LoadCategories(ref ds) && ds.Tables.Count > 0)
        {
            ddlMemberType.DataSource = ds.Tables[0];
            ddlMemberType.DataTextField = "Category";
            ddlMemberType.DataValueField = "CategoryID";
            ddlMemberType.DataBind();
        }
    }

    private void BindFamilyDropdown()
    {
        var memberObj = new clsmembers { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();
        if (memberObj.SearchFamilyName(ref ds))
            modGeneral.PopulateComboBox(ds, ddlFamily, "FamilyID", "FamilyName", "Select Family Name");
    }

    private void BindBloodGroupDropdown()
    {
        var memberObj = new clsmembers();
        DataSet ds = new DataSet();
        if (memberObj.SearchBloodGroup(ref ds))
            modGeneral.PopulateComboBox(ds, ddlBloodGroup, "BloodGroupID", "BloodGroup", "Select Blood Group");
    }

    private void BindFromCountryDropdown()
    {
        var surveyObj = new clsmemberSurveyAndContact();
        DataSet ds = new DataSet();
        if (surveyObj.LoadCountry(ref ds))
            modGeneral.PopulateComboBoxDash(ds, ddlFromCountry, "CountryID", "CountryName", "Select");
    }

    private void BindFromCityDropdown(string countryId)
    {
        var surveyObj = new clsmemberSurveyAndContact { CountryID = countryId };
        DataSet ds = new DataSet();
        ddlFromCity.Items.Clear();
        if (surveyObj.LoadCity(ref ds))
            modGeneral.PopulateComboBoxDash(ds, ddlFromCity, "CityId", "CityName", "Select");
    }

    protected void ddlFromCountry_SelectedIndexChanged(object sender, EventArgs e)
    {
        BindFromCityDropdown(ddlFromCountry.SelectedValue);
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

        if (DateTime.TryParseExact(
            displayDate,
            modGeneral.SHORTDATEFORMATDISPLAY,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out dt))
        {
            return dt.ToString("dd-MM-yyyy");
        }

        if (DateTime.TryParse(displayDate, CultureInfo.InvariantCulture,
            DateTimeStyles.None, out dt))
        {
            return dt.ToString("dd-MM-yyyy");
        }

        return "";
    }

    private static string NullIfZero(string val) => val == "0" ? "" : val;

    protected string GetFamilyPhotoUrl(object picPath)
    {
        var path = picPath as string;
        return ResolveUrl(string.IsNullOrEmpty(path) ? "~/Images/avatar.jpg" : path);
    }

    private string BuildPersonalSnapshot()
    {
        return string.Join("|",
            ddlMemberType.SelectedValue, ddlActive.SelectedValue, txtMembershipDate.Text,
            ddlTitle.SelectedValue, txtName.Text, ddlGender.SelectedValue,
            txtFatherName.Text, ddlFamily.SelectedValue, ddlMaritalStatus.SelectedValue,
            txtDOB.Text, txtCNICNo.Text, txtCellNo.Text, txtEmergencyContactNo.Text, txtEmailID.Text, ddlBloodGroup.SelectedValue,
            ddlFromCountry.SelectedValue, ddlFromCity.SelectedValue,
            txtAddress.Text);
    }

    private void LoadMemberForEdit(string memberId)
    {
        var memberObj = new clsMemberUpdateRequest { MemberID = memberId, CompanyID = CurrentCompanyId };
        if (!memberObj.LoadMemberMst())
        {
            toastrError(memberObj.ErrMessage);
            Response.Redirect("~/Admin/Dashboard.aspx");
            return;
        }

        txtMembershipNo.Text = memberObj.MemberShipNo;
        txtMembershipDate.Text = ToHtmlDateValue(memberObj.MemberShipDt);
        txtName.Text = memberObj.MemberName;
        txtFatherName.Text = memberObj.MemberFatherName;
        txtDOB.Text = ToHtmlDateValue(memberObj.DOB);
        txtCNICNo.Text = memberObj.CNICNo;
        txtCellNo.Text = memberObj.CellNo;

        // Pending request value if there is one, otherwise the number on the member record
        string emergency = MemberEmergencyContact.GetTemp(memberId);
        if (string.IsNullOrEmpty(emergency))
            emergency = new clsmembers { MemberID = memberId }.LoadEmergencyContact();
        txtEmergencyContactNo.Text = emergency;
        txtEmailID.Text = memberObj.EmailID;
        txtAddress.Text = memberObj.PostalAddress;

        SetDropdownIfExists(ddlMemberType, memberObj.DughterOfJamat);
        SetDropdownIfExists(ddlActive, memberObj.Status);
        SetDropdownIfExists(ddlTitle, memberObj.Title);
        SetDropdownIfExists(ddlGender, memberObj.Gender);
        SetDropdownIfExists(ddlMaritalStatus, memberObj.MartialStatus);
        SetDropdownIfExists(ddlFamily, memberObj.FamilyID);
        SetDropdownIfExists(ddlBloodGroup, memberObj.BloodGroupID);

        if (!string.IsNullOrEmpty(memberObj.FromCountryID))
        {
            SetDropdownIfExists(ddlFromCountry, memberObj.FromCountryID);
            BindFromCityDropdown(memberObj.FromStateID);
            SetDropdownIfExists(ddlFromCity, memberObj.FromCityID);
        }

        imgMemberPhoto.ImageUrl = ResolveUrl(modGeneral.ResolveAdminPicPath(memberObj.PicPath) ?? "~/Images/avatar.jpg");
        imgQRCode.ImageUrl = QRHelper.ForMember(memberObj.CNICNo);

        hdnPersonalSnapshot.Value = BuildPersonalSnapshot();
    }

    private static void SetDropdownIfExists(DropDownList ddl, string value)
    {
        if (string.IsNullOrEmpty(value)) return;
        var item = ddl.Items.FindByValue(value);
        if (item != null) ddl.SelectedValue = value;
    }

    private void SelectDropdownValue(DropDownList ddl, string value)
    {
        if (ddl == null)
            return;

        if (string.IsNullOrWhiteSpace(value))
            return;

        value = value.Trim();

        ListItem item = ddl.Items.FindByValue(value);

        if (item != null)
        {
            ddl.ClearSelection();
            item.Selected = true;
        }
    }

    private bool ApplyPersonalCrossFieldValidation()
    {
        if (ddlMemberType.SelectedValue == "1" && ddlGender.SelectedValue == "0")
        {
            toastrError("Please check Gender - DOJ members must be Female.");
            return true;
        }
        if (ddlMemberType.SelectedValue == "0" && ddlGender.SelectedValue == "1")
        {
            toastrError("Please check Gender - Member type must be Male.");
            return true;
        }

        return false;
    }

    protected void btnPersonalNext_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid) return;

        if (!HasSavedMember)
        {
            toastrError("Member record not found.");
            return;
        }

        if (ApplyPersonalCrossFieldValidation()) return;

        bool personalChanged = BuildPersonalSnapshot() != hdnPersonalSnapshot.Value;
        bool photoChanged = fuPhoto.HasFile;   // normally false: the photo auto-uploads. Fallback only.

        if (!personalChanged && !photoChanged)
        {
            RedirectToStep(2);
            return;
        }

        if (personalChanged)
        {
            var memberObj = new clsMemberUpdateRequest
            {
                Mode = "UPD",
                MemberID = ActiveMemberId,
                CompanyID = CurrentCompanyId,
                DughterOfJamat = ddlMemberType.SelectedValue,
                Status = ddlActive.SelectedValue,
                MemberShipNo = txtMembershipNo.Text.Trim(),
                MemberShipDt = ToShortDateDisplay(txtMembershipDate.Text),
                Title = ddlTitle.SelectedValue,
                MemberName = txtName.Text.Trim(),
                Gender = ddlGender.SelectedValue,
                MemberFatherName = txtFatherName.Text.Trim(),
                FamilyID = NullIfZero(ddlFamily.SelectedValue),
                MartialStatus = ddlMaritalStatus.SelectedValue,
                DOB = ToShortDateDisplay(txtDOB.Text),
                CNICNo = txtCNICNo.Text.Trim(),
                CellNo = txtCellNo.Text.Trim(),
                EmailID = txtEmailID.Text.Trim(),
                BloodGroupID = NullIfZero(ddlBloodGroup.SelectedValue),
                FromCountryID = NullIfZero(ddlFromCountry.SelectedValue),
                FromCityID = NullIfZero(ddlFromCity.SelectedValue),
                PostalAddress = txtAddress.Text.Trim(),
                TransDate = DateTime.Now.ToString(modGeneral.SHORTDATEFORMATDISPLAY)
            };

            if (!memberObj.UpdateMemberMstReq())
            {
                toastrError(string.IsNullOrEmpty(memberObj.ErrMessage) ? "Failed to update member." : memberObj.ErrMessage);
                return;
            }

            // Emergency contact: own column on the pending request row
            MemberEmergencyContact.SetTemp(ActiveMemberId, txtEmergencyContactNo.Text);

            new clsAppActivityHistory().LogActivity(
                "tb_member_mst", ActiveMemberId, "Updated", CurrentUserId,
                $"Updated member '{memberObj.MemberName}'");

            Session["MemberUpdateSuccess"] = "Personal info saved.";
        }

        if (photoChanged)
        {
            string picPath = SaveRegistrationPhoto(fuPhoto, ActiveMemberId);
            if (string.IsNullOrEmpty(picPath)) return;

            var picReg = new clsMemberUpdateRequest { MemberID = ActiveMemberId, PicPath = picPath };
            if (!picReg.UpdateMemberMstPicReq())
            {
                toastrError(string.IsNullOrEmpty(picReg.ErrMessage) ? "Photo could not be saved." : picReg.ErrMessage);
                return;
            }
        }

        hdnPersonalSnapshot.Value = BuildPersonalSnapshot();
        RedirectToStep(2);
    }

    private string SaveRegistrationPhoto(FileUpload upload, string memberId)
    {
        string ext = System.IO.Path.GetExtension(upload.FileName).ToLower();
        if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".gif")
        {
            toastrError("Photo must be a JPG, PNG, or GIF image.");
            return null;
        }
        const int maxBytes = 2 * 1024 * 1024;
        if (upload.PostedFile.ContentLength > maxBytes)
        {
            toastrError("Photo is too large (max 2MB).");
            return null;
        }

        string physicalFolder = Server.MapPath("~/Admin/Documents/MemberImages/" + memberId + "/");
        if (!System.IO.Directory.Exists(physicalFolder))
            System.IO.Directory.CreateDirectory(physicalFolder);

        string fileName = memberId + ext.ToUpper();
        string physicalPath = System.IO.Path.Combine(physicalFolder, fileName);

        upload.SaveAs(physicalPath);

        // Fully "~/Admin/"-rooted, matching the live tb_member_mst convention: the UPLOAD
        // stored procedure copies PicPath straight into the live table.
        return "~/Admin/Documents/MemberImages/" + memberId + "/" + fileName;
    }


    // ================================================================
    //  STEP 2: EDUCATIONAL INFO
    // ================================================================

    private static string BuildEduSnapshot(string highestQual, string areaOfSpec, string degreeTitle,
        string completionYear, string description)
    {
        return string.Join("|", highestQual, areaOfSpec, degreeTitle, completionYear, description);
    }

    private static readonly string EmptyEduSnapshot = BuildEduSnapshot("", "", "", "", "");

    private void BindEducationRepeater(int pendingNewCount)
    {
        var eduObj = new clsMemberUpdateRequest { MemberID = ActiveMemberId, CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();
        if (!eduObj.LoadEducationDetDataSet(ref ds))
        {
            toastrError(eduObj.ErrMessage);
            return;
        }

        DataTable table = (ds.Tables.Count > 0) ? ds.Tables[0].Copy() : new DataTable();
        foreach (var col in new[] { "MemberEduID", "HighestQualificationID", "AreaofSpecializationID",
                                     "DegreeTitle", "DegreeCompleteInYear", "Description", "EduSnapshot" })
        {
            if (!table.Columns.Contains(col)) table.Columns.Add(col, typeof(string));
        }

        for (int i = 0; i < pendingNewCount; i++)
        {
            DataRow blank = table.NewRow();
            blank["MemberEduID"] = DBNull.Value;
            table.Rows.Add(blank);
        }

        rptEducation.DataSource = table;
        rptEducation.DataBind();
    }

    private void BindEducationRepeater(DataTable table)
    {
        rptEducation.DataSource = table;
        rptEducation.DataBind();
    }

    private DataTable ReadCurrentEducationRows()
    {
        DataTable table = new DataTable();

        table.Columns.Add("MemberEduID");
        table.Columns.Add("HighestQualificationID");
        table.Columns.Add("AreaofSpecializationID");
        table.Columns.Add("DegreeTitle");
        table.Columns.Add("DegreeCompleteInYear");
        table.Columns.Add("Description");
        table.Columns.Add("EduSnapshot");

        foreach (RepeaterItem item in rptEducation.Items)
        {
            var hdnEduId = (HiddenField)item.FindControl("hdnEduId");
            var hdnEduSnapshot = (HiddenField)item.FindControl("hdnEduSnapshot");
            var ddlHighestQualification = (DropDownList)item.FindControl("ddlHighestQualification");
            var ddlAreaOfSpecialization = (DropDownList)item.FindControl("ddlAreaOfSpecialization");
            var txtDegreeTitle = (TextBox)item.FindControl("txtDegreeTitle");
            var txtCompletionYear = (TextBox)item.FindControl("txtCompletionYear");
            var txtEduDescription = (TextBox)item.FindControl("txtEduDescription");

            DataRow row = table.NewRow();

            row["MemberEduID"] = hdnEduId?.Value ?? "";
            row["HighestQualificationID"] = ddlHighestQualification?.SelectedValue ?? "0";
            row["AreaofSpecializationID"] = ddlAreaOfSpecialization?.SelectedValue ?? "";
            row["DegreeTitle"] = txtDegreeTitle?.Text ?? "";
            row["DegreeCompleteInYear"] = txtCompletionYear?.Text ?? "";
            row["Description"] = txtEduDescription?.Text ?? "";
            row["EduSnapshot"] = hdnEduSnapshot?.Value ?? "";

            table.Rows.Add(row);
        }

        return table;
    }

    private void BindHighestQualificationDropdown(DropDownList ddl)
    {
        var educationObj = new clsmemberEducationDetail();
        DataSet ds = new DataSet();

        if (educationObj.SearchHighestQualification(ref ds))
            modGeneral.PopulateComboBox(ds, ddl, "HQID", "HighestQualification", "Select Highest Qualification");
    }

    protected void ddlHighestQualification_SelectedIndexChanged(object sender, EventArgs e)
    {
        var ddlHighestQualification = (DropDownList)sender;
        var item = (RepeaterItem)ddlHighestQualification.NamingContainer;
        var ddlAreaOfSpecialization = (DropDownList)item.FindControl("ddlAreaOfSpecialization");

        BindAreaOfSpecializationDropdown(ddlAreaOfSpecialization, ddlHighestQualification.SelectedValue);
    }

    private void BindAreaOfSpecializationDropdown(DropDownList ddl, string hqid)
    {
        ddl.Items.Clear();

        if (string.IsNullOrEmpty(hqid) || hqid == "0")
        {
            ddl.Items.Add(new ListItem("Select Area of Specialization", ""));
            return;
        }

        var educationObj = new clsmemberEducationDetail { HQID = hqid };
        DataSet ds = new DataSet();

        if (educationObj.SearchAreaOfSpecialization(ref ds))
        {
            modGeneral.PopulateComboBox(
                ds,
                ddl,
                "HQSPId",
                "AreaofSpecialization",
                "Select Area of Specialization"
            );
        }
    }

    protected void rptEducation_ItemDataBound(object sender, RepeaterItemEventArgs e)
    {
        if (e.Item.ItemType != ListItemType.Item &&
            e.Item.ItemType != ListItemType.AlternatingItem)
            return;

        var ddlHighestQualification = (DropDownList)e.Item.FindControl("ddlHighestQualification");
        var ddlAreaOfSpecialization = (DropDownList)e.Item.FindControl("ddlAreaOfSpecialization");
        var txtDegreeTitle = (TextBox)e.Item.FindControl("txtDegreeTitle");
        var txtCompletionYear = (TextBox)e.Item.FindControl("txtCompletionYear");
        var txtEduDescription = (TextBox)e.Item.FindControl("txtEduDescription");
        var hdnEduSnapshot = (HiddenField)e.Item.FindControl("hdnEduSnapshot");

        string hqid = DataBinder.Eval(e.Item.DataItem, "HighestQualificationID")?.ToString();
        string hqspid = DataBinder.Eval(e.Item.DataItem, "AreaofSpecializationID")?.ToString();

        // 1. Lookup + selected qualification
        BindHighestQualificationDropdown(ddlHighestQualification);

        if (!string.IsNullOrEmpty(hqid) && hqid != "0")
        {
            ListItem hqItem = ddlHighestQualification.Items.FindByValue(hqid);
            if (hqItem != null)
                ddlHighestQualification.SelectedValue = hqid;
        }

        // 2. Area of specialization for that qualification
        BindAreaOfSpecializationDropdown(ddlAreaOfSpecialization, hqid);

        if (!string.IsNullOrEmpty(hqspid) && hqspid != "0")
        {
            ListItem areaItem = ddlAreaOfSpecialization.Items.FindByValue(hqspid);
            if (areaItem != null)
                ddlAreaOfSpecialization.SelectedValue = hqspid;
        }

        // 3. Snapshot (keeps the ORIGINAL on rebind after Add/Remove)
        hdnEduSnapshot.Value = PickSnapshot((DataRowView)e.Item.DataItem, "MemberEduID", "EduSnapshot",
            BuildEduSnapshot(ddlHighestQualification.SelectedValue, ddlAreaOfSpecialization.SelectedValue,
                txtDegreeTitle.Text, txtCompletionYear.Text, txtEduDescription.Text),
            EmptyEduSnapshot);
    }

    protected void rptEducation_ItemCommand(object sender, RepeaterCommandEventArgs e)
    {
        if (e.CommandName == "RemoveEdu")
        {
            if (!int.TryParse(e.CommandArgument?.ToString(), out int index))
                return;

            if (index < 0 || index >= rptEducation.Items.Count)
                return;

            DataTable table = ReadCurrentEducationRows();

            if (index < table.Rows.Count)
            {
                table.Rows.RemoveAt(index);
                BindEducationRepeater(table);
            }

            return;
        }

        if (e.CommandName == "DeleteEdu")
        {
            string eduId = e.CommandArgument?.ToString();

            if (string.IsNullOrWhiteSpace(eduId))
                return;

            var eduObj = new clsMemberUpdateRequest
            {
                MemberEduID = eduId,
                CompanyID = CurrentCompanyId,
                Mode = "DEL"
            };

            if (eduObj.DeleteMemberEducationDet())
            {
                toastrSuccess("Education record deleted.");
                BindEducationRepeater(pendingNewCount: 0);
            }
            else
            {
                toastrError(
                    string.IsNullOrEmpty(eduObj.ErrMessage)
                        ? "Failed to delete record."
                        : eduObj.ErrMessage
                );
            }
        }
    }

    protected void btnAddEducation_Click(object sender, EventArgs e)
    {
        DataTable table = ReadCurrentEducationRows();

        DataRow blankRow = table.NewRow();

        blankRow["MemberEduID"] = "";
        blankRow["HighestQualificationID"] = "0";
        blankRow["AreaofSpecializationID"] = "";
        blankRow["DegreeTitle"] = "";
        blankRow["DegreeCompleteInYear"] = "";
        blankRow["Description"] = "";
        blankRow["EduSnapshot"] = EmptyEduSnapshot;

        table.Rows.Add(blankRow);

        BindEducationRepeater(table);
    }

    /// <summary>Validates and saves any changed education rows. Returns false only when
    /// validation/save fails (caller stays on this step); with nothing to save it still
    /// returns true so Next can proceed.</summary>
    private bool SaveEducation()
    {
        foreach (RepeaterItem item in rptEducation.Items)
        {
            var hdnEduId = (HiddenField)item.FindControl("hdnEduId");
            var hdnEduSnapshot = (HiddenField)item.FindControl("hdnEduSnapshot");
            var ddlHighestQualification = (DropDownList)item.FindControl("ddlHighestQualification");
            var ddlAreaOfSpecialization = (DropDownList)item.FindControl("ddlAreaOfSpecialization");
            var txtDegreeTitle = (TextBox)item.FindControl("txtDegreeTitle");
            var txtCompletionYear = (TextBox)item.FindControl("txtCompletionYear");
            var txtEduDescription = (TextBox)item.FindControl("txtEduDescription");
            var rfvEduQualification = (RequiredFieldValidator)item.FindControl("rfvEduQualification");

            string currentSnapshot = BuildEduSnapshot(
                ddlHighestQualification.SelectedValue, ddlAreaOfSpecialization.SelectedValue,
                txtDegreeTitle.Text, txtCompletionYear.Text, txtEduDescription.Text);

            bool isNew = string.IsNullOrEmpty(hdnEduId.Value);
            bool willBeSkipped = (isNew && currentSnapshot == EmptyEduSnapshot)
                               || (!isNew && currentSnapshot == hdnEduSnapshot.Value);

            rfvEduQualification.Enabled = !willBeSkipped;
        }

        Page.Validate("EduForm");
        if (!Page.IsValid) return false;

        int savedCount = 0;
        foreach (RepeaterItem item in rptEducation.Items)
        {
            var hdnEduId = (HiddenField)item.FindControl("hdnEduId");
            var hdnEduSnapshot = (HiddenField)item.FindControl("hdnEduSnapshot");
            var ddlHighestQualification = (DropDownList)item.FindControl("ddlHighestQualification");
            var ddlAreaOfSpecialization = (DropDownList)item.FindControl("ddlAreaOfSpecialization");
            var txtDegreeTitle = (TextBox)item.FindControl("txtDegreeTitle");
            var txtCompletionYear = (TextBox)item.FindControl("txtCompletionYear");
            var txtEduDescription = (TextBox)item.FindControl("txtEduDescription");

            string currentSnapshot = BuildEduSnapshot(
                ddlHighestQualification.SelectedValue, ddlAreaOfSpecialization.SelectedValue,
                txtDegreeTitle.Text, txtCompletionYear.Text, txtEduDescription.Text);

            bool isNew = string.IsNullOrEmpty(hdnEduId.Value);
            if (isNew && currentSnapshot == EmptyEduSnapshot) continue;
            if (!isNew && currentSnapshot == hdnEduSnapshot.Value) continue;

            var eduObj = new clsMemberUpdateRequest
            {
                Mode = isNew ? "NEW" : "UPDATE",
                MemberID = ActiveMemberId,
                CompanyID = CurrentCompanyId,
                HighestQualificationID = NullIfZero(ddlHighestQualification.SelectedValue),
                AreaofSpecializationID = NullIfZero(ddlAreaOfSpecialization.SelectedValue),
                DegreeTitle = txtDegreeTitle.Text.Trim(),
                DegreeCompleteInYear = txtCompletionYear.Text.Trim(),
                Description = txtEduDescription.Text.Trim()
            };

            bool success;
            if (isNew) success = eduObj.InsertEducationDetReq();
            else { eduObj.MemberEduID = hdnEduId.Value; success = eduObj.UpdateMemberEducationDet(); }

            if (!success)
            {
                toastrError(string.IsNullOrEmpty(eduObj.ErrMessage) ? "Failed to save one of the education records." : eduObj.ErrMessage);
                return false;
            }
            savedCount++;
        }

        if (savedCount > 0)
            Session["MemberUpdateSuccess"] = savedCount == 1 ? "1 education record saved." : $"{savedCount} education records saved.";
        else
            Session.Remove("MemberUpdateSuccess");

        return true;
    }

    private bool HasUnsavedEducationChanges()
    {
        foreach (RepeaterItem item in rptEducation.Items)
        {
            var hdnEduId = (HiddenField)item.FindControl("hdnEduId");
            var hdnEduSnapshot = (HiddenField)item.FindControl("hdnEduSnapshot");
            var ddlHighestQualification = (DropDownList)item.FindControl("ddlHighestQualification");
            var ddlAreaOfSpecialization = (DropDownList)item.FindControl("ddlAreaOfSpecialization");
            var txtDegreeTitle = (TextBox)item.FindControl("txtDegreeTitle");
            var txtCompletionYear = (TextBox)item.FindControl("txtCompletionYear");
            var txtEduDescription = (TextBox)item.FindControl("txtEduDescription");

            string current = BuildEduSnapshot(
                ddlHighestQualification.SelectedValue, ddlAreaOfSpecialization.SelectedValue,
                txtDegreeTitle.Text, txtCompletionYear.Text, txtEduDescription.Text);

            bool isNew = string.IsNullOrEmpty(hdnEduId.Value);
            if (isNew) { if (current != EmptyEduSnapshot) return true; }
            else if (current != hdnEduSnapshot.Value) return true;
        }
        return false;
    }

    // ================================================================
    //  STEP 3: PROFESSIONAL INFO
    // ================================================================

    private static string BuildProSnapshot(string profession, string companyName, string currentPosition, string profExp, string employeeStatus)
    {
        return string.Join("|", profession, companyName, currentPosition, profExp, employeeStatus);
    }

    private static readonly string EmptyProSnapshot = BuildProSnapshot("", "", "", "", "");

    private void BindProfessionalRepeater(int pendingNewCount)
    {
        var proObj = new clsMemberUpdateRequest { MemberID = ActiveMemberId, CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();
        if (!proObj.LoadProfessionalDetDataSet(ref ds))
        {
            toastrError(proObj.ErrMessage);
            return;
        }

        DataTable table = (ds.Tables.Count > 0) ? ds.Tables[0].Copy() : new DataTable();
        foreach (var col in new[] { "MemberProID", "CurrentProfession", "CompanyName", "CurrentPosition",
                                     "ProfessionalExperience", "EmployeeUnEmployeed", "ProSnapshot" })
        {
            if (!table.Columns.Contains(col)) table.Columns.Add(col, typeof(string));
        }

        for (int i = 0; i < pendingNewCount; i++)
        {
            DataRow blank = table.NewRow();
            blank["MemberProID"] = DBNull.Value;
            table.Rows.Add(blank);
        }

        rptProfessional.DataSource = table;
        rptProfessional.DataBind();
    }

    private DataTable ReadCurrentProfessionalRows()
    {
        DataTable table = new DataTable();

        table.Columns.Add("MemberProID");
        table.Columns.Add("CurrentProfession");
        table.Columns.Add("CompanyName");
        table.Columns.Add("CurrentPosition");
        table.Columns.Add("ProfessionalExperience");
        table.Columns.Add("EmployeeUnEmployeed");
        table.Columns.Add("ProSnapshot");

        foreach (RepeaterItem item in rptProfessional.Items)
        {
            var hdnProId = (HiddenField)item.FindControl("hdnProId");
            var hdnProSnapshot = (HiddenField)item.FindControl("hdnProSnapshot");
            var ddlProfession = (DropDownList)item.FindControl("ddlProfession");
            var ddlProfessionalExp = (DropDownList)item.FindControl("ddlProfessionalExp");
            var ddlEmployeeStatus = (DropDownList)item.FindControl("ddlEmployeeStatus");
            var txtCompanyName = (TextBox)item.FindControl("txtCompanyName");
            var txtCurrentPosition = (TextBox)item.FindControl("txtCurrentPosition");

            DataRow row = table.NewRow();

            row["MemberProID"] = hdnProId?.Value ?? "";
            row["CurrentProfession"] = ddlProfession?.SelectedValue ?? "";
            row["CompanyName"] = txtCompanyName?.Text ?? "";
            row["CurrentPosition"] = txtCurrentPosition?.Text ?? "";
            row["ProfessionalExperience"] = ddlProfessionalExp?.SelectedValue ?? "";
            row["EmployeeUnEmployeed"] = ddlEmployeeStatus?.SelectedValue ?? "";
            row["ProSnapshot"] = hdnProSnapshot?.Value ?? "";

            table.Rows.Add(row);
        }

        return table;
    }

    private void BindProfessionalRepeater(DataTable table)
    {
        rptProfessional.DataSource = table;
        rptProfessional.DataBind();
    }

    protected void rptProfessional_ItemDataBound(object sender, RepeaterItemEventArgs e)
    {
        if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem) return;

        var row = (DataRowView)e.Item.DataItem;
        var ddlProfession = (DropDownList)e.Item.FindControl("ddlProfession");
        var ddlProfessionalExp = (DropDownList)e.Item.FindControl("ddlProfessionalExp");
        var ddlEmployeeStatus = (DropDownList)e.Item.FindControl("ddlEmployeeStatus");
        var txtCompanyName = (TextBox)e.Item.FindControl("txtCompanyName");
        var txtCurrentPosition = (TextBox)e.Item.FindControl("txtCurrentPosition");
        var hdnProSnapshot = (HiddenField)e.Item.FindControl("hdnProSnapshot");

        SetDropdownIfExists(ddlProfession, row["CurrentProfession"].ToString());
        SetDropdownIfExists(ddlProfessionalExp, row["ProfessionalExperience"].ToString());
        SetDropdownIfExists(ddlEmployeeStatus, row["EmployeeUnEmployeed"].ToString());

        hdnProSnapshot.Value = PickSnapshot(row, "MemberProID", "ProSnapshot",
            BuildProSnapshot(ddlProfession.SelectedValue, txtCompanyName.Text, txtCurrentPosition.Text,
                ddlProfessionalExp.SelectedValue, ddlEmployeeStatus.SelectedValue),
            EmptyProSnapshot);
    }

    protected void rptProfessional_ItemCommand(object sender, RepeaterCommandEventArgs e)
    {
        if (e.CommandName == "RemovePro")
        {
            if (!int.TryParse(e.CommandArgument?.ToString(), out int index))
                return;

            if (index < 0 || index >= rptProfessional.Items.Count)
                return;

            DataTable table = ReadCurrentProfessionalRows();

            if (index < table.Rows.Count)
            {
                table.Rows.RemoveAt(index);
                BindProfessionalRepeater(table);
            }

            return;
        }

        if (e.CommandName == "DeletePro")
        {
            string proId = e.CommandArgument?.ToString();

            if (string.IsNullOrWhiteSpace(proId))
                return;

            var proObj = new clsMemberUpdateRequest
            {
                MemberProID = proId,
                CompanyID = CurrentCompanyId,
                Mode = "DEL"
            };

            if (proObj.DeleteMemberProfessionalDet())
            {
                toastrSuccess("Professional record deleted.");
                BindProfessionalRepeater(pendingNewCount: 0);
            }
            else
            {
                toastrError(
                    string.IsNullOrEmpty(proObj.ErrMessage)
                        ? "Failed to delete record."
                        : proObj.ErrMessage
                );
            }
        }
    }

    protected void btnAddProfessional_Click(object sender, EventArgs e)
    {
        DataTable table = ReadCurrentProfessionalRows();

        DataRow blankRow = table.NewRow();

        blankRow["MemberProID"] = "";
        blankRow["CurrentProfession"] = "";
        blankRow["CompanyName"] = "";
        blankRow["CurrentPosition"] = "";
        blankRow["ProfessionalExperience"] = "";
        blankRow["EmployeeUnEmployeed"] = "";
        blankRow["ProSnapshot"] = EmptyProSnapshot;

        table.Rows.Add(blankRow);

        BindProfessionalRepeater(table);
    }

    private bool SaveProfessional()
    {
        foreach (RepeaterItem item in rptProfessional.Items)
        {
            var hdnProId = (HiddenField)item.FindControl("hdnProId");
            var hdnProSnapshot = (HiddenField)item.FindControl("hdnProSnapshot");
            var ddlProfession = (DropDownList)item.FindControl("ddlProfession");
            var ddlProfessionalExp = (DropDownList)item.FindControl("ddlProfessionalExp");
            var ddlEmployeeStatus = (DropDownList)item.FindControl("ddlEmployeeStatus");
            var txtCompanyName = (TextBox)item.FindControl("txtCompanyName");
            var txtCurrentPosition = (TextBox)item.FindControl("txtCurrentPosition");
            var rfvProProfession = (RequiredFieldValidator)item.FindControl("rfvProProfession");
            var rfvProEmployeeStatus = (RequiredFieldValidator)item.FindControl("rfvProEmployeeStatus");

            string currentSnapshot = BuildProSnapshot(
                ddlProfession.SelectedValue, txtCompanyName.Text, txtCurrentPosition.Text,
                ddlProfessionalExp.SelectedValue, ddlEmployeeStatus.SelectedValue);

            bool isNew = string.IsNullOrEmpty(hdnProId.Value);
            bool willBeSkipped = (isNew && currentSnapshot == EmptyProSnapshot)
                               || (!isNew && currentSnapshot == hdnProSnapshot.Value);

            rfvProProfession.Enabled = !willBeSkipped;
            rfvProEmployeeStatus.Enabled = !willBeSkipped;
        }

        Page.Validate("ProForm");
        if (!Page.IsValid) return false;

        int savedCount = 0;
        foreach (RepeaterItem item in rptProfessional.Items)
        {
            var hdnProId = (HiddenField)item.FindControl("hdnProId");
            var hdnProSnapshot = (HiddenField)item.FindControl("hdnProSnapshot");
            var ddlProfession = (DropDownList)item.FindControl("ddlProfession");
            var ddlProfessionalExp = (DropDownList)item.FindControl("ddlProfessionalExp");
            var ddlEmployeeStatus = (DropDownList)item.FindControl("ddlEmployeeStatus");
            var txtCompanyName = (TextBox)item.FindControl("txtCompanyName");
            var txtCurrentPosition = (TextBox)item.FindControl("txtCurrentPosition");

            string currentSnapshot = BuildProSnapshot(
                ddlProfession.SelectedValue, txtCompanyName.Text, txtCurrentPosition.Text,
                ddlProfessionalExp.SelectedValue, ddlEmployeeStatus.SelectedValue);

            bool isNew = string.IsNullOrEmpty(hdnProId.Value);
            if (isNew && currentSnapshot == EmptyProSnapshot) continue;
            if (!isNew && currentSnapshot == hdnProSnapshot.Value) continue;

            var proObj = new clsMemberUpdateRequest
            {
                Mode = isNew ? "NEW" : "UPDATE",
                MemberID = ActiveMemberId,
                CompanyID = CurrentCompanyId,
                CurrentProfession = ddlProfession.SelectedValue,
                CompanyName = txtCompanyName.Text.Trim(),
                CurrentPosition = txtCurrentPosition.Text.Trim(),
                ProfessionalExperience = ddlProfessionalExp.SelectedValue,
                EmployeeUnEmployeed = ddlEmployeeStatus.SelectedValue
            };

            bool success;
            if (isNew) success = proObj.InsertProfessionalDetReq();
            else { proObj.MemberProID = hdnProId.Value; success = proObj.UpdateMemberProfessionalDet(); }

            if (!success)
            {
                toastrError(string.IsNullOrEmpty(proObj.ErrMessage) ? "Failed to save one of the professional records." : proObj.ErrMessage);
                return false;
            }
            savedCount++;
        }

        if (savedCount > 0)
            Session["MemberUpdateSuccess"] = savedCount == 1 ? "1 professional record saved." : $"{savedCount} professional records saved.";
        else
            Session.Remove("MemberUpdateSuccess");

        return true;
    }

    private bool HasUnsavedProfessionalChanges()
    {
        foreach (RepeaterItem item in rptProfessional.Items)
        {
            var hdnProId = (HiddenField)item.FindControl("hdnProId");
            var hdnProSnapshot = (HiddenField)item.FindControl("hdnProSnapshot");
            var ddlProfession = (DropDownList)item.FindControl("ddlProfession");
            var ddlProfessionalExp = (DropDownList)item.FindControl("ddlProfessionalExp");
            var ddlEmployeeStatus = (DropDownList)item.FindControl("ddlEmployeeStatus");
            var txtCompanyName = (TextBox)item.FindControl("txtCompanyName");
            var txtCurrentPosition = (TextBox)item.FindControl("txtCurrentPosition");

            string current = BuildProSnapshot(
                ddlProfession.SelectedValue, txtCompanyName.Text, txtCurrentPosition.Text,
                ddlProfessionalExp.SelectedValue, ddlEmployeeStatus.SelectedValue);

            bool isNew = string.IsNullOrEmpty(hdnProId.Value);
            if (isNew) { if (current != EmptyProSnapshot) return true; }
            else if (current != hdnProSnapshot.Value) return true;
        }
        return false;
    }

    // ================================================================
    //  STEP 4: WIFE INFO
    // ================================================================

    private void BindWifeFamilyDropdownInto(DropDownList ddl)
    {
        var memberObj = new clsmembers { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();
        if (memberObj.SearchFamilyName(ref ds))
            modGeneral.PopulateComboBox(ds, ddl, "FamilyID", "FamilyName", "Select Family Name");
    }

    private void BindWifeBloodGroupDropdownInto(DropDownList ddl)
    {
        var memberObj = new clsmembers();
        DataSet ds = new DataSet();
        if (memberObj.SearchBloodGroup(ref ds))
            modGeneral.PopulateComboBox(ds, ddl, "BloodGroupID", "BloodGroup", "Select Blood Group");
    }

    private void BindFatherDetailDropdownInto(DropDownList ddl, string familyId)
    {
        ddl.Items.Clear();
        if (string.IsNullOrEmpty(familyId) || familyId == "0")
        {
            toastrError("Please select Family Name first.");
            return;
        }
        var memberObj = new clsmembers { CompanyID = CurrentCompanyId, FamilyID = familyId };
        DataSet ds = new DataSet();
        if (memberObj.LoadMemberDropDown(ref ds) && ds.Tables.Count > 0)
            modGeneral.PopulateComboBox(ds, ddl, "MemberID", "MemberWithFamilyName", "Select Father Name");
    }

    private static string BuildWifeSnapshot(string wifeName, string familyId, string isFatherMember, string fatherIdOrName,
        string maritalStatus, string dob, string cnic, string cell, string email, string bloodGroup,
        string marriageDate)
    {
        return string.Join("|", wifeName, familyId, isFatherMember, fatherIdOrName, maritalStatus, dob, cnic, cell, email, bloodGroup, marriageDate);
    }

    private static readonly string EmptyWifeSnapshot = BuildWifeSnapshot("", "0", "0", "", "0", "", "", "", "", "0", "");

    private void BindWifeRepeater(int pendingNewCount)
    {
        var memberObj = new clsMemberUpdateRequest { MemberID = ActiveMemberId, CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();
        if (!memberObj.LoadWifeDetDataSet(ref ds))
        {
            toastrError(memberObj.ErrMessage);
            return;
        }

        DataTable table = (ds.Tables.Count > 0) ? ds.Tables[0].Copy() : new DataTable();
        foreach (var col in new[] { "memberwifeId", "WifeName", "FamilyID", "WifeFatherName", "IsFatherMember", "FatherId",
                                     "MaritalStatus", "DOB", "CNICNo", "CellNo", "EmailID", "BloodGroupID", "MarriageDt",
                                     "PicPath", "WifeSnapshot" })
        {
            if (!table.Columns.Contains(col)) table.Columns.Add(col, typeof(string));
        }

        for (int i = 0; i < pendingNewCount; i++)
        {
            DataRow blank = table.NewRow();
            blank["memberwifeId"] = DBNull.Value;
            table.Rows.Add(blank);
        }

        rptWife.DataSource = table;
        rptWife.DataBind();
    }

    private DataTable ReadCurrentWifeRows()
    {
        DataTable table = new DataTable();

        table.Columns.Add("WifeSnapshot");
        table.Columns.Add("memberwifeId");
        table.Columns.Add("WifeName");
        table.Columns.Add("FamilyID");
        table.Columns.Add("WifeFatherName");
        table.Columns.Add("IsFatherMember");
        table.Columns.Add("FatherId");
        table.Columns.Add("MaritalStatus");
        table.Columns.Add("DOB");
        table.Columns.Add("CNICNo");
        table.Columns.Add("CellNo");
        table.Columns.Add("EmailID");
        table.Columns.Add("BloodGroupID");
        table.Columns.Add("MarriageDt");
        table.Columns.Add("PicPath");

        foreach (RepeaterItem item in rptWife.Items)
        {
            var hdnWifeSnapshot = (HiddenField)item.FindControl("hdnWifeSnapshot");
            var hdnWifeId = (HiddenField)item.FindControl("hdnWifeId");
            var txtWifeName = (TextBox)item.FindControl("txtWifeName");
            var ddlWifeFamily = (DropDownList)item.FindControl("ddlWifeFamily");
            var chkFatherIsMember = (CheckBox)item.FindControl("chkFatherIsMember");
            var ddlFatherDetail = (DropDownList)item.FindControl("ddlFatherDetail");
            var txtWifeFatherName = (TextBox)item.FindControl("txtWifeFatherName");
            var ddlWifeMaritalStatus = (DropDownList)item.FindControl("ddlWifeMaritalStatus");
            var txtWifeDOB = (TextBox)item.FindControl("txtWifeDOB");
            var txtWifeCNIC = (TextBox)item.FindControl("txtWifeCNIC");
            var txtWifeCell = (TextBox)item.FindControl("txtWifeCell");
            var txtWifeEmail = (TextBox)item.FindControl("txtWifeEmail");
            var ddlWifeBloodGroup = (DropDownList)item.FindControl("ddlWifeBloodGroup");
            var txtMarriageDate = (TextBox)item.FindControl("txtMarriageDate");
            var imgWifePhoto = (System.Web.UI.WebControls.Image)item.FindControl("imgMemberWifePhoto");

            DataRow row = table.NewRow();

            row["WifeSnapshot"] = hdnWifeSnapshot?.Value ?? "";
            row["memberwifeId"] = hdnWifeId?.Value ?? "";
            row["WifeName"] = txtWifeName?.Text ?? "";
            row["FamilyID"] = ddlWifeFamily?.SelectedValue ?? "0";
            row["WifeFatherName"] = txtWifeFatherName?.Text ?? "";
            row["IsFatherMember"] = chkFatherIsMember != null && chkFatherIsMember.Checked ? "1" : "0";
            row["FatherId"] = chkFatherIsMember != null && chkFatherIsMember.Checked
                ? ddlFatherDetail?.SelectedValue ?? ""
                : "";
            row["MaritalStatus"] = ddlWifeMaritalStatus?.SelectedValue ?? "0";
            row["DOB"] = txtWifeDOB?.Text ?? "";
            row["CNICNo"] = txtWifeCNIC?.Text ?? "";
            row["CellNo"] = txtWifeCell?.Text ?? "";
            row["EmailID"] = txtWifeEmail?.Text ?? "";
            row["BloodGroupID"] = ddlWifeBloodGroup?.SelectedValue ?? "0";
            row["MarriageDt"] = txtMarriageDate?.Text ?? "";

            // GetFamilyPhotoUrl() runs ResolveUrl, which leaves an already-resolved path alone,
            // so round-tripping the current ImageUrl is safe.
            row["PicPath"] = imgWifePhoto?.ImageUrl ?? "";

            table.Rows.Add(row);
        }

        return table;
    }

    private void BindWifeRepeater(DataTable table)
    {
        rptWife.DataSource = table;
        rptWife.DataBind();
    }

    protected void rptWife_ItemDataBound(object sender, RepeaterItemEventArgs e)
    {
        if (e.Item.ItemType != ListItemType.Item &&
            e.Item.ItemType != ListItemType.AlternatingItem)
            return;

        DataRowView row = (DataRowView)e.Item.DataItem;

        var txtWifeName = (TextBox)e.Item.FindControl("txtWifeName");
        var ddlWifeFamily = (DropDownList)e.Item.FindControl("ddlWifeFamily");
        var chkFatherIsMember = (CheckBox)e.Item.FindControl("chkFatherIsMember");
        var pnlFatherIsMember = (Panel)e.Item.FindControl("pnlFatherIsMember");
        var pnlFatherNotMember = (Panel)e.Item.FindControl("pnlFatherNotMember");
        var ddlFatherDetail = (DropDownList)e.Item.FindControl("ddlFatherDetail");
        var txtWifeFatherName = (TextBox)e.Item.FindControl("txtWifeFatherName");
        var ddlWifeMaritalStatus = (DropDownList)e.Item.FindControl("ddlWifeMaritalStatus");
        var txtWifeDOB = (TextBox)e.Item.FindControl("txtWifeDOB");
        var txtWifeCNIC = (TextBox)e.Item.FindControl("txtWifeCNIC");
        var txtWifeCell = (TextBox)e.Item.FindControl("txtWifeCell");
        var txtWifeEmail = (TextBox)e.Item.FindControl("txtWifeEmail");
        var ddlWifeBloodGroup = (DropDownList)e.Item.FindControl("ddlWifeBloodGroup");
        var txtMarriageDate = (TextBox)e.Item.FindControl("txtMarriageDate");
        var hdnWifeSnapshot = (HiddenField)e.Item.FindControl("hdnWifeSnapshot");

        string familyId = row["FamilyID"] == DBNull.Value ? "" : row["FamilyID"].ToString().Trim();
        string bloodGroupId = row["BloodGroupID"] == DBNull.Value ? "" : row["BloodGroupID"].ToString().Trim();
        string fatherId = row["FatherId"] == DBNull.Value ? "" : row["FatherId"].ToString().Trim();

        BindWifeFamilyDropdownInto(ddlWifeFamily);
        SelectDropdownValue(ddlWifeFamily, familyId);

        BindWifeBloodGroupDropdownInto(ddlWifeBloodGroup);
        SelectDropdownValue(ddlWifeBloodGroup, bloodGroupId);

        string maritalStatus = row["MaritalStatus"] == DBNull.Value ? "0" : row["MaritalStatus"].ToString().Trim();
        SelectDropdownValue(ddlWifeMaritalStatus, maritalStatus);

        string isFatherMemberValue = row["IsFatherMember"] == DBNull.Value ? "0" : row["IsFatherMember"].ToString().Trim();

        bool isFatherMember =
            isFatherMemberValue == "1" ||
            isFatherMemberValue.Equals("true", StringComparison.OrdinalIgnoreCase);

        chkFatherIsMember.Checked = isFatherMember;
        pnlFatherIsMember.Visible = isFatherMember;
        pnlFatherNotMember.Visible = !isFatherMember;

        if (isFatherMember)
        {
            // Family must be selected before loading the father list
            if (!string.IsNullOrEmpty(familyId) && familyId != "0")
            {
                BindFatherDetailDropdownInto(ddlFatherDetail, familyId);

                // IMPORTANT: set father AFTER binding the dropdown
                SelectDropdownValue(ddlFatherDetail, fatherId);
            }
        }
        else
        {
            txtWifeFatherName.Text = row["WifeFatherName"] == DBNull.Value ? "" : row["WifeFatherName"].ToString();
        }

        string fatherIdOrName = isFatherMember ? ddlFatherDetail.SelectedValue : txtWifeFatherName.Text;

        hdnWifeSnapshot.Value = PickSnapshot(row, "memberwifeId", "WifeSnapshot",
            BuildWifeSnapshot(txtWifeName.Text, ddlWifeFamily.SelectedValue, isFatherMember ? "1" : "0", fatherIdOrName,
                ddlWifeMaritalStatus.SelectedValue, txtWifeDOB.Text, txtWifeCNIC.Text, txtWifeCell.Text,
                txtWifeEmail.Text, ddlWifeBloodGroup.SelectedValue, txtMarriageDate.Text),
            EmptyWifeSnapshot);
    }

    protected void chkWifeFatherIsMember_CheckedChanged(object sender, EventArgs e)
    {
        var chk = (CheckBox)sender;
        var item = (RepeaterItem)chk.NamingContainer;

        var ddlWifeFamily = (DropDownList)item.FindControl("ddlWifeFamily");
        var pnlFatherIsMember = (Panel)item.FindControl("pnlFatherIsMember");
        var pnlFatherNotMember = (Panel)item.FindControl("pnlFatherNotMember");
        var ddlFatherDetail = (DropDownList)item.FindControl("ddlFatherDetail");
        var txtWifeFatherName = (TextBox)item.FindControl("txtWifeFatherName");

        if (chk.Checked && (string.IsNullOrEmpty(ddlWifeFamily.SelectedValue) || ddlWifeFamily.SelectedValue == "0"))
        {
            chk.Checked = false;
            pnlFatherIsMember.Visible = false;
            pnlFatherNotMember.Visible = true;
            toastrError("Please select Family Name first.");
            return;
        }

        pnlFatherIsMember.Visible = chk.Checked;
        pnlFatherNotMember.Visible = !chk.Checked;

        if (chk.Checked)
        {
            txtWifeFatherName.Text = "";
            BindFatherDetailDropdownInto(ddlFatherDetail, ddlWifeFamily.SelectedValue);
        }
    }

    protected void rptWife_ItemCommand(object sender, RepeaterCommandEventArgs e)
    {
        if (e.CommandName == "RemoveWife")
        {
            if (!int.TryParse(e.CommandArgument?.ToString(), out int index))
                return;

            if (index < 0 || index >= rptWife.Items.Count)
                return;

            DataTable table = ReadCurrentWifeRows();

            if (index < table.Rows.Count)
            {
                table.Rows.RemoveAt(index);
                BindWifeRepeater(table);
            }

            return;
        }

        if (e.CommandName == "DeleteWife")
        {
            string wifeId = e.CommandArgument?.ToString();

            if (string.IsNullOrWhiteSpace(wifeId))
                return;

            var memberObj = new clsMemberUpdateRequest
            {
                MemberWifeID = wifeId,
                CompanyID = CurrentCompanyId,
                Mode = "DEL"
            };

            if (memberObj.DeleteMemberWifeDet())
            {
                toastrSuccess("Wife record deleted.");
                BindWifeRepeater(pendingNewCount: 0);
            }
            else
            {
                toastrError(
                    string.IsNullOrEmpty(memberObj.ErrMessage)
                        ? "Failed to delete record."
                        : memberObj.ErrMessage
                );
            }
        }
    }

    protected void btnAddWife_Click(object sender, EventArgs e)
    {
        DataTable table = ReadCurrentWifeRows();

        DataRow blankRow = table.NewRow();

        blankRow["memberwifeId"] = "";
        blankRow["WifeName"] = "";
        blankRow["FamilyID"] = "0";
        blankRow["WifeFatherName"] = "";
        blankRow["IsFatherMember"] = "0";
        blankRow["FatherId"] = "";
        blankRow["MaritalStatus"] = "0";
        blankRow["DOB"] = "";
        blankRow["CNICNo"] = "";
        blankRow["CellNo"] = "";
        blankRow["EmailID"] = "";
        blankRow["BloodGroupID"] = "0";
        blankRow["MarriageDt"] = "";
        blankRow["PicPath"] = "";
        blankRow["WifeSnapshot"] = EmptyWifeSnapshot;

        table.Rows.Add(blankRow);

        BindWifeRepeater(table);
    }

    private bool SaveWife()
    {
        // Pass 1: toggle validators for name/family (skip untouched blanks)
        foreach (RepeaterItem item in rptWife.Items)
        {
            var (_, willBeSkipped) = GetWifeRowDirtyState(item);
            var rfvWifeName = (RequiredFieldValidator)item.FindControl("rfvWifeName");
            var rfvWifeFamily = (RequiredFieldValidator)item.FindControl("rfvWifeFamily");
            rfvWifeName.Enabled = !willBeSkipped;
            rfvWifeFamily.Enabled = !willBeSkipped;
        }

        Page.Validate("WifeForm");
        if (!Page.IsValid) return false;

        // Manual cross-field check (father name / member) for rows that will actually be saved
        foreach (RepeaterItem item in rptWife.Items)
        {
            var (_, willBeSkipped) = GetWifeRowDirtyState(item);
            if (willBeSkipped) continue;

            var chkFatherIsMember = (CheckBox)item.FindControl("chkFatherIsMember");
            var ddlFatherDetail = (DropDownList)item.FindControl("ddlFatherDetail");
            var txtWifeFatherName = (TextBox)item.FindControl("txtWifeFatherName");

            if (!chkFatherIsMember.Checked && string.IsNullOrWhiteSpace(txtWifeFatherName.Text))
            {
                toastrError("Please enter Father's Name for one of the wife records.");
                return false;
            }
            if (chkFatherIsMember.Checked && (string.IsNullOrEmpty(ddlFatherDetail.SelectedValue) || ddlFatherDetail.SelectedValue == "0"))
            {
                toastrError("Please select the Father from the member list for one of the wife records.");
                return false;
            }
        }

        int savedCount = 0;
        foreach (RepeaterItem item in rptWife.Items)
        {
            var (isNew, willBeSkipped) = GetWifeRowDirtyState(item);
            if (willBeSkipped) continue;

            var hdnWifeId = (HiddenField)item.FindControl("hdnWifeId");
            var txtWifeName = (TextBox)item.FindControl("txtWifeName");
            var ddlWifeFamily = (DropDownList)item.FindControl("ddlWifeFamily");
            var chkFatherIsMember = (CheckBox)item.FindControl("chkFatherIsMember");
            var ddlFatherDetail = (DropDownList)item.FindControl("ddlFatherDetail");
            var txtWifeFatherName = (TextBox)item.FindControl("txtWifeFatherName");
            var ddlWifeMaritalStatus = (DropDownList)item.FindControl("ddlWifeMaritalStatus");
            var txtWifeDOB = (TextBox)item.FindControl("txtWifeDOB");
            var txtWifeCNIC = (TextBox)item.FindControl("txtWifeCNIC");
            var txtWifeCell = (TextBox)item.FindControl("txtWifeCell");
            var txtWifeEmail = (TextBox)item.FindControl("txtWifeEmail");
            var ddlWifeBloodGroup = (DropDownList)item.FindControl("ddlWifeBloodGroup");
            var txtMarriageDate = (TextBox)item.FindControl("txtMarriageDate");

            var memberObj = new clsMemberUpdateRequest
            {
                Mode = isNew ? "NEW" : "UPDATE",
                MemberID = ActiveMemberId,
                CompanyID = CurrentCompanyId,
                WifeName = txtWifeName.Text.Trim(),
                WifeCellNo = txtWifeCell.Text.Trim(),
                WifeCNICNo = txtWifeCNIC.Text.Trim(),
                WifeDOB = ToShortDateDisplay(txtWifeDOB.Text),
                WifeEmailID = txtWifeEmail.Text.Trim(),
                WifeGenderID = "1",
                WifeBloodGroupID = NullIfZero(ddlWifeBloodGroup.SelectedValue),
                WifeFamilyID = NullIfZero(ddlWifeFamily.SelectedValue),
                MartialStatus = ddlWifeMaritalStatus.SelectedValue,
                MarriageDate = ToShortDateDisplay(txtMarriageDate.Text),
                IsFatherMember = chkFatherIsMember.Checked ? "1" : "0",
                FatherId = chkFatherIsMember.Checked ? NullIfZero(ddlFatherDetail.SelectedValue) : "",
                WifeFatherName = chkFatherIsMember.Checked ? "" : txtWifeFatherName.Text.Trim()
            };

            bool success;
            if (isNew) success = memberObj.InsertWifeDetReq();
            else { memberObj.MemberWifeID = hdnWifeId.Value; success = memberObj.UpdateWifeDet(); }

            if (!success)
            {
                toastrError(string.IsNullOrEmpty(memberObj.ErrMessage) ? "Failed to save one of the wife records." : memberObj.ErrMessage);
                return false;
            }
            savedCount++;
        }

        if (savedCount > 0)
            Session["MemberUpdateSuccess"] = savedCount == 1 ? "1 wife record saved." : $"{savedCount} wife records saved.";
        else
            Session.Remove("MemberUpdateSuccess");

        return true;
    }

    private (bool isNew, bool willBeSkipped) GetWifeRowDirtyState(RepeaterItem item)
    {
        var hdnWifeId = (HiddenField)item.FindControl("hdnWifeId");
        var hdnWifeSnapshot = (HiddenField)item.FindControl("hdnWifeSnapshot");
        var txtWifeName = (TextBox)item.FindControl("txtWifeName");
        var ddlWifeFamily = (DropDownList)item.FindControl("ddlWifeFamily");
        var chkFatherIsMember = (CheckBox)item.FindControl("chkFatherIsMember");
        var ddlFatherDetail = (DropDownList)item.FindControl("ddlFatherDetail");
        var txtWifeFatherName = (TextBox)item.FindControl("txtWifeFatherName");
        var ddlWifeMaritalStatus = (DropDownList)item.FindControl("ddlWifeMaritalStatus");
        var txtWifeDOB = (TextBox)item.FindControl("txtWifeDOB");
        var txtWifeCNIC = (TextBox)item.FindControl("txtWifeCNIC");
        var txtWifeCell = (TextBox)item.FindControl("txtWifeCell");
        var txtWifeEmail = (TextBox)item.FindControl("txtWifeEmail");
        var ddlWifeBloodGroup = (DropDownList)item.FindControl("ddlWifeBloodGroup");
        var txtMarriageDate = (TextBox)item.FindControl("txtMarriageDate");

        string fatherIdOrName = chkFatherIsMember.Checked ? ddlFatherDetail.SelectedValue : txtWifeFatherName.Text;
        string current = BuildWifeSnapshot(
            txtWifeName.Text, ddlWifeFamily.SelectedValue, chkFatherIsMember.Checked ? "1" : "0", fatherIdOrName,
            ddlWifeMaritalStatus.SelectedValue, txtWifeDOB.Text, txtWifeCNIC.Text, txtWifeCell.Text, txtWifeEmail.Text,
            ddlWifeBloodGroup.SelectedValue, txtMarriageDate.Text);

        bool isNew = string.IsNullOrEmpty(hdnWifeId.Value);
        bool skipped = (isNew && current == EmptyWifeSnapshot) || (!isNew && current == hdnWifeSnapshot.Value);
        return (isNew, skipped);
    }

    private bool HasUnsavedWifeChanges()
    {
        foreach (RepeaterItem item in rptWife.Items)
        {
            var (_, willBeSkipped) = GetWifeRowDirtyState(item);
            if (!willBeSkipped) return true;
        }
        return false;
    }

    // ================================================================
    //  STEP 5: CHILDREN INFO
    // ================================================================

    private void BindChildBloodGroupDropdownInto(DropDownList ddl)
    {
        var memberObj = new clsmembers();
        DataSet ds = new DataSet();
        if (memberObj.SearchBloodGroup(ref ds))
            modGeneral.PopulateComboBox(ds, ddl, "BloodGroupID", "BloodGroup", "Select Blood Group");
    }

    private void BindHusbandDetailDropdownInto(DropDownList ddl)
    {
        var memberObj = new clsmembers { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();
        if (memberObj.LoadMemberDropDown(ref ds) && ds.Tables.Count > 0)
            modGeneral.PopulateComboBox(ds, ddl, "MemberID", "MemberWithFamilyName", "Select Husband Name");
    }

    private static string BuildChildSnapshot(string childName, string gender, string dob, string bForm,
        string bloodGroup, string maritalStatus, string isHusbandMember, string husbandId)
    {
        return string.Join("|", childName, gender, dob, bForm, bloodGroup, maritalStatus, isHusbandMember, husbandId);
    }

    private static readonly string EmptyChildSnapshot = BuildChildSnapshot("", "", "", "", "0", "0", "0", "");

    private void BindChildRepeater(int pendingNewCount)
    {
        var memberObj = new clsMemberUpdateRequest { MemberID = ActiveMemberId, CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();
        if (!memberObj.LoadChildDetDataSet(ref ds))
        {
            toastrError(memberObj.ErrMessage);
            return;
        }

        DataTable table = (ds.Tables.Count > 0) ? ds.Tables[0].Copy() : new DataTable();
        foreach (var col in new[] { "memberChildId", "ChildMemberShipNo", "ChildName", "Gender", "Genders", "DOB",
                                     "BFormNo", "BloodGroupID", "MartialStatus", "IsHusbandMember", "HusbandId",
                                     "Age18", "Age", "PicPath", "ChildSnapshot" })
        {
            if (!table.Columns.Contains(col)) table.Columns.Add(col, typeof(string));
        }

        for (int i = 0; i < pendingNewCount; i++)
        {
            DataRow blank = table.NewRow();
            blank["memberChildId"] = DBNull.Value;
            table.Rows.Add(blank);
        }

        rptChild.DataSource = table;
        rptChild.DataBind();
    }

    private DataTable ReadCurrentChildRows()
    {
        DataTable table = new DataTable();

        table.Columns.Add("ChildSnapshot");
        table.Columns.Add("memberChildId");
        table.Columns.Add("ChildMemberShipNo");
        table.Columns.Add("ChildName");
        table.Columns.Add("Genders");
        table.Columns.Add("DOB");
        table.Columns.Add("BFormNo");
        table.Columns.Add("BloodGroupID");
        table.Columns.Add("MartialStatus");
        table.Columns.Add("IsHusbandMember");
        table.Columns.Add("HusbandId");
        table.Columns.Add("PicPath");

        foreach (RepeaterItem item in rptChild.Items)
        {
            var hdnChildSnapshot = (HiddenField)item.FindControl("hdnChildSnapshot");
            var hdnChildId = (HiddenField)item.FindControl("hdnChildId");
            var imgChildPhoto = (System.Web.UI.WebControls.Image)item.FindControl("imgMemberChildPhoto");
            var txtChildName = (TextBox)item.FindControl("txtChildName");
            var txtChildMembershipNo = (TextBox)item.FindControl("txtChildMembershipNo");
            var ddlChildGender = (DropDownList)item.FindControl("ddlChildGender");
            var txtChildDOB = (TextBox)item.FindControl("txtChildDOB");
            var txtBFormNo = (TextBox)item.FindControl("txtBFormNo");
            var ddlChildBloodGroup = (DropDownList)item.FindControl("ddlChildBloodGroup");
            var ddlChildMaritalStatus = (DropDownList)item.FindControl("ddlChildMaritalStatus");
            var chkHusbandIsMember = (CheckBox)item.FindControl("chkHusbandIsMember");
            var ddlHusbandDetail = (DropDownList)item.FindControl("ddlHusbandDetail");

            DataRow row = table.NewRow();

            row["ChildSnapshot"] = hdnChildSnapshot?.Value ?? "";
            row["memberChildId"] = hdnChildId?.Value ?? "";
            row["ChildMemberShipNo"] = txtChildMembershipNo?.Text ?? "";
            row["ChildName"] = txtChildName?.Text ?? "";

            row["Genders"] =
                ddlChildGender?.SelectedValue == "1"
                    ? "Female"
                    : ddlChildGender?.SelectedValue == "0"
                        ? "Male"
                        : "";

            row["DOB"] = txtChildDOB?.Text ?? "";
            row["BFormNo"] = txtBFormNo?.Text ?? "";
            row["BloodGroupID"] = ddlChildBloodGroup?.SelectedValue ?? "0";
            row["MartialStatus"] = ddlChildMaritalStatus?.SelectedValue ?? "0";
            row["IsHusbandMember"] = chkHusbandIsMember != null && chkHusbandIsMember.Checked ? "1" : "0";
            row["HusbandId"] = chkHusbandIsMember != null && chkHusbandIsMember.Checked
                ? ddlHusbandDetail?.SelectedValue ?? ""
                : "";

            // rptChild_ItemDataBound always runs the column through ResolveAdminPicPath, so
            // round-trip only the bare relative path, not the already-resolved ImageUrl.
            string currentChildImageUrl = imgChildPhoto?.ImageUrl ?? "";
            row["PicPath"] = currentChildImageUrl.StartsWith("~/Admin/")
                ? currentChildImageUrl.Substring("~/Admin/".Length)
                : "";

            table.Rows.Add(row);
        }

        return table;
    }

    private void BindChildRepeater(DataTable table)
    {
        rptChild.DataSource = table;
        rptChild.DataBind();
    }

    protected void rptChild_ItemDataBound(object sender, RepeaterItemEventArgs e)
    {
        if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem) return;

        var row = (DataRowView)e.Item.DataItem;

        var imgMemberChildPhoto = (System.Web.UI.WebControls.Image)e.Item.FindControl("imgMemberChildPhoto");
        var txtChildName = (TextBox)e.Item.FindControl("txtChildName");
        var ddlChildGender = (DropDownList)e.Item.FindControl("ddlChildGender");
        var txtChildDOB = (TextBox)e.Item.FindControl("txtChildDOB");
        var txtBFormNo = (TextBox)e.Item.FindControl("txtBFormNo");
        var ddlChildBloodGroup = (DropDownList)e.Item.FindControl("ddlChildBloodGroup");
        var ddlChildMaritalStatus = (DropDownList)e.Item.FindControl("ddlChildMaritalStatus");
        var husbandCheckbox = e.Item.FindControl("husbandCheckbox") as System.Web.UI.HtmlControls.HtmlGenericControl;
        var chkHusbandIsMember = (CheckBox)e.Item.FindControl("chkHusbandIsMember");
        var pnlHusbandIsMember = (Panel)e.Item.FindControl("pnlHusbandIsMember");
        var ddlHusbandDetail = (DropDownList)e.Item.FindControl("ddlHusbandDetail");
        var hdnChildSnapshot = (HiddenField)e.Item.FindControl("hdnChildSnapshot");

        BindChildBloodGroupDropdownInto(ddlChildBloodGroup);
        BindHusbandDetailDropdownInto(ddlHusbandDetail);

        SetDropdownIfExists(ddlChildGender, row["Genders"].ToString() == "Male" ? "0" : (row["Genders"].ToString() == "Female" ? "1" : ""));
        SetDropdownIfExists(ddlChildBloodGroup, row["BloodGroupID"].ToString());
        SetDropdownIfExists(ddlChildMaritalStatus, row["MartialStatus"].ToString());

        string gender = row["Genders"].ToString();
        bool isFemale = gender.Equals("Female", StringComparison.OrdinalIgnoreCase);

        husbandCheckbox.Visible = isFemale;

        string picPath = row["PicPath"] == DBNull.Value ? "" : row["PicPath"].ToString().Trim();
        imgMemberChildPhoto.ImageUrl = modGeneral.ResolveAdminPicPath(picPath) ?? "~/Images/avatar.jpg";

        bool isHusbandMember = false;

        if (row["IsHusbandMember"] != DBNull.Value)
        {
            string value = row["IsHusbandMember"].ToString().Trim();

            isHusbandMember =
                value == "1" ||
                value.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        chkHusbandIsMember.Checked = isHusbandMember;
        pnlHusbandIsMember.Visible = isHusbandMember;

        if (isHusbandMember)
        {
            SetDropdownIfExists(ddlHusbandDetail, row["HusbandId"].ToString());
        }

        string husbandIdOrEmpty = isHusbandMember ? ddlHusbandDetail.SelectedValue : "";

        hdnChildSnapshot.Value = PickSnapshot(row, "memberChildId", "ChildSnapshot",
            BuildChildSnapshot(txtChildName.Text, ddlChildGender.SelectedValue, txtChildDOB.Text, txtBFormNo.Text,
                ddlChildBloodGroup.SelectedValue, ddlChildMaritalStatus.SelectedValue,
                isHusbandMember ? "1" : "0", husbandIdOrEmpty),
            EmptyChildSnapshot);
    }

    protected void ddlChildGender_SelectedIndexChanged(object sender, EventArgs e)
    {
        var ddl = (DropDownList)sender;
        var item = (RepeaterItem)ddl.NamingContainer;
        var husbandCheckbox = item.FindControl("husbandCheckbox") as System.Web.UI.HtmlControls.HtmlGenericControl;
        var chkHusbandIsMember = (CheckBox)item.FindControl("chkHusbandIsMember");
        var pnlHusbandIsMember = (Panel)item.FindControl("pnlHusbandIsMember");
        var ddlHusbandDetail = (DropDownList)item.FindControl("ddlHusbandDetail");

        bool isFemale = ddl.SelectedValue == "1";
        husbandCheckbox.Visible = isFemale;
        if (!isFemale)
        {
            chkHusbandIsMember.Checked = false;
            pnlHusbandIsMember.Visible = false;
            ddlHusbandDetail.SelectedValue = "0";
        }
    }

    protected void chkChildHusbandIsMember_CheckedChanged(object sender, EventArgs e)
    {
        var chk = (CheckBox)sender;
        var item = (RepeaterItem)chk.NamingContainer;
        var pnlHusbandIsMember = (Panel)item.FindControl("pnlHusbandIsMember");
        var ddlHusbandDetail = (DropDownList)item.FindControl("ddlHusbandDetail");

        pnlHusbandIsMember.Visible = chk.Checked;
        if (!chk.Checked)
        {
            ddlHusbandDetail.ClearSelection();
            ddlHusbandDetail.SelectedIndex = 0;
        }
    }

    protected void rptChild_ItemCommand(object sender, RepeaterCommandEventArgs e)
    {
        if (e.CommandName == "RemoveChild")
        {
            if (!int.TryParse(e.CommandArgument?.ToString(), out int index))
                return;

            if (index < 0 || index >= rptChild.Items.Count)
                return;

            DataTable table = ReadCurrentChildRows();

            if (index < table.Rows.Count)
            {
                table.Rows.RemoveAt(index);
                BindChildRepeater(table);
            }

            return;
        }

        if (e.CommandName == "DeleteChild")
        {
            string childId = e.CommandArgument?.ToString();

            if (string.IsNullOrWhiteSpace(childId))
                return;

            var delObj = new clsMemberUpdateRequest
            {
                MemberChildID = childId,
                CompanyID = CurrentCompanyId,
                Mode = "DEL"
            };

            if (delObj.DeleteMemberChildDet())
            {
                toastrSuccess("Child record deleted.");
                BindChildRepeater(pendingNewCount: 0);
            }
            else
            {
                toastrError(
                    string.IsNullOrEmpty(delObj.ErrMessage)
                        ? "Failed to delete record."
                        : delObj.ErrMessage
                );
            }
        }
    }

    protected void btnAddChild_Click(object sender, EventArgs e)
    {
        DataTable table = ReadCurrentChildRows();

        DataRow blankRow = table.NewRow();

        blankRow["memberChildId"] = "";
        blankRow["ChildMemberShipNo"] = "";
        blankRow["ChildName"] = "";
        blankRow["Genders"] = "";
        blankRow["DOB"] = "";
        blankRow["BFormNo"] = "";
        blankRow["BloodGroupID"] = "0";
        blankRow["MartialStatus"] = "0";
        blankRow["IsHusbandMember"] = "0";
        blankRow["HusbandId"] = "";
        blankRow["PicPath"] = "";
        blankRow["ChildSnapshot"] = EmptyChildSnapshot;

        table.Rows.Add(blankRow);

        BindChildRepeater(table);
    }

    /// <summary>Validates and saves any changed child rows (and fallback photos). Returns
    /// false only when validation/save fails (caller stays on this step); with nothing to
    /// save it still returns true so Finish can proceed.</summary>
    private bool SaveChild()
    {
        foreach (RepeaterItem item in rptChild.Items)
        {
            var (_, willBeSkipped) = GetChildRowDirtyState(item);
            ((RequiredFieldValidator)item.FindControl("rfvChildName")).Enabled = !willBeSkipped;
            ((RequiredFieldValidator)item.FindControl("rfvChildGender")).Enabled = !willBeSkipped;
            ((RequiredFieldValidator)item.FindControl("rfvChildDOB")).Enabled = !willBeSkipped;
        }

        Page.Validate("ChildForm");
        if (!Page.IsValid) return false;

        foreach (RepeaterItem item in rptChild.Items)
        {
            var (_, willBeSkipped) = GetChildRowDirtyState(item);
            if (willBeSkipped) continue;

            var chk = (CheckBox)item.FindControl("chkHusbandIsMember");
            var ddl = (DropDownList)item.FindControl("ddlHusbandDetail");

            if (chk.Checked && (string.IsNullOrEmpty(ddl.SelectedValue) || ddl.SelectedValue == "0"))
            {
                toastrError("Please select the Husband from the member list for one of the child records, or uncheck 'Husband is a member too'.");
                return false;
            }
        }

        int savedCount = 0;
        foreach (RepeaterItem item in rptChild.Items)
        {
            var (isNew, willBeSkipped) = GetChildRowDirtyState(item);

            var fuChildPhoto = (FileUpload)item.FindControl("fuChildPhoto");
            bool photoChangedForRow = fuChildPhoto != null && fuChildPhoto.HasFile;   // fallback only
            bool dataChangedForRow = !willBeSkipped;

            if (!dataChangedForRow && !photoChangedForRow) continue;

            var hdnChildId = (HiddenField)item.FindControl("hdnChildId");
            string childId = hdnChildId.Value;

            if (dataChangedForRow)
            {
                var txtChildName = (TextBox)item.FindControl("txtChildName");
                var ddlChildGender = (DropDownList)item.FindControl("ddlChildGender");
                var txtChildDOB = (TextBox)item.FindControl("txtChildDOB");
                var txtBFormNo = (TextBox)item.FindControl("txtBFormNo");
                var ddlChildBloodGroup = (DropDownList)item.FindControl("ddlChildBloodGroup");
                var ddlChildMaritalStatus = (DropDownList)item.FindControl("ddlChildMaritalStatus");
                var chkHusbandIsMember = (CheckBox)item.FindControl("chkHusbandIsMember");
                var ddlHusbandDetail = (DropDownList)item.FindControl("ddlHusbandDetail");

                var memberObj = new clsMemberUpdateRequest
                {
                    Mode = isNew ? "NEW" : "UPDATE",
                    MemberID = ActiveMemberId,
                    CompanyID = CurrentCompanyId,
                    ChildName = txtChildName.Text.Trim(),
                    ChildGender = ddlChildGender.SelectedValue,
                    ChildDOB = ToShortDateDisplay(txtChildDOB.Text),
                    BFormNo = txtBFormNo.Text.Trim(),
                    ChildBloodGroupID = NullIfZero(ddlChildBloodGroup.SelectedValue),
                    MartialStatus = ddlChildMaritalStatus.SelectedValue,
                    IsHusbandMember = chkHusbandIsMember.Checked ? "1" : "0",
                    HusbandId = chkHusbandIsMember.Checked ? NullIfZero(ddlHusbandDetail.SelectedValue) : ""
                };

                bool success;
                if (isNew)
                {
                    success = memberObj.InsertChildDetReq();
                    if (success) childId = memberObj.MemberChildID;
                }
                else
                {
                    memberObj.MemberChildID = childId;
                    success = memberObj.UpdateChildDet();
                }

                if (!success)
                {
                    toastrError(string.IsNullOrEmpty(memberObj.ErrMessage) ? "Failed to save one of the child records." : memberObj.ErrMessage);
                    return false;
                }
            }

            if (photoChangedForRow)
            {
                if (string.IsNullOrEmpty(childId))
                {
                    toastrError("Child record must be saved before uploading the photo.");
                    return false;
                }

                string picPath = SaveMemberChildPhoto(fuChildPhoto, childId);
                if (string.IsNullOrEmpty(picPath)) return false;

                var pic = new clsMemberUpdateRequest { MemberChildID = childId, PicPath = picPath };
                if (!pic.UpdateMemberChildPic())
                {
                    toastrError(string.IsNullOrEmpty(pic.ErrMessage) ? "Child photo could not be saved." : pic.ErrMessage);
                    return false;
                }
            }

            savedCount++;
        }

        if (savedCount > 0)
            Session["MemberUpdateSuccess"] = savedCount == 1 ? "1 child record saved successfully." : $"{savedCount} child records saved successfully.";
        else
            Session.Remove("MemberUpdateSuccess");

        return true;
    }

    private (bool isNew, bool willBeSkipped) GetChildRowDirtyState(RepeaterItem item)
    {
        var hdnChildId = (HiddenField)item.FindControl("hdnChildId");
        var hdnChildSnapshot = (HiddenField)item.FindControl("hdnChildSnapshot");
        var txtChildName = (TextBox)item.FindControl("txtChildName");
        var ddlChildGender = (DropDownList)item.FindControl("ddlChildGender");
        var txtChildDOB = (TextBox)item.FindControl("txtChildDOB");
        var txtBFormNo = (TextBox)item.FindControl("txtBFormNo");
        var ddlChildBloodGroup = (DropDownList)item.FindControl("ddlChildBloodGroup");
        var ddlChildMaritalStatus = (DropDownList)item.FindControl("ddlChildMaritalStatus");
        var chkHusbandIsMember = (CheckBox)item.FindControl("chkHusbandIsMember");
        var ddlHusbandDetail = (DropDownList)item.FindControl("ddlHusbandDetail");

        string husbandIdOrEmpty = chkHusbandIsMember.Checked ? ddlHusbandDetail.SelectedValue : "";
        string current = BuildChildSnapshot(
            txtChildName.Text, ddlChildGender.SelectedValue, txtChildDOB.Text, txtBFormNo.Text,
            ddlChildBloodGroup.SelectedValue, ddlChildMaritalStatus.SelectedValue, chkHusbandIsMember.Checked ? "1" : "0", husbandIdOrEmpty);

        bool isNew = string.IsNullOrEmpty(hdnChildId.Value);
        bool skipped = (isNew && current == EmptyChildSnapshot) || (!isNew && current == hdnChildSnapshot.Value);
        return (isNew, skipped);
    }

    private bool HasUnsavedChildChanges()
    {
        foreach (RepeaterItem item in rptChild.Items)
        {
            var (_, willBeSkipped) = GetChildRowDirtyState(item);
            if (!willBeSkipped) return true;
        }
        return false;
    }

    private string SaveMemberChildPhoto(FileUpload upload, string childId)
    {
        if (upload == null || !upload.HasFile)
            return null;

        string ext = System.IO.Path.GetExtension(upload.FileName).ToLower();

        if (ext != ".jpg" &&
            ext != ".jpeg" &&
            ext != ".png" &&
            ext != ".gif")
        {
            toastrError("Photo must be a JPG, PNG, or GIF image.");
            return null;
        }

        const int maxBytes = 2 * 1024 * 1024;

        if (upload.PostedFile.ContentLength > maxBytes)
        {
            toastrError("Photo is too large (max 2MB).");
            return null;
        }

        string physicalFolder =
            Server.MapPath("~/Admin/Documents/MemberChildImages/" + childId + "/");

        if (!System.IO.Directory.Exists(physicalFolder))
            System.IO.Directory.CreateDirectory(physicalFolder);

        string fileName = childId + ext.ToUpper();
        string physicalPath = System.IO.Path.Combine(physicalFolder, fileName);

        upload.SaveAs(physicalPath);

        // Fully "~/Admin/"-rooted: the UPLOAD stored procedure does a straight column copy
        // of PicPath into the live table with no path rewriting.
        return "~/Admin/Documents/MemberChildImages/" + childId + "/" + fileName;
    }

    // ================================================================
    //  PDF
    // ================================================================

    protected void btnDownloadMemberUpdatePdf_Click(object sender, EventArgs e)
    {
        try
        {
            MemberPdfData pdfData = GetMemberPdfData();

            byte[] pdfBytes =
                MemberPdfHelper.GeneratePdf(
                    pdfData,
                    MemberPdfType.MemberInformation
                );

            Response.Clear();
            Response.ClearHeaders();
            Response.ClearContent();

            Response.ContentType = "application/pdf";

            Response.AddHeader(
                "Content-Disposition",
                "attachment; filename=Member_Information_" +
                ActiveMemberId +
                ".pdf"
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

    private MemberPdfData GetMemberPdfData()
    {
        if (string.IsNullOrWhiteSpace(ActiveMemberId))
            throw new Exception("Member ID is missing.");

        var memberObj = new clsMemberUpdateRequest
        {
            MemberID = ActiveMemberId,
            CompanyID = CurrentCompanyId
        };

        if (!memberObj.LoadMemberMst())
            throw new Exception("Unable to load member information.");

        MemberPdfData pdfData = new MemberPdfData();

        pdfData.PicPath = memberObj.PicPath;
        pdfData.MemberId = memberObj.MemberID;
        pdfData.MembershipNo = memberObj.MemberShipNo;
        pdfData.MembershipDate = ToHtmlDateValue(memberObj.MemberShipDt);
        pdfData.MemberType = memberObj.DughterOfJamat;
        pdfData.MemberName = (memberObj.Title + " " + memberObj.MemberName).Trim();
        pdfData.FatherName = memberObj.MemberFatherName;
        pdfData.CNIC = memberObj.CNICNo;
        pdfData.CellNo = memberObj.CellNo;
        pdfData.DOB = ToHtmlDateValue(memberObj.DOB);
        pdfData.Gender = memberObj.Gender;
        pdfData.Email = memberObj.EmailID;
        pdfData.BloodGroup = MemberPdfHelper.ResolveBloodGroup(memberObj.BloodGroupID);
        pdfData.Family = memberObj.FamilyID;
        pdfData.MaritalStatus = memberObj.MartialStatus == "1" ? "Married" : "Single";
        pdfData.Status = memberObj.Status;
        pdfData.Country = MemberPdfHelper.ResolveCountryName(memberObj.FromCountryID);
        pdfData.City = MemberPdfHelper.ResolveCityName(memberObj.FromCountryID, memberObj.FromCityID);
        pdfData.Address = memberObj.PostalAddress;

        var eduObj = new clsMemberUpdateRequest { MemberID = ActiveMemberId, CompanyID = CurrentCompanyId };
        DataSet eduDs = new DataSet();
        if (eduObj.LoadEducationDetDataSet(ref eduDs) && eduDs.Tables.Count > 0)
            pdfData.Education = eduDs.Tables[0];

        var professionalObj = new clsMemberUpdateRequest { MemberID = ActiveMemberId, CompanyID = CurrentCompanyId };
        DataSet professionalDs = new DataSet();
        if (professionalObj.LoadProfessionalDetDataSet(ref professionalDs) && professionalDs.Tables.Count > 0)
            pdfData.Professional = professionalDs.Tables[0];

        var wifeObj = new clsMemberUpdateRequest { MemberID = ActiveMemberId, CompanyID = CurrentCompanyId };
        DataSet wifeDs = new DataSet();
        if (wifeObj.LoadWifeDetDataSet(ref wifeDs) && wifeDs.Tables.Count > 0)
            pdfData.Wife = wifeDs.Tables[0];

        var childObj = new clsMemberUpdateRequest { MemberID = ActiveMemberId, CompanyID = CurrentCompanyId };
        DataSet childDs = new DataSet();
        if (childObj.LoadChildDetDataSet(ref childDs) && childDs.Tables.Count > 0)
            pdfData.Children = childDs.Tables[0];

        return pdfData;
    }

    // ---- Shared helpers ----

    private void toastrSuccess(string message)
    {
        string script = $"toastr.success('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        ScriptManager.RegisterStartupScript(this, GetType(), "toastrSuccess_" + Guid.NewGuid(), script, true);
    }

    private void toastrError(string message)
    {
        string script = $"toastr.error('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        ScriptManager.RegisterStartupScript(this, GetType(), "toastrError_" + Guid.NewGuid(), script, true);
    }
}