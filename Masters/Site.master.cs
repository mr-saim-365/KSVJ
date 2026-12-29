
using System;
using System.Activities.Expressions;
using System.Collections.Generic;
using System.Data;
using System.Web;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;
using System.Web.UI.WebControls.WebParts;

/// <summary>
/// Admin master page code-behind. Class name MUST match Inherits="SiteMaster".
/// Uses your real AppSession API (DisplayNameFormatted / Clear).
/// </summary>
public partial class SiteMaster : System.Web.UI.MasterPage
{
    // ─── Helpers ────────────────────────────────────────────────────────────────

    private string SafeSession(string key) =>
        Session[key] != null ? Session[key].ToString() : string.Empty;

    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string CurrentUserId => Session["UserId"]?.ToString();

    private string CurrentMemberId => Session["MemberId"]?.ToString();

    // ─── Pre-Render: auto-apply CSS classes to all controls ─────────────────────

    protected override void OnPreRender(EventArgs e)
    {
        base.OnPreRender(e);
    }

    private void AddClassesToControls(Control parent)
    {
        foreach (Control c in parent.Controls)
        {
            if (!IsInsideGridView(c))
            {
                if (c is LinkButton lb)
                {
                    bool isExcluded = lb.ID != null &&
                        (lb.ID.IndexOf("lnkSearch", StringComparison.OrdinalIgnoreCase) >= 0 ||
                         lb.ID.IndexOf("lnkLogout", StringComparison.OrdinalIgnoreCase) >= 0);

                    if (!isExcluded)
                        lb.CssClass = EnsureBtnClasses(lb.CssClass);
                }
                else if (c is Button btn)
                {
                    btn.CssClass = EnsureBtnClasses(btn.CssClass);
                }
                else if (c is HtmlButton hb)
                {
                    hb.Attributes["class"] = EnsureBtnClasses(hb.Attributes["class"]);
                }
                else if (c is TextBox tb)
                {
                    var classes = (tb.CssClass ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (!Array.Exists(classes, x => x == "TextBox"))
                        tb.CssClass = string.IsNullOrEmpty(tb.CssClass) ? "TextBox" : tb.CssClass + " TextBox";
                }
            }

            if (c.HasControls())
                AddClassesToControls(c);
        }
    }

    private static string EnsureBtnClasses(string existing)
    {
        if (!string.IsNullOrWhiteSpace(existing))
            return existing;

        return "btn toolbtn";
    }

    private static bool IsInsideGridView(Control ctrl)
    {
        var current = ctrl.Parent;
        while (current != null)
        {
            if (current is GridView) return true;
            current = current.Parent;
        }
        return false;
    }

    // ─── Member role: which pages a member may open ─────────────────────────────
    // The menu only hides links; typing an address still reached any admin page.
    // A member (RoleId 15) may open only these pages, and only for their own record.
    // Staff roles are not changed by this gate.

    private static readonly HashSet<string> MemberAllowedPages =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "Dashboard.aspx",
            "MemberList.aspx",
            "MemberManage.aspx",
            "MemberUpdateInformation.aspx",
            "NewsLetter.aspx",
            "FinancialStatistics.aspx",
            "MemberFeeReceipt.aspx",
            "MemberIdCard.aspx",
            "Passkeys.aspx",
            "UserChangePassword.aspx"
        };

    private bool MemberMayOpenThisPage()
    {
        string page = GetCurrentPageFileName();

        if (!MemberAllowedPages.Contains(page))
            return false;

        string own = SafeSession("MemberId");

        // Pages that work on one member: it must be the member's own record
        if (page.Equals("MemberManage.aspx", StringComparison.OrdinalIgnoreCase) ||
            page.Equals("MemberFeeReceipt.aspx", StringComparison.OrdinalIgnoreCase))
        {
            string id = Request.QueryString["id"];

            if (string.IsNullOrEmpty(own) || own == "0" || id != own)
                return false;
        }

        // Postbacks: the hidden "which member" field must not have been changed in the browser
        foreach (string key in Request.Form.AllKeys)
        {
            if (key != null && key.EndsWith("hdnMemberId", StringComparison.OrdinalIgnoreCase))
            {
                string posted = Request.Form[key];

                if (!string.IsNullOrEmpty(posted) && posted != "0" && posted != own)
                    return false;
            }
        }

        return true;
    }

