using System;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class MemberManage : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string CurrentUserId => Session["UserId"]?.ToString();

    private string MemberIdParam => Request.QueryString["id"];
    private bool IsEditMode => !string.IsNullOrEmpty(MemberIdParam);
    private string ActiveMemberId => hdnMemberId.Value;
    private bool HasSavedMember => !string.IsNullOrEmpty(ActiveMemberId);
    private bool IsEditFlow => Request.QueryString["mode"] == "edit";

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
        if (!IsPostBack)
        {
    

            BindMemberTypeDropdown();
            BindFamilyDropdown();
            BindBloodGroupDropdown();
            BindFromCountryDropdown();
            BindMemberDropdown();

            if (IsEditMode)
            {
                hdnMemberId.Value = MemberIdParam;
                LoadMemberForEdit(MemberIdParam);
                //pnlPhotoUpload.Visible = true;
            }
            else
            {
                imgMemberPhoto.ImageUrl = "~/Images/avatar.jpg";
                imgQRCode.ImageUrl = "~/Images/QRCodeColor.png";
            }

            if (IsEditMode)
                ShowStep(StepFromUrl);
            else
                ShowStep(1);



            if (Session["MemberManageSuccess"] != null)
            {
                toastrSuccess(Session["MemberManageSuccess"].ToString());
                Session.Remove("MemberManageSuccess");
            }
        }
    }

    // ---- Step navigation ----

    protected void StepNav_Command(object sender, System.Web.UI.WebControls.CommandEventArgs e)
    {
        if (!IsEditFlow)
        {
            toastrError("Please use Next/Back to navigate while creating a new member.");
            return;
        }

        int targetStep = int.Parse(e.CommandArgument.ToString());

        if (targetStep != CurrentStep && CurrentStepHasUnsavedChanges())
        {
            toastrError("Please save your records first.");
            return;
        }

        RedirectToStep(targetStep);
    }

    /// <summary>Routes to the right dirty-check for whichever step is currently open.</summary>
    private bool CurrentStepHasUnsavedChanges()
    {
        switch (CurrentStep)
        {
            case 2: return HasUnsavedEducationChanges();
            case 3: return HasUnsavedProfessionalChanges();
            case 4: return HasUnsavedWifeChanges();
            case 5: return HasUnsavedChildChanges();
            default: return false;
        }
    }

    private void RedirectToStep(int step)
    {
        string mode = IsEditFlow ? "&mode=edit" : "";
        string url = "MemberManage.aspx?id=" + Server.UrlEncode(ActiveMemberId) + "&step=" + step + mode;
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

        // The "+ Add New" button lives in the shared top toolbar now (not
        // inside each step panel), so only the current step's one shows.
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

    /// <summary>
    /// FIX: only the ACTIVE step ever gets the filled/colored circle -
    /// every other enabled step stays a plain white outline circle. The
    /// previous version's "completed" branch applied a filled style to
    /// every step whenever IsEditFlow was true, regardless of which one
    /// was active - that's removed entirely here.
    /// </summary>
    private void SetStepItemClass(System.Web.UI.HtmlControls.HtmlGenericControl item, int stepNumber, int activeStep)
    {
        string cls = "step-track-item";

        if (IsEditFlow)
        {
            // Edit: fully clickable, only the active step is ever filled.
            if (stepNumber == activeStep) cls += " active";
        }
        else
        {
            // New Member: sequential only. Steps already passed show filled/
            // colored (but are NOT click-disabled visually - StepNav_Command's
            // server-side check is what actually blocks jumping to them, so
            // they stay full-color like the reference screenshot instead of
            // fading out). Only steps not yet reached are visually disabled.
            if (stepNumber < activeStep) cls += " completed";
            else if (stepNumber == activeStep) cls += " active";
            else cls += " disabled";
        }

        item.Attributes["class"] = cls;
    }
    protected void btnBackToList_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/MemberList.aspx");
    }

    protected void btnFinish_Click(object sender, EventArgs e)
    {
        if (!SaveChild())
            return;

        string message = "Child records saved successfully.";

        if (Session["MemberManageSuccess"] != null)
        {
            message = Session["MemberManageSuccess"].ToString();
            Session.Remove("MemberManageSuccess");
        }

        toastrSuccess(message);

        ScriptManager.RegisterStartupScript(
            this,
            GetType(),
            "RedirectAfterSuccess",
            "setTimeout(function(){ window.location.href = '" +
            ResolveUrl("~/Admin/MemberList.aspx") +
            "'; }, 2500);",
            true
        );
    }
    // ---- Step Back/Next navigation ----

    protected void btnEduBack_Click(object sender, EventArgs e)
    {
        Session.Remove("MemberManageSuccess");
        RedirectToStep(1);
    }
    protected void btnEduNext_Click(object sender, EventArgs e)
    {
        if (!SaveEducation()) return;
        RedirectToStep(3);
    }
    protected void btnProBack_Click(object sender, EventArgs e)
    {
        Session.Remove("MemberManageSuccess");
        RedirectToStep(2);
    }
    protected void btnProNext_Click(object sender, EventArgs e)
    {
        if (!SaveProfessional()) return;
        RedirectToStep(4);
    }
    protected void btnWifeBack_Click(object sender, EventArgs e)
    {
        Session.Remove("MemberManageSuccess");
        RedirectToStep(3);
    }
    protected void btnWifeNext_Click(object sender, EventArgs e)
    {
        if (!SaveWife()) return;
        RedirectToStep(5);
    }
    protected void btnChildBack_Click(object sender, EventArgs e)
    {
        Session.Remove("MemberManageSuccess");
        RedirectToStep(4);
    }

    // ---- Silent (in-place) row saves, used before an AJAX photo upload can
    // attach to a brand-new wife/child row that has no ID yet. Unlike Next,
    // these stay on the current step and only rebind from the database when
    // the save actually succeeds - a failed validation leaves whatever the
    // user already typed on screen untouched. ----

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


    private void BindMemberDropdown()
    {
        var memberObj = new clsmembers { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();
        if (memberObj.LoadMemberDropDown(ref ds))
            modGeneral.PopulateComboBox(ds, ddlFamilyMemberId, "MemberID", "MemberWithFamilyName", "Select Father Member");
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

    private static string NullIfZero(string val) => val == "0" ? "" : val;


    private string BuildPersonalSnapshot()
    {
        return string.Join("|",
            ddlMemberType.SelectedValue, ddlActive.SelectedValue, txtMembershipDate.Text,
            ddlTitle.SelectedValue, txtName.Text, ddlGender.SelectedValue,
            txtFatherName.Text, ddlFamilyMemberId.SelectedValue, ddlFamily.SelectedValue, ddlMaritalStatus.SelectedValue,
            txtDOB.Text, txtCNICNo.Text, txtCellNo.Text, txtEmergencyContactNo.Text, txtEmailID.Text, ddlBloodGroup.SelectedValue,
            ddlFromCountry.SelectedValue, ddlFromCity.SelectedValue, txtDeathOn.Text, txtGraveNumber.Text,
            txtAddress.Text, txtRemarks.Text);
    }
    private void LoadMemberForEdit(string memberId)
    {
        var memberObj = new clsmembers { MemberID = memberId, CompanyID = CurrentCompanyId };
        if (!memberObj.LoadMemberMst())
        {
            toastrError(memberObj.ErrMessage);
            Response.Redirect("~/Admin/MemberList.aspx");
            return;
        }

        txtMembershipNo.Text = memberObj.MemberShipNo;
        txtMembershipDate.Text = ToHtmlDateValue(memberObj.MemberShipDt);
        txtName.Text = memberObj.MemberName;
        txtFatherName.Text = memberObj.MemberFatherName;
        txtDOB.Text = ToHtmlDateValue(memberObj.DOB);
        txtCNICNo.Text = memberObj.CNICNo;
        txtCellNo.Text = memberObj.CellNo;
        txtEmergencyContactNo.Text = memberObj.LoadEmergencyContact();
        txtEmailID.Text = memberObj.EmailID;
        txtAddress.Text = memberObj.PostalAddress;
        txtDeathOn.Text = ToHtmlDateValue(memberObj.DeathOn);
        txtGraveNumber.Text = memberObj.GraveNumber;
        txtRemarks.Text = memberObj.Remarks;

        SetDropdownIfExists(ddlMemberType, memberObj.DughterOfJamat);
        SetDropdownIfExists(ddlFamilyMemberId, memberObj.MemberFatherID);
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

        imgMemberPhoto.ImageUrl = string.IsNullOrEmpty(memberObj.PicPath) ? "~/Images/avatar.jpg" : memberObj.PicPath;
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
        if (!string.IsNullOrEmpty(txtDeathOn.Text) && ddlActive.SelectedValue == "0")
        {
            toastrError("A deceased member cannot be marked Active.");
            return true;
        }
        return false;
    }

    protected void btnPersonalNext_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid) return;

        if (ApplyPersonalCrossFieldValidation()) return;

        // Nothing actually changed since the last save - nothing to persist,
        // just move on to Educational Info.
        bool personalChanged =
            !HasSavedMember ||
            BuildPersonalSnapshot() != hdnPersonalSnapshot.Value;

        bool photoChanged = fuPhoto.HasFile;

        if (!personalChanged && !photoChanged)
        {
            RedirectToStep(2);
            return;
        }


        var memberObj = new clsmembers
        {
            CompanyID = CurrentCompanyId,
            DughterOfJamat = ddlMemberType.SelectedValue,
            Status = ddlActive.SelectedValue,
            MemberShipNo = txtMembershipNo.Text.Trim(),
            MemberShipDt = ToShortDateDisplay(txtMembershipDate.Text),
            Title = ddlTitle.SelectedValue,
            MemberName = txtName.Text.Trim(),
            Gender = ddlGender.SelectedValue,
            MemberFatherName = txtFatherName.Text.Trim(),
            MemberFatherID = NullIfZero(ddlFamilyMemberId.SelectedValue),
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
            DeathOn = ToShortDateDisplay(txtDeathOn.Text),
            GraveNumber = txtGraveNumber.Text.Trim(),
            Remarks = txtRemarks.Text.Trim(),
            TransDate = DateTime.Now.ToString(modGeneral.SHORTDATEFORMATDISPLAY)
        };

        bool success;
        bool wasNew = !HasSavedMember;
        string savedMemberId;

        if (HasSavedMember)
        {
            memberObj.MemberID = ActiveMemberId;
            success = memberObj.UpdateMemberMst();
            savedMemberId = ActiveMemberId;
        }
        else
        {
            success = memberObj.InsertMemberMst();
            savedMemberId = memberObj.MemberID;
        }

        if (!success)
        {
            toastrError(string.IsNullOrEmpty(memberObj.ErrMessage) ? "Failed to save member." : memberObj.ErrMessage);
            return;
        }

        // Emergency contact: own column (not part of the member procedures)
        var emergency = new clsmembers
        {
            MemberID = savedMemberId,
            EmergencyContactNo = txtEmergencyContactNo.Text.Trim()
        };

        if (!emergency.SaveEmergencyContact())
        {
            toastrError("Member saved, but the emergency contact could not be saved. " +
                        "Has the column been added to the database (SQL/member_emergency_contact.sql)?");
        }

        // Save photo for the existing member
        if (photoChanged)
        {
            string picPath = SaveMemberPhoto(fuPhoto, savedMemberId);

            if (string.IsNullOrEmpty(picPath))
                return;

            var pic = new clsmembers
            {
                MemberID = savedMemberId,
                PicPath = picPath
            };

            if (!pic.UpdateMemberMstPic())
            {
                toastrError(
                    string.IsNullOrEmpty(pic.ErrMessage)
                        ? "Photo could not be saved."
                        : pic.ErrMessage
                );

                return;
            }
        }

        hdnMemberId.Value = savedMemberId;
        hdnPersonalSnapshot.Value = BuildPersonalSnapshot();

        new clsAppActivityHistory().LogActivity(
            "tb_member_mst", savedMemberId, wasNew ? "Created" : "Updated",
            CurrentUserId, $"{(wasNew ? "Created" : "Updated")} member '{memberObj.MemberName}'");



        Session["MemberManageSuccess"] =
            wasNew ? "Member created successfully." : "Member updated successfully.";

        string mode = IsEditFlow ? "&mode=edit" : "";
        string redirectUrl =
            "MemberManage.aspx?id=" + Server.UrlEncode(savedMemberId) + "&step=2" + mode;

        Response.Redirect(redirectUrl, false);
        Context.ApplicationInstance.CompleteRequest();
        return;
    }

    protected string GetFamilyPhotoUrl(object picPath)
    {
        var path = picPath as string;
        return ResolveUrl(string.IsNullOrEmpty(path) ? "~/Images/avatar.jpg" : path);
    }

    private string SaveMemberPhoto(FileUpload upload, string memberId)
    {
        string ext = System.IO.Path.GetExtension(upload.FileName).ToLower();
        if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".gif")
        {
            toastrError("Photo must be a JPG, PNG, or GIF image - registration was still submitted without it.");
            return null;
        }
        const int maxBytes = 2 * 1024 * 1024;
        if (upload.PostedFile.ContentLength > maxBytes)
        {
            toastrError("Photo is too large (max 2MB) - registration was still submitted without it.");
            return null;
        }

        string physicalFolder = Server.MapPath("~/Admin/Documents/MemberImages/" + memberId + "/");
        if (!System.IO.Directory.Exists(physicalFolder))
            System.IO.Directory.CreateDirectory(physicalFolder);

        // Member ID as filename
        string fileName = memberId + ext.ToUpper();

        string physicalPath =
            System.IO.Path.Combine(physicalFolder, fileName);

        upload.SaveAs(physicalPath);

        return "~/Admin/Documents/MemberImages/" + memberId + "/" + fileName;
    }
 

    //private string SaveMemberFile(FileUpload upload, string rootFolder)
    //{
    //    string ext = System.IO.Path.GetExtension(upload.FileName).ToLower();
    //    if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".gif")
    //    {
    //        toastrError("File must be a JPG, PNG, or GIF image.");
    //        return null;
    //    }
    //    const int maxBytes = 2 * 1024 * 1024;
    //    if (upload.PostedFile.ContentLength > maxBytes)
    //    {
    //        toastrError("File is too large (max 2MB).");
    //        return null;
    //    }

    //    string relativeFolder = "~/Admin/" + rootFolder + "/" + ActiveMemberId + "/";
    //    string physicalFolder = Server.MapPath(relativeFolder);
    //    if (!System.IO.Directory.Exists(physicalFolder))
    //        System.IO.Directory.CreateDirectory(physicalFolder);

    //    string uniqueName = Guid.NewGuid().ToString("N") + ext;
    //    upload.SaveAs(System.IO.Path.Combine(physicalFolder, uniqueName));
    //    return relativeFolder + uniqueName;
    //}

    // ================================================================
    //  STEP 2: EDUCATIONAL INFO
    // ================================================================

    private void BindHighestQualificationDropdown(DropDownList ddl)
    {
        var educationObj = new clsmemberEducationDetail();
        DataSet ds = new DataSet();

        if (educationObj.SearchHighestQualification(ref ds))
            modGeneral.PopulateComboBox(ds, ddl, "HQID", "HighestQualification", "Select Highest Qualification");
    }


    private static string BuildEduSnapshot(string highestQual, string institute, string degreeTitle,
       string academicYear, string completionYear, string totalMarks, string obtainMarks, string description)
    {
        return string.Join("|", highestQual, institute, degreeTitle, academicYear, completionYear, totalMarks, obtainMarks, description);
    }

    private static readonly string EmptyEduSnapshot = BuildEduSnapshot("", "", "", "", "", "", "", "");

    private void BindEducationRepeater(int pendingNewCount)
    {
        var eduObj = new clsmemberEducationDetail { MemberID = ActiveMemberId, CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();
        if (!eduObj.LoadMemberEducationDetDataSetMember(ref ds))
        {
            toastrError(eduObj.ErrMessage);
            return;
        }

        DataTable table = (ds.Tables.Count > 0) ? ds.Tables[0].Copy() : new DataTable();
        foreach (var col in new[] { "MemberEduID", "HighestQualificationID", "AreaofSpecializationID", "Institute",
                                     "DegreeTitle", "AcademicYear", "DegreeCompleteInYear", "TotalMarks", "ObtainMarks", "Description" })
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

    private DataTable ReadCurrentEducationRows()
    {
        DataTable table = new DataTable();

        table.Columns.Add("MemberEduID");
        table.Columns.Add("HighestQualificationID");
        table.Columns.Add("Institute");
        table.Columns.Add("DegreeTitle");
        table.Columns.Add("AcademicYear");
        table.Columns.Add("DegreeCompleteInYear");
        table.Columns.Add("TotalMarks");
        table.Columns.Add("ObtainMarks");
        table.Columns.Add("Description");

        table.Columns.Add("EduSnapshot");

        foreach (RepeaterItem item in rptEducation.Items)
        {
            HiddenField hdnEduId =
                (HiddenField)item.FindControl("hdnEduId");

            HiddenField hdnEduSnapshot =
                (HiddenField)item.FindControl("hdnEduSnapshot");

            DropDownList ddlHighestQualification =
                (DropDownList)item.FindControl("ddlHighestQualification");

            TextBox txtInstitute =
                (TextBox)item.FindControl("txtInstitute");

            TextBox txtDegreeTitle =
                (TextBox)item.FindControl("txtDegreeTitle");

            TextBox txtAcademicYear =
                (TextBox)item.FindControl("txtAcademicYear");

            TextBox txtCompletionYear =
                (TextBox)item.FindControl("txtCompletionYear");

            TextBox txtTotalMarks =
                (TextBox)item.FindControl("txtTotalMarks");

            TextBox txtObtainMarks =
                (TextBox)item.FindControl("txtObtainMarks");

            TextBox txtEduDescription =
                (TextBox)item.FindControl("txtEduDescription");

            DataRow row = table.NewRow();

            row["MemberEduID"] =
                hdnEduId != null
                    ? hdnEduId.Value
                    : "";

            row["HighestQualificationID"] =
                ddlHighestQualification != null
                    ? ddlHighestQualification.SelectedValue
                    : "";

            row["Institute"] =
                txtInstitute != null
                    ? txtInstitute.Text
                    : "";

            row["DegreeTitle"] =
                txtDegreeTitle != null
                    ? txtDegreeTitle.Text
                    : "";

            row["AcademicYear"] =
                txtAcademicYear != null
                    ? txtAcademicYear.Text
                    : "";

            row["DegreeCompleteInYear"] =
                txtCompletionYear != null
                    ? txtCompletionYear.Text
                    : "";

            row["TotalMarks"] =
                txtTotalMarks != null
                    ? txtTotalMarks.Text
                    : "";

            row["ObtainMarks"] =
                txtObtainMarks != null
                    ? txtObtainMarks.Text
                    : "";

            row["Description"] =
                txtEduDescription != null
                    ? txtEduDescription.Text
                    : "";

            row["EduSnapshot"] =
                hdnEduSnapshot != null
                    ? hdnEduSnapshot.Value
                    : "";

            table.Rows.Add(row);
        }

        return table;
    }

    private void BindEducationRepeater(DataTable table)
    {
        rptEducation.DataSource = table;
        rptEducation.DataBind();
    }

    protected void rptEducation_ItemDataBound(
        object sender,
        RepeaterItemEventArgs e)
    {
        if (e.Item.ItemType != ListItemType.Item &&
            e.Item.ItemType != ListItemType.AlternatingItem)
            return;

        DataRowView row =
            e.Item.DataItem as DataRowView;

        if (row == null)
            return;

        var hdnEduId =
            (HiddenField)e.Item.FindControl("hdnEduId");

        var ddlHighestQualification =
            (DropDownList)e.Item.FindControl("ddlHighestQualification");

        var txtInstitute =
            (TextBox)e.Item.FindControl("txtInstitute");

        var txtDegreeTitle =
            (TextBox)e.Item.FindControl("txtDegreeTitle");

        var txtAcademicYear =
            (TextBox)e.Item.FindControl("txtAcademicYear");

        var txtCompletionYear =
            (TextBox)e.Item.FindControl("txtCompletionYear");

        var txtTotalMarks =
            (TextBox)e.Item.FindControl("txtTotalMarks");

        var txtObtainMarks =
            (TextBox)e.Item.FindControl("txtObtainMarks");

        var txtEduDescription =
            (TextBox)e.Item.FindControl("txtEduDescription");

        var hdnEduSnapshot =
            (HiddenField)e.Item.FindControl("hdnEduSnapshot");


        // =========================================================
        // Education ID
        // =========================================================

        string eduId = "";

        if (row.DataView.Table.Columns.Contains("MemberEduID") &&
            row["MemberEduID"] != DBNull.Value)
        {
            eduId =
                row["MemberEduID"]
                    .ToString()
                    .Trim();
        }

        if (hdnEduId != null)
            hdnEduId.Value = eduId;


        // =========================================================
        // Bind Qualification dropdown
        // =========================================================

        BindHighestQualificationDropdown(
            ddlHighestQualification
        );


        string qualificationId = "";

        if (row.DataView.Table.Columns.Contains(
                "HighestQualificationID") &&
            row["HighestQualificationID"] != DBNull.Value)
        {
            qualificationId =
                row["HighestQualificationID"]
                    .ToString()
                    .Trim();
        }

        SetDropdownIfExists(
            ddlHighestQualification,
            qualificationId
        );


        // =========================================================
        // IMPORTANT:
        // Restore the other values from DataRow
        // =========================================================

        if (txtInstitute != null)
        {
            txtInstitute.Text =
                row.DataView.Table.Columns.Contains("Institute") &&
                row["Institute"] != DBNull.Value
                    ? row["Institute"].ToString()
                    : "";
        }

        if (txtDegreeTitle != null)
        {
            txtDegreeTitle.Text =
                row.DataView.Table.Columns.Contains("DegreeTitle") &&
                row["DegreeTitle"] != DBNull.Value
                    ? row["DegreeTitle"].ToString()
                    : "";
        }

        if (txtAcademicYear != null)
        {
            txtAcademicYear.Text =
                row.DataView.Table.Columns.Contains("AcademicYear") &&
                row["AcademicYear"] != DBNull.Value
                    ? row["AcademicYear"].ToString()
                    : "";
        }

        if (txtCompletionYear != null)
        {
            txtCompletionYear.Text =
                row.DataView.Table.Columns.Contains("DegreeCompleteInYear") &&
                row["DegreeCompleteInYear"] != DBNull.Value
                    ? row["DegreeCompleteInYear"].ToString()
                    : "";
        }

        if (txtTotalMarks != null)
        {
            txtTotalMarks.Text =
                row.DataView.Table.Columns.Contains("TotalMarks") &&
                row["TotalMarks"] != DBNull.Value
                    ? row["TotalMarks"].ToString()
                    : "";
        }

        if (txtObtainMarks != null)
        {
            txtObtainMarks.Text =
                row.DataView.Table.Columns.Contains("ObtainMarks") &&
                row["ObtainMarks"] != DBNull.Value
                    ? row["ObtainMarks"].ToString()
                    : "";
        }

        if (txtEduDescription != null)
        {
            txtEduDescription.Text =
                row.DataView.Table.Columns.Contains("Description") &&
                row["Description"] != DBNull.Value
                    ? row["Description"].ToString()
                    : "";
        }


        // =========================================================
        // Get ORIGINAL saved snapshot
        // =========================================================

        string savedSnapshot = "";

        bool hasSnapshotColumn =
            row.DataView.Table.Columns.Contains(
                "EduSnapshot"
            );

        if (hasSnapshotColumn &&
            row["EduSnapshot"] != DBNull.Value)
        {
            savedSnapshot =
                row["EduSnapshot"].ToString();
        }


        // =========================================================
        // Build snapshot from DB-loaded values
        //
        // This is only used on the initial DB bind when there
        // isn't already an EduSnapshot column/value.
        // =========================================================

        string currentDbSnapshot =
            BuildEduSnapshot(
                ddlHighestQualification != null
                    ? ddlHighestQualification.SelectedValue
                    : "",

                txtInstitute != null
                    ? txtInstitute.Text
                    : "",

                txtDegreeTitle != null
                    ? txtDegreeTitle.Text
                    : "",

                txtAcademicYear != null
                    ? txtAcademicYear.Text
                    : "",

                txtCompletionYear != null
                    ? txtCompletionYear.Text
                    : "",

                txtTotalMarks != null
                    ? txtTotalMarks.Text
                    : "",

                txtObtainMarks != null
                    ? txtObtainMarks.Text
                    : "",

                txtEduDescription != null
                    ? txtEduDescription.Text
                    : ""
            );


        if (!string.IsNullOrEmpty(eduId))
        {
            if (!string.IsNullOrEmpty(savedSnapshot))
            {
                // Rebind after Add/Remove:
                // KEEP ORIGINAL DB snapshot.
                hdnEduSnapshot.Value =
                    savedSnapshot;
            }
            else
            {
                // Initial DB bind:
                // Current controls contain actual DB values.
                hdnEduSnapshot.Value =
                    currentDbSnapshot;
            }
        }
        else
        {
            // New blank education row.
            hdnEduSnapshot.Value =
                EmptyEduSnapshot;
        }
    }

    protected void rptEducation_ItemCommand(
     object sender,
     RepeaterCommandEventArgs e)
    {
        if (e.CommandName == "RemoveEdu")
        {
            if (!int.TryParse(
                    e.CommandArgument?.ToString(),
                    out int index))
                return;

            if (index < 0 || index >= rptEducation.Items.Count)
                return;

            // Read current UI values first
            DataTable table = ReadCurrentEducationRows();

            // Remove only the selected row
            if (index < table.Rows.Count)
            {
                table.Rows.RemoveAt(index);

                // Rebind current in-memory values
                BindEducationRepeater(table);
            }

            return;
        }

        if (e.CommandName == "DeleteEdu")
        {
            string eduId = e.CommandArgument?.ToString();

            if (string.IsNullOrWhiteSpace(eduId))
                return;

            var eduObj = new clsmemberEducationDetail
            {
                MemberEduID = eduId,
                CompanyID = CurrentCompanyId
            };

            if (eduObj.DeleteMemberEducationDet())
            {
                toastrSuccess("Education record deleted.");

                // Database changed, so reload from DB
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

            return;
        }
    }

    protected void btnAddEducation_Click(object sender, EventArgs e)
    {

        if (Session["MemberManageSuccess"] != null)
        {
            toastrSuccess(Session["MemberManageSuccess"].ToString());
            Session.Remove("MemberManageSuccess");
        }

        DataTable table = ReadCurrentEducationRows();

        DataRow blankRow = table.NewRow();

        blankRow["MemberEduID"] = "";
        blankRow["HighestQualificationID"] = "";
        blankRow["Institute"] = "";
        blankRow["DegreeTitle"] = "";
        blankRow["AcademicYear"] = "";
        blankRow["DegreeCompleteInYear"] = "";
        blankRow["TotalMarks"] = "";
        blankRow["ObtainMarks"] = "";
        blankRow["Description"] = "";

        // IMPORTANT
        blankRow["EduSnapshot"] = EmptyEduSnapshot;

        table.Rows.Add(blankRow);

        BindEducationRepeater(table);
    }

    /// <summary>Validates and saves any changed education rows. Returns false only when
    /// validation fails (caller should stay on this step); with nothing to save it
    /// still returns true so Next can proceed.</summary>
    private bool SaveEducation()
    {
        foreach (RepeaterItem item in rptEducation.Items)
        {
            var hdnEduId = (HiddenField)item.FindControl("hdnEduId");
            var hdnEduSnapshot = (HiddenField)item.FindControl("hdnEduSnapshot");
            var ddlHighestQualification = (DropDownList)item.FindControl("ddlHighestQualification");
            var txtInstitute = (TextBox)item.FindControl("txtInstitute");
            var txtDegreeTitle = (TextBox)item.FindControl("txtDegreeTitle");
            var txtAcademicYear = (TextBox)item.FindControl("txtAcademicYear");
            var txtCompletionYear = (TextBox)item.FindControl("txtCompletionYear");
            var txtTotalMarks = (TextBox)item.FindControl("txtTotalMarks");
            var txtObtainMarks = (TextBox)item.FindControl("txtObtainMarks");
            var txtEduDescription = (TextBox)item.FindControl("txtEduDescription");
            var rfvEduQualification = (RequiredFieldValidator)item.FindControl("rfvEduQualification");

            string currentSnapshot = BuildEduSnapshot(
                ddlHighestQualification.SelectedValue,
                txtInstitute.Text, txtDegreeTitle.Text, txtAcademicYear.Text, txtCompletionYear.Text,
                txtTotalMarks.Text, txtObtainMarks.Text, txtEduDescription.Text);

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
            var txtInstitute = (TextBox)item.FindControl("txtInstitute");
            var txtDegreeTitle = (TextBox)item.FindControl("txtDegreeTitle");
            var txtAcademicYear = (TextBox)item.FindControl("txtAcademicYear");
            var txtCompletionYear = (TextBox)item.FindControl("txtCompletionYear");
            var txtTotalMarks = (TextBox)item.FindControl("txtTotalMarks");
            var txtObtainMarks = (TextBox)item.FindControl("txtObtainMarks");
            var txtEduDescription = (TextBox)item.FindControl("txtEduDescription");

            string currentSnapshot = BuildEduSnapshot(
                ddlHighestQualification.SelectedValue,
                txtInstitute.Text, txtDegreeTitle.Text, txtAcademicYear.Text, txtCompletionYear.Text,
                txtTotalMarks.Text, txtObtainMarks.Text, txtEduDescription.Text);

            bool isNew = string.IsNullOrEmpty(hdnEduId.Value);
            if (isNew && currentSnapshot == EmptyEduSnapshot) continue;
            if (!isNew && currentSnapshot == hdnEduSnapshot.Value) continue;

            var eduObj = new clsmemberEducationDetail
            {
                MemberID = ActiveMemberId,
                CompanyID = CurrentCompanyId,
                HighestQualificationID = NullIfZero(ddlHighestQualification.SelectedValue),
                Institute = txtInstitute.Text.Trim(),
                DegreeTitle = txtDegreeTitle.Text.Trim(),
                AcademicYear = txtAcademicYear.Text.Trim(),
                DegreeCompleteInYear = txtCompletionYear.Text.Trim(),
                TotalMarks = txtTotalMarks.Text.Trim(),
                ObtainMarks = txtObtainMarks.Text.Trim(),
                Description = txtEduDescription.Text.Trim()
            };

            bool success;
            if (isNew) success = eduObj.InsertMemberEducationDet();
            else { eduObj.MemberEduID = hdnEduId.Value; success = eduObj.UpdateMemberEducationDet(); }

            if (!success)
            {
                toastrError(string.IsNullOrEmpty(eduObj.ErrMessage) ? "Failed to save one of the education records." : eduObj.ErrMessage);
                return false;
            }
            savedCount++;
        }

        if (savedCount > 0)
        {
            Session["MemberManageSuccess"] = savedCount == 1 ? "1 education record saved." : $"{savedCount} education records saved.";
        }
        else
        {
            Session.Remove("MemberManageSuccess");
        }
        return true;
    }

    private bool HasUnsavedEducationChanges()
    {
        foreach (RepeaterItem item in rptEducation.Items)
        {
            var hdnEduId = (HiddenField)item.FindControl("hdnEduId");
            var hdnEduSnapshot = (HiddenField)item.FindControl("hdnEduSnapshot");
            var ddlHighestQualification = (DropDownList)item.FindControl("ddlHighestQualification");
            var txtInstitute = (TextBox)item.FindControl("txtInstitute");
            var txtDegreeTitle = (TextBox)item.FindControl("txtDegreeTitle");
            var txtAcademicYear = (TextBox)item.FindControl("txtAcademicYear");
            var txtCompletionYear = (TextBox)item.FindControl("txtCompletionYear");
            var txtTotalMarks = (TextBox)item.FindControl("txtTotalMarks");
            var txtObtainMarks = (TextBox)item.FindControl("txtObtainMarks");
            var txtEduDescription = (TextBox)item.FindControl("txtEduDescription");

            string current = BuildEduSnapshot(
                ddlHighestQualification.SelectedValue,
                txtInstitute.Text, txtDegreeTitle.Text, txtAcademicYear.Text, txtCompletionYear.Text,
                txtTotalMarks.Text, txtObtainMarks.Text, txtEduDescription.Text);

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
        var proObj = new clsmemberProfessionalDetail { MemberID = ActiveMemberId, CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();
        if (!proObj.LoadMemberProfessionalDetDataSet(ref ds))
        {
            toastrError(proObj.ErrMessage);
            return;
        }

        DataTable table = (ds.Tables.Count > 0) ? ds.Tables[0].Copy() : new DataTable();
        foreach (var col in new[] { "MemberProID", "CurrentProfession", "CompanyName", "CurrentPosition", "ProfessionalExperience", "EmployeeUnEmployeed" })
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

        // IMPORTANT:
        // Preserve original saved snapshot during Add/Remove/rebind.
        table.Columns.Add("ProSnapshot");

        foreach (RepeaterItem item in rptProfessional.Items)
        {
            HiddenField hdnProId =
                (HiddenField)item.FindControl("hdnProId");

            HiddenField hdnProSnapshot =
                (HiddenField)item.FindControl("hdnProSnapshot");

            DropDownList ddlProfession =
                (DropDownList)item.FindControl("ddlProfession");

            DropDownList ddlProfessionalExp =
                (DropDownList)item.FindControl("ddlProfessionalExp");

            DropDownList ddlEmployeeStatus =
                (DropDownList)item.FindControl("ddlEmployeeStatus");

            TextBox txtCompanyName =
                (TextBox)item.FindControl("txtCompanyName");

            TextBox txtCurrentPosition =
                (TextBox)item.FindControl("txtCurrentPosition");

            DataRow row = table.NewRow();

            row["MemberProID"] =
                hdnProId != null
                    ? hdnProId.Value
                    : "";

            row["CurrentProfession"] =
                ddlProfession != null
                    ? ddlProfession.SelectedValue
                    : "";

            row["CompanyName"] =
                txtCompanyName != null
                    ? txtCompanyName.Text
                    : "";

            row["CurrentPosition"] =
                txtCurrentPosition != null
                    ? txtCurrentPosition.Text
                    : "";

            row["ProfessionalExperience"] =
                ddlProfessionalExp != null
                    ? ddlProfessionalExp.SelectedValue
                    : "";

            row["EmployeeUnEmployeed"] =
                ddlEmployeeStatus != null
                    ? ddlEmployeeStatus.SelectedValue
                    : "";

            // IMPORTANT:
            // Keep the ORIGINAL saved snapshot.
            row["ProSnapshot"] =
                hdnProSnapshot != null
                    ? hdnProSnapshot.Value
                    : "";

            table.Rows.Add(row);
        }

        return table;
    }

    private void BindProfessionalRepeater(DataTable table)
    {
        rptProfessional.DataSource = table;
        rptProfessional.DataBind();
    }

    protected void rptProfessional_ItemDataBound(
        object sender,
        RepeaterItemEventArgs e)
    {
        if (e.Item.ItemType != ListItemType.Item &&
            e.Item.ItemType != ListItemType.AlternatingItem)
            return;

        DataRowView row =
            e.Item.DataItem as DataRowView;

        if (row == null)
            return;

        var hdnProId =
            (HiddenField)e.Item.FindControl("hdnProId");

        var ddlProfession =
            (DropDownList)e.Item.FindControl("ddlProfession");

        var ddlProfessionalExp =
            (DropDownList)e.Item.FindControl("ddlProfessionalExp");

        var ddlEmployeeStatus =
            (DropDownList)e.Item.FindControl("ddlEmployeeStatus");

        var txtCompanyName =
            (TextBox)e.Item.FindControl("txtCompanyName");

        var txtCurrentPosition =
            (TextBox)e.Item.FindControl("txtCurrentPosition");

        var hdnProSnapshot =
            (HiddenField)e.Item.FindControl("hdnProSnapshot");


        string proId = "";

        if (row.DataView.Table.Columns.Contains("MemberProID") &&
            row["MemberProID"] != DBNull.Value)
        {
            proId =
                row["MemberProID"]
                    .ToString()
                    .Trim();
        }

        if (hdnProId != null)
            hdnProId.Value = proId;


        SetDropdownIfExists(
            ddlProfession,
            row["CurrentProfession"].ToString()
        );

        SetDropdownIfExists(
            ddlProfessionalExp,
            row["ProfessionalExperience"].ToString()
        );

        SetDropdownIfExists(
            ddlEmployeeStatus,
            row["EmployeeUnEmployeed"].ToString()
        );


        if (txtCompanyName != null)
        {
            txtCompanyName.Text =
                row.DataView.Table.Columns.Contains("CompanyName") &&
                row["CompanyName"] != DBNull.Value
                    ? row["CompanyName"].ToString()
                    : "";
        }

        if (txtCurrentPosition != null)
        {
            txtCurrentPosition.Text =
                row.DataView.Table.Columns.Contains("CurrentPosition") &&
                row["CurrentPosition"] != DBNull.Value
                    ? row["CurrentPosition"].ToString()
                    : "";
        }


        // =========================================================
        // Get ORIGINAL saved snapshot
        // =========================================================

        string savedSnapshot = "";

        bool hasSnapshotColumn =
            row.DataView.Table.Columns.Contains(
                "ProSnapshot"
            );

        if (hasSnapshotColumn &&
            row["ProSnapshot"] != DBNull.Value)
        {
            savedSnapshot =
                row["ProSnapshot"].ToString();
        }


        // =========================================================
        // Build snapshot from current DB-loaded values
        //
        // Only used during the initial DB bind when there is
        // no ProSnapshot available yet.
        // =========================================================

        string currentDbSnapshot =
            BuildProSnapshot(
                ddlProfession != null
                    ? ddlProfession.SelectedValue
                    : "",

                txtCompanyName != null
                    ? txtCompanyName.Text
                    : "",

                txtCurrentPosition != null
                    ? txtCurrentPosition.Text
                    : "",

                ddlProfessionalExp != null
                    ? ddlProfessionalExp.SelectedValue
                    : "",

                ddlEmployeeStatus != null
                    ? ddlEmployeeStatus.SelectedValue
                    : ""
            );


        // =========================================================
        // PRESERVE ORIGINAL SNAPSHOT
        // =========================================================

        if (!string.IsNullOrEmpty(proId))
        {
            if (!string.IsNullOrEmpty(savedSnapshot))
            {
                // Add/Remove/rebind:
                // Keep the ORIGINAL DB snapshot.
                hdnProSnapshot.Value =
                    savedSnapshot;
            }
            else
            {
                // Initial DB bind:
                // Current controls contain actual DB values.
                hdnProSnapshot.Value =
                    currentDbSnapshot;
            }
        }
        else
        {
            // New blank professional row.
            hdnProSnapshot.Value =
                EmptyProSnapshot;
        }
    }

    protected void rptProfessional_ItemCommand(
        object sender,
        RepeaterCommandEventArgs e)
    {
        if (e.CommandName == "RemovePro")
        {
            if (!int.TryParse(
                    e.CommandArgument?.ToString(),
                    out int index))
                return;

            if (index < 0 || index >= rptProfessional.Items.Count)
                return;

            DataTable table = ReadCurrentProfessionalRows();

            table.Rows.RemoveAt(index);

            BindProfessionalRepeater(table);


            return;
        }

        if (e.CommandName == "DeletePro")
        {
            string proId = e.CommandArgument?.ToString();

            if (string.IsNullOrWhiteSpace(proId))
                return;

            var proObj = new clsmemberProfessionalDetail
            {
                MemberProID = proId,
                CompanyID = CurrentCompanyId
            };

            if (proObj.DeleteMemberProfessionalDet())
            {
                toastrSuccess("Professional record deleted.");

                // Reload from database after actual delete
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

        if (Session["MemberManageSuccess"] != null)
        {
            toastrSuccess(Session["MemberManageSuccess"].ToString());
            Session.Remove("MemberManageSuccess");
        }

        DataTable table = ReadCurrentProfessionalRows();

        DataRow blankRow = table.NewRow();

        blankRow["MemberProID"] = "";
        blankRow["CurrentProfession"] = "";
        blankRow["CompanyName"] = "";
        blankRow["CurrentPosition"] = "";
        blankRow["ProfessionalExperience"] = "";
        blankRow["EmployeeUnEmployeed"] = "";

        // IMPORTANT
        blankRow["ProSnapshot"] = EmptyProSnapshot;

        table.Rows.Add(blankRow);

        BindProfessionalRepeater(table);
    }

    /// <summary>Validates and saves any changed professional rows. Returns false only when
    /// validation fails (caller should stay on this step); with nothing to save it
    /// still returns true so Next can proceed.</summary>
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

            var proObj = new clsmemberProfessionalDetail
            {
                MemberID = ActiveMemberId,
                CompanyID = CurrentCompanyId,
                CurrentProfession = ddlProfession.SelectedValue,
                CompanyName = txtCompanyName.Text.Trim(),
                CurrentPosition = txtCurrentPosition.Text.Trim(),
                ProfessionalExperience = ddlProfessionalExp.SelectedValue,
                EmployeeUnEmployeed = ddlEmployeeStatus.SelectedValue
            };

            bool success;
            if (isNew) success = proObj.InsertMemberProfessionalDet();
            else { proObj.MemberProID = hdnProId.Value; success = proObj.UpdateMemberProfessionalDet(); }

            if (!success)
            {
                toastrError(string.IsNullOrEmpty(proObj.ErrMessage) ? "Failed to save one of the professional records." : proObj.ErrMessage);
                return false;
            }
            savedCount++;
        }

        if (savedCount > 0)
        {
            Session["MemberManageSuccess"] = savedCount == 1 ? "1 professional record saved." : $"{savedCount} professional records saved.";
        }
        else
        {
            Session.Remove("MemberManageSuccess");
        }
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
            modGeneral.PopulateComboBox(ds, ddl, "MemberID", "MemberWithFamilyName", "Select Father Name (member)");
    }

    private static string BuildWifeSnapshot(string wifeName, string familyId, string isFatherMember, string fatherIdOrName,
        string maritalStatus, string dob, string cnic, string cell, string email, string bloodGroup,
        string marriageDate, string deathOn, string graveNumber)
    {
        return string.Join("|", wifeName, familyId, isFatherMember, fatherIdOrName, maritalStatus, dob, cnic, cell, email, bloodGroup, marriageDate, deathOn, graveNumber);
    }

    private static readonly string EmptyWifeSnapshot = BuildWifeSnapshot("", "0", "0", "", "0", "", "", "", "", "0", "", "", "");

    private void BindWifeRepeater(int pendingNewCount)
    {
        var memberObj = new clsmembers { MemberID = ActiveMemberId, CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();
        if (!memberObj.SearchFamilyNameWife(ref ds))
        {
            toastrError(memberObj.ErrMessage);
            return;
        }

        DataTable table = (ds.Tables.Count > 0) ? ds.Tables[0].Copy() : new DataTable();
        foreach (DataColumn col in table.Columns)
        {
            System.Diagnostics.Debug.WriteLine(
                "COLUMN: " + col.ColumnName
            );
        }
        foreach (var col in new[] {
    "memberwifeId",
    "WifeName",
    "FamilyID",
    "WifeFatherName",
    "IsFatherMember",
    "FatherId",
    "MaritalStatus",
    "DOB",
    "CNICNo",
    "CellNo",
    "EmailID",
    "BloodGroupID",
    "MarriageDt",
    "DeathOn",
    "GraveNumber",
    "PicPath"
})
        {
            if (!table.Columns.Contains(col))
                table.Columns.Add(col, typeof(string));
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
        table.Columns.Add("DeathOn");
        table.Columns.Add("GraveNumber");
        table.Columns.Add("PicPath");

        foreach (RepeaterItem item in rptWife.Items)
        {

            HiddenField hdnWifeSnapshot =
    (HiddenField)item.FindControl("hdnWifeSnapshot");

            HiddenField hdnWifeId =
                (HiddenField)item.FindControl("hdnWifeId");

            TextBox txtWifeName =
                (TextBox)item.FindControl("txtWifeName");

            DropDownList ddlWifeFamily =
                (DropDownList)item.FindControl("ddlWifeFamily");

            CheckBox chkFatherIsMember =
                (CheckBox)item.FindControl("chkFatherIsMember");

            DropDownList ddlFatherDetail =
                (DropDownList)item.FindControl("ddlFatherDetail");

            TextBox txtWifeFatherName =
                (TextBox)item.FindControl("txtWifeFatherName");

            DropDownList ddlWifeMaritalStatus =
                (DropDownList)item.FindControl("ddlWifeMaritalStatus");

            TextBox txtWifeDOB =
                (TextBox)item.FindControl("txtWifeDOB");

            TextBox txtWifeCNIC =
                (TextBox)item.FindControl("txtWifeCNIC");

            TextBox txtWifeCell =
                (TextBox)item.FindControl("txtWifeCell");

            TextBox txtWifeEmail =
                (TextBox)item.FindControl("txtWifeEmail");

            DropDownList ddlWifeBloodGroup =
                (DropDownList)item.FindControl("ddlWifeBloodGroup");

            TextBox txtMarriageDate =
                (TextBox)item.FindControl("txtMarriageDate");

            TextBox txtWifeDeathOn =
                (TextBox)item.FindControl("txtWifeDeathOn");

            TextBox txtWifeGraveNumber =
                (TextBox)item.FindControl("txtWifeGraveNumber");

            System.Web.UI.WebControls.Image imgWifePhoto =
                (System.Web.UI.WebControls.Image)item.FindControl("imgMemberWifePhoto");


            DataRow row = table.NewRow();

            row["WifeSnapshot"] =
    hdnWifeSnapshot?.Value ?? "";

            row["memberwifeId"] =
                hdnWifeId?.Value ?? "";

            row["WifeName"] =
                txtWifeName?.Text ?? "";

            row["FamilyID"] =
                ddlWifeFamily?.SelectedValue ?? "0";

            row["WifeFatherName"] =
                txtWifeFatherName?.Text ?? "";

            row["IsFatherMember"] =
                chkFatherIsMember != null && chkFatherIsMember.Checked
                    ? "1"
                    : "0";

            row["FatherId"] =
                chkFatherIsMember != null && chkFatherIsMember.Checked
                    ? ddlFatherDetail?.SelectedValue ?? ""
                    : "";

            row["MaritalStatus"] =
                ddlWifeMaritalStatus?.SelectedValue ?? "0";

            row["DOB"] =
                txtWifeDOB?.Text ?? "";

            row["CNICNo"] =
                txtWifeCNIC?.Text ?? "";

            row["CellNo"] =
                txtWifeCell?.Text ?? "";

            row["EmailID"] =
                txtWifeEmail?.Text ?? "";

            row["BloodGroupID"] =
                ddlWifeBloodGroup?.SelectedValue ?? "0";

            row["MarriageDt"] =
                txtMarriageDate?.Text ?? "";

            row["DeathOn"] =
                txtWifeDeathOn?.Text ?? "";

            row["GraveNumber"] =
                txtWifeGraveNumber?.Text ?? "";

            row["PicPath"] =
                imgWifePhoto?.ImageUrl ?? "";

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

        DataRowView drv = e.Item.DataItem as DataRowView;
        if (drv == null)
            return;

        DataRow row = drv.Row;


        HiddenField hdnWifeId =
    (HiddenField)e.Item.FindControl("hdnWifeId");

        HiddenField hdnWifeSnapshot =
            (HiddenField)e.Item.FindControl("hdnWifeSnapshot");

        var txtWifeName = (TextBox)e.Item.FindControl("txtWifeName");

        var ddlWifeFamily =
            (DropDownList)e.Item.FindControl("ddlWifeFamily");

        var chkFatherIsMember =
            (CheckBox)e.Item.FindControl("chkFatherIsMember");

        var pnlFatherIsMember =
            (Panel)e.Item.FindControl("pnlFatherIsMember");

        var pnlFatherNotMember =
            (Panel)e.Item.FindControl("pnlFatherNotMember");

        var ddlFatherDetail =
            (DropDownList)e.Item.FindControl("ddlFatherDetail");

        var txtWifeFatherName =
            (TextBox)e.Item.FindControl("txtWifeFatherName");

        var ddlWifeMaritalStatus =
            (DropDownList)e.Item.FindControl("ddlWifeMaritalStatus");

        var txtWifeDOB =
            (TextBox)e.Item.FindControl("txtWifeDOB");

        var txtWifeCNIC =
            (TextBox)e.Item.FindControl("txtWifeCNIC");

        var txtWifeCell =
            (TextBox)e.Item.FindControl("txtWifeCell");

        var txtWifeEmail =
            (TextBox)e.Item.FindControl("txtWifeEmail");

        var ddlWifeBloodGroup =
            (DropDownList)e.Item.FindControl("ddlWifeBloodGroup");

        var txtMarriageDate =
            (TextBox)e.Item.FindControl("txtMarriageDate");

        var txtWifeDeathOn =
            (TextBox)e.Item.FindControl("txtWifeDeathOn");

        var txtWifeGraveNumber =
            (TextBox)e.Item.FindControl("txtWifeGraveNumber");


        string wifeId =
    row["memberwifeId"] == DBNull.Value
        ? ""
        : row["memberwifeId"].ToString().Trim();

        string savedSnapshot = "";

        if (row.Table.Columns.Contains("WifeSnapshot") &&
            row["WifeSnapshot"] != DBNull.Value)
        {
            savedSnapshot = row["WifeSnapshot"].ToString();
        }


        string familyId =
            row["FamilyID"] == DBNull.Value
                ? ""
                : row["FamilyID"].ToString().Trim();

        string bloodGroupId =
            row["BloodGroupID"] == DBNull.Value
                ? ""
                : row["BloodGroupID"].ToString().Trim();

        string fatherId =
            row["FatherId"] == DBNull.Value
                ? ""
                : row["FatherId"].ToString().Trim();


        BindWifeFamilyDropdownInto(ddlWifeFamily);

        SelectDropdownValue(ddlWifeFamily, familyId);


        BindWifeBloodGroupDropdownInto(ddlWifeBloodGroup);

        SelectDropdownValue(ddlWifeBloodGroup, bloodGroupId);



        string maritalStatus =
            row["MaritalStatus"] == DBNull.Value
                ? "0"
                : row["MaritalStatus"].ToString().Trim();

        SelectDropdownValue(
            ddlWifeMaritalStatus,
            maritalStatus
        );


        string isFatherMemberValue =
            row["IsFatherMember"] == DBNull.Value
                ? "0"
                : row["IsFatherMember"].ToString().Trim();

        bool isFatherMember =
            isFatherMemberValue == "1" ||
            isFatherMemberValue.Equals("true",
                StringComparison.OrdinalIgnoreCase);


        chkFatherIsMember.Checked = isFatherMember;

        pnlFatherIsMember.Visible = isFatherMember;
        pnlFatherNotMember.Visible = !isFatherMember;



        if (isFatherMember)
        {
            // Family must be selected before loading father list
            if (!string.IsNullOrEmpty(familyId) &&
                familyId != "0")
            {
                BindFatherDetailDropdownInto(
                    ddlFatherDetail,
                    familyId
                );

                // IMPORTANT:
                // Set father AFTER binding dropdown
                SelectDropdownValue(
                    ddlFatherDetail,
                    fatherId
                );
            }
        }
        else
        {
            // Non-member father
            txtWifeFatherName.Text =
                row["WifeFatherName"] == DBNull.Value
                    ? ""
                    : row["WifeFatherName"].ToString();
        }


        string fatherIdOrName = isFatherMember ? ddlFatherDetail.SelectedValue : txtWifeFatherName.Text;

        if (!string.IsNullOrEmpty(wifeId))
        {
            if (!string.IsNullOrEmpty(savedSnapshot))
            {
                hdnWifeSnapshot.Value = savedSnapshot;   // rebind after Add/Remove
            }
            else
            {
                // initial DB bind: controls now hold the DB values
                hdnWifeSnapshot.Value = BuildWifeSnapshot(
                    txtWifeName.Text, ddlWifeFamily.SelectedValue, isFatherMember ? "1" : "0", fatherIdOrName,
                    ddlWifeMaritalStatus.SelectedValue, txtWifeDOB.Text, txtWifeCNIC.Text, txtWifeCell.Text,
                    txtWifeEmail.Text, ddlWifeBloodGroup.SelectedValue, txtMarriageDate.Text,
                    txtWifeDeathOn.Text, txtWifeGraveNumber.Text);
            }
        }
        else
        {
            hdnWifeSnapshot.Value = EmptyWifeSnapshot;
        }

    }

    protected void chkWifeFatherIsMember_CheckedChanged(object sender, EventArgs e)
    {
        var chk = (CheckBox)sender;
        var item = (RepeaterItem)chk.NamingContainer;

        var ddlWifeFamily =
            (DropDownList)item.FindControl("ddlWifeFamily");

        var pnlFatherIsMember =
            (Panel)item.FindControl("pnlFatherIsMember");

        var pnlFatherNotMember =
            (Panel)item.FindControl("pnlFatherNotMember");

        var ddlFatherDetail =
            (DropDownList)item.FindControl("ddlFatherDetail");

        if (chk.Checked &&
            (string.IsNullOrEmpty(ddlWifeFamily.SelectedValue) ||
             ddlWifeFamily.SelectedValue == "0"))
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

            BindFatherDetailDropdownInto(
                ddlFatherDetail,
                ddlWifeFamily.SelectedValue
            );
        }
    }

    protected void rptWife_ItemCommand(
     object sender,
     RepeaterCommandEventArgs e)
    {
        if (e.CommandName == "RemoveWife")
        {
            if (!int.TryParse(
                    e.CommandArgument?.ToString(),
                    out int index))
                return;

            if (index < 0 || index >= rptWife.Items.Count)
                return;

            // Read current values from ALL repeater rows
            DataTable table = ReadCurrentWifeRows();

            // Remove ONLY the clicked unsaved row
            if (index < table.Rows.Count)
            {
                table.Rows.RemoveAt(index);

                // Rebind remaining rows
                BindWifeRepeater(table);
            }

            return;
        }

        if (e.CommandName == "DeleteWife")
        {
            string wifeId = e.CommandArgument?.ToString();

            if (string.IsNullOrWhiteSpace(wifeId))
                return;

            var memberObj = new clsmembers
            {
                MemberWifeID = wifeId,
                CompanyID = CurrentCompanyId
            };

            if (memberObj.DeleteMemberWife())
            {
                toastrSuccess("Wife record deleted.");

                // Reload from database after actual deletion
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

        if (Session["MemberManageSuccess"] != null)
        {
            toastrSuccess(Session["MemberManageSuccess"].ToString());
            Session.Remove("MemberManageSuccess");
        }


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
        blankRow["DeathOn"] = "";
        blankRow["GraveNumber"] = "";
        blankRow["PicPath"] = "";
        blankRow["WifeSnapshot"] = EmptyWifeSnapshot;

        table.Rows.Add(blankRow);

        BindWifeRepeater(table);
    }

    /// <summary>Validates and saves any changed wife rows. Returns false only when
    /// validation fails (caller should stay on this step); with nothing to save it
    /// still returns true so Next can proceed.</summary>
    private bool SaveWife()
    {
        // Pass 1: toggle validators for name/family (skip untouched blanks)
        foreach (RepeaterItem item in rptWife.Items)
        {
            var (isNew, willBeSkipped) = GetWifeRowDirtyState(item);
            var rfvWifeName = (RequiredFieldValidator)item.FindControl("rfvWifeName");
            var rfvWifeFamily = (RequiredFieldValidator)item.FindControl("rfvWifeFamily");
            rfvWifeName.Enabled = !willBeSkipped;
            rfvWifeFamily.Enabled = !willBeSkipped;
        }

        Page.Validate("WifeForm");
        if (!Page.IsValid) return false;

        // Manual cross-field check (father name/member) for rows that will
        // actually be saved - mirrors the original non-repeater form's logic.
        foreach (RepeaterItem item in rptWife.Items)
        {
            var (isNew, willBeSkipped) = GetWifeRowDirtyState(item);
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
            var txtWifeDeathOn = (TextBox)item.FindControl("txtWifeDeathOn");
            var txtWifeGraveNumber = (TextBox)item.FindControl("txtWifeGraveNumber");

            var memberObj = new clsmembers
            {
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
                WifeDeathOn = txtWifeDeathOn.Text,
                GraveNumber = txtWifeGraveNumber.Text.Trim(),
                IsFatherMember = chkFatherIsMember.Checked ? "1" : "0",
                FatherId = chkFatherIsMember.Checked ? NullIfZero(ddlFatherDetail.SelectedValue) : "",
                WifeFatherName = chkFatherIsMember.Checked ? "" : txtWifeFatherName.Text.Trim()
            };

            bool success;
            if (isNew) success = memberObj.InsertWifeDet();
            else { memberObj.MemberWifeID = hdnWifeId.Value; success = memberObj.UpdateWifeDet(); }

            if (!success)
            {
                toastrError(string.IsNullOrEmpty(memberObj.ErrMessage) ? "Failed to save one of the wife records." : memberObj.ErrMessage);
                return false;
            }
            savedCount++;
        }

        if (savedCount > 0)
        {
            Session["MemberManageSuccess"] =
                savedCount == 1
                    ? "1 wife record saved."
                    : $"{savedCount} wife records saved.";
        }
        else
        {
            // No wife changes were made, so remove any old message.
            Session.Remove("MemberManageSuccess");
        }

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
        var txtWifeDeathOn = (TextBox)item.FindControl("txtWifeDeathOn");
        var txtWifeGraveNumber = (TextBox)item.FindControl("txtWifeGraveNumber");

        string fatherIdOrName = chkFatherIsMember.Checked ? ddlFatherDetail.SelectedValue : txtWifeFatherName.Text;
        string current = BuildWifeSnapshot(
            txtWifeName.Text, ddlWifeFamily.SelectedValue, chkFatherIsMember.Checked ? "1" : "0", fatherIdOrName,
            ddlWifeMaritalStatus.SelectedValue, txtWifeDOB.Text, txtWifeCNIC.Text, txtWifeCell.Text, txtWifeEmail.Text,
            ddlWifeBloodGroup.SelectedValue, txtMarriageDate.Text, txtWifeDeathOn.Text, txtWifeGraveNumber.Text);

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

    private void BindMotherDropdownInto(DropDownList ddl)
    {
        var memberObj = new clsmembers { MemberID = ActiveMemberId, CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();
        if (memberObj.SearchFamilyNameWife(ref ds) && ds.Tables.Count > 0)
            modGeneral.PopulateComboBox(ds, ddl, "MemberWifeID", "WifeName", "Select Mother Name");
    }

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

    private static string BuildChildSnapshot(string motherId, string childName, string gender, string dob, string bForm,
        string bloodGroup, string maritalStatus, string isHusbandMember, string husbandId, string deathOn, string graveNumber)
    {
        return string.Join("|", motherId, childName, gender, dob, bForm, bloodGroup, maritalStatus, isHusbandMember, husbandId, deathOn, graveNumber);
    }

    private static readonly string EmptyChildSnapshot = BuildChildSnapshot("0", "", "", "", "", "0", "0", "0", "", "", "");

    private void BindChildRepeater(int pendingNewCount)
    {
        var memberObj = new clsmembers { MemberID = ActiveMemberId, CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();
        if (!memberObj.SearchFamilyChildDet(ref ds))
        {
            toastrError(memberObj.ErrMessage);
            return;
        }

        DataTable table = (ds.Tables.Count > 0) ? ds.Tables[0].Copy() : new DataTable();

        foreach (var col in new[] { "memberChildId", "ChildMemberShipNo", "MemberWifeID", "ChildName", "Gender", "Genders", "DOB",
                                     "BFormNo", "BloodGroupID", "MartialStatus", "IsHusbandMember", "HusbandId", "DeathOn", "GraveNumber", "Age18", "Age","PicPath"})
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
        table.Columns.Add("MemberWifeID");
        table.Columns.Add("ChildName");
        table.Columns.Add("Gender");
        table.Columns.Add("Genders");
        table.Columns.Add("DOB");
        table.Columns.Add("BFormNo");
        table.Columns.Add("BloodGroupID");
        table.Columns.Add("MartialStatus");
        table.Columns.Add("IsHusbandMember");
        table.Columns.Add("HusbandId");
        table.Columns.Add("DeathOn");
        table.Columns.Add("GraveNumber");
        table.Columns.Add("Age18");
        table.Columns.Add("Age");
        table.Columns.Add("PicPath");

        foreach (RepeaterItem item in rptChild.Items)
        {

            HiddenField hdnChildSnapshot =
    (HiddenField)item.FindControl("hdnChildSnapshot");

            HiddenField hdnChildId =
                (HiddenField)item.FindControl("hdnChildId");

            Image imgChildPhoto =
                (Image)item.FindControl("imgMemberChildPhoto");

            DropDownList ddlMotherName =
                (DropDownList)item.FindControl("ddlMotherName");

            TextBox txtChildName =
                (TextBox)item.FindControl("txtChildName");

            DropDownList ddlChildGender =
                (DropDownList)item.FindControl("ddlChildGender");

            TextBox txtChildDOB =
                (TextBox)item.FindControl("txtChildDOB");

            TextBox txtBFormNo =
                (TextBox)item.FindControl("txtBFormNo");

            DropDownList ddlChildBloodGroup =
                (DropDownList)item.FindControl("ddlChildBloodGroup");

            DropDownList ddlChildMaritalStatus =
                (DropDownList)item.FindControl("ddlChildMaritalStatus");

            CheckBox chkHusbandIsMember =
                (CheckBox)item.FindControl("chkHusbandIsMember");

            DropDownList ddlHusbandDetail =
                (DropDownList)item.FindControl("ddlHusbandDetail");

            TextBox txtChildDeathOn =
                (TextBox)item.FindControl("txtChildDeathOn");

            TextBox txtChildGraveNumber =
                (TextBox)item.FindControl("txtChildGraveNumber");


            DataRow row = table.NewRow();

            row["ChildSnapshot"] =
    hdnChildSnapshot?.Value ?? "";

            row["memberChildId"] =
                hdnChildId?.Value ?? "";

            row["ChildMemberShipNo"] = "";

            row["MemberWifeID"] =
                ddlMotherName?.SelectedValue ?? "0";

            row["ChildName"] =
                txtChildName?.Text ?? "";

            row["Gender"] =
                ddlChildGender?.SelectedValue ?? "";

            row["Genders"] =
                ddlChildGender?.SelectedValue == "1"
                    ? "Female"
                    : ddlChildGender?.SelectedValue == "0"
                        ? "Male"
                        : "";

            row["DOB"] =
                txtChildDOB?.Text ?? "";

            row["BFormNo"] =
                txtBFormNo?.Text ?? "";

            row["BloodGroupID"] =
                ddlChildBloodGroup?.SelectedValue ?? "0";

            row["MartialStatus"] =
                ddlChildMaritalStatus?.SelectedValue ?? "0";

            row["IsHusbandMember"] =
                chkHusbandIsMember != null &&
                chkHusbandIsMember.Checked
                    ? "1"
                    : "0";

            row["HusbandId"] =
                chkHusbandIsMember != null &&
                chkHusbandIsMember.Checked
                    ? ddlHusbandDetail?.SelectedValue ?? ""
                    : "";

            row["DeathOn"] =
                txtChildDeathOn?.Text ?? "";

            row["GraveNumber"] =
                txtChildGraveNumber?.Text ?? "";

            row["Age18"] = "0";
            row["Age"] = "";

            // rptChild_ItemDataBound always prepends "~/Admin/" to whatever
            // is in this column, so round-trip only the bare relative path
            // it stores in the database - not the already-resolved ImageUrl
            // (which would otherwise get prefixed a second time next bind).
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
        if (e.Item.ItemType != ListItemType.Item &&
            e.Item.ItemType != ListItemType.AlternatingItem)
            return;

        DataRowView drv = e.Item.DataItem as DataRowView;
        if (drv == null)
            return;

        DataRow row = drv.Row;

        var imgMemberChildPhoto =
            (Image)e.Item.FindControl("imgMemberChildPhoto");

        var ddlMotherName =
            (DropDownList)e.Item.FindControl("ddlMotherName");

        var txtChildName =
            (TextBox)e.Item.FindControl("txtChildName");

        var ddlChildGender =
            (DropDownList)e.Item.FindControl("ddlChildGender");

        var txtChildDOB =
            (TextBox)e.Item.FindControl("txtChildDOB");

        var txtBFormNo =
            (TextBox)e.Item.FindControl("txtBFormNo");

        var ddlChildBloodGroup =
            (DropDownList)e.Item.FindControl("ddlChildBloodGroup");

        var ddlChildMaritalStatus =
            (DropDownList)e.Item.FindControl("ddlChildMaritalStatus");

        var husbandCheckbox =
            e.Item.FindControl("husbandCheckbox")
            as System.Web.UI.HtmlControls.HtmlGenericControl;

        var chkHusbandIsMember =
            (CheckBox)e.Item.FindControl("chkHusbandIsMember");

        var pnlHusbandIsMember =
            (Panel)e.Item.FindControl("pnlHusbandIsMember");

        var ddlHusbandDetail =
            (DropDownList)e.Item.FindControl("ddlHusbandDetail");

        var txtChildDeathOn =
            (TextBox)e.Item.FindControl("txtChildDeathOn");

        var txtChildGraveNumber =
            (TextBox)e.Item.FindControl("txtChildGraveNumber");

        var hdnChildSnapshot =
            (HiddenField)e.Item.FindControl("hdnChildSnapshot");

        var hdnChildId =
            (HiddenField)e.Item.FindControl("hdnChildId");

        var btnMakeMember =
            (LinkButton)e.Item.FindControl("btnMakeMember");

        var btnLinkMember =
            (LinkButton)e.Item.FindControl("btnLinkMember");


        // ---------------------------------------------------------
        // Bind dropdowns
        // ---------------------------------------------------------

        BindMotherDropdownInto(ddlMotherName);
        BindChildBloodGroupDropdownInto(ddlChildBloodGroup);
        BindHusbandDetailDropdownInto(ddlHusbandDetail);


        SetDropdownIfExists(
            ddlMotherName,
            row["memberwifeId"].ToString()
        );

        SetDropdownIfExists(
            ddlChildGender,
            row["Genders"].ToString() == "Male"
                ? "0"
                : (row["Genders"].ToString() == "Female"
                    ? "1"
                    : "")
        );

        SetDropdownIfExists(
            ddlChildBloodGroup,
            row["BloodGroupID"].ToString()
        );

        SetDropdownIfExists(
            ddlChildMaritalStatus,
            row["MartialStatus"].ToString()
        );


        // ---------------------------------------------------------
        // Child ID
        // ---------------------------------------------------------

        string childId =
            row["memberchildId"] == DBNull.Value
                ? ""
                : row["memberchildId"].ToString().Trim();

        if (hdnChildId != null)
            hdnChildId.Value = childId;


        // ---------------------------------------------------------
        // Saved / Original Snapshot
        // ---------------------------------------------------------

        string savedSnapshot = "";

        bool hasSnapshotColumn =
            row.Table.Columns.Contains("ChildSnapshot");

        if (hasSnapshotColumn &&
            row["ChildSnapshot"] != DBNull.Value)
        {
            savedSnapshot =
                row["ChildSnapshot"].ToString();
        }


        // ---------------------------------------------------------
        // Gender
        // ---------------------------------------------------------

        string gender =
            row["Genders"] == DBNull.Value
                ? ""
                : row["Genders"].ToString();

        bool isFemale =
            gender.Equals(
                "Female",
                StringComparison.OrdinalIgnoreCase
            );


        if (husbandCheckbox != null)
            husbandCheckbox.Visible = isFemale;


        // ---------------------------------------------------------
        // Photo
        // ---------------------------------------------------------

        string picPath =
            row["PicPath"] == DBNull.Value
                ? ""
                : row["PicPath"].ToString().Trim();

        imgMemberChildPhoto.ImageUrl =
            modGeneral.ResolveAdminPicPath(picPath)
            ?? "~/Images/avatar.jpg";


        // ---------------------------------------------------------
        // Husband
        // ---------------------------------------------------------

        bool isHusbandMember = false;

        if (row["IsHusbandMember"] != DBNull.Value)
        {
            string value =
                row["IsHusbandMember"]
                    .ToString()
                    .Trim();

            isHusbandMember =
                value == "1" ||
                value.Equals(
                    "true",
                    StringComparison.OrdinalIgnoreCase
                );
        }


        chkHusbandIsMember.Checked =
            isHusbandMember;

        pnlHusbandIsMember.Visible =
            isHusbandMember;


        if (isHusbandMember)
        {
            SetDropdownIfExists(
                ddlHusbandDetail,
                row["HusbandId"].ToString()
            );
        }


        // ---------------------------------------------------------
        // Make Member / Link Member eligibility
        // ---------------------------------------------------------

        string childMembershipNo =
            row["ChildMemberShipNo"].ToString();

        int age18 = 0;

        int.TryParse(
            row["Age18"].ToString(),
            out age18
        );

        bool alreadyMember =
            !string.IsNullOrEmpty(childMembershipNo);

        bool eligible =
            !string.IsNullOrEmpty(childId) &&
            gender.Equals(
                "Male",
                StringComparison.OrdinalIgnoreCase
            ) &&
            age18 >= 18 &&
            !alreadyMember;

        btnMakeMember.Visible = eligible;
        btnLinkMember.Visible = eligible;


        // =========================================================
        // IMPORTANT
        //
        // Build the snapshot from the currently loaded values.
        // This is used ONLY when we don't already have an
        // original ChildSnapshot.
        // =========================================================

        string husbandIdOrEmpty =
            isHusbandMember
                ? ddlHusbandDetail.SelectedValue
                : "";

        string currentDbSnapshot =
            BuildChildSnapshot(
                ddlMotherName.SelectedValue,
                txtChildName.Text,
                ddlChildGender.SelectedValue,
                txtChildDOB.Text,
                txtBFormNo.Text,
                ddlChildBloodGroup.SelectedValue,
                ddlChildMaritalStatus.SelectedValue,
                isHusbandMember ? "1" : "0",
                husbandIdOrEmpty,
                txtChildDeathOn.Text,
                txtChildGraveNumber.Text
            );


        // =========================================================
        // PRESERVE ORIGINAL SNAPSHOT
        // =========================================================

        if (!string.IsNullOrEmpty(childId))
        {
            if (!string.IsNullOrEmpty(savedSnapshot))
            {
                // Rebind after Add/Remove:
                // KEEP ORIGINAL DB SNAPSHOT.
                hdnChildSnapshot.Value =
                    savedSnapshot;
            }
            else
            {
                // Initial DB bind:
                // Current controls contain the actual DB values.
                hdnChildSnapshot.Value =
                    currentDbSnapshot;
            }
        }
        else
        {
            // New blank child row
            hdnChildSnapshot.Value =
                EmptyChildSnapshot;
        }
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

        var pnlHusbandIsMember =
            (Panel)item.FindControl("pnlHusbandIsMember");

        var ddlHusbandDetail =
            (DropDownList)item.FindControl("ddlHusbandDetail");

        pnlHusbandIsMember.Visible = chk.Checked;

        if (!chk.Checked)
        {
            ddlHusbandDetail.ClearSelection();
            ddlHusbandDetail.SelectedIndex = 0;
        }
    }

    protected void rptChild_ItemCommand(
     object sender,
     RepeaterCommandEventArgs e)
    {

        if (e.CommandName == "RemoveChild")
        {
            if (!int.TryParse(
                    e.CommandArgument?.ToString(),
                    out int index))
                return;

            if (index < 0 || index >= rptChild.Items.Count)
                return;

            // Read current values from all rows
            DataTable table = ReadCurrentChildRows();

            // Remove ONLY clicked row
            if (index < table.Rows.Count)
            {
                table.Rows.RemoveAt(index);

                // Rebind remaining rows
                BindChildRepeater(table);
            }

            return;
        }

        if (e.CommandName == "DeleteChild")
        {
            string childId = e.CommandArgument?.ToString();

            if (string.IsNullOrWhiteSpace(childId))
                return;

            var delObj = new clsmembers
            {
                MemberChildID = childId,
                CompanyID = CurrentCompanyId
            };

            if (delObj.DeleteChildDet())
            {
                toastrSuccess("Record deleted.");

                // Reload saved records from database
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

            return;
        }

        if (e.CommandName == "MakeMember")
        {
            string childId = e.CommandArgument?.ToString();

            if (string.IsNullOrWhiteSpace(childId))
                return;

            MakeMember(childId);
            return;
        }

        if (e.CommandName == "OpenLinkMember")
        {
            string childId = e.CommandArgument?.ToString();

            if (string.IsNullOrWhiteSpace(childId))
                return;

            OpenLinkMemberModal(childId);
            return;
        }
    }

    protected void btnAddChild_Click(object sender, EventArgs e)
    {
        if (Session["MemberManageSuccess"] != null)
        {
            toastrSuccess(Session["MemberManageSuccess"].ToString());
            Session.Remove("MemberManageSuccess");
        }

        DataTable table = ReadCurrentChildRows();

        // Add one new blank wife row
        DataRow blankRow = table.NewRow();

        blankRow["memberChildId"] = "";
        blankRow["ChildMemberShipNo"] = "";
        blankRow["MemberWifeID"] = "0";
        blankRow["ChildName"] = "";
        blankRow["Gender"] = "";
        blankRow["Genders"] = "";
        blankRow["DOB"] = "";
        blankRow["BFormNo"] = "";
        blankRow["BloodGroupID"] = "0";
        blankRow["MartialStatus"] = "0";
        blankRow["IsHusbandMember"] = "0";
        blankRow["HusbandId"] = "";
        blankRow["DeathOn"] = "";
        blankRow["GraveNumber"] = "";
        blankRow["Age18"] = "0";
        blankRow["Age"] = "";

        blankRow["ChildSnapshot"] = EmptyChildSnapshot;

        table.Rows.Add(blankRow);

        BindChildRepeater(table);
    }
    /// <summary>Validates and saves any changed child rows (and photos). Returns false only
    /// when validation fails (caller should stay on this step); with nothing to save it
    /// still returns true so Finish can proceed.</summary>
    private bool SaveChild()
    {
        foreach (RepeaterItem item in rptChild.Items)
        {
            var (isNew, willBeSkipped) = GetChildRowDirtyState(item);
            var rfvChildName = (RequiredFieldValidator)item.FindControl("rfvChildName");
            var rfvChildGender = (RequiredFieldValidator)item.FindControl("rfvChildGender");
            var rfvChildDOB = (RequiredFieldValidator)item.FindControl("rfvChildDOB");
            rfvChildName.Enabled = !willBeSkipped;
            rfvChildGender.Enabled = !willBeSkipped;
            rfvChildDOB.Enabled = !willBeSkipped;
        }

        Page.Validate("ChildForm");
        if (!Page.IsValid) return false;

        foreach (RepeaterItem item in rptChild.Items)
        {
            var (isNew, willBeSkipped) = GetChildRowDirtyState(item);
            if (willBeSkipped) continue;

            var chkHusbandIsMember = (CheckBox)item.FindControl("chkHusbandIsMember");
            var ddlHusbandDetail = (DropDownList)item.FindControl("ddlHusbandDetail");

            if (chkHusbandIsMember.Checked && (string.IsNullOrEmpty(ddlHusbandDetail.SelectedValue) || ddlHusbandDetail.SelectedValue == "0"))
            {
                toastrError("Please select the Husband from the member list for one of the child records, or uncheck 'Husband is a member too'.");
                return false;
            }
        }

        int savedCount = 0;
        foreach (RepeaterItem item in rptChild.Items)
        {
            var (isNew, willBeSkipped) = GetChildRowDirtyState(item);

            var fuChildPhoto =
                (FileUpload)item.FindControl("fuChildPhoto");

            bool photoChangedForRow =
                fuChildPhoto != null && fuChildPhoto.HasFile;

            bool dataChangedForRow = !willBeSkipped;

            // Nothing changed for this row
            if (!dataChangedForRow && !photoChangedForRow)
                continue;

            var hdnChildId =
                (HiddenField)item.FindControl("hdnChildId");

            var ddlMotherName =
                (DropDownList)item.FindControl("ddlMotherName");

            var txtChildName =
                (TextBox)item.FindControl("txtChildName");

            var ddlChildGender =
                (DropDownList)item.FindControl("ddlChildGender");

            var txtChildDOB =
                (TextBox)item.FindControl("txtChildDOB");

            var txtBFormNo =
                (TextBox)item.FindControl("txtBFormNo");

            var ddlChildBloodGroup =
                (DropDownList)item.FindControl("ddlChildBloodGroup");

            var ddlChildMaritalStatus =
                (DropDownList)item.FindControl("ddlChildMaritalStatus");

            var chkHusbandIsMember =
                (CheckBox)item.FindControl("chkHusbandIsMember");

            var ddlHusbandDetail =
                (DropDownList)item.FindControl("ddlHusbandDetail");

            var txtChildDeathOn =
                (TextBox)item.FindControl("txtChildDeathOn");

            var txtChildGraveNumber =
                (TextBox)item.FindControl("txtChildGraveNumber");


            string childId = hdnChildId.Value;


            // -----------------------------
            // Save child data ONLY if changed
            // -----------------------------

            if (dataChangedForRow)
            {
                var memberObj = new clsmembers
                {
                    MemberID = ActiveMemberId,
                    CompanyID = CurrentCompanyId,

                    ChildName = txtChildName.Text.Trim(),
                    ChildGender = ddlChildGender.SelectedValue,
                    ChildDOB = ToShortDateDisplay(txtChildDOB.Text),
                    BFormNo = txtBFormNo.Text.Trim(),

                    MemberWifeID =
                        NullIfZero(ddlMotherName.SelectedValue),

                    ChildBloodGroupID =
                        NullIfZero(ddlChildBloodGroup.SelectedValue),

                    MartialStatus =
                        ddlChildMaritalStatus.SelectedValue,

                    ChildDeathOn =
                        txtChildDeathOn.Text,

                    GraveNumber =
                        txtChildGraveNumber.Text.Trim(),

                    IsHusbandMember =
                        chkHusbandIsMember.Checked ? "1" : "0",

                    HusbandId =
                        chkHusbandIsMember.Checked
                            ? NullIfZero(ddlHusbandDetail.SelectedValue)
                            : ""
                };


                bool success;

                if (isNew)
                {
                    success = memberObj.InsertChildDet();

                    if (success)
                        childId = memberObj.MemberChildID;
                }
                else
                {
                    memberObj.MemberChildID = childId;

                    success = memberObj.UpdateChildDet();
                }


                if (!success)
                {
                    toastrError(
                        string.IsNullOrEmpty(memberObj.ErrMessage)
                            ? "Failed to save one of the child records."
                            : memberObj.ErrMessage
                    );

                    return false;
                }
            }


            // -----------------------------
            // Save photo if selected
            // -----------------------------

            if (photoChangedForRow)
            {
                // New child must have been inserted first
                if (string.IsNullOrEmpty(childId))
                {
                    toastrError("Child record must be saved before uploading the photo.");
                    return false;
                }

                string picPath =
                    SaveMemberChildPhoto(
                        fuChildPhoto,
                        childId
                    );

                if (string.IsNullOrEmpty(picPath))
                    return false;


                var pic = new clsmembers
                {
                    MemberChildID = childId,
                    PicPath = picPath
                };


                if (!pic.UpdateMemberChildPic())
                {
                    toastrError(
                        string.IsNullOrEmpty(pic.ErrMessage)
                            ? "Child photo could not be saved."
                            : pic.ErrMessage
                    );

                    return false;
                }
            }


            savedCount++;
        }

        if (savedCount > 0)
        {
            Session["MemberManageSuccess"] =
                savedCount == 1
                    ? "1 child record saved successfully."
                    : $"{savedCount} child records saved successfully.";
        }

        return true;
    }

    private bool HasChildPhotoChanges()
    {
        foreach (RepeaterItem item in rptChild.Items)
        {
            FileUpload fuChildPhoto =
                item.FindControl("fuChildPhoto") as FileUpload;

            if (fuChildPhoto != null && fuChildPhoto.HasFile)
                return true;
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

        string physicalPath =
            System.IO.Path.Combine(physicalFolder, fileName);

        upload.SaveAs(physicalPath);

        return "~/Admin/Documents/MemberChildImages/" + childId + "/" + fileName;
    }

    private (bool isNew, bool willBeSkipped) GetChildRowDirtyState(RepeaterItem item)
    {
        var hdnChildId = (HiddenField)item.FindControl("hdnChildId");
        var hdnChildSnapshot = (HiddenField)item.FindControl("hdnChildSnapshot");
        var ddlMotherName = (DropDownList)item.FindControl("ddlMotherName");
        var txtChildName = (TextBox)item.FindControl("txtChildName");
        var ddlChildGender = (DropDownList)item.FindControl("ddlChildGender");
        var txtChildDOB = (TextBox)item.FindControl("txtChildDOB");
        var txtBFormNo = (TextBox)item.FindControl("txtBFormNo");
        var ddlChildBloodGroup = (DropDownList)item.FindControl("ddlChildBloodGroup");
        var ddlChildMaritalStatus = (DropDownList)item.FindControl("ddlChildMaritalStatus");
        var chkHusbandIsMember = (CheckBox)item.FindControl("chkHusbandIsMember");
        var ddlHusbandDetail = (DropDownList)item.FindControl("ddlHusbandDetail");
        var txtChildDeathOn = (TextBox)item.FindControl("txtChildDeathOn");
        var txtChildGraveNumber = (TextBox)item.FindControl("txtChildGraveNumber");

        string husbandIdOrEmpty = chkHusbandIsMember.Checked ? ddlHusbandDetail.SelectedValue : "";
        string current = BuildChildSnapshot(
            ddlMotherName.SelectedValue, txtChildName.Text, ddlChildGender.SelectedValue, txtChildDOB.Text, txtBFormNo.Text,
            ddlChildBloodGroup.SelectedValue, ddlChildMaritalStatus.SelectedValue, chkHusbandIsMember.Checked ? "1" : "0", husbandIdOrEmpty,
            txtChildDeathOn.Text, txtChildGraveNumber.Text);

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

    private void MakeMember(string childId)
    {
        var parentObj = new clsmembers { MemberID = ActiveMemberId, CompanyID = CurrentCompanyId };
        if (!parentObj.LoadMemberMst())
        {
            toastrError(parentObj.ErrMessage);
            return;
        }

        var childObj = new clsmembers
        {
            MemberID = ActiveMemberId,
            MemberChildID = childId,
            CompanyID = CurrentCompanyId,
            FamilyID = parentObj.FamilyID,
            DughterOfJamat = parentObj.DughterOfJamat,
            Status = "0",
            MartialStatus = parentObj.MartialStatus,
            TransDate = DateTime.Now.ToString(modGeneral.SHORTDATEFORMATDISPLAY)
        };

        if (childObj.MakeMember())
        {
            toastrSuccess("Member created successfully for this child.");
            BindChildRepeater(pendingNewCount: 0);
        }
        else
        {
            toastrError(string.IsNullOrEmpty(childObj.ErrMessage) ? "Failed to make member." : childObj.ErrMessage);
        }
    }

    private void OpenLinkMemberModal(string childId)
    {
        hdnLinkChildId.Value = childId;

        var memberObj = new clsmembers { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        if (memberObj.LoadMemberIDDataSet(ref ds) && ds.Tables.Count > 0)
            modGeneral.PopulateComboBox(ds, ddlLinkMemberNo, "MemberID", "MemberWithFamilyName", "Select Member");

        System.Web.UI.ScriptManager.RegisterStartupScript(
            this, GetType(), "showLinkMember_" + Guid.NewGuid(), "showLinkMemberModal();", true);
    }

    protected void btnConfirmLink_Click(object sender, EventArgs e)
    {
        if (ddlLinkMemberNo.SelectedValue == "0")
        {
            toastrError("Please select a member to link.");
            return;
        }

        var childObj = new clsmembers
        {
            MemberID = ActiveMemberId,
            MemberChildID = hdnLinkChildId.Value,
            CompanyID = CurrentCompanyId,
            SonMemberShipID = ddlLinkMemberNo.SelectedValue,
            TransDate = DateTime.Now.ToString(modGeneral.SHORTDATEFORMATDISPLAY)
        };

        if (childObj.LinkMember())
        {
            toastrSuccess("Member linked successfully.");
            BindChildRepeater(pendingNewCount: 0);
        }
        else
        {
            toastrError(string.IsNullOrEmpty(childObj.ErrMessage) ? "Failed to link member." : childObj.ErrMessage);
        }
    }

    private MemberPdfData GetMemberPdfData()
    {
        if (string.IsNullOrWhiteSpace(ActiveMemberId))
            throw new Exception("Member ID is missing.");


        var memberObj = new clsmembers
        {
            MemberID = ActiveMemberId,
            CompanyID = CurrentCompanyId
        };

        if (!memberObj.LoadMemberMst())
            throw new Exception("Unable to load member information.");


        MemberPdfData pdfData = new MemberPdfData();

        pdfData.PicPath =
    memberObj.PicPath;

        pdfData.MemberId =
            memberObj.MemberID;

        pdfData.MembershipNo =
            memberObj.MemberShipNo;

        pdfData.MembershipDate =
            ToHtmlDateValue(memberObj.MemberShipDt);

        pdfData.MemberType =
            MemberPdfHelper.ResolveMemberType(memberObj.DughterOfJamat);

        pdfData.MemberName =
            (memberObj.Title + " " + memberObj.MemberName).Trim();

        pdfData.FatherName =
            memberObj.MemberFatherName;

        pdfData.CNIC =
            memberObj.CNICNo;

        pdfData.CellNo =
            memberObj.CellNo;

        pdfData.DOB =
            ToHtmlDateValue(memberObj.DOB);

        pdfData.Gender =
            memberObj.Gender == "0" ? "Male" : "Female";

        pdfData.Email =
            memberObj.EmailID;

        pdfData.BloodGroup =
            MemberPdfHelper.ResolveBloodGroup(memberObj.BloodGroupID);

        pdfData.Family =
            MemberPdfHelper.ResolveFamilyName(memberObj.FamilyID, CurrentCompanyId);

        pdfData.MaritalStatus =
            memberObj.MartialStatus == "1"
                ? "Married"
                : "Single";

        pdfData.Status =
            memberObj.Status;

        pdfData.Country =
            MemberPdfHelper.ResolveCountryName(memberObj.FromCountryID);

        pdfData.City =
           MemberPdfHelper.ResolveCityName(
                memberObj.FromCountryID,
                memberObj.FromCityID
            );

        pdfData.Address =
            memberObj.PostalAddress;


        var eduObj = new clsmembers
        {
            MemberID = ActiveMemberId,
            CompanyID = CurrentCompanyId
        };

        DataSet eduDs = new DataSet();

        if (eduObj.LoadEducationDetDataSet(ref eduDs) &&
            eduDs.Tables.Count > 0)
        {
            pdfData.Education = eduDs.Tables[0];
        }


        var professionalObj = new clsmembers
        {
            MemberID = ActiveMemberId,
            CompanyID = CurrentCompanyId
        };

        DataSet professionalDs = new DataSet();

        if (professionalObj.LoadProfessionalDetDataSet(
            ref professionalDs) &&
            professionalDs.Tables.Count > 0)
        {
            pdfData.Professional = professionalDs.Tables[0];
        }

        var wifeObj = new clsmembers
        {
            MemberID = ActiveMemberId,
            CompanyID = CurrentCompanyId
        };  

        DataSet wifeDs = new DataSet();


        if (wifeObj.LoadWifeDetDataSet(ref wifeDs) &&
            wifeDs.Tables.Count > 0)
        {
            pdfData.Wife = wifeDs.Tables[0];
        }

        var childObj = new clsmembers
        {
            MemberID = ActiveMemberId,
            CompanyID = CurrentCompanyId
        };

        DataSet childDs = new DataSet();


        if (childObj.LoadChildDetDataSet(ref childDs) &&
            childDs.Tables.Count > 0)
        {
            pdfData.Children = childDs.Tables[0];
        }


        return pdfData;
    }

    protected void btnDownloadMemberPdf_Click(object sender, EventArgs e)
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

            string fileNamePart = System.Text.RegularExpressions.Regex.Replace(
                string.IsNullOrWhiteSpace(pdfData.MembershipNo) ? ActiveMemberId : pdfData.MembershipNo,
                "[^A-Za-z0-9_-]", "");

            Response.AddHeader(
                "Content-Disposition",
                "attachment; filename=" + fileNamePart + ".pdf"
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

    // ---- Shared helpers ----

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
