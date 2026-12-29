using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
using static iTextSharp.text.pdf.AcroFields;

/// <summary>
/// Public self-registration wizard. Unlike MemberManage.aspx, nothing is
/// written to the database until btnSubmit_Click on Step 5 - Steps 1-4 hold
/// everything purely in ordinary control ViewState (Next/Back are pure
/// client-side JS, no postback at all). Every insert here goes through
/// clsMemberRegistrationTemp's *_reg methods, landing in the staging (_temp)
/// tables as a pending, unapproved registration.
/// </summary>
public partial class RegisterMember : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString() ?? "1";

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            BindBloodGroupDropdown();
            BindFamilyDropdown(ddlFamily);
            BindFromCountryDropdown();
            BindReferenceDropdown();
            BindMemberTypeDropdown();
            BindEducationRepeater(NewEducationTable());
            BindProfessionalRepeater(NewProfessionalTable());

   
            BindWifeRepeater(NewWifeTable());
            BindChildRepeater(NewChildTable());


            ToggleMaritalFields();
        }
    }


    protected void ddlMaritalStatus_SelectedIndexChanged(object sender, EventArgs e)
    {
        ToggleMaritalFields();
    }

    private void ToggleMaritalFields()
    {
        var trackitem = new List<System.Web.UI.HtmlControls.HtmlGenericControl> { trackItem4, trackItem5 };

        if (ddlMaritalStatus.SelectedValue == "0") 
        {
            foreach (var trackitems in trackitem)
            {
                trackitems.Visible = false;
            }
            submission.Visible = true;
            ProDiv.Visible = false;
        }
        else 
        {
            foreach (var trackitems in trackitem)
            {
                trackitems.Visible = true; 
            }
            submission.Visible = false;
            ProDiv.Visible = true;

            BindWifeRepeater(NewWifeTable());
            BindChildRepeater(NewChildTable());
        }
    }

    protected void btnNextPersonal_Click(object sender, EventArgs e)
    {
        Page.Validate("RegForm");

        if (!Page.IsValid)
            return;

        clsMemberRegistrationTemp member = new clsMemberRegistrationTemp();

        member.CNICNo = txtCNICNo.Text.Trim();

        if (member.CheckMemberCNIC())
        {
            toastrError("This CNIC is already registered.");
            return;
        }

        if (!string.IsNullOrEmpty(member.ErrMessage))
        {
            toastrError(member.ErrMessage);
            return;
        }

        ScriptManager.RegisterStartupScript(
            upNextPersonal,
            upNextPersonal.GetType(),
            "NextStep",
            "goToStep(2);",
            true
        );
    }

    // ================================================================
    //  LOOKUP DROPDOWNS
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

    private void BindBloodGroupDropdown()
    {
        var memberObj = new clsmembers();
        DataSet ds = new DataSet();
        if (memberObj.SearchBloodGroup(ref ds))
            modGeneral.PopulateComboBox(ds, ddlBloodGroup, "BloodGroupID", "BloodGroup", "Select Blood Group");
    }

    private void BindFamilyDropdown(DropDownList ddl)
    {
        var memberObj = new clsmembers { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();
        if (memberObj.SearchFamilyName(ref ds))
            modGeneral.PopulateComboBox(ds, ddl, "FamilyID", "FamilyName", "Select Family Name");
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
        ddlFromCity.Items.Clear();

        if (string.IsNullOrEmpty(countryId) || countryId == "0")
        {
            ddlFromCity.Items.Add(new ListItem("Select", ""));
            return;
        }

        var surveyObj = new clsmemberSurveyAndContact
        {
            CountryID = countryId
        };

        DataSet ds = new DataSet();

        if (surveyObj.LoadCity(ref ds))
        {
            modGeneral.PopulateComboBoxDash(
                ds,
                ddlFromCity,
                "CityId",
                "CityName",
                "Select"
            );
        }
    }

    protected void ddlFromCountry_SelectedIndexChanged(object sender, EventArgs e)
    {
        string countryId = ddlFromCountry.SelectedValue;

        if (string.IsNullOrEmpty(countryId) || countryId == "0")
        {
            ddlFromCity.Items.Clear();
            ddlFromCity.Items.Add(new ListItem("Select", ""));
            return;
        }

        BindFromCityDropdown(countryId);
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


    /// <summary>
    /// Reference = an existing member vouching for the registrant. Lists
    /// real members by MemberID/name, same shape as MemberManage's
    /// Father-Detail-style member pickers.
    /// </summary>
    private void BindReferenceDropdown()
    {
        var memberObj = new clsmembers { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();
        if (memberObj.LoadMemberDropDown(ref ds) && ds.Tables.Count > 0)
            modGeneral.PopulateComboBox(ds, ddlReference, "MemberID", "MemberWithFamilyName", "Select Reference");
    }

    private static void SetDropdownIfExists(DropDownList ddl, string value)
    {
        if (string.IsNullOrEmpty(value)) return;
        var item = ddl.Items.FindByValue(value);
        if (item != null) ddl.SelectedValue = value;
    }



    private static string NullIfEmpty(string val) => string.IsNullOrEmpty(val) || val == "0" ? "" : val;

    private static string ToShortDateDisplay(string htmlDateValue)
    {
        if (string.IsNullOrEmpty(htmlDateValue)) return "";
        return DateTime.TryParseExact(htmlDateValue, "dd-MM-yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt)
            ? dt.ToString("dd-MM-yyyy") : htmlDateValue;
    }

    // ================================================================
    //  EDUCATION REPEATER - no per-row Save, purely in-memory until Submit
    // ================================================================

    private DataTable NewEducationTable()
    {
        var table = new DataTable();
        foreach (var col in new[] { "HQID", "HQSPId", "DegreeTitle", "DegreeCompleteInYear", "Description" })
            table.Columns.Add(col, typeof(string));
        return table;
    }
    /// <summary>
    /// Reads whatever is CURRENTLY typed/selected in every rendered
    /// education row - called before any Add/Delete rebind, so nothing the
    /// user already entered in other rows gets lost.
    /// </summary>
    private DataTable ReadCurrentEducationRows()
    {
        var table = NewEducationTable();

        foreach (RepeaterItem item in rptEducation.Items)
        {
            var ddlHighestQualification =
                (DropDownList)item.FindControl("ddlHighestQualification");

            var ddlAreaOfSpecialization =
                (DropDownList)item.FindControl("ddlAreaOfSpecialization");

            var txtDegreeTitle = (TextBox)item.FindControl("txtDegreeTitle");
            var txtCompletionYear = (TextBox)item.FindControl("txtCompletionYear");
            var txtEduDescription = (TextBox)item.FindControl("txtEduDescription");

            var row = table.NewRow();

            row["HQID"] =
                ddlHighestQualification?.SelectedValue ?? "";

            row["HQSPId"] =
                ddlAreaOfSpecialization?.SelectedValue ?? "";

            row["DegreeTitle"] = txtDegreeTitle?.Text.Trim() ?? "";
            row["DegreeCompleteInYear"] = txtCompletionYear?.Text.Trim() ?? "";
            row["Description"] = txtEduDescription?.Text.Trim() ?? "";

            //row["OtherCertifications"] =
            //    txtOtherCertifications?.Text.Trim() ?? "";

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


    protected void ddlHighestQualification_SelectedIndexChanged(
        object sender,
        EventArgs e)
    {
        var ddlHighestQualification = (DropDownList)sender;

        var item =
            (RepeaterItem)ddlHighestQualification.NamingContainer;

        var ddlAreaOfSpecialization =
            (DropDownList)item.FindControl("ddlAreaOfSpecialization");

        string hqid = ddlHighestQualification.SelectedValue;

        if (string.IsNullOrEmpty(hqid) || hqid == "0")
        {
            ddlAreaOfSpecialization.Items.Clear();

            ddlAreaOfSpecialization.Items.Add(
                new ListItem(
                    "Select Area of Specialization",
                    ""
                )
            );

            upEducation.Update();

            return;
        }

        BindAreaOfSpecializationDropdown(
            ddlAreaOfSpecialization,
            hqid
        );

        upEducation.Update();
    }
    private void BindAreaOfSpecializationDropdown(
    DropDownList ddl,
    string hqid)
{
    ddl.Items.Clear();

    if (string.IsNullOrEmpty(hqid) || hqid == "0")
    {
        ddl.Items.Add(
            new ListItem("Select Area of Specialization", "")
        );

        return;
    }

    var educationObj = new clsmemberEducationDetail
    {
        HQID = hqid
    };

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

    private void BindEducationRepeater(DataTable table)
    {
        rptEducation.DataSource = table;
        rptEducation.DataBind();

        foreach (RepeaterItem item in rptEducation.Items)
        {
            var row = table.Rows[item.ItemIndex];

            var ddlHighestQualification =
                (DropDownList)item.FindControl("ddlHighestQualification");

            var ddlAreaOfSpecialization =
                (DropDownList)item.FindControl("ddlAreaOfSpecialization");

            // Bind Highest Qualification
            BindHighestQualificationDropdown(ddlHighestQualification);

            // Restore Highest Qualification
            string hqid = row["HQID"]?.ToString();

            if (!string.IsNullOrEmpty(hqid) &&
                ddlHighestQualification.Items.FindByValue(hqid) != null)
            {
                ddlHighestQualification.SelectedValue = hqid;
            }

            // Bind Specialization only if a qualification is selected
            if (!string.IsNullOrEmpty(ddlHighestQualification.SelectedValue))
            {
                BindAreaOfSpecializationDropdown(
                    ddlAreaOfSpecialization,
                    ddlHighestQualification.SelectedValue
                );
            }

            // Restore Specialization
            string hqspId = row["HQSPId"]?.ToString();

            if (!string.IsNullOrEmpty(hqspId) &&
                ddlAreaOfSpecialization.Items.FindByValue(hqspId) != null)
            {
                ddlAreaOfSpecialization.SelectedValue = hqspId;
            }
        }
    }


    protected void btnAddEducation_Click(object sender, EventArgs e)
    {
        var table = ReadCurrentEducationRows();
        table.Rows.Add(table.NewRow());
        BindEducationRepeater(table);
    }

    protected void rptEducation_ItemCommand(object sender, RepeaterCommandEventArgs e)
    {
        if (e.CommandName != "DeleteEdu") return;
        int index = int.Parse(e.CommandArgument.ToString());
        var table = ReadCurrentEducationRows();
        table.Rows.RemoveAt(index);
        BindEducationRepeater(table);
    }

    // ================================================================
    //  PROFESSIONAL REPEATER
    // ================================================================

    
private DataTable NewProfessionalTable()
    {
        var table = new DataTable();

        table.Columns.Add("Profession", typeof(string));
        table.Columns.Add("CompanyName", typeof(string));
        table.Columns.Add("CurrentPosition", typeof(string));
        table.Columns.Add("EmployeeStatus", typeof(string));
        table.Columns.Add("ProfessionalExperience", typeof(string));

        return table;
    }

    private DataTable ReadCurrentProfessionalRows()
    {
        var table = NewProfessionalTable();

        foreach (RepeaterItem item in rptProfessional.Items)
        {
            var ddlProfession = (DropDownList)item.FindControl("ddlProfession");
            var txtCompanyName = (TextBox)item.FindControl("txtCompanyName");
            var txtCurrentPosition = (TextBox)item.FindControl("txtCurrentPosition");
            var ddlEmployeeStatus = (DropDownList)item.FindControl("ddlEmployeeStatus");
            var ddlProfessionalExp = (DropDownList)item.FindControl("ddlProfessionalExp");

            var row = table.NewRow();

            row["Profession"] = ddlProfession.SelectedValue;
            row["CompanyName"] = txtCompanyName.Text;
            row["CurrentPosition"] = txtCurrentPosition.Text;
            row["EmployeeStatus"] = ddlEmployeeStatus.SelectedValue;
            row["ProfessionalExperience"] = ddlProfessionalExp.SelectedValue;

            table.Rows.Add(row);
        }

        return table;
    }

    private void BindProfessionalRepeater(DataTable table)
    {
        rptProfessional.DataSource = table;
        rptProfessional.DataBind();
    }

    protected void btnAddProfessional_Click(object sender, EventArgs e)
    {
        // Save all current textbox + dropdown values
        var table = ReadCurrentProfessionalRows();

        // Add a new blank row
        table.Rows.Add(table.NewRow());

        // Rebind
        BindProfessionalRepeater(table);

        upProfessional.Update();
    }

    protected void rptProfessional_ItemCommand(object sender, RepeaterCommandEventArgs e)
    {
        if (e.CommandName != "DeletePro")
            return;

        int index = int.Parse(e.CommandArgument.ToString());

        var table = ReadCurrentProfessionalRows();

        if (index >= 0 && index < table.Rows.Count)
        {
            table.Rows.RemoveAt(index);
        }

        BindProfessionalRepeater(table);

        upProfessional.Update();
    }


    // ================================================================
    //  WIFE REPEATER
    // ================================================================

    private void BindWifeBloodGroupDropdownInto(DropDownList ddl)
    {
        var memberObj = new clsmembers();
        DataSet ds = new DataSet();
        if (memberObj.SearchBloodGroup(ref ds))
            modGeneral.PopulateComboBox(ds, ddl, "BloodGroupID", "BloodGroup", "Select Blood Group");
    }

    private DataTable NewWifeTable()
    {
        var table = new DataTable();

        foreach (var col in new[]
        {
        "WifeName",
        "WifeFatherName",
        "DOB",
        "CNICNo",
        "CellNo",
        "EmailID",
        "MarriageDt",
        "IsFatherMember",
        "FatherId",
        "WifeFamily",
        "BloodGroup"
    })
        {
            table.Columns.Add(col, typeof(string));
        }

        return table;
    }
    private DataTable ReadCurrentWifeRows()
    {
        var table = NewWifeTable();

        foreach (RepeaterItem item in rptWife.Items)
        {
            var txtWifeName = (TextBox)item.FindControl("txtWifeName");
            var txtWifeFatherName = (TextBox)item.FindControl("txtWifeFatherName");
            var txtWifeDOB = (TextBox)item.FindControl("txtWifeDOB");
            var txtWifeCNIC = (TextBox)item.FindControl("txtWifeCNIC");
            var txtWifeCell = (TextBox)item.FindControl("txtWifeCell");
            var txtMarriageDate = (TextBox)item.FindControl("txtMarriageDate");
            var txtWifeEmail = (TextBox)item.FindControl("txtWifeEmail");

            var ddlWifeFamily = (DropDownList)item.FindControl("ddlWifeFamily");
            var ddlWifeBloodGroup = (DropDownList)item.FindControl("ddlWifeBloodGroup");

            var chkFatherIsMember = (CheckBox)item.FindControl("chkFatherIsMember");
            var ddlFatherDetail = (DropDownList)item.FindControl("ddlFatherDetail");

            var row = table.NewRow();

            row["WifeName"] = txtWifeName.Text;
            row["WifeFatherName"] = txtWifeFatherName.Text;
            row["DOB"] = txtWifeDOB.Text;
            row["CNICNo"] = txtWifeCNIC.Text;
            row["CellNo"] = txtWifeCell.Text;
            row["MarriageDt"] = txtMarriageDate.Text;
            row["EmailID"] = txtWifeEmail?.Text ?? "";

            row["WifeFamily"] = ddlWifeFamily.SelectedValue;

            row["BloodGroup"] = ddlWifeBloodGroup.SelectedValue;

            row["IsFatherMember"] = chkFatherIsMember.Checked ? "1" : "0";

            row["FatherId"] = chkFatherIsMember.Checked
                ? ddlFatherDetail.SelectedValue
                : "";

            table.Rows.Add(row);
        }

        return table;
    }

    private void BindWifeRepeater(DataTable table)
    {
        rptWife.DataSource = table;
        rptWife.DataBind();

        foreach (RepeaterItem item in rptWife.Items)
        {
            var row = table.Rows[item.ItemIndex];

            var ddlWifeFamily =
                (DropDownList)item.FindControl("ddlWifeFamily");

            var ddlWifeBloodGroup =
                (DropDownList)item.FindControl("ddlWifeBloodGroup");

            var chkFatherIsMember =
                (CheckBox)item.FindControl("chkFatherIsMember");

            var pnlFatherIsMember =
                (Panel)item.FindControl("pnlFatherIsMember");

            var pnlFatherNotMember =
                (Panel)item.FindControl("pnlFatherNotMember");

            var ddlFatherDetail =
                (DropDownList)item.FindControl("ddlFatherDetail");


            BindFamilyDropdown(ddlWifeFamily);

            SetDropdownIfExists(
                ddlWifeFamily,
                row["WifeFamily"].ToString()
            );

            BindWifeBloodGroupDropdownInto(ddlWifeBloodGroup);

            SetDropdownIfExists(
                ddlWifeBloodGroup,
                row["BloodGroup"].ToString()
            );


            bool isFatherMember =
                row["IsFatherMember"].ToString() == "1";

            chkFatherIsMember.Checked = isFatherMember;

            pnlFatherIsMember.Visible = isFatherMember;
            pnlFatherNotMember.Visible = !isFatherMember;


            if (isFatherMember)
            {
                BindFatherDetailDropdownInto(
                    ddlFatherDetail,
                    ddlWifeFamily.SelectedValue
                );

                SetDropdownIfExists(
                    ddlFatherDetail,
                    row["FatherId"].ToString()
                );
            }
        }
    }

    protected void btnAddWife_Click(object sender, EventArgs e)
    {
        var table = ReadCurrentWifeRows();
        table.Rows.Add(table.NewRow());
        BindWifeRepeater(table);
        //RefreshChildMotherDropdowns();
    }

    protected void rptWife_ItemCommand(object sender, RepeaterCommandEventArgs e)
    {
        if (e.CommandName != "DeleteWife") return;
        int index = int.Parse(e.CommandArgument.ToString());
        var table = ReadCurrentWifeRows();
        table.Rows.RemoveAt(index);
        BindWifeRepeater(table);
        //RefreshChildMotherDropdowns();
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

    // ================================================================
    //  CHILDREN REPEATER
    // ================================================================


    private void BindChildBloodGroupDropdownInto(DropDownList ddl)
    {
        var memberObj = new clsmembers();
        DataSet ds = new DataSet();
        if (memberObj.SearchBloodGroup(ref ds))
            modGeneral.PopulateComboBox(ds, ddl, "BloodGroupID", "BloodGroup", "Select Blood Group");
    }

    private DataTable NewChildTable()
    {
        var table = new DataTable();
        foreach (var col in new[] { "ChildName", "DOB" , "BFormNo" , "BloodGroup","Gender", "MartialStatus" })
            table.Columns.Add(col, typeof(string));
        return table;
    }

    private DataTable ReadCurrentChildRows()
    {
        var table = NewChildTable();
        foreach (RepeaterItem item in rptChild.Items)
        {
            var txtChildName = (TextBox)item.FindControl("txtChildName");
            var txtChildDOB = (TextBox)item.FindControl("txtChildDOB");
            var txtChildBFormNo = (TextBox)item.FindControl("txtChildBFormNo");
            var ddlChildBloodGroup = (DropDownList)item.FindControl("ddlChildBloodGroup");
            var ddlChildGender = (DropDownList)item.FindControl("ddlChildGender");
            var ddlChildMaritalStatus = (DropDownList)item.FindControl("ddlChildMaritalStatus");

            var row = table.NewRow();
            row["ChildName"] = txtChildName.Text;
            row["DOB"] = txtChildDOB.Text;
            row["BFormNo"] = txtChildBFormNo.Text;
            row["BloodGroup"] = ddlChildBloodGroup.SelectedValue;
            row["Gender"] = ddlChildGender.SelectedValue;
            row["MartialStatus"] = ddlChildMaritalStatus.SelectedValue;

            table.Rows.Add(row);
        }
        return table;
    }


    private void BindChildRepeater(DataTable table)
    {
        rptChild.DataSource = table;
        rptChild.DataBind();


        foreach (RepeaterItem item in rptChild.Items)
        {
            var row = table.Rows[item.ItemIndex];
            var ddlChildBloodGroup = (DropDownList)item.FindControl("ddlChildBloodGroup");

            var ddlChildGender = (DropDownList)item.FindControl("ddlChildGender");
            var ddlChildMaritalStatus = (DropDownList)item.FindControl("ddlChildMaritalStatus");

            BindChildBloodGroupDropdownInto(ddlChildBloodGroup);

            SetDropdownIfExists(
    ddlChildBloodGroup,
    row["BloodGroup"].ToString()
);

            SetDropdownIfExists(ddlChildGender, row["Gender"].ToString());
            SetDropdownIfExists(ddlChildMaritalStatus, row["MartialStatus"].ToString());


        }

    }

    protected void btnAddChild_Click(object sender, EventArgs e)
    {
        var table = ReadCurrentChildRows();
        table.Rows.Add(table.NewRow());
        BindChildRepeater(table);
    }

    protected void rptChild_ItemCommand(object sender, RepeaterCommandEventArgs e)
    {
        if (e.CommandName != "DeleteChild") return;
        int index = int.Parse(e.CommandArgument.ToString());
        var table = ReadCurrentChildRows();
        table.Rows.RemoveAt(index);
        BindChildRepeater(table);
    }

    // ================================================================
    //  SUBMIT - the only place anything actually gets written to the DB
    // ================================================================

    protected void btnSubmit_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid) return;

        // ---- 1. Personal Info ----
        var reg = new clsMemberRegistrationTemp
        {
            Mode = "NEW",
            CompanyID = CurrentCompanyId,
            DughterOfJamat = ddlMemberType.SelectedValue,
            Title = ddlTitle.SelectedValue,
            MemberName = txtName.Text.Trim(),
            BloodGroupID = NullIfEmpty(ddlBloodGroup.SelectedValue),
            Gender = MemberGenderRule.Expected(ddlMemberType.SelectedValue),   // Member = Male, Daughter of Jamat = Female
            MemberFatherName = txtFatherName.Text.Trim(),
            FamilyID = NullIfEmpty(ddlFamily.SelectedValue),
            MartialStatus = ddlMaritalStatus.SelectedValue,
            DOB = ToShortDateDisplay(txtDOB.Text),
            CNICNo = txtCNICNo.Text.Trim(),
            CellNo = txtCellNo.Text.Trim(),
            ReferenceID = NullIfEmpty(ddlReference.SelectedValue),
            ReferenceNum = txtReferenceNum.Text.Trim(),
            EmailID = txtEmailID.Text.Trim(),
            FromCountryID = NullIfEmpty(ddlFromCountry.SelectedValue),
            FromCityID = NullIfEmpty(ddlFromCity.SelectedValue),
            PostalAddress = txtAddress.Text.Trim(),
            TransDate = DateTime.Now.ToString("dd-MM-yyyy"),
            Status = "" // pending - left blank until an admin approves, per confirmed behavior
            // TODO: Reference/ReferenceNum have no home yet on clsMemberRegistrationTemp/
            // sp_tb_member_mst_ins_reg - that SP has no @ReferenceID or @ReferenceNum
            // parameter at all. ddlReference.SelectedValue and txtReferenceNum.Text
            // are collected on the form but currently go nowhere - needs either a
            // procedure change or a follow-up UPDATE, same as the flag decision earlier.
        };

        if (!reg.InsertMemberMstReg())
        {
            toastrError(string.IsNullOrEmpty(reg.ErrMessage) ? "Failed to submit registration." : reg.ErrMessage);
            return;
        }

        string newMemberId = reg.MemberID;

        // Optional emergency contact (own column on the temp row; copied to the member on approval)
        MemberEmergencyContact.SetTemp(newMemberId, txtEmergencyContactNo.Text);

        // ---- Photo (optional) - only now, at Submit, does the file the
        // user previewed client-side actually get written anywhere. The
        // save folder needs newMemberId, so this can only happen after the
        // Personal Info insert above, never before it. ----
        if (fuPhoto.HasFile)
        {
            string picPath = SaveRegistrationPhoto(fuPhoto, newMemberId);
            if (picPath != null)
            {
                var picReg = new clsMemberRegistrationTemp { MemberID = newMemberId, PicPath = picPath };
                if (!picReg.UpdateMemberMstPicReg())
                    toastrError(string.IsNullOrEmpty(picReg.ErrMessage) ? "Photo could not be saved." : picReg.ErrMessage);
            }
        }
        // ---- 3. Education records - scoped to the primary registrant only,
        // matching this form's flat single-section design. ----
        var eduTable = ReadCurrentEducationRows();
        for (int i = 0; i < eduTable.Rows.Count; i++)
        {
            var row = eduTable.Rows[i];

            var eduItem = rptEducation.Items[i];
            var ddlHighestQualification = (DropDownList)eduItem.FindControl("ddlHighestQualification");
            var ddlAreaOfSpecialization = (DropDownList)eduItem.FindControl("ddlAreaOfSpecialization");
            var DegreeTitle = (TextBox)eduItem.FindControl("txtDegreeTitle");
            var DegreeCompleteInYear = (TextBox)eduItem.FindControl("txtCompletionYear");
            var Description = (TextBox)eduItem.FindControl("txtEduDescription");

            if (string.IsNullOrEmpty(ddlHighestQualification.SelectedValue) &&
    string.IsNullOrEmpty(ddlAreaOfSpecialization.SelectedValue))
            {
                continue;
            }

            var eduReg = new clsMemberRegistrationTemp
            {
                Mode = "NEW",
                CompanyID = CurrentCompanyId,
                MemberID = newMemberId,
                HighestQualificationID = NullIfEmpty(ddlHighestQualification.SelectedValue),
                AreaofSpecializationID = NullIfEmpty(ddlAreaOfSpecialization.SelectedValue),
                DegreeTitle = DegreeTitle.Text.Trim(),
                DegreeCompleteInYear = DegreeCompleteInYear.Text.Trim(),
                Description = Description.Text.Trim()
            };

            if (!eduReg.InsertEducationDetReg())
            {
                toastrError(string.IsNullOrEmpty(eduReg.ErrMessage) ? "Failed to submit one of the education records." : eduReg.ErrMessage);
                return;
            }
        }

        // ---- 4. Professional records - same scoping as Education above. ----
        var proTable = ReadCurrentProfessionalRows();
        for (int i = 0; i < proTable.Rows.Count; i++)
        {
            var row = proTable.Rows[i];
            string companyName = row["CompanyName"].ToString().Trim();
            string currentPosition = row["CurrentPosition"].ToString().Trim();

            var proItem = rptProfessional.Items[i];
            var ddlProfession = (DropDownList)proItem.FindControl("ddlProfession");
            var ddlEmployeeStatus = (DropDownList)proItem.FindControl("ddlEmployeeStatus");
              var ddlProfessionalExp = (DropDownList)proItem.FindControl("ddlProfessionalExp");

            if (string.IsNullOrEmpty(companyName) && string.IsNullOrEmpty(currentPosition)
                && string.IsNullOrEmpty(ddlProfession.SelectedValue) && string.IsNullOrEmpty(ddlEmployeeStatus.SelectedValue))
                continue;

            var proReg = new clsMemberRegistrationTemp
            {
                Mode = "NEW",
                CompanyID = CurrentCompanyId,
                MemberID = newMemberId,
                CurrentProfession = ddlProfession.SelectedValue,
                CompanyName = companyName,
                CurrentPosition = currentPosition,
                ProfessionalExperience = ddlProfessionalExp.SelectedValue,
                EmployeeUnEmployeed = ddlEmployeeStatus.SelectedValue
            };

            if (!proReg.InsertProfessionalDetReg())
            {
                toastrError(string.IsNullOrEmpty(proReg.ErrMessage) ? "Failed to submit one of the professional records." : proReg.ErrMessage);
                return;
            }
        }


        // ---- 4. Wife records - collect real MemberWifeIDs in row order, so
        // Children's Mother-by-index selection can be translated afterward. ----
        var wifeTable = ReadCurrentWifeRows();
        var wifeIdByIndex = new System.Collections.Generic.Dictionary<int, string>();

        for (int i = 0; i < wifeTable.Rows.Count; i++)
        {
            var row = wifeTable.Rows[i];
            string wifeName = row["WifeName"].ToString().Trim();
            if (string.IsNullOrEmpty(wifeName)) continue; // blank row - skip, not inserted


            var wifeItem = rptWife.Items[i];
            var ddlWifeFamily = (DropDownList)wifeItem.FindControl("ddlWifeFamily");
            var ddlWifeBloodGroup = (DropDownList)wifeItem.FindControl("ddlWifeBloodGroup");
            var chkFatherIsMember = (CheckBox)wifeItem.FindControl("chkFatherIsMember");
            var ddlFatherDetail = (DropDownList)wifeItem.FindControl("ddlFatherDetail");
            var txtWifeFatherName = (TextBox)wifeItem.FindControl("txtWifeFatherName");
            var txtWifeEmail = (TextBox)wifeItem.FindControl("txtWifeEmail");

            var wifeReg = new clsMemberRegistrationTemp
            {
                Mode = "NEW",
                CompanyID = CurrentCompanyId,
                MemberID = newMemberId,
                WifeName = wifeName,
                WifeDOB = ToShortDateDisplay(row["DOB"].ToString()),
                WifeEmailID = txtWifeEmail.Text.Trim(),
                WifeCNICNo = row["CNICNo"].ToString().Trim(),
                WifeCellNo = row["CellNo"].ToString().Trim(),
                MarriageDate = ToShortDateDisplay(row["MarriageDt"].ToString()),
                WifeFamilyID = NullIfEmpty(ddlWifeFamily.SelectedValue),
                WifeBloodGroupID = ddlWifeBloodGroup.SelectedValue,
                WifeGenderID = "1",
                IsFatherMember = chkFatherIsMember.Checked ? "1" : "0",
                FatherId = chkFatherIsMember.Checked ? NullIfEmpty(ddlFatherDetail.SelectedValue) : "",
                WifeFatherName = chkFatherIsMember.Checked ? "" : txtWifeFatherName.Text.Trim()
            };

            if (!wifeReg.InsertWifeDetReg())
            {
                toastrError(string.IsNullOrEmpty(wifeReg.ErrMessage) ? "Failed to submit one of the wife records." : wifeReg.ErrMessage);
                return;
            }

            wifeIdByIndex[i] = wifeReg.MemberWifeID;
        }



        // ---- 5. Child records - Mother mapped from wife-row-index to the
        // real MemberWifeID collected in step 2 above. ----
        var childTable = ReadCurrentChildRows();
        for (int i = 0; i < childTable.Rows.Count; i++)
        {
            var row = childTable.Rows[i];
            string childName = row["ChildName"].ToString().Trim();
            string BFormNo = row["BFormNo"].ToString().Trim();
            if (string.IsNullOrEmpty(childName)) continue;

            var childItem = rptChild.Items[i];
            var ddlChildGender = (DropDownList)childItem.FindControl("ddlChildGender");
            var ddlChildBloodGroup = (DropDownList)childItem.FindControl("ddlChildBloodGroup");
            var ddlChildMaritalStatus = (DropDownList)childItem.FindControl("ddlChildMaritalStatus");

            var childReg = new clsMemberRegistrationTemp
            {
                Mode = "NEW",
                CompanyID = CurrentCompanyId,
                MemberID = newMemberId,
                BFormNo = BFormNo,
                ChildBloodGroupID = ddlChildBloodGroup.SelectedValue,
                ChildName = childName,
                ChildGender = ddlChildGender.SelectedValue,
                ChildDOB = ToShortDateDisplay(row["DOB"].ToString()),
                ChildMartialStatus = ddlChildMaritalStatus.SelectedValue

            };

            if (!childReg.InsertChildDetReg())
            {
                toastrError(string.IsNullOrEmpty(childReg.ErrMessage) ? "Failed to submit one of the child records." : childReg.ErrMessage);
                return;
            }
        }

        try
        {
            string smtpHost = ConfigurationManager.AppSettings["SMTP_Host"];
            int smtpPort = int.Parse(ConfigurationManager.AppSettings["SMTP_Port"]);
            string smtpUser = ConfigurationManager.AppSettings["SMTP_Username"];
            string smtpPass = ConfigurationManager.AppSettings["SMTP_Password"];
            string smtpFrom = ConfigurationManager.AppSettings["SMTP_From"];
            int maxRetries = int.Parse(ConfigurationManager.AppSettings["SMTP_MaxRetries"] ?? "3");
            bool ignoreCert = bool.Parse(ConfigurationManager.AppSettings["SMTP_IgnoreInvalidCert"] ?? "false");

            string emailBody = "<p>Dear " + System.Web.HttpUtility.HtmlEncode(txtName.Text.Trim()) + ",</p>"
                              + "<p>Your registration has been submitted and sent to the admin for review. "
                              + "You will receive an update once it has been approved.</p>"
                              + "<p>Thank you.</p>";

            if (!string.IsNullOrWhiteSpace(txtEmailID.Text))
            {
                clsSendImplicitSslEmail.SendEmail(
                    smtpHost, smtpPort, smtpUser, smtpPass, smtpFrom, "KSVJ Registration",
                    txtEmailID.Text.Trim(), "", "Registration Received - Pending Approval",
                    emailBody, null, null, maxRetries, ignoreCert);
            }
        }
        catch
        {
            // Registration already succeeded regardless of email outcome - nothing
            // to do here. If a logging mechanism exists elsewhere in the project,
            // this is the spot to record the failure instead of swallowing it.
        }


        System.Web.UI.ScriptManager.RegisterStartupScript(
            this,
            GetType(),
            "regSuccessRedirect",
            "sessionStorage.removeItem('registerWizardStep');" +
            "toastr.success('Registration submitted successfully for " +
            System.Web.HttpUtility.JavaScriptStringEncode(txtName.Text.Trim()) +
            "', 'Success');" +
            "setTimeout(function() { window.location.href='Login.aspx'; }, 3000);",
            true);
    }


    protected void btnSubmit3Steps_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid) return;

        // ---- 1. Personal Info ----
        var reg = new clsMemberRegistrationTemp
        {
            CompanyID = CurrentCompanyId,
            DughterOfJamat = ddlMemberType.SelectedValue,
            Title = ddlTitle.SelectedValue,
            MemberName = txtName.Text.Trim(),
            Gender = MemberGenderRule.Expected(ddlMemberType.SelectedValue),   // Member = Male, Daughter of Jamat = Female
            MemberFatherName = txtFatherName.Text.Trim(),
            FamilyID = NullIfEmpty(ddlFamily.SelectedValue),
            MartialStatus = ddlMaritalStatus.SelectedValue,
            DOB = ToShortDateDisplay(txtDOB.Text),
            CNICNo = txtCNICNo.Text.Trim(),
            CellNo = txtCellNo.Text.Trim(),
            ReferenceNum = txtReferenceNum.Text.Trim(),
            EmailID = txtEmailID.Text.Trim(),
            FromCountryID = NullIfEmpty(ddlFromCountry.SelectedValue),
            FromCityID = NullIfEmpty(ddlFromCity.SelectedValue),
            PostalAddress = txtAddress.Text.Trim(),
            TransDate = DateTime.Now.ToString("dd-MM-yyyy"),
            Status = "" // pending - left blank until an admin approves, per confirmed behavior
            // TODO: Reference/ReferenceNum have no home yet on clsMemberRegistrationTemp/
            // sp_tb_member_mst_ins_reg - that SP has no @ReferenceID or @ReferenceNum
            // parameter at all. ddlReference.SelectedValue and txtReferenceNum.Text
            // are collected on the form but currently go nowhere - needs either a
            // procedure change or a follow-up UPDATE, same as the flag decision earlier.
        };

        if (!reg.InsertMemberMstReg())
        {
            toastrError(string.IsNullOrEmpty(reg.ErrMessage) ? "Failed to submit registration." : reg.ErrMessage);
            return;
        }

        string newMemberId = reg.MemberID;

        // Optional emergency contact (own column on the temp row; copied to the member on approval)
        MemberEmergencyContact.SetTemp(newMemberId, txtEmergencyContactNo.Text);

        // ---- Photo (optional) - only now, at Submit, does the file the
        // user previewed client-side actually get written anywhere. The
        // save folder needs newMemberId, so this can only happen after the
        // Personal Info insert above, never before it. ----
        if (fuPhoto.HasFile)
        {
            string picPath = SaveRegistrationPhoto(fuPhoto, newMemberId);
            if (picPath != null)
            {
                var picReg = new clsMemberRegistrationTemp { MemberID = newMemberId, PicPath = picPath };
                if (!picReg.UpdateMemberMstPicReg())
                    toastrError(string.IsNullOrEmpty(picReg.ErrMessage) ? "Photo could not be saved." : picReg.ErrMessage);
            }
        }

        // ---- 2. Education records - scoped to the primary registrant only,
        // matching this form's flat single-section design. ----
        var eduTable = ReadCurrentEducationRows();
        for (int i = 0; i < eduTable.Rows.Count; i++)
        {
            var row = eduTable.Rows[i];

            var eduItem = rptEducation.Items[i];
            var ddlHighestQualification = (DropDownList)eduItem.FindControl("ddlHighestQualification");
            var ddlAreaOfSpecialization = (DropDownList)eduItem.FindControl("ddlAreaOfSpecialization");
            var DegreeTitle = (TextBox)eduItem.FindControl("txtDegreeTitle");
            var DegreeCompleteInYear = (TextBox)eduItem.FindControl("txtCompletionYear");
            var Description = (TextBox)eduItem.FindControl("txtEduDescription");

            if (string.IsNullOrEmpty(ddlHighestQualification.SelectedValue) &&
    string.IsNullOrEmpty(ddlAreaOfSpecialization.SelectedValue))
            {
                continue;
            }

            var eduReg = new clsMemberRegistrationTemp
            {
                CompanyID = CurrentCompanyId,
                MemberID = newMemberId,
                HighestQualificationID = NullIfEmpty(ddlHighestQualification.SelectedValue),
                AreaofSpecializationID = NullIfEmpty(ddlAreaOfSpecialization.SelectedValue),
                DegreeTitle = DegreeTitle.Text.Trim(),
                DegreeCompleteInYear = DegreeCompleteInYear.Text.Trim(),
                Description = Description.Text.Trim()
            };

            if (!eduReg.InsertEducationDetReg())
            {
                toastrError(string.IsNullOrEmpty(eduReg.ErrMessage) ? "Failed to submit one of the education records." : eduReg.ErrMessage);
                return;
            }
        }

        // ---- 3. Professional records - same scoping as Education above. ----
        var proTable = ReadCurrentProfessionalRows();
        for (int i = 0; i < proTable.Rows.Count; i++)
        {
            var row = proTable.Rows[i];
            string companyName = row["CompanyName"].ToString().Trim();
            string currentPosition = row["CurrentPosition"].ToString().Trim();

            var proItem = rptProfessional.Items[i];
            var ddlProfession = (DropDownList)proItem.FindControl("ddlProfession");
            var ddlEmployeeStatus = (DropDownList)proItem.FindControl("ddlEmployeeStatus");
            var ddlProfessionalExp = (DropDownList)proItem.FindControl("ddlProfessionalExp");

            if (string.IsNullOrEmpty(companyName) && string.IsNullOrEmpty(currentPosition)
                && string.IsNullOrEmpty(ddlProfession.SelectedValue) && string.IsNullOrEmpty(ddlEmployeeStatus.SelectedValue))
                continue;

            var proReg = new clsMemberRegistrationTemp
            {
                CompanyID = CurrentCompanyId,
                MemberID = newMemberId,
                CurrentProfession = ddlProfession.SelectedValue,
                CompanyName = companyName,
                CurrentPosition = currentPosition,
                ProfessionalExperience = ddlProfessionalExp.SelectedValue,
                EmployeeUnEmployeed = ddlEmployeeStatus.SelectedValue
            };

            if (!proReg.InsertProfessionalDetReg())
            {
                toastrError(string.IsNullOrEmpty(proReg.ErrMessage) ? "Failed to submit one of the professional records." : proReg.ErrMessage);
                return;
            }
        }


        try
        {
            string smtpHost = ConfigurationManager.AppSettings["SMTP_Host"];
            int smtpPort = int.Parse(ConfigurationManager.AppSettings["SMTP_Port"]);
            string smtpUser = ConfigurationManager.AppSettings["SMTP_Username"];
            string smtpPass = ConfigurationManager.AppSettings["SMTP_Password"];
            string smtpFrom = ConfigurationManager.AppSettings["SMTP_From"];
            int maxRetries = int.Parse(ConfigurationManager.AppSettings["SMTP_MaxRetries"] ?? "3");
            bool ignoreCert = bool.Parse(ConfigurationManager.AppSettings["SMTP_IgnoreInvalidCert"] ?? "false");

            string emailBody = "<p>Dear " + System.Web.HttpUtility.HtmlEncode(txtName.Text.Trim()) + ",</p>"
                              + "<p>Your registration has been submitted and sent to the admin for review. "
                              + "You will receive an update once it has been approved.</p>"
                              + "<p>Thank you.</p>";

            if (!string.IsNullOrWhiteSpace(txtEmailID.Text))
            {
                clsSendImplicitSslEmail.SendEmail(
                    smtpHost, smtpPort, smtpUser, smtpPass, smtpFrom, "KSVJ Registration",
                    txtEmailID.Text.Trim(), "", "Registration Received - Pending Approval",
                    emailBody, null, null, maxRetries, ignoreCert);
            }
        }
        catch
        {
            // Registration already succeeded regardless of email outcome - nothing
            // to do here. If a logging mechanism exists elsewhere in the project,
            // this is the spot to record the failure instead of swallowing it.
        }


        //Session["RegistrationSuccessName"] = txtName.Text.Trim();


        System.Web.UI.ScriptManager.RegisterStartupScript(
            this,
            GetType(),
            "regSuccessRedirect",
            "sessionStorage.removeItem('registerWizardStep');" +
            "toastr.success('Registration submitted successfully for " +
            System.Web.HttpUtility.JavaScriptStringEncode(txtName.Text.Trim()) +
            "', 'Success');" +
            "setTimeout(function() { window.location.href='Login.aspx'; }, 3000);",
            true);
    }

    private string SaveRegistrationPhoto(FileUpload upload, string memberId)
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

        // Fully "~/Admin/"-rooted, matching the live tb_member_mst convention -
        // sp_tb_member_mst_temp's UPLOAD mode copies PicPath straight into the
        // live table with no path rewriting once a registration is approved.
        return "~/Admin/Documents/MemberImages/" + memberId + "/" + fileName;
    }
    private void toastrError(string message)
    {
        string script = $"toastr.error('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        System.Web.UI.ScriptManager.RegisterStartupScript(this, GetType(), "toastrError_" + Guid.NewGuid(), script, true);
    }
}
