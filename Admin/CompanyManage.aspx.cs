using System;
using System.Data;
using System.IO;

public partial class CompanyManage : System.Web.UI.Page
{
    private string CurrentUserId => Session["UserId"]?.ToString();

    private string CompanyIdParam => Request.QueryString["id"];
    private bool IsEditMode => !string.IsNullOrEmpty(CompanyIdParam);

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            BindCountryDropdown();
            BindCurrencyDropdown();

            if (IsEditMode)
            {
                litPageTitle.Text = "Edit Company";
                LoadCompanyForEdit(CompanyIdParam);
            }
            else
            {
                litPageTitle.Text = "Add Company";
            }
        }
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

    private void BindCurrencyDropdown()
    {
        // Company_mst.CurrencyId is a real int FK to Currency_Mst - bind the
        // dropdown's value to CurrencyID, not CurrencyCode (unlike Country's
        // CurrencyCode-text column, which uses the other overload).
        var currencyObj = new clsCurrency();
        currencyObj.FillDropDownCurrency(ref ddlCurrency, "Select Currency", useCurrencyIdAsValue: true);
    }

    private void LoadCompanyForEdit(string companyId)
    {
        var companyObj = new clsCompany { CompanyID = companyId };

        if (!companyObj.Load())
        {
            toastrError(companyObj.ErrMessage);
            Response.Redirect("~/Admin/CompanyList.aspx");
            return;
        }

        hdnCompanyId.Value = companyObj.CompanyID;
        txtCompanyName.Text = companyObj.CompanyName;
        txtCompanyCode.Text = companyObj.CompanyCode;
        txtAddress.Text = companyObj.Address;
        txtCity.Text = companyObj.CityId;
        txtPostCode.Text = companyObj.PostalCode;
        txtEmail.Text = companyObj.EmailId;
        txtPhone.Text = companyObj.Phone;
        txtMobile.Text = companyObj.Mobile;
        txtFax.Text = companyObj.Fax;
        txtNTN.Text = companyObj.NTNNo;
        txtSTRN.Text = companyObj.STRNo;

        if (!string.IsNullOrEmpty(companyObj.CountryId))
        {
            var item = ddlCountry.Items.FindByValue(companyObj.CountryId);
            if (item != null)
                ddlCountry.SelectedValue = companyObj.CountryId;
        }

        if (!string.IsNullOrEmpty(companyObj.CurrencyId))
        {
            var item = ddlCurrency.Items.FindByValue(companyObj.CurrencyId);
            if (item != null)
                ddlCurrency.SelectedValue = companyObj.CurrencyId;
        }

        if (!string.IsNullOrEmpty(companyObj.LogoPath))
        {
            imgLogo.ImageUrl = companyObj.LogoPath;
            imgLogo.Visible = true;
            pnlRemoveLogo.Visible = true;
        }
    }

    /// <summary>
    /// modGeneral.PopulateDropDown always uses "0" as the placeholder value,
    /// regardless of the bound column's real type - convert back to blank so
    /// an unselected dropdown becomes NULL, not the literal text "0".
    /// </summary>
    private string NullIfZero(string val)
    {
        return val == "0" ? "" : val;
    }

    protected void btnBack_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/CompanyList.aspx");
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid)
            return;

        var companyObj = new clsCompany
        {
            CompanyName = txtCompanyName.Text.Trim(),
            CompanyCode = txtCompanyCode.Text.Trim(),
            Address = txtAddress.Text.Trim(),
            CityId = txtCity.Text.Trim(),
            PostalCode = txtPostCode.Text.Trim(),
            CountryId = NullIfZero(ddlCountry.SelectedValue),
            CurrencyId = NullIfZero(ddlCurrency.SelectedValue),
            EmailId = txtEmail.Text.Trim(),
            Phone = txtPhone.Text.Trim(),
            Mobile = txtMobile.Text.Trim(),
            Fax = txtFax.Text.Trim(),
            NTNNo = txtNTN.Text.Trim(),
            STRNo = txtSTRN.Text.Trim()
        };

        bool success;

        if (IsEditMode)
        {
            companyObj.CompanyID = CompanyIdParam;
            success = companyObj.Save();
        }
        else
        {
            success = companyObj.Add();
        }

        if (!success)
        {
            toastrError(string.IsNullOrEmpty(companyObj.ErrMessage) ? "Failed to save company." : companyObj.ErrMessage);
            return;
        }

        // Modernization: handle the logo in the SAME postback as the save, using the
        // CompanyID that Add() just returned - no more "save first, then upload" step.
        HandleLogoUpload(companyObj);

        new clsAppActivityHistory().LogActivity(
            "Company_mst", companyObj.CompanyID, IsEditMode ? "Updated" : "Created",
            CurrentUserId, $"{(IsEditMode ? "Updated" : "Created")} company '{companyObj.CompanyName}'");

        toastrSuccess(IsEditMode ? "Company updated successfully." : "Company created successfully.");
        Response.Redirect("~/Admin/CompanyList.aspx");
    }

    private void HandleLogoUpload(clsCompany companyObj)
    {
        if (fuLogo.HasFile)
        {
            string ext = Path.GetExtension(fuLogo.FileName).ToLower();
            if (ext != ".jpg" && ext != ".jpeg" && ext != ".gif" && ext != ".png")
            {
                toastrError("Logo must be a JPG, PNG, or GIF file. The company was saved, but the logo was not updated.");
                return;
            }

            const int maxBytes = 2 * 1024 * 1024;
            if (fuLogo.PostedFile.ContentLength > maxBytes)
            {
                toastrError("Logo file is too large (max 2MB). The company was saved, but the logo was not updated.");
                return;
            }

            string relativeFolder = "~/Logo/";
            string physicalFolder = Server.MapPath(relativeFolder);

            if (!Directory.Exists(physicalFolder))
                Directory.CreateDirectory(physicalFolder);

            string uniqueName = Guid.NewGuid().ToString("N") + ext;
            fuLogo.SaveAs(Path.Combine(physicalFolder, uniqueName));

            var logoObj = new clsCompany
            {
                CompanyID = companyObj.CompanyID,
                LogoPath = relativeFolder + uniqueName
            };
            logoObj.SaveImagePathAppend();
        }
        else if (chkRemoveLogo.Checked)
        {
            var logoObj = new clsCompany
            {
                CompanyID = companyObj.CompanyID,
                LogoPath = ""
            };
            logoObj.SaveImagePath();
        }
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
