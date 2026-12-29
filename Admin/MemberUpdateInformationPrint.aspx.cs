using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class Admin_MemberUpdateInformationPrint : System.Web.UI.Page
{

    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            string memberId = Request.QueryString["memberId"];

            if (string.IsNullOrWhiteSpace(memberId))
            {
                litPrintView.Text =
                    "<div style='color:red;font-size:20px;'>Member ID is missing.</div>";
                return;
            }

            litPrintView.Text = BuildPrintHtml(memberId);

            ClientScript.RegisterStartupScript(
                GetType(),
                "printPage",
                "setTimeout(function(){ window.print(); }, 500);",
                true
            );
        }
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

    private string ResolveBloodGroup(string bloodGroupId)
    {
        if (string.IsNullOrEmpty(bloodGroupId)) return "";
        var bloodGroupObj = new clsmembers();
        DataSet ds = new DataSet();
        if (bloodGroupObj.SearchBloodGroup(ref ds) && ds.Tables.Count > 0)
        {
            foreach (DataRow row in ds.Tables[0].Rows)
                if (row["BloodGroupID"].ToString() == bloodGroupId)
                    return row["BloodGroup"].ToString();
        }
        return "";
    }

    private string ResolveFamilyName(string familyId)
    {
        if (string.IsNullOrEmpty(familyId)) return "";
        var familyNameObj = new clsmembers { CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();
        if (familyNameObj.SearchFamilyName(ref ds) && ds.Tables.Count > 0)
        {
            foreach (DataRow row in ds.Tables[0].Rows)
                if (row["FamilyID"].ToString() == familyId)
                    return row["FamilyName"].ToString();
        }
        return "";
    }

    private string BuildPrintHtml(string memberId)
    {
        var sb = new System.Text.StringBuilder();

        // ---- Personal Info ----
        var reg = new clsMemberRegistrationTemp { MemberID = memberId, CompanyID = CurrentCompanyId };
        reg.LoadMemberMst();

        sb.Append("<div class='print-section-title'>Personal Information</div>");
        sb.Append("<div class='print-personal-grid'>");
        sb.Append("<div class='print-field'><b>Member Type:</b> " + Server.HtmlEncode(reg.DughterOfJamat == "1" ? "Daughter of Jamat" : "Member") + "</div>");
        sb.Append("<div class='print-field'><b>Membership #:</b> " + Server.HtmlEncode(reg.MemberShipNo) + "</div>");
        sb.Append("<div class='print-field'><b>Membership Date:</b> " + Server.HtmlEncode(reg.MemberShipDt) + "</div>");
        sb.Append("<div class='print-field'><b>Name:</b> " + Server.HtmlEncode(((reg.Title ?? "") + " " + (reg.MemberName ?? "")).Trim()) + "</div>");
        sb.Append("<div class='print-field'><b>Father/Husband Name:</b> " + Server.HtmlEncode(reg.MemberFatherName) + "</div>");
        sb.Append("<div class='print-field'><b>Family Name:</b> " + Server.HtmlEncode(ResolveFamilyName(reg.FamilyID)) + "</div>");
        sb.Append("<div class='print-field'><b>Gender:</b> " + Server.HtmlEncode(reg.Gender == "1" ? "Female" : "Male") + "</div>");
        sb.Append("<div class='print-field'><b>DOB:</b> " + Server.HtmlEncode(reg.DOB) + "</div>");
        sb.Append("<div class='print-field'><b>CNIC No:</b> " + Server.HtmlEncode(reg.CNICNo) + "</div>");
        sb.Append("<div class='print-field'><b>Cell #:</b> " + Server.HtmlEncode(reg.CellNo) + "</div>");
        sb.Append("<div class='print-field'><b>E-mail ID:</b> " + Server.HtmlEncode(reg.EmailID) + "</div>");
        sb.Append("<div class='print-field'><b>Current Country:</b> " + Server.HtmlEncode(ResolveCountryName(reg.FromCountryID)) + "</div>");
        sb.Append("<div class='print-field'><b>Current City:</b> " + Server.HtmlEncode(ResolveCityName(reg.FromCountryID, reg.FromCityID)) + "</div>"); ;
        sb.Append("<div class='print-field'><b>Marital Status:</b> " + Server.HtmlEncode(reg.MartialStatus == "1" ? "Married" : "Single") + "</div>");
        sb.Append("<div class='print-field'><b>Blood Group:</b> " + Server.HtmlEncode(ResolveBloodGroup(reg.BloodGroupID)) + "</div>");
        sb.Append("<div class='print-field' style='grid-column:1/-1;'><b>Current Address:</b> " + Server.HtmlEncode(reg.PostalAddress) + "</div>");
        sb.Append("</div>");

        // ---- Professional Info ----
        sb.Append("<div class='print-section-title'>Professional Information</div>");
        var proObj = new clsMemberRegistrationTemp { MemberID = memberId, CompanyID = CurrentCompanyId };
        DataSet proDs = new DataSet();
        proObj.LoadProfessionalDetDataSet(ref proDs);
        if (proDs.Tables.Count > 0 && proDs.Tables[0].Rows.Count > 0)
        {
            sb.Append("<table class='print-table'><tr><th>Company Name</th><th>Current Position</th><th>Profession</th><th>Experience</th><th>Employed Status</th></tr>");
            foreach (DataRow row in proDs.Tables[0].Rows)
            {
                sb.Append("<tr><td>" + Server.HtmlEncode(row["CompanyName"].ToString()) + "</td>"
                    + "<td>" + Server.HtmlEncode(row["CurrentPosition"].ToString()) + "</td>"
                    + "<td>" + Server.HtmlEncode(row["CurrentProfession"].ToString()) + "</td>"
                    + "<td>" + Server.HtmlEncode(row["ProfessionalExperience"].ToString()) + "</td>"
                    + "<td>" + Server.HtmlEncode(row["EmployeeUnEmployeed"].ToString()) + "</td></tr>");
            }
            sb.Append("</table>");
        }
        else sb.Append("<div class='print-empty'>No professional information available</div>");

        // ---- Educational Info ----
        sb.Append("<div class='print-section-title'>Educational Information</div>");
        var eduObj = new clsMemberRegistrationTemp { MemberID = memberId, CompanyID = CurrentCompanyId };
        DataSet eduDs = new DataSet();
        eduObj.LoadEducationDetDataSet(ref eduDs);
        if (eduDs.Tables.Count > 0 && eduDs.Tables[0].Rows.Count > 0)
        {
            sb.Append("<table class='print-table'><tr><th>Qualification</th><th>Specialization</th></tr>");
            foreach (DataRow row in eduDs.Tables[0].Rows)
            {
                sb.Append("<tr><td>" + Server.HtmlEncode(row["HighestQualification"].ToString()) + "</td>"
                    + "<td>" + Server.HtmlEncode(row["AreaofSpecialization"].ToString()) + "</td></tr>");
            }
            sb.Append("</table>");
        }
        else sb.Append("<div class='print-empty'>No educational information available</div>");

        // ---- Wife Info ----
        sb.Append("<div class='print-section-title'>Wife Information</div>");
        var wifeObj = new clsMemberRegistrationTemp { MemberID = memberId, CompanyID = CurrentCompanyId };
        DataSet wifeDs = new DataSet();
        wifeObj.LoadWifeDetDataSet(ref wifeDs);
        if (wifeDs.Tables.Count > 0 && wifeDs.Tables[0].Rows.Count > 0)
        {
            sb.Append("<table class='print-table'><tr><th>Wife Name</th><th>Father</th><th>Family</th><th>DOB</th><th>CNIC</th><th>Cell #</th><th>Email</th><th>Marriage Date</th><th>Blood Group</th></tr>");
            foreach (DataRow row in wifeDs.Tables[0].Rows)
            {
                sb.Append("<tr><td>" + Server.HtmlEncode(row["WifeName"].ToString()) + "</td>"
                    + "<td>" + Server.HtmlEncode(row["WifeFatherName"].ToString()) + "</td>"
                    + "<td>" + Server.HtmlEncode(row["MemberFamilyName"].ToString()) + "</td>"
                    + "<td>" + Server.HtmlEncode(ToHtmlDateValue(row["DOB"].ToString())) + "</td>"
                    + "<td>" + Server.HtmlEncode(row["CNICNo"].ToString()) + "</td>"
                    + "<td>" + Server.HtmlEncode(row["CellNo"].ToString()) + "</td>"
                    + "<td>" + Server.HtmlEncode(row["EmailID"].ToString()) + "</td>"
                    + "<td>" + Server.HtmlEncode(ToHtmlDateValue(row["MarriageDt"].ToString())) + "</td>"
                    + "<td>" + Server.HtmlEncode(row["BloodGroup"].ToString()) + "</td></tr>");
            }
            sb.Append("</table>");
        }
        else sb.Append("<div class='print-empty'>No wife information available</div>");

        // ---- Children Info ----
        sb.Append("<div class='print-section-title'>Children Information</div>");
        var childObj = new clsMemberRegistrationTemp { MemberID = memberId, CompanyID = CurrentCompanyId };
        DataSet childDs = new DataSet();
        childObj.LoadChildDetDataSet(ref childDs);
        if (childDs.Tables.Count > 0 && childDs.Tables[0].Rows.Count > 0)
        {
            sb.Append("<table class='print-table'><tr><th>Membership ID</th><th>Child Name</th><th>Gender</th><th>B-Form #</th><th>Blood Group</th><th>Date of Birth</th></tr>");
            foreach (DataRow row in childDs.Tables[0].Rows)
            {
                sb.Append("<tr><td>" + Server.HtmlEncode(row["ChildMemberShipNo1"].ToString()) + "</td>"
                    + "<td>" + Server.HtmlEncode(row["ChildName"].ToString()) + "</td>"
                    + "<td>" + Server.HtmlEncode(row["Genders"].ToString()) + "</td>"
                    + "<td>" + Server.HtmlEncode(row["BFormNo"].ToString()) + "</td>"
                    + "<td>" + Server.HtmlEncode(row["BloodGroup"].ToString()) + "</td>"
                    + "<td>" + Server.HtmlEncode(ToHtmlDateValue(row["DOB"].ToString())) + "</td></tr>");
            }
            sb.Append("</table>");
        }
        else sb.Append("<div class='print-empty'>No children information available</div>");

        return sb.ToString();
    }
}