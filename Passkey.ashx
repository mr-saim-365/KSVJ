<%@ WebHandler Language="C#" Class="PasskeyHandler" %>

using System;
using System.Collections.Generic;
using System.Text;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

// JSON endpoint for passkey (fingerprint) login. Actions (?a=):
//   auth-options / auth-verify : anonymous (this is the sign-in itself)
//   reg-options  / reg-verify  : only for a signed-in user, to add this device
// Every call is a POST with the header X-Passkey: 1 (a page on another site cannot send it).
public class PasskeyHandler : IHttpHandler, IRequiresSessionState
{
    public bool IsReusable { get { return false; } }

    public void ProcessRequest(HttpContext ctx)
    {
        ctx.Response.ContentType = "application/json";
        ctx.Response.Cache.SetCacheability(HttpCacheability.NoCache);
        ctx.Response.Cache.SetNoStore();

        try
        {
            if (ctx.Request.HttpMethod != "POST" || ctx.Request.Headers["X-Passkey"] != "1")
            {
                Fail(ctx, 400, "Bad request.");
                return;
            }

            Dictionary<string, object> body;

            using (var rd = new System.IO.StreamReader(ctx.Request.InputStream, Encoding.UTF8))
            {
                string text = rd.ReadToEnd();

                if (text.Length > 20000)
                {
                    Fail(ctx, 400, "Bad request.");
                    return;
                }

                body = string.IsNullOrWhiteSpace(text)
                    ? new Dictionary<string, object>()
                    : new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(text);
            }

            switch (ctx.Request.QueryString["a"])
            {
                case "auth-options": AuthOptions(ctx); break;
                case "auth-verify": AuthVerify(ctx, body); break;
                case "reg-options": RegOptions(ctx); break;
                case "reg-verify": RegVerify(ctx, body); break;
                default: Fail(ctx, 400, "Bad request."); break;
            }
        }
        catch (Exception)
        {
            Fail(ctx, 500, "Something went wrong. Please try again.");
        }
    }

    private static string S(Dictionary<string, object> b, string key)
    {
        object v;
        return b.TryGetValue(key, out v) && v != null ? Convert.ToString(v) : "";
    }

    private static void Write(HttpContext ctx, object o)
    {
        ctx.Response.Write(new JavaScriptSerializer().Serialize(o));
    }

    private static void Fail(HttpContext ctx, int status, string message)
    {
        ctx.Response.StatusCode = status;
        Write(ctx, new { ok = false, error = message });
    }

    // ---- sign-in ----

    private static void AuthOptions(HttpContext ctx)
    {
        string rpId, origin;

        if (!Passkey.GetRelyingParty(ctx.Request, out rpId, out origin))
        {
            Fail(ctx, 400, "Fingerprint login is only available on the official site address.");
            return;
        }

        Write(ctx, new
        {
            ok = true,
            challenge = Passkey.NewChallenge(ctx, "pk_auth"),
            rpId = rpId,
            timeout = 120000,
            userVerification = "required"      // fingerprint / face / PIN of the device is a must
        });
    }

    private static void AuthVerify(HttpContext ctx, Dictionary<string, object> b)
    {
        string error;

        int userId = Passkey.VerifyAssertion(ctx, S(b, "id"), S(b, "clientDataJSON"), S(b, "authenticatorData"), S(b, "signature"), out error);

        if (userId <= 0)
        {
            Fail(ctx, 401, error);
            return;
        }

        if (!Passkey.SignIn(ctx, userId, out error))
        {
            Fail(ctx, 403, error);
            return;
        }

        Write(ctx, new { ok = true, redirect = VirtualPathUtility.ToAbsolute("~/Admin/Dashboard.aspx") });
    }

    // ---- add this device (signed in) ----

    private static int CurrentUserId(HttpContext ctx)
    {
        int id;
        return ctx.User != null && ctx.User.Identity.IsAuthenticated && int.TryParse(Convert.ToString(ctx.Session["UserId"]), out id) && id > 0 ? id : 0;
    }

    private static void RegOptions(HttpContext ctx)
    {
        int userId = CurrentUserId(ctx);

        if (userId == 0)
        {
            Fail(ctx, 401, "Please sign in first.");
            return;
        }

        string rpId, origin;

        if (!Passkey.GetRelyingParty(ctx.Request, out rpId, out origin))
        {
            Fail(ctx, 400, "Fingerprint login is only available on the official site address.");
            return;
        }

        var exclude = new List<object>();

        foreach (string id in Passkey.CredentialIds(userId))
            exclude.Add(new { type = "public-key", id = id });

        string name = Convert.ToString(ctx.Session["UserName"]);
        string display = Convert.ToString(ctx.Session["AdminName"]);

        Write(ctx, new
        {
            ok = true,
            challenge = Passkey.NewChallenge(ctx, "pk_reg"),
            rp = new { name = "KSVJ", id = rpId },
            user = new { id = Passkey.B64(Encoding.UTF8.GetBytes("ksvj-user-" + userId)), name = string.IsNullOrEmpty(name) ? "user" + userId : name, displayName = string.IsNullOrEmpty(display) ? name : display },
            pubKeyCredParams = new object[] { new { type = "public-key", alg = -7 }, new { type = "public-key", alg = -257 } },
            authenticatorSelection = new { residentKey = "required", requireResidentKey = true, userVerification = "required" },
            excludeCredentials = exclude,
            attestation = "none",
            timeout = 120000
        });
    }

    private static void RegVerify(HttpContext ctx, Dictionary<string, object> b)
    {
        int userId = CurrentUserId(ctx);

        if (userId == 0)
        {
            Fail(ctx, 401, "Please sign in first.");
            return;
        }

        string error = Passkey.VerifyRegistration(ctx, userId, S(b, "clientDataJSON"), S(b, "attestationObject"), S(b, "deviceName"));

        if (error != null)
        {
            Fail(ctx, 400, error);
            return;
        }

        Write(ctx, new { ok = true });
    }
}
