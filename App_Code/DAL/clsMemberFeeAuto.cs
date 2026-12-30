using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;

// Automatic monthly member fee. The first staff page view of each day runs sp_tb_member_fee_gen_auto (in the background),
// which creates the fee of every month that has started (from the 1st) and is not generated yet, and writes one row per month
// to tb_member_fee_gen_log. Nobody is charged twice. If the database call fails it is tried again on the next page view
// after 30 minutes. SQL: SQL\monthly_fee_catchup.sql
public static class clsMemberFeeAuto
{
    private static readonly object Lock = new object();
    private static DateTime _doneOn = DateTime.MinValue;      // the day the run last finished without an error
    private static DateTime _lastTry = DateTime.MinValue;
    private static bool _running;

    public static void EnsureToday(string companyId)
    {
        if (string.IsNullOrEmpty(companyId)) return;

        lock (Lock)
        {
            if (_running || _doneOn == DateTime.Today) return;
            if (DateTime.Now - _lastTry < TimeSpan.FromMinutes(30)) return;
            _running = true;
            _lastTry = DateTime.Now;
        }

        Task.Run(() =>
        {
            bool ok = false;
            try
            {
                var db = new cls_Database();
                ok = db.Execute("exec sp_tb_member_fee_gen_auto @CompanyId=" + modGeneral.gFixQuotes(companyId) + ", @Source='Website'");
                db.CloseDatabase();
            }
            catch { }
            finally
            {
                lock (Lock)
                {
                    _running = false;
                    if (ok) _doneOn = DateTime.Today;
                }
            }
        });
    }
}
