using System;
using System.Collections;
using System.Data;

public partial class PerformanceMonitorPage : SuperUserPage
{
    // needs VIEW SERVER STATE; without it the page still shows the page times
    private const string SlowSql = @"
SELECT TOP 15
    LEFT(SUBSTRING(t.text, s.statement_start_offset / 2 + 1,
        (CASE s.statement_end_offset WHEN -1 THEN DATALENGTH(t.text) ELSE s.statement_end_offset END - s.statement_start_offset) / 2 + 1), 300) AS Query,
    s.execution_count AS Runs,
    s.total_elapsed_time / s.execution_count / 1000 AS AvgMs,
    s.max_elapsed_time / 1000 AS MaxMs
FROM sys.dm_exec_query_stats s
CROSS APPLY sys.dm_exec_sql_text(s.sql_handle) t
CROSS APPLY (SELECT CONVERT(int, value) AS dbid FROM sys.dm_exec_plan_attributes(s.plan_handle) WHERE attribute = 'dbid') a
WHERE a.dbid = DB_ID()
ORDER BY s.total_elapsed_time / s.execution_count DESC";

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack) Bind();
    }

    private void Bind()
    {
        var pages = PerfStats.List();
        rptPages.DataSource = pages;
        rptPages.DataBind();
        litSummary.Text = "Since " + PerfStats.Since.ToString("dd-MMM HH:mm");

        var db = new cls_Database();
        try
        {
            DataSet ds = new DataSet();
            bool ok = db.GetDataSet(ref ds, SlowSql, new Hashtable());
            rptSql.DataSource = ok ? ds.Tables[0] : null;
            rptSql.DataBind();
            lblSql.Text = ok ? "" : "Not available: the database login needs the VIEW SERVER STATE permission.";
        }
        finally { db.CloseDatabase(); }
    }

    protected void btnRefresh_Click(object sender, EventArgs e)
    {
        Bind();
    }

    protected void btnReset_Click(object sender, EventArgs e)
    {
        PerfStats.Reset();
        Bind();
    }
}
