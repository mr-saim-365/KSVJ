using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

public class clsFiscalYear : cls_Database
{
    public string FiscalYearId { get; set; }
    public string YearName { get; set; }
    public string CompanyID { get; set; }
    public string StartDate { get; set; }
    public string EndDate { get; set; }
    public string FiscalYearDateFrom { get; set; }
    public string FiscalYearDateTo { get; set; }
    public string Active { get; set; }
    public string SearchText { get; set; }
    public string LastUpdateUser { get; set; }
    public string LastUpdateDate { get; set; }
    public string Debit { get; set; }
    public string Credit { get; set; }
    public string AccountID { get; set; }
    public string ID { get; set; }

    public clsFiscalYear() { }

    // ─── Helpers ────────────────────────────────────────────────────────────────

    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    /// <summary>
    /// Returns a SQL-formatted date parameter string, or "NULL" when the input
    /// string is blank — mirrors the DateParam() pattern used elsewhere in the project.
    /// </summary>
    private static string DateParam(string displayDate)
    {
        if (string.IsNullOrWhiteSpace(displayDate))
            return "NULL";

        if (DateTime.TryParseExact(displayDate.Trim(),
                                   modGeneral.SHORTDATEFORMATDISPLAY,
                                   CultureInfo.InvariantCulture,
                                   DateTimeStyles.None,
                                   out DateTime dt))
            return modGeneral.gFixQuotes(dt.ToString(modGeneral.SQLLONGDATEFORMAT));

        // Fallback: let the server reject an obviously bad value rather than silently swallowing it
        return modGeneral.gFixQuotes(displayDate);
    }

    // ─── Load (single record) ────────────────────────────────────────────────────

    public bool Load()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec FiscalYear_sel "
                          + " @FiscalYearId=" + modGeneral.gFixQuotes(FiscalYearId)
                          + " ,@Active="+ modGeneral.gFixQuotes(Active)
                          + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            CompanyID = SafeStr(rs, "CompanyID");

            // FiscalYearDateFrom / FiscalYearDateTo — stored in SQL long-date format
            object rawStart = rs["StartDate"];
            if (rawStart != DBNull.Value && DateTime.TryParse(rawStart.ToString(), out DateTime fyStart))
                FiscalYearDateFrom = modGeneral.gFixQuotes(fyStart.ToString(modGeneral.SQLLONGDATEFORMAT));
            else
                FiscalYearDateFrom = "";

            object rawEnd = rs["EndDate"];
            if (rawEnd != DBNull.Value && DateTime.TryParse(rawEnd.ToString(), out DateTime fyEnd))
                FiscalYearDateTo = modGeneral.gFixQuotes(fyEnd.ToString(modGeneral.SQLLONGDATEFORMAT));
            else
                FiscalYearDateTo = "";

            // DateFrom / DateTo — display format for UI
            if (rawStart != DBNull.Value && DateTime.TryParse(rawStart.ToString(), out DateTime dispStart))
                StartDate = dispStart.ToString(modGeneral.SHORTDATEFORMATDISPLAY);
            else
                StartDate = "";

            if (rawEnd != DBNull.Value && DateTime.TryParse(rawEnd.ToString(), out DateTime dispEnd))
                EndDate = dispEnd.ToString(modGeneral.SHORTDATEFORMATDISPLAY);
            else
                EndDate = "";

            Active = SafeStr(rs, "Active");
            FiscalYearId = SafeStr(rs, "FiscalYearId");
            YearName = SafeStr(rs, "YearName");
            LastUpdateUser = SafeStr(rs, "LastUpdateUser");

            object rawLUD = rs["LastUpdateDate"];
            if (rawLUD != DBNull.Value && DateTime.TryParse(rawLUD.ToString(), out DateTime lud))
                LastUpdateDate = lud.ToString(modGeneral.LONGDATEFORMATDISPLAY);
            else
                LastUpdateDate = "";

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    // ─── ValidateDateInput ───────────────────────────────────────────────────────