    // ─── Page_Init ───────────────────────────────────────────────────────────────

    protected void Page_Init(object sender, EventArgs e)
    {
        string userId = SafeSession("UserId");
        if (string.IsNullOrWhiteSpace(userId) || userId == "0")
        {
            SetNoCacheHeaders();
            Response.Redirect("~/Login.aspx", true);
        }

        // Member role: only their own pages and records (see MemberMayOpenThisPage)
        if (SafeSession("RoleId") == "15" && !MemberMayOpenThisPage())
        {
            Session["AccessDeniedMsg"] = "You do not have access to that page.";
            Response.Redirect("~/Admin/Dashboard.aspx", true);
        }
    }

    // ─── Page_Load ───────────────────────────────────────────────────────────────

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {


            BuildMenu(Page);

            string superFlag = SafeSession("IsAdmin");
            bool superUser = superFlag == "1" || superFlag.Equals("true", StringComparison.OrdinalIgnoreCase);
            liRecycleBin.Visible = liOnlineUsers.Visible = liEmailSettings.Visible = liPerformance.Visible = superUser;
            lnkMyEmail.Visible = string.IsNullOrEmpty(CurrentMemberId) || CurrentMemberId == "0";

            // monthly member fee: from the 1st of a month, create the months not generated yet (staff only; once a day, in the background)
            if (!string.IsNullOrEmpty(CurrentUserId) && (string.IsNullOrEmpty(CurrentMemberId) || CurrentMemberId == "0"))
                clsMemberFeeAuto.EnsureToday(CurrentCompanyId);

            if (Session["AccessDeniedMsg"] != null)
            {
                toastrError(Session["AccessDeniedMsg"].ToString());
                Session.Remove("AccessDeniedMsg");
            }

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
            CheckRoleMoreOptions();

            string roleId = Convert.ToString(Session["RoleId"]);
            string imagePath = "~/Images/avatar.jpg";

            if (roleId == "15")
            {
                // =========================
                // MEMBER
                // =========================

                var memberObj = new clsmembers
                {
                    MemberID = CurrentMemberId,
                    CompanyID = CurrentCompanyId
                };

                if (!memberObj.LoadMemberMst())
                {
                    toastrError(memberObj.ErrMessage);
                    return;
                }

                if (!string.IsNullOrWhiteSpace(memberObj.PicPath))
                {
                    imagePath = modGeneral.ResolveAdminPicPath(memberObj.PicPath);
                }
            }
            else
            {
                // =========================
                // USER / STAFF
                // =========================

                var userObj = new cls_Users
                {
                    UserId = CurrentUserId
                };

                if (userObj.Load())
                {
                    if (!string.IsNullOrWhiteSpace(userObj.ProfilePhoto))
                    {
                        imagePath = modGeneral.ResolveAdminPicPath(userObj.ProfilePhoto);
                    }
                }
            }

            string name = SafeSession("UserName").Trim();
            string displayName = !string.IsNullOrEmpty(name)
                ? char.ToUpper(name[0]) + name.Substring(1)
                : "Welcome Guest";

            UserName.InnerText = displayName;
            UserDropName.InnerText = displayName;
            UserEmail.InnerText = SafeSession("UserEmailId").Trim();
            ShowUserDetails();

            // a photo that is recorded but missing on disk would show as a broken picture
            if (string.IsNullOrEmpty(imagePath) || !System.IO.File.Exists(Server.MapPath(imagePath)))
                imagePath = "~/Images/avatar.jpg";

            imgUserTrigger.ImageUrl = imagePath;
            imgUserDropdown.ImageUrl = imagePath;


        }

