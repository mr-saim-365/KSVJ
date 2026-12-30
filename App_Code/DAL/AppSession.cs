// ════════════════════════════════════════════════════════════════
//  AppSession.cs  —  App_Code/AppSession.cs
//
//  Wraps Session[] with typed properties.
//  Keys match EXACTLY what your VB Login.aspx.vb sets:
//    UserId, RoleId, AdminType, AdminName, UserName,
//    CompanyId, CompanyName, CompanyCode,
//    BranchId, BranchName, CurrencyCode, CurrencyName,
//    CountryId, IsPrincipal, RoleIDCompanyWise,
//    ActiveFYID, FYName, FYDateFrom, FYDateTo,
//    CompanyAddress, CompanyPhone, CompanyLogo etc.
//
//  Usage in any page:
//    string cid = AppSession.CompanyId;
//    int    uid = AppSession.UserIdInt;
//    bool loggedIn = AppSession.IsLoggedIn;
// ════════════════════════════════════════════════════════════════
using System;
using System.Configuration;
using System.Web;

public static class AppSession
{
    // ── Helper (read/write Session safely) ───────────────────────
    private static string Get(string key)
    => HttpContext.Current.Session[key]?.ToString() ?? "";

    private static void Set(string key, object value)
        => HttpContext.Current.Session[key] = value;

    // ════════════════════════════════════════════════════════════════
    //  USER — exact session keys from your VB Login
    // ════════════════════════════════════════════════════════════════
    public static string UserId
    { get => Get("UserId");    set => Set("UserId",    value); }

    public static int UserIdInt
        => int.TryParse(Get("UserId"), out int v) ? v : 0;

    public static string UserName
    { get => Get("UserName");   set => Set("UserName",   value); }

    // AdminName = FullName in your VB (Session("AdminName") = objUser.FullName)
    public static string AdminName
    { get => Get("AdminName");  set => Set("AdminName",  value); }

    public static string AdminType
    { get => Get("AdminType");  set => Set("AdminType",  value); }

    public static string AdminTypeTitle
    { get => Get("AdminTypeTitle"); set => Set("AdminTypeTitle", value); }

    public static string RoleId
    { get => Get("RoleId");     set => Set("RoleId",     value); }

    public static string RoleIDCompanyWise
    { get => Get("RoleIDCompanyWise"); set => Set("RoleIDCompanyWise", value); }

    public static string IsPrincipal
    { get => Get("IsPrincipal"); set => Set("IsPrincipal", value); }

    // ── Company ───────────────────────────────────────────────────
    public static string CompanyId
    { get => Get("CompanyId");   set => Set("CompanyId",   value); }

    public static string CompanyName
    { get => Get("CompanyName"); set => Set("CompanyName", value); }

    public static string CompanyCode
    { get => Get("CompanyCode"); set => Set("CompanyCode", value); }

    public static string CompanyAddress
    { get => Get("CompanyAddress"); set => Set("CompanyAddress", value); }

    public static string CompanyPhone
    { get => Get("CompanyPhone");   set => Set("CompanyPhone",   value); }

    public static string CompanyEmailId
    { get => Get("CompanyEmailId"); set => Set("CompanyEmailId", value); }

    public static string CompanyRegistration
    { get => Get("CompanyRegistration"); set => Set("CompanyRegistration", value); }

    public static string CompanyLogo
    { get => Get("CompanyLogo"); set => Set("CompanyLogo", value); }

    // ── Branch ────────────────────────────────────────────────────
    public static string BranchId
    { get => Get("BranchId");   set => Set("BranchId",   value); }

    public static string BranchName
    { get => Get("BranchName"); set => Set("BranchName", value); }

    // ── Currency / Country ────────────────────────────────────────
    public static string CurrencyCode
    { get => Get("CurrencyCode"); set => Set("CurrencyCode", value); }

    public static string CurrencyName
    { get => Get("CurrencyName"); set => Set("CurrencyName", value); }

    public static string CountryId
    { get => Get("CountryId"); set => Set("CountryId", value); }

    public static string UserEmailId
    { get => Get("UserEmailId"); set => Set("UserEmailId", value); }

    // ── Fiscal Year ───────────────────────────────────────────────
    public static string ActiveFYID
    { get => Get("ActiveFYID"); set => Set("ActiveFYID", value); }

    public static string FYName
    { get => Get("FYName");     set => Set("FYName",     value); }

    public static string FYDateFrom
    { get => Get("FYDateFrom"); set => Set("FYDateFrom", value); }

    public static string FYDateTo
    { get => Get("FYDateTo");   set => Set("FYDateTo",   value); }

    // ── Grid page size (from your VB: Session("GridPageSize") = 25) ──
    public static int GridPageSize
    {
        get => HttpContext.Current.Session["GridPageSize"] != null
               ? Convert.ToInt32(HttpContext.Current.Session["GridPageSize"])
               : 25;
        set => Set("GridPageSize", value);
    }

    // ── Helpers ───────────────────────────────────────────────────
    public static bool IsLoggedIn
        => !string.IsNullOrEmpty(UserId) && UserId != "0";

    /// <summary>Display name for navbar: AdminName or UserName</summary>
    public static string DisplayName
        => !string.IsNullOrEmpty(AdminName) ? AdminName : UserName;

    /// <summary>Capitalised first letter — same as your VB Dashboard code</summary>
    public static string DisplayNameFormatted
    {
        get
        {
            string n = DisplayName.Trim();
            return n.Length > 0
                ? char.ToUpper(n[0]) + n.Substring(1) : "Guest";
        }
    }

    // ════════════════════════════════════════════════════════════════
    //  SMTP — reads YOUR Web.config keys exactly
    //  (SMTP_Username not SMTP_User, SMTP_EnableSSL not SMTP_SSL)
    // ════════════════════════════════════════════════════════════════
    public static string SMTP_Host     => Cfg("SMTP_Host");
    public static int    SMTP_Port     => int.TryParse(Cfg("SMTP_Port"), out int p) ? p : 465;
    public static string SMTP_User     => Cfg("SMTP_Username");   // YOUR key
    public static string SMTP_Password => Cfg("SMTP_Password");
    public static string SMTP_From     => Cfg("SMTP_From");
    public static bool   SMTP_SSL      => Cfg("SMTP_EnableSSL").ToLower() == "true"; // YOUR key

    // ════════════════════════════════════════════════════════════════
    //  WHATSAPP
    // ════════════════════════════════════════════════════════════════
    public static string WA_AccessToken   => Cfg("WA_AccessToken");
    public static string WA_PhoneNumberId => Cfg("WA_PhoneNumberId");

    // ════════════════════════════════════════════════════════════════
    //  CLEAR — same as your VB Logout (Session.Clear + Session.Abandon)
    // ════════════════════════════════════════════════════════════════
    public static void Clear()
    {
        HttpContext.Current.Session.Clear();
        HttpContext.Current.Session.Abandon();
        System.Web.Security.FormsAuthentication.SignOut();
    }

    private static string Cfg(string key)
        => ConfigurationManager.AppSettings[key] ?? "";
}
