using System;
using System.Data;
using System.Text;
using System.Web;
using SelectPdf;
using System.IO;

public static class MemberPdfHelper
{
    // =========================================================
    // MAIN METHOD
    // =========================================================

    public static byte[] GeneratePdf(
      MemberPdfData data,
      MemberPdfType pdfType)
    {
        if (data == null)
            throw new Exception("PDF data is missing.");

        string html = BuildHtml(data, pdfType);

        HtmlToPdf converter = new HtmlToPdf();

        converter.Options.PdfPageSize = PdfPageSize.A4;
        converter.Options.PdfPageOrientation = PdfPageOrientation.Portrait;

        converter.Options.MarginTop = 20;
        converter.Options.MarginBottom = 20;
        converter.Options.MarginLeft = 20;
        converter.Options.MarginRight = 20;

        // Allow SelectPdf to resolve relative image paths
        string baseUrl =
            HttpContext.Current.Server.MapPath("~/Admin/");

        PdfDocument doc =
            converter.ConvertHtmlString(html, baseUrl);

        try
        {
            return doc.Save();
        }
        finally
        {
            doc.Close();
        }
    }


    public static string ResolveCountryName(string countryId)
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

    public static string ResolveCityName(string countryId, string cityId)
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
    public static string ResolveBloodGroup(string bloodGroupId)
    {
        if (string.IsNullOrEmpty(bloodGroupId))
            return "";

        var bloodGroupObj = new clsmembers();
        DataSet ds = new DataSet();

        if (bloodGroupObj.SearchBloodGroup(ref ds) &&
            ds.Tables.Count > 0)
        {
            foreach (DataRow row in ds.Tables[0].Rows)
            {
                if (row["BloodGroupID"].ToString() == bloodGroupId)
                    return row["BloodGroup"].ToString();
            }
        }

        return "";
    }

    public static string ResolveMemberType(string categoryId)
    {
        if (string.IsNullOrEmpty(categoryId)) return "";
        var categoryObj = new clsmemberCategory();
        DataSet ds = new DataSet();
        if (categoryObj.LoadCategories(ref ds) && ds.Tables.Count > 0)
        {
            foreach (DataRow row in ds.Tables[0].Rows)
                if (row["CategoryID"].ToString() == categoryId)
                    return row["Category"].ToString();
        }
        return "";
    }

    public static string ResolveFamilyName(
        string familyId,
        string companyId)
    {
        if (string.IsNullOrEmpty(familyId))
            return "";

        var familyNameObj = new clsmembers
        {
            CompanyID = companyId
        };

        DataSet ds = new DataSet();

        if (familyNameObj.SearchFamilyName(ref ds) &&
            ds.Tables.Count > 0)
        {
            foreach (DataRow row in ds.Tables[0].Rows)
            {
                if (row["FamilyID"].ToString() == familyId)
                    return row["FamilyName"].ToString();
            }
        }

        return "";
    }

    private static string GetImageSrc(string picPath)
    {
        string physicalPath;

        if (!string.IsNullOrWhiteSpace(picPath))
        {
            physicalPath = HttpContext.Current.Server.MapPath(picPath);
        }
        else
        {
            physicalPath = HttpContext.Current.Server.MapPath("~/Images/avatar.jpg");
        }

        if (!File.Exists(physicalPath))
            return "";

        byte[] imageBytes = File.ReadAllBytes(physicalPath);

        string extension = Path.GetExtension(physicalPath)
                                  .ToLowerInvariant();

        string mimeType = "image/png";

        if (extension == ".jpg" || extension == ".jpeg")
            mimeType = "image/jpeg";
        else if (extension == ".gif")
            mimeType = "image/gif";

        return "data:" + mimeType + ";base64," +
               Convert.ToBase64String(imageBytes);
    }

    private static string RowPhotoImg(string picPath)
    {
        string src = GetImageSrc(picPath);
        if (string.IsNullOrEmpty(src)) return "";
        return "<img src='" + src + "' style='width:36px;height:36px;object-fit:cover;border-radius:50%;border:1px solid #d0d5db;' />";
    }

