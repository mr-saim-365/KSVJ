using System;
using System.Data;
using System.IO;
using System.Web.UI.WebControls;

public partial class UserManage : System.Web.UI.Page
{
    // NOTE: adjust these Session key names to match your actual login flow.
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string CurrentUserId => Session["UserId"]?.ToString();

    private string UserIdParam => Request.QueryString["id"];
    private bool IsEditMode => !string.IsNullOrEmpty(UserIdParam);

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            BindCountryDropdown();
            BindBranchDropdown();
            BindRoleDropdown();
            //BindEmpCodeDropdown();

            if (IsEditMode)
            {
                litPageTitle.Text = "Edit User";
                pnlPassword.Visible = false;
                pnlConfirmPassword.Visible = false;
                rfvPassword.Enabled = false;
                cvPassword.Enabled = false;

                LoadUserForEdit(UserIdParam);
            }
            else
            {
                litPageTitle.Text = "Add User";
                imgAvatarPreview.ImageUrl = "~/Images/avatar.jpg";
            }
        }
    }

    private void LoadUserForEdit(string userId)
    {
        var usersObj = new cls_Users
        {
            UserId = userId,
            CompanyId = CurrentCompanyId
        };

        if (!usersObj.Load())
        {
            toastrError(usersObj.ErrMessage);
            Response.Redirect("~/Admin/UserList.aspx");
            return;
        }

        hdnUserId.Value = usersObj.UserId;
        txtUserName.Text = usersObj.UserName;
        txtEmail.Text = usersObj.Email;

        int mailUserId;
        if (int.TryParse(userId, out mailUserId))
        {
            DataRow mail = new clsUserMail().User(mailUserId);
            if (mail != null && (bool)mail["HasPassword"]) litMailState.Text = "A password is saved (stored encrypted). Leave empty to keep it.";
        }
        txtFullName.Text = usersObj.FullName;
        txtPhone.Text = usersObj.Phone;
        txtPostCode.Text = usersObj.PostCode;
        txtAddress.Text = usersObj.Address;
        txtEmployeeId.Text = usersObj.EmployeeId;


        ddlGender.SelectedValue = string.IsNullOrEmpty(usersObj.Gender) ? "" : usersObj.Gender;

        if (!string.IsNullOrEmpty(usersObj.CountryId))
        {
            ddlCountry.SelectedValue = usersObj.CountryId;
            BindCityDropdown(usersObj.CountryId);
            if (!string.IsNullOrEmpty(usersObj.City))
                ddlCity.SelectedValue = usersObj.City;
        }

        if (!string.IsNullOrEmpty(usersObj.BranchId))
            ddlBranch.SelectedValue = usersObj.BranchId;

        if (!string.IsNullOrEmpty(usersObj.RoleId))
            ddlRole.SelectedValue = usersObj.RoleId;

        //if (!string.IsNullOrEmpty(usersObj.EmployeeCode))
        //    ddlEmpCode.SelectedValue = usersObj.EmployeeCode;

        chkIsSuperAdmin.Checked = usersObj.IsAdmin == "1" || usersObj.IsAdmin?.ToLower() == "true";
        chkIsPrincipal.Checked = usersObj.IsPrincipal == "1" || usersObj.IsPrincipal?.ToLower() == "true";

        ddlStatus.SelectedValue = (usersObj.IsActive?.ToLower() == "true" || usersObj.IsActive == "1") ? "1" : "0";

        imgAvatarPreview.ImageUrl = string.IsNullOrEmpty(usersObj.ImagePath)
            ? "~/Images/avatar.jpg"
            : usersObj.ImagePath;
    }

    private void BindCountryDropdown()
    {
        var countryObj = new cls_Country { CountryID = "" };
        DataSet ds = new DataSet();

        if (countryObj.LoadAllRecords(ref ds))
        {
            modGeneral.PopulateDropDown(ds, ddlCountry, "CountryID", "CountryName", "Select Country", modGeneral.SortMode.ByIdAsc);
        }
    }

    private void BindCityDropdown(string countryId)
    {
        var cityObj = new cls_City { CountryID = countryId };
        DataSet ds = new DataSet();

        ddlCity.Items.Clear();

        if (cityObj.LoadAllRecords(ref ds))
        {
            modGeneral.PopulateDropDown(ds, ddlCity, "CityId", "CityName", "Select City", modGeneral.SortMode.ByIdAsc);
        }
    }

    private void BindBranchDropdown()
    {
        var branchObj = new clsCompanyBranches { CompanyID = CurrentCompanyId };
        DropDownList ddl = ddlBranch;
        branchObj.FillDropDownBranches(ref ddl, "Select Branch");
    }

    private void BindRoleDropdown()
    {
        var roleObj = new clsRoleType { CompanyID = CurrentCompanyId, RoleId = "" };
        DataSet ds = new DataSet();

        if (roleObj.LoadAllRecords(ref ds))
        {
            modGeneral.PopulateDropDown(ds, ddlRole, "RoleId", "RoleName", "Select Role", modGeneral.SortMode.ByIdAsc);
        }
    }

    //private void BindEmpCodeDropdown()s
    //{
    //    var EmpObj = new clsEmployeeMst { CompanyId = CurrentCompanyId };
    //    DataSet ds = new DataSet();

    //    if (EmpObj.LoadAllRecords(ref ds))
    //    {
    //        modGeneral.PopulateDropDown(ds, ddlEmpCode, "EmpCode", "EmpCodeWithName", "Select Employee Code", modGeneral.SortMode.ByIdAsc);
    //    }
    //}


    /// <summary>
    /// modGeneral.PopulateDropDown uses "0" as the value for its placeholder item
    /// (e.g. "Select Country"). A literal 0 would violate the CountryId/BranchId/RoleId
    /// foreign keys, so convert an unselected dropdown back to blank -> gFixQuotes -> NULL.
    /// </summary>
    private string NullIfZero(string val)
    {
        return val == "0" ? "" : val;
    }

    protected void ddlCountry_SelectedIndexChanged(object sender, EventArgs e)
    {
        BindCityDropdown(ddlCountry.SelectedValue);
    }

    protected void btnBack_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/UserList.aspx");
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid)
            return;

        // checked before anything is saved
        if (txtMailPassword.Text.Length > 0)
        {
            var sender_ = new clsMailStore().Saved();
            string domain = sender_ == null ? "" : Convert.ToString(sender_["DomainName"]);
            if (!clsUserMail.InDomain(txtEmail.Text.Trim(), domain))
            {
                toastrError("Only @" + domain + " addresses can send mail: change the email or leave the mailbox password empty.");
                return;
            }
        }

        var usersObj = new cls_Users
        {
            UserName = txtUserName.Text.Trim(),
            Email = txtEmail.Text.Trim(),
            FullName = txtFullName.Text.Trim(),
            Gender = ddlGender.SelectedValue,
            Phone = txtPhone.Text.Trim(),
            CountryId = NullIfZero(ddlCountry.SelectedValue),
            City = NullIfZero(ddlCity.SelectedValue),
            PostCode = txtPostCode.Text.Trim(),
            Address = txtAddress.Text.Trim(),
            CompanyId = CurrentCompanyId,
            BranchId = NullIfZero(ddlBranch.SelectedValue),
            RoleId = NullIfZero(ddlRole.SelectedValue),
            EmployeeId = txtEmployeeId.Text.Trim(),
            IsAdmin = chkIsSuperAdmin.Checked ? "1" : "0",
            IsPrincipal = chkIsPrincipal.Checked ? "1" : "0",
            IsActive = ddlStatus.SelectedValue
        };

        bool success;

        if (IsEditMode)
        {
            usersObj.UserId = UserIdParam;
            usersObj.LastUpdateBy = CurrentUserId;

            if (!fuProfilePhoto.HasFile)
            {
                cls_Users oldUser = new cls_Users
                {
                    UserId = UserIdParam,
                    CompanyId = CurrentCompanyId
                };

                if (oldUser.Load())
                {
                    usersObj.ProfilePhoto = oldUser.ProfilePhoto;
                    usersObj.FileExtenstion = oldUser.FileExtenstion;
                }
            }

            success = usersObj.Save();

            if (success && fuProfilePhoto.HasFile)
            {
                string profilePhotoPath = SaveUserPhoto(
                    fuProfilePhoto,
                    UserIdParam
                );

                if (!string.IsNullOrEmpty(profilePhotoPath))
                {
                    usersObj.ProfilePhoto = profilePhotoPath;
                    usersObj.FileExtenstion =
                        Path.GetExtension(fuProfilePhoto.FileName).ToLower();

                    if (!usersObj.Save())
                    {
                        toastrError(
                            string.IsNullOrEmpty(usersObj.ErrMessage)
                                ? "User saved, but photo could not be saved."
                                : usersObj.ErrMessage
                        );

                        return;
                    }
                }
            }
        }
        else
        {
            usersObj.UserPassword = txtPassword.Text;
            usersObj.LastUpdateBy = CurrentUserId;

            success = usersObj.Add();

            if (success)
            {
                string newUserId = usersObj.UserId;

                if (fuProfilePhoto.HasFile && !string.IsNullOrEmpty(newUserId))
                {
                    string profilePhotoPath = SaveUserPhoto(
                        fuProfilePhoto,
                        newUserId
                    );

                    if (!string.IsNullOrEmpty(profilePhotoPath))
                    {
                        usersObj.ProfilePhoto = profilePhotoPath;
                        usersObj.FileExtenstion =
                            Path.GetExtension(fuProfilePhoto.FileName).ToLower();

                        usersObj.LastUpdateBy = CurrentUserId;

                        if (!usersObj.Save())
                        {
                            toastrError(
                                string.IsNullOrEmpty(usersObj.ErrMessage)
                                    ? "User created, but photo could not be saved."
                                    : usersObj.ErrMessage
                            );

                            return;
                        }
                    }
                }
            }
        }

        int savedId;
        if (success && txtMailPassword.Text.Length > 0 && int.TryParse(IsEditMode ? UserIdParam : usersObj.UserId, out savedId))
        {
            var mailStore = new clsUserMail();
            if (!mailStore.SavePassword(savedId, txtMailPassword.Text))
                toastrError("User saved, but the mailbox password was not: " + mailStore.ErrMessage);
        }

        if (success)
        {
            toastrSuccess(
                IsEditMode
                    ? "User updated successfully."
                    : "User created successfully."
            );

            Response.Redirect("~/Admin/UserList.aspx");
        }
        else
        {
            toastrError(
                string.IsNullOrEmpty(usersObj.ErrMessage)
                    ? "Failed to save user."
                    : usersObj.ErrMessage
            );
        }
    }

    private string SaveUserPhoto(FileUpload upload, string userId)
    {
        string ext = Path.GetExtension(upload.FileName).ToLower();

        if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".gif")
        {
            toastrError("Photo must be a JPG, PNG, or GIF image - user was still saved without it.");
            return null;
        }

        const int maxBytes = 2 * 1024 * 1024;

        if (upload.PostedFile.ContentLength > maxBytes)
        {
            toastrError("Photo is too large (max 2MB) - user was still saved without it.");
            return null;
        }

        string physicalFolder =
            Server.MapPath("~/Admin/Documents/UserImages/" + userId + "/");

        if (!Directory.Exists(physicalFolder))
            Directory.CreateDirectory(physicalFolder);

        // User ID as filename
        string fileName = userId + ext.ToUpper();

        string physicalPath =
            Path.Combine(physicalFolder, fileName);

        upload.SaveAs(physicalPath);

        return "Documents/UserImages/" + userId + "/" + fileName;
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
