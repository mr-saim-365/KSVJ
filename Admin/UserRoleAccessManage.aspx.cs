using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;

public partial class UserRoleAccessManage : System.Web.UI.Page
{
    // NOTE: adjust to match your actual login session key names.
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private string CurrentUserId => Session["UserId"]?.ToString();

    private string RoleIdParam => Request.QueryString["id"];

    // ---- View models used only to shape data for the nested repeaters ----


    private class ButtonVM
    {
        public string RoleMoreOptionsId { get; set; }
        public string ForMenu { get; set; }
        public string ButtonName { get; set; }
        public string LinkButtonName { get; set; }
        public string ButtonPageName { get; set; }
        public bool IsAllow { get; set; }
    }

    //private class ButtonVM
    //{
    //    public string RoleMoreOptionsId;
    //    public string ForMenu;
    //    public string ButtonName;
    //    public string LinkButtonName;
    //    public string ButtonPageName;
    //    public bool IsAllow;
    //}

    private class MenuVM
    {
        public string RoleAccessMasterId;
        public string MenuName;
        public string ForMenu;
        public string GroupName;
        public bool IsNew;
        public bool IsUpdate;
        public bool IsDelete;
        public bool IsMoreOptions;
        public List<ButtonVM> Buttons = new List<ButtonVM>();
    }

    private class GroupVM
    {
        public string GroupName;
        public List<MenuVM> Menus = new List<MenuVM>();
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (string.IsNullOrEmpty(RoleIdParam))
        {
            Response.Redirect("~/Admin/UsersRole.aspx");
            return;
        }

        if (!IsPostBack)
        {
            LoadRoleName();
            BindPermissions();
        }
    }

    private void LoadRoleName()
    {
        var roleObj = new clsRoleType { RoleId = RoleIdParam, CompanyID = CurrentCompanyId };

        if (roleObj.Load())
        {
            litRoleName.Text = roleObj.RoleName;
        }
        else
        {
            toastrError(roleObj.ErrMessage);
            Response.Redirect("~/Admin/UsersRole.aspx");
        }
    }

    private List<GroupVM> BuildPermissionModel()
    {
        var roleObj = new clsRoleType { RoleId = RoleIdParam, CompanyID = CurrentCompanyId };
        DataSet ds = new DataSet();

        var groups = new List<GroupVM>();

        if (!roleObj.LoadMenusForRole(ref ds) || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            return groups;
        }

        var buttonsByMenuCache = new Dictionary<string, List<ButtonVM>>();

        foreach (DataRow row in ds.Tables[0].Rows)
        {
            string groupName = row["GroupName"]?.ToString() ?? "General";
            string forMenu = row["ForMenu"]?.ToString();

            GroupVM group = groups.FirstOrDefault(g => g.GroupName == groupName);
            if (group == null)
            {
                group = new GroupVM { GroupName = groupName };
                groups.Add(group);
            }

            var menu = new MenuVM
            {
                RoleAccessMasterId = row["RoleAccessMasterId"]?.ToString(),
                MenuName = row["MenuName"]?.ToString(),
                ForMenu = forMenu,
                GroupName = groupName,
                IsNew = ToBool(row["IsNew"]),
                IsUpdate = ToBool(row["IsUpdate"]),
                IsDelete = ToBool(row["IsDelete"]),
                IsMoreOptions = ToBool(row["IsMoreOptions"])
            };

            if (!string.IsNullOrEmpty(forMenu))
            {
                if (!buttonsByMenuCache.ContainsKey(forMenu))
                {
                    buttonsByMenuCache[forMenu] = LoadButtonsForMenu(forMenu);
                }

                menu.Buttons = buttonsByMenuCache[forMenu];
            }

            group.Menus.Add(menu);
        }

        return groups;
    }

