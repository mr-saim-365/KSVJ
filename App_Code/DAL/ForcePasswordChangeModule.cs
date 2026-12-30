using System;
using System.Web;
using System.Web.SessionState;

// Site-wide guard for the weak-password flow (see PasswordPolicy.cs). While the session is flagged
// (Session["MustChangePassword"] = true), every request that uses the session is stopped:
//   - pages (.aspx, also without a master page, also extensionless URLs) -> redirect to ForceChangePassword.aspx
//   - handlers / web services / page methods (.ashx, .asmx, PageMethods) -> 403
// Static files (css, js, images) do not use the session and are not touched.
//
// Registered in Web.config:  <system.webServer><modules> <add name="ForcePasswordChange" type="ForcePasswordChangeModule" />
// Site.master, Member.master and BasePage make the same check, so pages stay protected even
// if the Web.config line is missing.
public class ForcePasswordChangeModule : IHttpModule
{
    public void Init(HttpApplication app)
    {
        app.PostAcquireRequestState += OnPostAcquireRequestState;
    }

    public void Dispose() { }

    private static void OnPostAcquireRequestState(object sender, EventArgs e)
    {
        HttpContext ctx = ((HttpApplication)sender).Context;
        HttpSessionState session = ctx.Session;

        if (session == null || !PasswordPolicy.MustChange(session))
            return;

        string path = ctx.Request.AppRelativeCurrentExecutionFilePath ?? "";

        // The change page itself, and the login page (it forwards a flagged user to the change page).
        if (path.Equals(PasswordPolicy.ChangePageUrl, StringComparison.OrdinalIgnoreCase) ||
            path.Equals("~/ForceChangePassword", StringComparison.OrdinalIgnoreCase) ||
            path.Equals("~/Login.aspx", StringComparison.OrdinalIgnoreCase) ||
            path.Equals("~/Login", StringComparison.OrdinalIgnoreCase))
            return;

        if (ctx.Handler is System.Web.UI.Page && ctx.Request.PathInfo.Length == 0)
        {
            ctx.Response.Redirect(PasswordPolicy.ChangePageUrl, false);
        }
        else
        {
            ctx.Response.StatusCode = 403;
            ctx.Response.ContentType = "text/plain";
            ctx.Response.Write("Please change your password before continuing.");
        }

        ctx.ApplicationInstance.CompleteRequest();
    }
}
