using System;
using System.Data;

public partial class CityManage : System.Web.UI.Page
{
    private string CityIdParam => Request.QueryString["id"];
    private bool IsEditMode => !string.IsNullOrEmpty(CityIdParam);

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            BindCountryDropdown();

            if (IsEditMode)
            {
                litPageTitle.Text = "Edit City";
                LoadCityForEdit(CityIdParam);
            }
            else
            {
                litPageTitle.Text = "Add City";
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

    private void LoadCityForEdit(string cityId)
    {
        var cityObj = new cls_City { CityId = cityId };

        if (!cityObj.Load())
        {
            toastrError(cityObj.ErrMessage);
            Response.Redirect("~/Admin/CityList.aspx");
            return;
        }

        hdnCityId.Value = cityObj.CityId;
        txtCityName.Text = cityObj.CityName;
        txtCityCode.Text = cityObj.CityCode;

        if (!string.IsNullOrEmpty(cityObj.CountryID))
        {
            var item = ddlCountry.Items.FindByValue(cityObj.CountryID);
            if (item != null)
                ddlCountry.SelectedValue = cityObj.CountryID;
        }
    }

    /// <summary>
    /// modGeneral.PopulateDropDown always uses "0" as the placeholder value -
    /// convert back to blank so an unselected country becomes NULL, not "0".
    /// </summary>
    private string NullIfZero(string val)
    {
        return val == "0" ? "" : val;
    }

    protected void btnBack_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/CityList.aspx");
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid)
            return;

        var cityObj = new cls_City
        {
            CountryID = NullIfZero(ddlCountry.SelectedValue),
            CityName = txtCityName.Text.Trim(),
            CityCode = txtCityCode.Text.Trim()
        };

        bool success;

        if (IsEditMode)
        {
            cityObj.CityId = CityIdParam;
            success = cityObj.Save();
        }
        else
        {
            success = cityObj.Add();
        }

        if (success)
        {
            toastrSuccess(IsEditMode ? "City updated successfully." : "City created successfully.");
            Response.Redirect("~/Admin/CityList.aspx");
        }
        else
        {
            toastrError(string.IsNullOrEmpty(cityObj.ErrMessage) ? "Failed to save city." : cityObj.ErrMessage);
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
