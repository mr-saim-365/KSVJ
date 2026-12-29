using System;
using System.Collections.Generic;
using System.Data;
using System.Web;
using System.Web.UI.WebControls;

// Children Detail: children of the members (not members themselves), grouped by family, with print / PDF / Excel.
// Page -> KsvjReportBuilders.MemberChildren -> clsmembers.LoadMembersChild.
// Staff only: a member login is sent back to the dashboard.
public partial class Admin_MemberChildDetail : System.Web.UI.Page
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

        ds = new DataSet();

        if (obj.SearchBloodGroup(ref ds))
            modGeneral.PopulateComboBox(ds, ddlBlood, "BloodGroupID", "BloodGroup", "Select Blood Group");
    }

    // The report for the filters on the page (null + message when there is nothing to show)
    private RkReport BuildReport()
    {
        string age = (txtAge.Text ?? "").Trim();
        int ageValue;

        if (age.Length > 0 && !int.TryParse(age, out ageValue))
        {
            Message("warning", "Age must be a number.");
            return null;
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

        RkReport rep = KsvjReportBuilders.MemberChildren(CurrentCompanyId,
            ddlStatus.SelectedValue, ddlStatus.SelectedItem.Text,
            families, string.Join("; ", familyNames),
            ddlMaritalStatus.SelectedValue, ddlMaritalStatus.SelectedItem.Text,
            ddlGender.SelectedValue, ddlGender.SelectedItem.Text,
            age,
            ddlBlood.SelectedValue, ddlBlood.SelectedItem.Text,
            out message, out kind);

        if (rep == null)
            Message(kind, message);

        return rep;
    }

    protected void btnShow_Click(object sender, EventArgs e)
    {
        litMsg.Text = "";
        litReport.Text = "";
        btnPrint.Visible = false;

        RkReport rep = BuildReport();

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

        ReportKit.Send(Response, pdf, "application/pdf", "ChildrenDetail-" + DateTime.Today.ToString("yyyyMMdd") + ".pdf");
    }

    protected void btnExcel_Click(object sender, EventArgs e)
    {
        RkReport rep = BuildReport();

        if (rep == null)
            return;

        clsExcelExport.StreamReport(Context, rep, "ChildrenDetail-" + DateTime.Today.ToString("yyyyMMdd") + ".xlsx");
    }

    private void Message(string kind, string text)
    {
        litMsg.Text = "<div class=\"alert alert-" + kind + " py-2\">" + HttpUtility.HtmlEncode(text) + "</div>";
    }
}