    private static string BuildHtml(
        MemberPdfData data,
        MemberPdfType pdfType)
    {
        StringBuilder html = new StringBuilder();


        html.Append(@"
<!DOCTYPE html>
<html>
<head>
<meta charset='utf-8' />

<style>

    body {
        font-family: Arial, Helvetica, sans-serif;
        font-size: 12px;
        color: #222;
        margin: 0;
        padding: 0;
        background: #fff;
    }

    .top-ribbon {
        height: 6px;
        background: #154360;
        border-radius: 4px 4px 0 0;
        margin-bottom: 14px;
    }

    .pdf-container {
        border: 1px solid #dfe3e8;
        border-radius: 10px;
        padding: 16px 20px 20px 20px;
    }

.photo-cell {
    width: 100px;
    text-align: center;
    vertical-align: middle;
}

.member-photo {
    width: 108px;
    height: 108px;
    object-fit: cover;
    border: 2px solid #fff;
    border-radius: 8px;
    box-shadow: 0 0 0 1px #d0d5db;
}

.profile-table {
    table-layout: fixed;
}

.profile-table .field-cell {
    border: none;
    border-bottom: 1px dotted #d9dee4;
    padding: 7px 10px;
    vertical-align: top;
}

.profile-table .photo-cell {
    border: none;
    width: 118px;
}

.profile-table tr:nth-child(even) td {
    background: transparent;
}

.field-label {
    display: block;
    font-size: 8px;
    text-transform: uppercase;
    letter-spacing: 0.05em;
    color: #8a92a3;
    font-weight: bold;
    margin-bottom: 3px;
}

.field-value {
    display: block;
    font-size: 11px;
    color: #20242c;
    font-weight: 600;
    word-wrap: break-word;
}

.field-value.strong {
    font-size: 14px;
    color: #154360;
}

.status-pill {
    display: inline-block;
    padding: 2px 9px;
    border-radius: 9px;
    font-size: 9.5px;
    font-weight: 700;
}

.status-pill.active {
    background: #e3f6ea;
    color: #1a7f43;
}

.status-pill.inactive {
    background: #f1f2f4;
    color: #6c757d;
}

    .header-table {
        width: 100%;
        border: none;
        border-collapse: collapse;
        margin-bottom: 6px;
    }

    .header-table td {
        border: none;
        padding: 0;
    }

    .logo-cell {
        width: 78px;
        vertical-align: middle;
    }

    .logo-cell img {
        width: 66px;
        height: 66px;
        object-fit: contain;
        border-radius: 8px;
    }

    .org-text-cell {
        text-align: center;
        vertical-align: middle;
    }

    .org-spacer-cell {
        width: 78px;
    }

    .header h1 {
        font-size: 20px;
        margin: 0 0 4px 0;
        color: #154360;
        letter-spacing: 0.03em;
    }

    .header h2 {
        font-size: 12.5px;
        font-weight: normal;
        margin: 0 0 5px 0;
        color: #444;
    }

    .header .contact-line {
        font-size: 10px;
        margin: 0;
        color: #555;
    }

    .printed-on {
        text-align: right;
        font-size: 8.5px;
        color: #8a92a3;
        font-style: italic;
        margin: 2px 0 10px 0;
    }

    .main-title {
        text-align: center;
        font-size: 15px;
        font-weight: bold;
        color: #fff;
        background: #154360;
        margin: 10px 0 0 0;
        padding: 8px;
        border-radius: 6px;
        letter-spacing: 0.04em;
        text-transform: uppercase;
    }

    .section-title {
        background: #154360;
        color: #fff;
        border-radius: 6px 6px 0 0;
        padding: 6px 10px;
        font-size: 12px;
        font-weight: bold;
        margin-top: 14px;
        letter-spacing: 0.03em;
        text-transform: uppercase;
    }

    table {
        width: 100%;
        border-collapse: separate;
        border-spacing: 0;
        border: 1px solid #d0d5db;
        border-radius: 0 0 6px 6px;
        overflow: hidden;
        margin-bottom: 10px;
    }

    th,
    td {
        border-bottom: 1px solid #e3e7ec;
        border-right: 1px solid #e3e7ec;
        padding: 5px 6px;
        vertical-align: top;
        font-size: 10px;
    }

    th:last-child,
    td:last-child {
        border-right: none;
    }

    tr:last-child td {
        border-bottom: none;
    }

    th {
        background: #eef3f7;
        color: #154360;
        font-weight: bold;
        text-align: center;
    }

    tr:nth-child(even) td {
        background: #f8fafb;
    }

    .info-table td {
        font-size: 11px;
    }

    .label {
        font-weight: bold;
        color: #154360;
    }

    .no-data {
        text-align: center;
        padding: 8px;
        font-style: italic;
        color: #8a92a3;
    }

</style>

</head>

<body>

<div class='top-ribbon'></div>
<div class='pdf-container'>
");


        string logoSrc = GetImageSrc("~/Images/Jamaat-Logo.jpeg");
        string logoImgHtml = string.IsNullOrWhiteSpace(logoSrc)
            ? ""
            : "<img src='" + logoSrc + "' alt='KSVJ Logo' />";

        html.Append(@"
<table class='header-table'>
    <tr>
        <td class='logo-cell'>" + logoImgHtml + @"</td>
        <td class='org-text-cell'>
            <div class='header'>
                <h1>Kathiawar Sunni Vohra Jamat</h1>
                <h2>553/C, Haji Suleman Haji Omer Street, Adamjee Nagar, K.C.H.S. Karachi-75350</h2>
                <p class='contact-line'>Email: ksvj_karachi@yahoo.com &nbsp;&#124;&nbsp; Phone: 021-34931434</p>
            </div>
        </td>
        <td class='org-spacer-cell'></td>
    </tr>
</table>

<div class='printed-on'>Printed on " + DateTime.Now.ToString("dd MMM yyyy, hh:mm tt") + @"</div>

<div class='main-title'>
");

        if (pdfType == MemberPdfType.RegistrationApproval)
        {
            html.Append("Member Registration Information");
        }
        else
        {
            html.Append("Member Information");
        }

        html.Append(@"
</div>
");


        // =========================================================
        // PERSONAL INFORMATION
        // =========================================================

        html.Append(BuildPersonalInformation(data, pdfType));


        // =========================================================
        // COMMON SECTIONS
        // =========================================================

        html.Append(@"
<div class='section-title'>
    Professional Information
</div>
");

        html.Append(BuildProfessionalTable(data.Professional));


        html.Append(@"
<div class='section-title'>
    Educational Information
</div>
");

        html.Append(BuildEducationTable(data.Education));


        html.Append(@"
<div class='section-title'>
    Wife Information
</div>
");

        html.Append(BuildWifeTable(data.Wife));


        html.Append(@"
<div class='section-title'>
    Children Information
</div>
");

        html.Append(BuildChildrenTable(data.Children));


        html.Append(@"
</div>
</body>
</html>
");

        return html.ToString();
    }

    private static string BuildPersonalInformation(
        MemberPdfData data,
        MemberPdfType pdfType)
    {
        StringBuilder html = new StringBuilder();

        html.Append(@"
<div class='section-title'>
    Personal Information
</div>
");

        // =========================================================
        // REGISTRATION APPROVAL
        // =========================================================

        if (pdfType == MemberPdfType.RegistrationApproval)
        {
            html.Append("<table class='info-table'>");

            html.Append(@"
<tr>
    <td>
        <span class='label'>Member Type:</span>
        " + Encode(data.MemberType) + @"
    </td>

    <td>
        <span class='label'>Name:</span>
        " + Encode(data.MemberName) + @"
    </td>

    <td class='photo-cell' rowspan='7'>
");

         
            // PHOTO
            string photoSrc = GetImageSrc(data.PicPath);

            if (!string.IsNullOrWhiteSpace(photoSrc))
            {
                html.Append(@"
        <img src='" + photoSrc + @"'
             class='member-photo' />
    ");
            }

            html.Append(@"
    </td>
</tr>

<tr>
    <td>
        <span class='label'>Father/Husband Name:</span>
        " + Encode(data.FatherName) + @"
    </td>

    <td>
        <span class='label'>Gender:</span>
        " + Encode(data.Gender) + @"
    </td>
</tr>

<tr>
    <td>
        <span class='label'>DOB:</span>
        " + Encode(data.DOB) + @"
    </td>

    <td>
        <span class='label'>Cell #:</span>
        " + Encode(data.CellNo) + @"
    </td>
</tr>

<tr>
    <td>
        <span class='label'>Family Name:</span>
        " + Encode(data.Family) + @"
    </td>

    <td>
        <span class='label'>E-mail ID:</span>
        " + Encode(data.Email) + @"
    </td>
</tr>

<tr>
    <td>
        <span class='label'>CNIC No:</span>
        " + Encode(data.CNIC) + @"
    </td>

    <td>
        <span class='label'>Current Country:</span>
        " + Encode(data.Country) + @"
    </td>
</tr>

<tr>
    <td>
        <span class='label'>Marital Status:</span>
        " + Encode(data.MaritalStatus) + @"
    </td>

    <td>
        <span class='label'>Current City:</span>
        " + Encode(data.City) + @"
    </td>
</tr>

<tr>
    <td>
        <span class='label'>Blood Group:</span>
        " + Encode(data.BloodGroup) + @"
    </td>

    <td></td>
</tr>

<tr>
    <td colspan='3'>
        <span class='label'>Current Address:</span>
        " + Encode(data.Address) + @"
    </td>
</tr>
");

            html.Append("</table>");
        }

        // =========================================================
        // MEMBER INFORMATION
        // =========================================================

        else
        {
            string photoSrc = GetImageSrc(data.PicPath);
            string photoImg = string.IsNullOrWhiteSpace(photoSrc)
                ? ""
                : "<img src='" + photoSrc + "' class='member-photo' />";

            bool isActive = data.Status == "0";
            string statusPill = "<span class='status-pill " + (isActive ? "active" : "inactive") + "'>"
                + (isActive ? "Active" : "Inactive") + "</span>";

            html.Append(@"
<table class='info-table profile-table'>
<tr>
    <td class='field-cell'>
        <span class='field-label'>Membership #</span>
        <span class='field-value'>" + Encode(data.MembershipNo) + @"</span>
    </td>
    <td class='field-cell'>
        <span class='field-label'>Membership Date</span>
        <span class='field-value'>" + Encode(data.MembershipDate) + @"</span>
    </td>
    <td class='field-cell'>
        <span class='field-label'>Status</span>
        <span class='field-value'>" + statusPill + @"</span>
    </td>
    <td class='photo-cell' rowspan='6'>" + photoImg + @"</td>
</tr>

<tr>
    <td class='field-cell' colspan='3'>
        <span class='field-label'>Name</span>
        <span class='field-value strong'>" + Encode(data.MemberName) + @"</span>
    </td>
</tr>

<tr>
    <td class='field-cell'>
        <span class='field-label'>Member Type</span>
        <span class='field-value'>" + Encode(data.MemberType) + @"</span>
    </td>
    <td class='field-cell'>
        <span class='field-label'>Father Name</span>
        <span class='field-value'>" + Encode(data.FatherName) + @"</span>
    </td>
    <td class='field-cell'>
        <span class='field-label'>Gender</span>
        <span class='field-value'>" + Encode(data.Gender) + @"</span>
    </td>
</tr>

<tr>
    <td class='field-cell'>
        <span class='field-label'>CNIC</span>
        <span class='field-value'>" + Encode(data.CNIC) + @"</span>
    </td>
    <td class='field-cell'>
        <span class='field-label'>Cell No</span>
        <span class='field-value'>" + Encode(data.CellNo) + @"</span>
    </td>
    <td class='field-cell'>
        <span class='field-label'>Date of Birth</span>
        <span class='field-value'>" + Encode(data.DOB) + @"</span>
    </td>
</tr>

<tr>
    <td class='field-cell'>
        <span class='field-label'>Email</span>
        <span class='field-value'>" + Encode(data.Email) + @"</span>
    </td>
    <td class='field-cell'>
        <span class='field-label'>Blood Group</span>
        <span class='field-value'>" + Encode(data.BloodGroup) + @"</span>
    </td>
    <td class='field-cell'>
        <span class='field-label'>Marital Status</span>
        <span class='field-value'>" + Encode(data.MaritalStatus) + @"</span>
    </td>
</tr>

<tr>
    <td class='field-cell'>
        <span class='field-label'>Family</span>
        <span class='field-value'>" + Encode(data.Family) + @"</span>
    </td>
    <td class='field-cell'>
        <span class='field-label'>Country</span>
        <span class='field-value'>" + Encode(data.Country) + @"</span>
    </td>
    <td class='field-cell'>
        <span class='field-label'>City</span>
        <span class='field-value'>" + Encode(data.City) + @"</span>
    </td>
</tr>

<tr>
    <td class='field-cell' colspan='4'>
        <span class='field-label'>Address</span>
        <span class='field-value'>" + Encode(data.Address) + @"</span>
    </td>
</tr>
</table>
");
        }

        return html.ToString();
    }
    private static string BuildEducationTable(DataTable table)
    {
        StringBuilder html = new StringBuilder();

        html.Append(@"
<table>

<tr>
    <th style='width:8%;'>#</th>
    <th style='width:18%;'>Qualification</th>
    <th style='width:18%;'>Specialization</th>
    <th style='width:20%;'>Degree</th>
    <th style='width:15%;'>Year</th>
    <th style='width:21%;'>Description</th>
</tr>
");

        if (table == null || table.Rows.Count == 0)
        {
            html.Append(@"
<tr>
    <td colspan='6' class='no-data'>
        No educational information available.
    </td>
</tr>
");

            html.Append("</table>");

            return html.ToString();
        }

        int count = 1;

        foreach (DataRow row in table.Rows)
        {
            html.Append("<tr>");

            html.Append("<td>" + count + "</td>");

            html.Append("<td>" +
                Encode(GetValue(row, "HighestQualification")) +
                "</td>");

            html.Append("<td>" +
                Encode(GetValue(row, "AreaofSpecialization")) +
                "</td>");

            html.Append("<td>" +
                Encode(GetValue(row, "DegreeTitle")) +
                "</td>");

            html.Append("<td>" +
                Encode(GetValue(row, "DegreeCompleteInYear")) +
                "</td>");

            html.Append("<td>" +
                Encode(GetValue(row, "Description")) +
                "</td>");

            html.Append("</tr>");

            count++;
        }

        html.Append("</table>");

        return html.ToString();
    }


    private static string BuildProfessionalTable(DataTable table)
    {
        StringBuilder html = new StringBuilder();

        html.Append(@"
<table>

<tr>
    <th style='width:8%;'>#</th>
    <th style='width:18%;'>Profession</th>
    <th style='width:24%;'>Company</th>
    <th style='width:20%;'>Position</th>
    <th style='width:15%;'>Experience</th>
    <th style='width:15%;'>Status</th>
</tr>
");

        if (table == null || table.Rows.Count == 0)
        {
            html.Append(@"
<tr>
    <td colspan='6' class='no-data'>
        No professional information available.
    </td>
</tr>
");

            html.Append("</table>");

            return html.ToString();
        }

        int count = 1;

        foreach (DataRow row in table.Rows)
        {
            html.Append("<tr>");

            html.Append("<td>" + count + "</td>");

            html.Append("<td>" +
                Encode(GetValue(row, "CurrentProfession")) +
                "</td>");

            html.Append("<td>" +
                Encode(GetValue(row, "CompanyName")) +
                "</td>");

            html.Append("<td>" +
                Encode(GetValue(row, "CurrentPosition")) +
                "</td>");

            html.Append("<td>" +
                Encode(GetValue(row, "ProfessionalExperience")) +
                "</td>");

            html.Append("<td>" +
                Encode(GetValue(row, "EmployeeUnEmployeed")) +
                "</td>");

            html.Append("</tr>");

            count++;
        }

        html.Append("</table>");

        return html.ToString();
    }

    private static string BuildWifeTable(DataTable table)
    {
        StringBuilder html = new StringBuilder();

        html.Append(@"
<table>

<tr>
    <th style='width:6%;'>#</th>
    <th style='width:8%;'>Photo</th>
    <th style='width:14%;'>Wife Name</th>
    <th style='width:11%;'>Family</th>
    <th style='width:14%;'>Father</th>
    <th style='width:8%;'>Marital</th>
    <th style='width:9%;'>DOB</th>
    <th style='width:10%;'>CNIC</th>
    <th style='width:10%;'>Cell</th>
    <th style='width:10%;'>Email</th>
</tr>
");

        if (table == null || table.Rows.Count == 0)
        {
            html.Append(@"
<tr>
    <td colspan='10' class='no-data'>
        No wife information available.
    </td>
</tr>
");

            html.Append("</table>");

            return html.ToString();
        }

        int count = 1;

        foreach (DataRow row in table.Rows)
        {
            string father = "";

            string isFatherMember =
                GetValue(row, "IsFatherMember");

            if (isFatherMember == "1" ||
                isFatherMember.Equals("true", StringComparison.OrdinalIgnoreCase))
            {
                father = GetValue(row, "FatherId");
            }
            else
            {
                father = GetValue(row, "WifeFatherName");
            }

            html.Append("<tr>");

            html.Append("<td>" + count + "</td>");

            html.Append("<td>" + RowPhotoImg(GetValue(row, "PicPath")) + "</td>");

            html.Append("<td>" +
                Encode(GetValue(row, "WifeName")) +
                "</td>");

            html.Append("<td>" +
                Encode(GetValue(row, "MemberFamilyName")) +
                "</td>");

            html.Append("<td>" +
                Encode(father) +
                "</td>");

            string maritalStatus = GetValue(row, "MaritalStatus");

            maritalStatus = maritalStatus == "0"
                ? "Married"
                : maritalStatus == "1"
                    ? "Single"
                    : maritalStatus;

            html.Append("<td>" +
                Encode(maritalStatus) +
                "</td>");

            html.Append("<td>" +
                Encode(ToHtmlDateValue(GetValue(row, "DOB"))) +
                "</td>");

            html.Append("<td>" +
                Encode(GetValue(row, "CNICNo")) +
                "</td>");

            html.Append("<td>" +
                Encode(GetValue(row, "CellNo")) +
                "</td>");

            html.Append("<td>" +
                Encode(GetValue(row, "EmailID")) +
                "</td>");

            html.Append("</tr>");

            count++;
        }

        html.Append("</table>");

        return html.ToString();
    }


    private static string BuildChildrenTable(DataTable table)
    {
        StringBuilder html = new StringBuilder();

        html.Append(@"
<table>

<tr>
    <th style='width:5%;'>#</th>
    <th style='width:7%;'>Photo</th>
    <th style='width:11%;'>Membership #</th>
    <th style='width:13%;'>Name</th>
    <th style='width:11%;'>Mother</th>
    <th style='width:7%;'>Gender</th>
    <th style='width:9%;'>DOB</th>
    <th style='width:9%;'>B-Form</th>
    <th style='width:8%;'>Blood Group</th>
    <th style='width:8%;'>Marital</th>
    <th style='width:11%;'>Husband</th>
</tr>
");

        if (table == null || table.Rows.Count == 0)
        {
            html.Append(@"
<tr>
    <td colspan='11' class='no-data'>
        No children information available.
    </td>
</tr>
");

            html.Append("</table>");

            return html.ToString();
        }

        int count = 1;

        foreach (DataRow row in table.Rows)
        {
            string husband = "";

            string isHusbandMember =
                GetValue(row, "IsHusbandMember");

            if (isHusbandMember == "1" ||
                isHusbandMember.Equals("true", StringComparison.OrdinalIgnoreCase))
            {
                husband = GetValue(row, "HusbandId");
            }

            html.Append("<tr>");

            html.Append("<td>" + count + "</td>");

            html.Append("<td>" + RowPhotoImg(GetValue(row, "PicPath")) + "</td>");

            html.Append("<td>" +
                Encode(GetValue(row, "ChildMemberShipNo")) +
                "</td>");

            html.Append("<td>" +
                Encode(GetValue(row, "ChildName")) +
                "</td>");

            html.Append("<td>" +
                Encode(GetValue(row, "MotherName")) +
                "</td>");

            html.Append("<td>" +
                Encode(GetValue(row, "Genders")) +
                "</td>");

            html.Append("<td>" +
                Encode(ToHtmlDateValue(GetValue(row, "DOB"))) +
                "</td>");

            html.Append("<td>" +
                Encode(GetValue(row, "BFormNo")) +
                "</td>");

            html.Append("<td>" +
                Encode(GetValue(row, "BloodGroup")) +
                "</td>");

            html.Append("<td>" +
                Encode(GetValue(row, "MartialStatus")) +
                "</td>");

            html.Append("<td>" +
                Encode(husband) +
                "</td>");

            html.Append("</tr>");

            count++;
        }

        html.Append("</table>");

        return html.ToString();
    }


    // =========================================================
    // SAFE DATATABLE VALUE
    // =========================================================

    private static string GetValue(DataRow row, string columnName)
    {
        if (row == null ||
            row.Table == null ||
            !row.Table.Columns.Contains(columnName) ||
            row[columnName] == DBNull.Value)
        {
            return "";
        }

        return row[columnName].ToString();
    }


    // =========================================================
    // HTML ENCODE
    // =========================================================

    private static string Encode(string value)
    {
        if (string.IsNullOrEmpty(value))
            return "";

        return HttpUtility.HtmlEncode(value);
    }


    // =========================================================
    // DATE FORMAT
    // =========================================================

    private static string ToHtmlDateValue(string displayDate)
    {
        if (string.IsNullOrWhiteSpace(displayDate))
            return "";

        DateTime dt;

        if (DateTime.TryParseExact(
            displayDate,
            modGeneral.SHORTDATEFORMATDISPLAY,
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None,
            out dt))
        {
            return dt.ToString("dd-MM-yyyy");
        }

        if (DateTime.TryParse(displayDate, out dt))
        {
            return dt.ToString("dd-MM-yyyy");
        }

        return displayDate;
    }
}