    /// <summary>
    /// Validates that a user-supplied date string (dd-MM-yyyy) is non-empty,
    /// parseable, not in the future, and falls within the active fiscal year range.
    /// </summary>
    public bool ValidateDateInput(string dateText, DateTime fyDateFrom, DateTime fyDateTo, ref string errorMessage)
    {
        if (string.IsNullOrWhiteSpace(dateText))
        {
            errorMessage = "Please enter a date.";
            return false;
        }

        if (!DateTime.TryParseExact(dateText.Trim(), "dd-MM-yyyy",
                                    CultureInfo.InvariantCulture,
                                    DateTimeStyles.None, out DateTime inputDate))
        {
            errorMessage = "Invalid date. Please use dd-MM-yyyy format.";
            return false;
        }

        inputDate = inputDate.Date;

        if (inputDate > DateTime.Now.Date)
        {
            errorMessage = "Date cannot be greater than today's date.";
            return false;
        }

        if (inputDate < fyDateFrom.Date || inputDate > fyDateTo.Date)
        {
            errorMessage = string.Format(
                "Date must be between fiscal year dates ({0:dd-MM-yyyy} and {1:dd-MM-yyyy}).",
                fyDateFrom, fyDateTo);
            return false;
        }

        errorMessage = "";
        return true;
    }

    // ─── Loads (DataSet — by FiscalYearId) ──────────────────────────────────────

    public bool Loads(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec FiscalYear_sel "
                        + " @FiscalYearId=" + modGeneral.gFixQuotes(FiscalYearId)
                        + " ,@Active=" + modGeneral.gFixQuotes(Active)
                        + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            return GetDataSet(ref rs, sSQL);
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

    // ─── LoadAllRecords (search) ─────────────────────────────────────────────────

    public bool LoadAllRecords(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec FiscalYear_search "
                        + " @SearchText=" + modGeneral.gFixQuotes(SearchText)
                        + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            return GetDataSet(ref rs, sSQL);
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

    // ─── Add ────────────────────────────────────────────────────────────────────

    public bool Add()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec FiscalYear_ins "
                        + " @StartDate=" + DateParam(StartDate)
                        + ", @EndDate=" + DateParam(EndDate)
                        + ", @YearName =" + modGeneral.gFixQuotes(YearName)
                        + ", @Active =" + modGeneral.gFixQuotes(Active)
                        + " ,@CompanyId=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
                        + ", @LastUpdateDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT));

            if (!GetData(ref rs, sSQL))
                return false;

            // FIX: assert Read() succeeded before accessing rs[0]
            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no FiscalYearId was returned by the stored procedure.";
                return false;
            }

            FiscalYearId = rs[0] == DBNull.Value ? "" : rs[0].ToString();
            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    // ─── Save ────────────────────────────────────────────────────────────────────

    public bool Save()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec FiscalYear_upd"
                        + " @FiscalYearId =" + modGeneral.gFixQuotes(FiscalYearId)
                        + " ,@StartDate=" + DateParam(StartDate)
                        + ", @EndDate=" + DateParam(EndDate)
                        + ", @YearName =" + modGeneral.gFixQuotes(YearName)
                        + ", @Active =" + modGeneral.gFixQuotes(Active)
                        + " ,@CompanyId=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
                        + ", @LastUpdateDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT));

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read() && rs[0] != DBNull.Value)
                LastUpdateDate = rs[0].ToString();

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    // ─── Delete ──────────────────────────────────────────────────────────────────

    public bool Delete()
    {
        try
        {
            string sSQL = "exec FiscalYear_del"
                        + "  @FiscalYearId =" + modGeneral.gFixQuotes(FiscalYearId)
                        + "  ,@CompanyID =" + modGeneral.gFixQuotes(CompanyID);

            bool rtn = Execute(sSQL);

            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "Delete failed for FiscalYearId " + FiscalYearId + ".";

            return rtn;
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

    // ─── LoadAllRecordsFiscalYearOb ──────────────────────────────────────────────

    public bool LoadAllRecordsFiscalYearOb(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec FiscalYearOB_sel "
                        + " @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + " ,@FiscalYearId=" + modGeneral.gFixQuotes(FiscalYearId);

            return GetDataSet(ref rs, sSQL);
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

    // ─── UpdateOpeningBalances ───────────────────────────────────────────────────

    public bool UpdateOpeningBalances()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec FiscalYearOB_upd "
                        + " @ID =" + modGeneral.gFixQuotes(ID)
                        + ", @Debit =" + modGeneral.gFixQuotes(Debit)
                        + ", @Credit =" + modGeneral.gFixQuotes(Credit);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read() && rs[0] != DBNull.Value)
                LastUpdateDate = rs[0].ToString();

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    // ─── UpdateOpeningBalancesZero ───────────────────────────────────────────────

    public bool UpdateOpeningBalancesZero()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec FiscalYearOB_zero_upd "
                        + " @CompanyID =" + modGeneral.gFixQuotes(CompanyID)
                        + " ,@FiscalYearId =" + modGeneral.gFixQuotes(FiscalYearId);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read() && rs[0] != DBNull.Value)
                LastUpdateDate = rs[0].ToString();

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }
}