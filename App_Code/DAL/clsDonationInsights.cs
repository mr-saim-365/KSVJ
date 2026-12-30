using System;
using System.Data;
using System.Web;

// Dashboard donation insights (admin): KPIs, by nature, last 12 months, top donors, highest fee dues.
// Class -> sp_dashboard_donations (SQL\dashboard_donations.sql). The result is kept for 5 minutes per company so the Dashboard stays fast.
public class clsDonationInsights : cls_Database
{
    public string CompanyId { get; set; }

    public bool Load(ref DataSet ds)
    {
        string key = "DonationInsights_" + CompanyId;
        var cached = HttpRuntime.Cache[key] as DataSet;

        if (cached != null)
        {
            ds = cached;
            return true;
        }

        try
        {
            if (!GetDataSet(ref ds, "exec sp_dashboard_donations @CompanyID=" + modGeneral.gFixQuotes(CompanyId)) || ds.Tables.Count < 5)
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
