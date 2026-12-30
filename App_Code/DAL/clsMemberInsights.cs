using System;
using System.Data;
using System.Web;

// Dashboard member insights (admin): active / inactive members per type (Member, DOJ, Overseas) and members added per month.
// Class -> sp_dashboard_members (SQL\dashboard_members.sql). The result is kept for 5 minutes per company so the Dashboard stays fast.
public class clsMemberInsights : cls_Database
{
    public string CompanyId { get; set; }

    public bool Load(ref DataSet ds)
    {
        string key = "MemberInsights_" + CompanyId;
        var cached = HttpRuntime.Cache[key] as DataSet;

        if (cached != null)
        {
            ds = cached;
            return true;
        }

        try
        {
            if (!GetDataSet(ref ds, "exec sp_dashboard_members @CompanyID=" + modGeneral.gFixQuotes(CompanyId)) || ds.Tables.Count < 2)
                return false;

            HttpRuntime.Cache.Insert(key, ds, null, DateTime.UtcNow.AddMinutes(5), System.Web.Caching.Cache.NoSlidingExpiration);
            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            CloseDatabase();
        }
    }
}