    private List<ButtonVM> LoadButtonsForMenu(string forMenu)
    {
        var buttons = new List<ButtonVM>();

        var btnObj = new clsRoleType { RoleId = RoleIdParam, ForMenu = forMenu };
        DataSet btnDs = new DataSet();

        if (!btnObj.LoadMoreOptionsForRole(ref btnDs) || btnDs.Tables.Count == 0)
            return buttons;

        foreach (DataRow row in btnDs.Tables[0].Rows)
        {
            buttons.Add(new ButtonVM
            {
                RoleMoreOptionsId = row["RoleMoreOptionsId"]?.ToString(),
                ForMenu = row["ForMenu"]?.ToString(),
                ButtonName = row["ButtonName"]?.ToString(),
                LinkButtonName = row["LinkButtonName"]?.ToString(),
                ButtonPageName = row["ButtonPageName"]?.ToString(),
                IsAllow = ToBool(row["IsAllow"])
            });
        }

        return buttons;
    }

    private static bool ToBool(object value)
    {
        if (value == null || value == DBNull.Value) return false;
        string s = value.ToString();
        return s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase);
    }

    private void BindPermissions()
    {
        var groups = BuildPermissionModel();

        if (groups.Count == 0)
        {
            pnlEmpty.Visible = true;
            rptGroups.DataSource = null;
            rptGroups.DataBind();
            return;
        }

        pnlEmpty.Visible = false;

        // Bind a lightweight DataTable for GroupName display; the actual menu/button
        // data is attached to each item in ItemDataBound via the Menus dictionary below.
        _currentGroups = groups;

        DataTable groupTable = new DataTable();
        groupTable.Columns.Add("GroupName");
        foreach (var g in groups)
            groupTable.Rows.Add(g.GroupName);

        rptGroups.DataSource = groupTable;
        rptGroups.DataBind();
    }

    // Kept alive only for the duration of this request/postback to hand menu data
    // from BindPermissions() over to the ItemDataBound handlers below.
    private List<GroupVM> _currentGroups;

    protected void rptGroups_ItemDataBound(object sender, RepeaterItemEventArgs e)
    {
        if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem)
            return;

        int groupIndex = e.Item.ItemIndex;
        if (_currentGroups == null || groupIndex >= _currentGroups.Count)
            return;

        GroupVM group = _currentGroups[groupIndex];

        Repeater rptMenus = (Repeater)e.Item.FindControl("rptMenus");

        DataTable menuTable = new DataTable();
        menuTable.Columns.Add("RoleAccessMasterId");
        menuTable.Columns.Add("MenuName");
        menuTable.Columns.Add("ForMenu");
        foreach (var m in group.Menus)
            menuTable.Rows.Add(m.RoleAccessMasterId, m.MenuName, m.ForMenu);

        rptMenus.DataSource = menuTable;
        rptMenus.DataBind();
    }

    protected void rptMenus_ItemDataBound(object sender, RepeaterItemEventArgs e)
    {
        if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem)
            return;

        Repeater rptMenus = (Repeater)sender;

        // Repeater has no Tag property - recover which group this nested repeater
        // belongs to by walking up to its parent RepeaterItem and using its index,
        // the same index BindPermissions()/rptGroups_ItemDataBound used to build it.
        RepeaterItem parentGroupItem = (RepeaterItem)rptMenus.NamingContainer;
        int groupIndex = parentGroupItem.ItemIndex;

        if (_currentGroups == null || groupIndex >= _currentGroups.Count)
            return;

        GroupVM group = _currentGroups[groupIndex];

        int menuIndex = e.Item.ItemIndex;
        if (menuIndex >= group.Menus.Count) return;

        MenuVM menu = group.Menus[menuIndex];

        ((CheckBox)e.Item.FindControl("chkNew")).Checked = menu.IsNew;
        ((CheckBox)e.Item.FindControl("chkUpdate")).Checked = menu.IsUpdate;
        ((CheckBox)e.Item.FindControl("chkDelete")).Checked = menu.IsDelete;
        var chkMoreOptions = (CheckBox)e.Item.FindControl("chkMoreOptions");
        chkMoreOptions.Checked = menu.IsMoreOptions;
        chkMoreOptions.Enabled = false; // informational only - IsMoreOptions belongs to the menu master, not per-role detail

        Repeater rptButtons = (Repeater)e.Item.FindControl("rptButtons");
        if (menu.Buttons.Count > 0)
        {
            rptButtons.DataSource = menu.Buttons;
            rptButtons.DataBind();

            for (int i = 0; i < rptButtons.Items.Count; i++)
            {
                var buttonItem = rptButtons.Items[i];
                var btnVm = menu.Buttons[i];
                var chkAllow = (HtmlInputCheckBox)buttonItem.FindControl("chkAllow");
                if (chkAllow != null)
                    chkAllow.Checked = btnVm.IsAllow;
            }
        }
    }

    protected void btnBack_Click(object sender, EventArgs e)
    {
        Response.Redirect("~/Admin/UserRoleList.aspx");
    }

    protected void btnSave_Click(object sender, EventArgs e)
    {
        bool allOk = true;
        string lastError = "";

        foreach (RepeaterItem groupItem in rptGroups.Items)
        {
            Repeater rptMenus = (Repeater)groupItem.FindControl("rptMenus");
            if (rptMenus == null) continue;

            foreach (RepeaterItem menuItem in rptMenus.Items)
            {
                var hdnRoleAccessMasterId = (HiddenField)menuItem.FindControl("hdnRoleAccessMasterId");
                var hdnForMenu = (HiddenField)menuItem.FindControl("hdnForMenu");
                var chkNew = (CheckBox)menuItem.FindControl("chkNew");
                var chkUpdate = (CheckBox)menuItem.FindControl("chkUpdate");
                var chkDelete = (CheckBox)menuItem.FindControl("chkDelete");

                var roleObj = new clsRoleType
                {
                    RoleAccessMasterId = hdnRoleAccessMasterId.Value,
                    RoleId = RoleIdParam,
                    IsNew = chkNew.Checked,
                    IsUpdate = chkUpdate.Checked,
                    IsDelete = chkDelete.Checked,
                    LastUpdateUser = CurrentUserId,
                    CompanyID = CurrentCompanyId
                };

                if (!roleObj.RoleAccessUpdate())
                {
                    allOk = false;
                    lastError = roleObj.ErrMessage;
                }

                Repeater rptButtons = (Repeater)menuItem.FindControl("rptButtons");
                if (rptButtons != null)
                {
                    foreach (RepeaterItem buttonItem in rptButtons.Items)
                    {
                        var hdnRoleMoreOptionsId = (HiddenField)buttonItem.FindControl("hdnRoleMoreOptionsId");
                        var hdnButtonName = (HiddenField)buttonItem.FindControl("hdnButtonName");
                        var hdnLinkButtonName = (HiddenField)buttonItem.FindControl("hdnLinkButtonName");
                        var hdnButtonPageName = (HiddenField)buttonItem.FindControl("hdnButtonPageName");
                        var chkAllow = (HtmlInputCheckBox)buttonItem.FindControl("chkAllow");

                        if (hdnRoleMoreOptionsId == null || chkAllow == null) continue;

                        var btnRoleObj = new clsRoleType
                        {
                            RoleMoreOptionsId = hdnRoleMoreOptionsId.Value,
                            RoleId = RoleIdParam,
                            ForMenu = hdnForMenu.Value,
                            ButtonName = hdnButtonName.Value,
                            LinkButtonName = hdnLinkButtonName.Value,
                            ButtonPageName = hdnButtonPageName.Value,
                            IsAllow = chkAllow.Checked,
                            LastUpdateUser = CurrentUserId
                        };

                        if (!btnRoleObj.RoleAccessMaster_LinkUpdate())
                        {
                            allOk = false;
                            lastError = btnRoleObj.ErrMessage;
                        }
                    }
                }
            }
        }

        if (allOk)
        {
            toastrSuccess("Permissions saved successfully.");
        }
        else
        {
            toastrError(string.IsNullOrEmpty(lastError) ? "Some permissions failed to save." : lastError);
        }

        BindPermissions();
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
