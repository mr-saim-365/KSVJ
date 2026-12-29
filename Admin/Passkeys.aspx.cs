using System;
using System.Data;
using System.Web.UI;
using System.Web.UI.WebControls;

// The signed-in user's fingerprint-login devices: list, remove. Adding a device is done in the browser (js/passkey.js).
public partial class Admin_Passkeys : System.Web.UI.Page
{
    private int CurrentUserIdInt
    {
        get
        {
            int id;
            return int.TryParse(Convert.ToString(Session["UserId"]), out id) ? id : 0;
        }
    }

    // Staff (not a member login) also see every member's devices and can remove one (lost phone)
    private bool IsStaff
    {
        get
        {
            string m = Convert.ToString(Session["MemberId"]);
            return string.IsNullOrEmpty(m) || m == "0";
        }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        pnlStaff.Visible = IsStaff;

        if (!IsPostBack)
        {
            LoadDevices();
            LoadAll();
        }
    }

    private void LoadAll()
    {
        if (!IsStaff)
            return;

        gvAll.DataSource = Passkey.ListAll();
        gvAll.DataBind();
    }

    protected void gvAll_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        int id;

        if (IsStaff && e.CommandName == "remove" && int.TryParse(Convert.ToString(e.CommandArgument), out id))
            Passkey.RemoveAny(id);

        LoadAll();
        LoadDevices();
    }

    private void LoadDevices()
    {
        DataTable dt = Passkey.List(CurrentUserIdInt);

        if (dt == null)
            dt = new DataTable();     // table missing: SQL/passkey_login.sql not run yet

        rptDevices.DataSource = dt;
        rptDevices.DataBind();
        pnlNone.Visible = dt.Rows.Count == 0;
    }

    protected void rptDevices_ItemCommand(object source, RepeaterCommandEventArgs e)
    {
        int id;

        // only the signed-in user's own devices (Remove checks the owner)
        if (e.CommandName == "remove" && int.TryParse(Convert.ToString(e.CommandArgument), out id))
            Passkey.Remove(CurrentUserIdInt, id);

        LoadDevices();
    }
}
