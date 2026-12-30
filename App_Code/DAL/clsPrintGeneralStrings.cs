// ════════════════════════════════════════════════════════════════
//  clsPrintGeneralStrings.cs  —  App_Code/clsPrintGeneralStrings.cs
//  C# conversion of clsPrintGeneralStrings.vb. Inherits cls_Database.
//  Server time -> UTC -> Pakistan Standard Time, plus print helpers.
// ════════════════════════════════════════════════════════════════
using System;
using System.Globalization;
using System.Web;
using System.Web.UI.WebControls;

public class clsPrintGeneralStrings : cls_Database
{
    private DateTime serverTime;
    private DateTime utcTime;
    private DateTime localTime;
    private readonly DateTimeFormatInfo InputFormat = new DateTimeFormatInfo();

    public clsPrintGeneralStrings()
    {
        InputFormat.ShortDatePattern = modGeneral.SHORTDATEFORMATDISPLAY;
        InputFormat.LongDatePattern  = modGeneral.LONGDATEFORMATDISPLAY;

        serverTime = DateTime.Now;
        utcTime    = serverTime.ToUniversalTime();
        TimeZoneInfo tzi = TimeZoneInfo.FindSystemTimeZoneById("Pakistan Standard Time");
        localTime  = TimeZoneInfo.ConvertTimeFromUtc(utcTime, tzi);
    }

    public string GetFormattedDateTime()
        => "Print Date & Time: " + localTime.ToString("dd-MMM-yyyy HH:mm:ss");

    public string GetDateTimeOnly()
        => localTime.ToString("dd-MMM-yyyy HH:mm:ss");

    public string GetDate()
        => localTime.ToString("dd-MM-yyyy");

    public DateTime CurrentLocalTime => localTime;

    // Original body is commented out in the VB and always returns True.
    public bool CanSendEmailOncePerDay() => true;

    public static string GetBaseUrl()
    {
        HttpContext context = HttpContext.Current;
        if (context != null)
        {
            string scheme = context.Request.IsSecureConnection ? "https" : "http";
            string host   = context.Request.ServerVariables["HTTP_HOST"];
            return scheme + "://" + host;
        }
        return "";
    }

    public bool ValidateDateRange(TextBox txtDateFrom, TextBox txtDateTo, ref string errorMessage)
    {
        if (string.IsNullOrWhiteSpace(txtDateFrom.Text))
        { errorMessage = "<div class=\"alert alert-danger\">Please Select Date From</div>"; return false; }

        if (string.IsNullOrWhiteSpace(txtDateTo.Text))
        { errorMessage = "<div class=\"alert alert-danger\">Please Select Date To</div>"; return false; }

        DateTime dateFrom, dateTo;

        if (!DateTime.TryParseExact(txtDateFrom.Text.Trim(), "dd-MM-yyyy",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out dateFrom))
        { errorMessage = "<div class=\"alert alert-danger\">Invalid Date From Format (dd-MM-yyyy required)</div>"; return false; }

        if (!DateTime.TryParseExact(txtDateTo.Text.Trim(), "dd-MM-yyyy",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out dateTo))
        { errorMessage = "<div class=\"alert alert-danger\">Invalid Date To Format (dd-MM-yyyy required)</div>"; return false; }

        if (dateTo < dateFrom)
        { errorMessage = "<div class=\"alert alert-danger\">Date To cannot be less than Date From</div>"; return false; }

        errorMessage = "";
        return true;
    }
}
