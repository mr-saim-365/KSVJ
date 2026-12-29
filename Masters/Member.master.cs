using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;

public partial class MemberMaster : System.Web.UI.MasterPage
{



    private string SafeSession(string key) =>
    Session[key] != null ? Session[key].ToString() : string.Empty;

    // ─── Pre-Render: auto-apply CSS classes to all controls ─────────────────────

    protected override void OnPreRender(EventArgs e)
    {
        base.OnPreRender(e);
    }


    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            //if (Session["RoleId"] != null && Session["RoleId"].ToString() == "1")
            //{
            //    liUserRoleList.Visible = true;
            //    liActivityLog.Visible = true;

            //} else
            //{
            //    liUserRoleList.Visible = false;
            //    liActivityLog.Visible = false;

            //}

            //CheckRole();
            //CheckRoleMoreOptions();

            string name = SafeSession("UserName").Trim();
            string displayName = !string.IsNullOrEmpty(name)
                ? char.ToUpper(name[0]) + name.Substring(1)
                : "Welcome Guest";

            UserName.InnerText = displayName;
            UserDropName.InnerText = displayName;
            UserEmail.InnerText = SafeSession("UserEmailId").Trim();

            //UserRole.InnerText = SafeSession("RoleName");

        }

        // Ensure lblMessage class wherever it exists on the page
        if (FindControlRecursive(this, "lblMessage") is Label lbl)
        {
            var classes = (lbl.CssClass ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (!Array.Exists(classes, x => x == "lblMessage"))
                lbl.CssClass = string.IsNullOrEmpty(lbl.CssClass) ? "lblMessage" : lbl.CssClass + " lblMessage";
        }
    }

    protected void Page_Init(object sender, EventArgs e)
    {
        string MemberId = SafeSession("MemberId");
        if (string.IsNullOrWhiteSpace(MemberId) || MemberId == "0")
        {
            SetNoCacheHeaders();
            Response.Redirect("~/Login.aspx", true);
        }
    }

    private static Control FindControlRecursive(Control root, string id)
    {
        if (root.ID == id) return root;
        foreach (Control c in root.Controls)
        {
            var found = FindControlRecursive(c, id);
            if (found != null) return found;
        }
        return null;
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────────

    private void HideContentControl(string id)
    {
        var ctrl = MainContent.FindControl(id);
        if (ctrl != null) ctrl.Visible = false;
    }

    private bool IsNumericQueryId()
    {
        var id = Request.QueryString["id"];
        return !string.IsNullOrEmpty(id) && int.TryParse(id, out _);
    }

    private void SetNoCacheHeaders()
    {
        Response.Cache.SetCacheability(HttpCacheability.NoCache);
        Response.Cache.SetExpires(DateTime.UtcNow.AddYears(-1));
        Response.Cache.SetNoStore();
    }

    // ─── Event handlers ──────────────────────────────────────────────────────────

    protected void lnkEdit_Click(object sender, EventArgs e)
    {
        string userId = ((LinkButton)sender).CommandArgument;
        Response.Redirect("UsersManage.aspx?id=" + userId);
    }

    protected void lnkLogout_Click(object sender, EventArgs e)
    {
        Session.Clear();
        Session.Abandon();
        System.Web.Security.FormsAuthentication.SignOut();
        var cookie = new HttpCookie("AsAdminLastLogin") { Value = "", Expires = DateTime.Now.AddYears(-1) };
        Response.Cookies.Add(cookie);

        SetNoCacheHeaders();
        Response.Redirect("~/Login.aspx", false);
    }





}
