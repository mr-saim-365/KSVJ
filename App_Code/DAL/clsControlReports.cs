using System;
using System.Collections;
using System.Data;
using System.Web;
using System.Web.UI;

// Accounts control reports: procedures in SQL\control_reports.sql.
public class clsControlReports : cls_Database
{
    public bool LedgerHealth(ref DataSet ds, int companyId, DateTime? from, DateTime? to)
    {
        return Load(ref ds, "exec sp_Control_LedgerHealth @CompanyID=@Company, @DateFrom=@From, @DateTo=@To",
            new Hashtable { { "@Company", companyId }, { "@From", (object)from ?? DBNull.Value }, { "@To", (object)to ?? DBNull.Value } });
    }

    public bool YearReconcile(ref DataSet ds, int companyId, int yearId)
    {
        return Load(ref ds, "exec sp_Control_YearReconcile @CompanyID=@Company, @YearId=@Year",
            new Hashtable { { "@Company", companyId }, { "@Year", yearId } });
    }

    public bool FSHealth(ref DataSet ds, int companyId, DateTime from, DateTime to)
    {
        return Load(ref ds, "exec sp_Control_FSHealth @CompanyID=@Company, @DateFrom=@From, @DateTo=@To",
            new Hashtable { { "@Company", companyId }, { "@From", from }, { "@To", to } });
    }

    public bool Years(ref DataSet ds, int companyId)
    {
        return Load(ref ds, "SELECT FiscalYearId, YearName, StartDate, EndDate, Active FROM FiscalYear WHERE CompanyID=@Company ORDER BY StartDate DESC",
            new Hashtable { { "@Company", companyId } });
    }

    private bool Load(ref DataSet ds, string sql, Hashtable values)
    {
        try { return GetDataSet(ref ds, sql, values); }
        finally { CloseDatabase(); }
    }
}

/// <summary>Base of the control report pages: staff only, never a member.</summary>
public class ControlReportPage : Page
{
    protected int CompanyId
    {
        get { int id; return int.TryParse(Convert.ToString(Session["CompanyId"]), out id) ? id : 0; }
    }

    protected override void OnInit(EventArgs e)
    {
        string member = Convert.ToString(Session["MemberId"]);
        if (CompanyId == 0) Response.Redirect("~/Login.aspx", true);
        if (member.Length > 0 && member != "0") Response.Redirect("~/Admin/Dashboard.aspx", true);
        base.OnInit(e);
    }

    protected void Toast(string kind, string message)
    {
        string script = "toastr." + kind + "('" + HttpUtility.JavaScriptStringEncode(message) + "');";
        ScriptManager.RegisterStartupScript(this, GetType(), "toast_" + Guid.NewGuid(), script, true);
    }

    /// <summary>PASS / FAIL / WARN badge of a check row.</summary>
    protected static string Badge(object issues, object severity)
    {
        if (Convert.ToInt32(issues) == 0) return "<span class=\"badge bg-success\">PASS</span>";
        return Convert.ToString(severity) == "FAIL"
            ? "<span class=\"badge bg-danger\">FAIL</span>"
            : "<span class=\"badge bg-warning text-dark\">CHECK</span>";
    }
}
