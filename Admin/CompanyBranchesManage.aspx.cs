using System;
using System.Data;
using System.Web.UI.WebControls;

public partial class CompanyBranchesManage : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string CurrentUserId => Session["UserId"]?.ToString();

    private string BranchIdParam => Request.QueryString["id"];
    private bool IsEditMode => !string.IsNullOrEmpty(BranchIdParam);

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {

            BindCountryDropdown();
            BindCurrencyCode();

            if (IsEditMode)
            {
                litPageTitle.Text = "Edit Branch";
                LoadBranchForEdit(BranchIdParam);
            }
            else
            {
                litPageTitle.Text = "Add Branch";
            }
        }
    }


    private void BindCurrencyCode()
    {
        var objCurrency = new cls_Country { CountryID = "" };
        DataSet ds = new DataSet();

        if (objCurrency.LoadAllCurrency(ref ds))
        {
            modGeneral.PopulateDropDown(ds, ddlCurrencyCode, "CountryID", "CurrencyCode", "Select Currency Code", modGeneral.SortMode.ByIdAsc);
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

    protected void ddlCountry_SelectedIndexChanged(object sender, EventArgs e)
    {
        BindCityDropdown(ddlCountry.SelectedValue);
    }

    private void LoadBranchForEdit(string branchId)
    {
        var branchObj = new clsCompanyBranches { BranchID = branchId };

        if (!branchObj.Load())
        {
            toastrError(branchObj.ErrMessage);
            Response.Redirect("~/Admin/CompanyBranchesList.aspx");
            return;
        }

        hdnBranchId.Value = branchObj.BranchID;
        txtEmail.Text = branchObj.EmailId;

        if (!string.IsNullOrEmpty(branchObj.CountryId))
        {
            ddlCountry.SelectedValue = branchObj.CountryId;
            BindCityDropdown(branchObj.CountryId);
            if (!string.IsNullOrEmpty(branchObj.CityId))
                ddlCity.SelectedValue = branchObj.CityId;
        }

        txtPostCode.Text = branchObj.PostCode;
        txtPhone.Text = branchObj.Phone;
        txtAddress.Text = branchObj.Address;
        ddlCurrencyCode.SelectedValue = branchObj.CurrencyId;
        txtName.Text = branchObj.BranchName;

    }

    protected void btnBack_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/CompanyBranchesList.aspx");
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid)
            return;

        var branchObj = new clsCompanyBranches
        {
            CompanyID = CurrentCompanyId,
            BranchName = txtName.Text.Trim(),
            EmailId = txtEmail.Text.Trim(),
            CountryId = ddlCountry.SelectedValue,
            CityId = ddlCity.SelectedValue,
            CurrencyId = ddlCurrencyCode.SelectedValue,
            Phone = txtPhone.Text.Trim(),
            PostCode = txtPostCode.Text.Trim(),
            Address = txtAddress.Text.Trim()
        };

        bool success;

        if (IsEditMode)
        {
            branchObj.BranchID = BranchIdParam;
            branchObj.LastUpdateBy = CurrentUserId;
            success = branchObj.Save();
        }
        else
        {
            branchObj.CreatedBy = CurrentUserId;
            success = branchObj.Add();
        }

        if (success)
        {
            new clsAppActivityHistory().LogActivity(
                "Company_Branch", branchObj.BranchID, IsEditMode ? "Updated" : "Created",
                CurrentUserId, $"{(IsEditMode ? "Updated" : "Created")} Branch '{branchObj.BranchName}'");

            toastrSuccess(IsEditMode ? "Branch updated successfully." : "Branch created successfully.");
            Response.Redirect("~/Admin/CompanyBranchesList.aspx");
        }
        else
        {
            toastrError(string.IsNullOrEmpty(branchObj.ErrMessage) ? "Failed to save Branch." : branchObj.ErrMessage);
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
