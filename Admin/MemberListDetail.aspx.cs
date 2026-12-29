using System;
using System.Collections.Generic;
using System.Data;
using System.Web;
using System.Web.UI.WebControls;

// Members Dues Detail: members with their dues, grouped by family, with print / PDF / Excel.
// Page -> clsmembers.LoadMembers -> sp_tb_member_mst_sel (_rpt / _rpt1 / _rpt2 for the dues filter).
// Staff only: a member login is sent back to the dashboard.
public partial class Admin_MemberListDetail : System.Web.UI.Page
{
    private string CurrentCompanyId => Session["CompanyId"]?.ToString();
    private bool IsMember => !string.IsNullOrEmpty(Session["MemberId"]?.ToString()) && Session["MemberId"].ToString() != "0";

    protected void Page_Load(object sender, EventArgs e)
    {
        if (IsMember)
        {
            Response.Redirect("Dashboard.aspx");
            return;
        }

        if (IsPostBack)
            return;

        var obj = new clsmembers { CompanyID = CurrentCompanyId };
        var ds = new DataSet();

        if (obj.SearchFamilyName(ref ds) && ds.Tables.Count > 0)
        {
            lstFamily.Items.Clear();
            ds.Tables[0].DefaultView.Sort = "FamilyName ASC";

            foreach (DataRowView r in ds.Tables[0].DefaultView)
                lstFamily.Items.Add(new ListItem(Convert.ToString(r["FamilyName"]), Convert.ToString(r["FamilyID"])));
        }

        var categoryObj = new clsmemberCategory();
        ds = new DataSet();


        if (categoryObj.LoadCategories(ref ds))
            modGeneral.PopulateComboBox(ds, lstMemberType, "CategoryID", "Category", "Select Member Type");

        lstMemberType.Items.Insert(1, new ListItem("All", "all"));     // all types (also what none chosen means)

        ds = new DataSet();

        if (obj.SearchBloodGroup(ref ds))
            modGeneral.PopulateComboBox(ds, ddlBlood, "BloodGroupID", "BloodGroup", "Select Blood Group");
    }

    // The report for the filters on the page (null + message when there is nothing to show)

    // The report for the filters on the page (null + message when there is nothing to show)
    private RkReport BuildReport(bool moreColumns = false)
    {
        var types = new List<string>();
        var typeNames = new List<string>();

        foreach (ListItem li in lstMemberType.Items)
            if (li.Selected)
            {
                types.Add(li.Value);
                typeNames.Add(li.Text);
            }

        // "All" chosen: every type, whatever else is ticked
        if (types.Contains("all"))
        {
            types.Clear();
            typeNames.Clear();
            typeNames.Add("All");
        }

        var families = new List<string>();
        var familyNames = new List<string>();

        foreach (ListItem li in lstFamily.Items)
            if (li.Selected)
            {
                families.Add(li.Value);
                familyNames.Add(li.Text);
            }

        string message, kind;

        RkReport rep = KsvjReportBuilders.MemberList(CurrentCompanyId,
            types, string.Join("; ", typeNames),
            ddlStatus.SelectedValue, ddlStatus.SelectedItem.Text,
            families, string.Join("; ", familyNames),
            ddlMaritalStatus.SelectedValue, ddlMaritalStatus.SelectedItem.Text,
            ddlBlood.SelectedValue, ddlBlood.SelectedItem.Text,
            txtMemberName.Text,
            out message, out kind, moreColumns);

        if (rep == null)
            Message(kind, message);

        return rep;
    }

    //private RkReport BuildReport()
    //{
    //    var families = new List<string>();
    //    var familyNames = new List<string>();

    //    foreach (ListItem li in lstFamily.Items)
    //        if (li.Selected)
    //        {
    //            families.Add(li.Value);
    //            familyNames.Add(li.Text);
    //        }

    //    string message, kind;

    //    RkReport rep = KsvjReportBuilders.MemberList(CurrentCompanyId,
    //        lstMemberType.SelectedValue, lstMemberType.SelectedItem.Text,
    //        ddlStatus.SelectedValue, ddlStatus.SelectedItem.Text,
    //        families, string.Join("; ", familyNames),
    //        ddlMaritalStatus.SelectedValue, ddlMaritalStatus.SelectedItem.Text,
    //        ddlBlood.SelectedValue, ddlBlood.SelectedItem.Text,
    //        out message, out kind);

    //    if (rep == null)
    //        Message(kind, message);

    //    return rep;
    //}
    protected void btnShow_Click(object sender, EventArgs e)
    {
        litMsg.Text = "";
        litReport.Text = "";
        btnPrint.Visible = false;

        RkReport rep = BuildReport(true);

        if (rep == null)
            return;

        litReport.Text = ReportKit.ToHtml(rep, true);
        btnPrint.Visible = true;
    }

    protected void btnPdf_Click(object sender, EventArgs e)
    {
        RkReport rep = BuildReport();

        if (rep == null)
            return;

        byte[] pdf;

        try
        {
            pdf = ReportKit.ToPdf(rep);
        }
        catch (Exception ex)
        {
            Message("danger", "Unable to create the PDF. " + ex.Message);
            return;
        }

        ReportKit.Send(Response, pdf, "application/pdf", "MemberDetails-" + DateTime.Today.ToString("yyyyMMdd") + ".pdf");
    }

    protected void btnExcel_Click(object sender, EventArgs e)
    {
        RkReport rep = BuildReport(true);

        if (rep == null)
            return;

        clsExcelExport.StreamReport(Context, rep, "MemberDetails-" + DateTime.Today.ToString("yyyyMMdd") + ".xlsx");
    }

    // every member with wives, children, education, profession, living history and documents: one Excel workbook, one sheet each.
    // Uses the Member Type (one type chosen, else all) and the Active / Inactive filter of the page.
    protected void btnBackup_Click(object sender, EventArgs e)
    {
        string type = "";
        int chosen = 0;

        foreach (ListItem li in lstMemberType.Items)
            if (li.Selected && li.Value != "all" && li.Value != "")
            {
                type = li.Value;
                chosen++;
            }

        var obj = new clsMemberBackup { CompanyId = CurrentCompanyId, Status = ddlStatus.SelectedValue, DughterOfJamat = chosen == 1 && !lstMemberType.Items.FindByValue("all").Selected ? type : "" };
        List<KeyValuePair<string, DataTable>> sheets;

        if (!obj.Load(out sheets))
        {
            Message("danger", "Unable to create the backup. " + obj.ErrMessage);
            return;
        }

        var titles = new List<string>();     // none: the sheets are plain tables, ready to be filtered or imported
        clsExcelExport.StreamWorkbook(Context, sheets, "MembersBackup-" + DateTime.Today.ToString("yyyyMMdd") + ".xlsx", titles, clsMemberBackup.Thumb);     // the Photo column holds pictures
    }

    private void Message(string kind, string text)
    {
        litMsg.Text = "<div class=\"alert alert-" + kind + " py-2\">" + HttpUtility.HtmlEncode(text) + "</div>";
    }
}
