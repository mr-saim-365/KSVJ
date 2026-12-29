using System;

public partial class CountryManage : System.Web.UI.Page
{
    private string CurrentUserId => Session["UserId"]?.ToString();

    private string CountryIdParam => Request.QueryString["id"];
    private bool IsEditMode => !string.IsNullOrEmpty(CountryIdParam);

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            BindCurrencyDropdown();

            if (IsEditMode)
            {
                litPageTitle.Text = "Edit Country";
                LoadCountryForEdit(CountryIdParam);
            }
            else
            {
                litPageTitle.Text = "Add Country";
            }
        }
    }

    private void BindCurrencyDropdown()
    {
        var currencyObj = new clsCurrency();
        currencyObj.FillDropDownCurrency(ref ddlCurrency, "Select Currency");
    }

    private void LoadCountryForEdit(string countryId)
    {
        var countryObj = new cls_Country { CountryID = countryId };

        if (!countryObj.Load())
        {
            toastrError(countryObj.ErrMessage);
            Response.Redirect("~/Admin/CountryList.aspx");
            return;
        }

        hdnCountryId.Value = countryObj.CountryID;
        txtCountryName.Text = countryObj.CountryName;
        txtCountryCode.Text = countryObj.CountryCode;

        if (!string.IsNullOrEmpty(countryObj.CurrencyCode))
        {
            var item = ddlCurrency.Items.FindByValue(countryObj.CurrencyCode);
            if (item != null)
                ddlCurrency.SelectedValue = countryObj.CurrencyCode;
        }
    }

    /// <summary>
    /// modGeneral.PopulateDropDown always uses "0" as the placeholder item's value
    /// regardless of the bound column's real type - convert that back to blank so
    /// gFixQuotes turns an unselected currency into NULL, not the literal text "0".
    /// </summary>
    private string NullIfZero(string val)
    {
        return val == "0" ? "" : val;
    }

    protected void btnBack_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/CountryList.aspx");
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        if (!Page.IsValid)
            return;

        var countryObj = new cls_Country
        {
            CountryName = txtCountryName.Text.Trim(),
            CountryCode = txtCountryCode.Text.Trim(),
            CurrencyCode = NullIfZero(ddlCurrency.SelectedValue),
            LastUpdateUser = CurrentUserId
        };

        bool success;

        if (IsEditMode)
        {
            countryObj.CountryID = CountryIdParam;
            success = countryObj.Save();
        }
        else
        {
            success = countryObj.Add();
        }

        if (success)
        {
            toastrSuccess(IsEditMode ? "Country updated successfully." : "Country created successfully.");
            Response.Redirect("~/Admin/CountryList.aspx");
        }
        else
        {
            toastrError(string.IsNullOrEmpty(countryObj.ErrMessage) ? "Failed to save country." : countryObj.ErrMessage);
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
