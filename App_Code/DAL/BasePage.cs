// ════════════════════════════════════════════════════════════════
//  BasePage.cs  —  App_Code/BasePage.cs
//
//  C# conversion of BasePage.vb.
//  CHANGE FROM ORIGINAL: redirect target updated from
//  "~/Admin/Login.aspx" (no longer exists) to "~/Login".
//
//  Note: your app also enforces auth via Forms Authentication +
//  Web.config <deny users="?">, so this Session check is a second
//  layer. Pages that inherit BasePage get the extra guard + no-cache.
// ════════════════════════════════════════════════════════════════
using System;
using System.Web;
using System.Web.UI;

public class BasePage : Page
{
    protected override void OnInit(EventArgs e)
    {
        base.OnInit(e);
        ValidateSession();
    }

    private void ValidateSession()
    {
        // If session expired or user not logged in, redirect to login
        if (Session["UserId"] == null ||
            Session["UserId"].ToString().Trim() == "")
        {
            // Prevent browser caching so Back button won't show protected pages
            Response.Cache.SetCacheability(HttpCacheability.NoCache);
            Response.Cache.SetExpires(DateTime.UtcNow.AddYears(-1));
            Response.Cache.SetNoStore();
            Response.Redirect("~/Login", false);
            return;
        }

        // Signed in with a weak password: must change it first (App_Code/PasswordPolicy.cs)
        PasswordPolicy.RedirectIfMustChange(Context);
    }
}