        // Ensure lblMessage class wherever it exists on the page
        if (FindControlRecursive(this, "lblMessage") is Label lbl)
        {
            var classes = (lbl.CssClass ?? string.Empty).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (!Array.Exists(classes, x => x == "lblMessage"))
                lbl.CssClass = string.IsNullOrEmpty(lbl.CssClass) ? "lblMessage" : lbl.CssClass + " lblMessage";
        }
    }

    // company, role and branch of the signed-in user, for the header and its popup
    private void ShowUserDetails()
    {
        var db = new cls_Database();
        try
        {
            var ds = new System.Data.DataSet();
            if (!db.GetDataSet(ref ds, "SELECT c.CompanyName, r.RoleName, b.BranchName FROM User_mst u " +
                    "LEFT JOIN Company_mst c ON c.CompanyID = u.CompanyId LEFT JOIN User_RoleType r ON r.RoleId = u.RoleId " +
                    "LEFT JOIN Company_Branches b ON b.BranchID = u.BranchId WHERE u.UserId = @User",
                    new System.Collections.Hashtable { { "@User", SafeSession("UserId") } }) || ds.Tables[0].Rows.Count == 0) return;

            System.Data.DataRow row = ds.Tables[0].Rows[0];
            UserCompany.InnerText = Convert.ToString(row["CompanyName"]);
            UseRole.InnerText = UserRole.InnerText = Convert.ToString(row["RoleName"]);
            UserBranch.InnerText = Convert.ToString(row["BranchName"]);
        }
        finally { db.CloseDatabase(); }
    }

    // ─── Recursive control finder ────────────────────────────────────────────────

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

    // ─── Menu visibility ─────────────────────────────────────────────────────────

    private void BuildMenu(Control parent)
    {
        var objRole = new clsRoleType
        {
            RoleId = SafeSession("RoleId"),
            CompanyID = SafeSession("CompanyId")
        };

        var ds = new DataSet();
        var allowedUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (objRole.GetRole(ref ds))
        {
            foreach (DataRow row in ds.Tables[0].Rows)
                allowedUrls.Add(row["ForMenu"].ToString().Trim().ToLower());
        }

        ProcessHyperLinks(parent, allowedUrls);
    }

    private static void ProcessHyperLinks(Control parent, HashSet<string> allowedUrls)
    {
        foreach (Control ctrl in parent.Controls)
        {
            if (ctrl is HyperLink hlink)
            {
                string rawUrl = hlink.NavigateUrl.Trim().ToLower();
                if (string.IsNullOrEmpty(rawUrl) || rawUrl == "#")
                    goto recurse;

                int qIndex = rawUrl.IndexOf('?');
                string pathPart = qIndex >= 0 ? rawUrl.Substring(0, qIndex) : rawUrl;
                string queryPart = qIndex >= 0 ? rawUrl.Substring(qIndex) : "";

                string normalized = pathPart.Replace("~/", "").TrimStart('/');
                string filename = System.IO.Path.GetFileName(normalized);

                if (filename == "dashboard.aspx")
                {
                    hlink.NavigateUrl = "~/Admin/" + filename;
                    hlink.Visible = true;
                    goto recurse;
                }

                bool allowed = allowedUrls.Contains(filename);
                hlink.Visible = allowed;

                if (allowed)
                    hlink.NavigateUrl = "~/Admin/" + filename + queryPart;   // query string preserved
                else if (ctrl.Parent != null)
                {
                    ctrl.Parent.Visible = false;
                }
            }
        recurse:
            if (ctrl.HasControls())
                ProcessHyperLinks(ctrl, allowedUrls);
        }
    }

    //private static void ProcessHyperLinks(Control parent, HashSet<string> allowedUrls)
    //{
    //    foreach (Control ctrl in parent.Controls)
    //    {
    //        if (ctrl is HyperLink hlink)
    //        {
    //            string rawUrl = hlink.NavigateUrl.Trim().ToLower();

    //            if (string.IsNullOrEmpty(rawUrl) || rawUrl == "#")
    //                goto recurse;

    //            string normalized = rawUrl.Replace("~/", "").TrimStart('/');

    //            string filename = System.IO.Path.GetFileName(normalized);

    //            if (filename == "dashboard.aspx")
    //            {
    //                hlink.NavigateUrl = "~/Admin/" + filename;
    //                hlink.Visible = true;
    //                goto recurse;
    //            }

    //            bool allowed = allowedUrls.Contains(filename);
    //            hlink.Visible = allowed;

    //            if (allowed)
    //                hlink.NavigateUrl = "~/Admin/" + filename;
    //            else if (ctrl.Parent != null)
    //            {
    //                ctrl.Parent.Visible = false;
    //            } 
    //        }

    //    recurse:
    //        if (ctrl.HasControls())
    //            ProcessHyperLinks(ctrl, allowedUrls);
    //    }
    //}

    // ─── Role / permission check ─────────────────────────────────────────────────

    private void CheckRole()
    {
        var objRole = new clsRoleType
        {
            RoleId = SafeSession("RoleId"),
            CompanyID = SafeSession("CompanyId"),
            ForNew = System.IO.Path.GetFileName(Request.PhysicalPath),
            ForMenu = System.IO.Path.GetFileName(Request.PhysicalPath),
            ForUpdate = System.IO.Path.GetFileName(Request.PhysicalPath)
        };

        var ds = new DataSet();
        if (!objRole.GetRole(ref ds)) return;

        if (ds.Tables[0].Rows.Count > 0)
        {
            var row = ds.Tables[0].Rows[0];
            var currentPage = System.IO.Path.GetFileName(Request.PhysicalPath);

            bool allowNew = !(row["IsNew"].ToString() == "False" && currentPage == row["ForNew"].ToString());
            bool allowUpdate = !(row["IsUpdate"].ToString() == "False" && currentPage == row["ForUpdate"].ToString());

            if (!allowNew && !allowUpdate) { Response.Redirect("NotAuthorized.aspx"); return; }
            if (allowNew && !allowUpdate && IsNumericQueryId()) { Response.Redirect("NotAuthorized.aspx"); return; }
            if (!allowNew && allowUpdate && Request.QueryString["id"] != "add") { Response.Redirect("NotAuthorized.aspx"); return; }

            // Hide action buttons based on role flags
            if (row["IsNew"].ToString() == "False") HideContentControl("lnkNew");
            if (row["IsDelete"].ToString() == "False") HideContentControl("lnkDelete");
            if (row["IsUpdate"].ToString() == "False") HideContentControl("lnkEdit");
        }
        else
        {
            // Page not in role table — check more-options
            var currentFile = System.IO.Path.GetFileName(Request.PhysicalPath);


            if (currentFile == "NotAuthorized.aspx") return;

            var objMore = new clsRoleType
            {
                RoleId = SafeSession("RoleId"),
                CompanyID = SafeSession("CompanyId"),
                ButtonPageName = currentFile
            };

            if (objMore.LoadMoreOptionsPage())
            {
                if (objMore.IsAllow) Response.Redirect("NotAuthorized.aspx");
            }
            else
            {
                Response.Redirect("NotAuthorized.aspx");
            }
        }
    }


    //private void CheckRoleMoreOptions()
    //{
    //    var objRole = new clsRoleType
    //    {
    //        RoleId = SafeSession("RoleId"),
    //        CompanyID = SafeSession("CompanyId"),
    //        ForMenu = System.IO.Path.GetFileName(Request.PhysicalPath)
    //    };

    //    var ds = new DataSet();
    //    if (!objRole.LoadMoreOptionsForRole(ref ds)) return;

    //    foreach (DataRow row in ds.Tables[0].Rows)
    //    {
    //        string controlName = row["LinkButtonName"].ToString();
    //        var ctrl = FindControlRecursive(MainContent, controlName);
    //        if (ctrl != null && bool.TryParse(row["IsAllow"].ToString(), out bool isAllow))
    //            ctrl.Visible = isAllow;
    //    }
    //}

    private string GetCurrentPageFileName()
    {
        // Page.AppRelativeVirtualPath is always the real .aspx path,
        // e.g. "~/Admin/UserList.aspx" — immune to friendly-URL rewriting.
        return System.IO.Path.GetFileName(Page.AppRelativeVirtualPath);
    }

    private void CheckRoleMoreOptions()
    {
        var objRole = new clsRoleType
        {
            RoleId = SafeSession("RoleId"),
            CompanyID = SafeSession("CompanyId"),
            ForMenu = GetCurrentPageFileName()   
        };

        var ds = new DataSet();
        if (!objRole.LoadMoreOptionsForRole(ref ds)) return;


        foreach (DataRow row in ds.Tables[0].Rows)
        {
            string controlName = row["LinkButtonName"].ToString();

            var ctrl = FindControlRecursive(MainContent, controlName);

            if (ctrl != null && bool.TryParse(row["IsAllow"].ToString(), out bool isAllow))
                ctrl.Visible = isAllow;
        }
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


    protected void lnkChangePass_Click(object sender, EventArgs e)
    {
        Response.Redirect("UserChangePassword.aspx");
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
