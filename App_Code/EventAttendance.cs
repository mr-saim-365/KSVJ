using System;
using System.Collections;
using System.Data;
using System.Text.RegularExpressions;

// Events and member attendance (tables: SQL/event_attendance.sql).
// Attendance is one row per member per event (unique key), marked by QR / CNIC / membership no / manual search.
// "Absent" is not stored: it is every eligible member without an attendance row for the event.
// Eligible = active, not deceased, not a "daughter of jamat" (the members themselves).
public static class EventAttendance
{
    public const int Failed = 0, Marked = 1, AlreadyPresent = 2;

    // Same rule everywhere (alias m = tb_member_mst)
    private const string EligibleSql =
        "ISNULL(m.Del,0) = 0 AND m.Status = '0' AND m.DeathOn IS NULL AND ISNULL(m.DughterOfJamat,0) = 0";

    public static string LastError = "";

    private static DataTable Query(string sql, Hashtable ht)
    {
        var db = new cls_Database();

        try
        {
            var ds = new DataSet();

            if (!db.GetDataSet(ref ds, sql, ht ?? new Hashtable()) || ds.Tables.Count == 0)
            {
                LastError = db.ErrMessage;
                return null;
            }

            return ds.Tables[0];
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return null;
        }
        finally
        {
            db.CloseDatabase();
        }
    }

    private static bool Run(string sql, Hashtable ht)
    {
        var db = new cls_Database();

        try
        {
            if (db.Execute(sql, ht))
                return true;

            LastError = db.ErrMessage;
            return false;
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            return false;
        }
        finally
        {
            db.CloseDatabase();
        }
    }

    // ---------------- events ----------------

    public static DataTable ListEvents(string companyId)
    {
        var ht = new Hashtable();
        ht["@Co"] = companyId ?? "";

        return Query(
            "SELECT e.EventId, e.EventTitle, e.EventType, e.EventDate, e.Venue, e.IsClosed, " +
            "       Present = (SELECT COUNT(*) FROM dbo.tb_event_attendance a WHERE a.EventId = e.EventId) " +
            "FROM dbo.tb_event e WHERE e.CompanyID = @Co AND e.Del = 0 " +
            "ORDER BY e.EventDate DESC, e.EventId DESC", ht);
    }

    public static DataRow GetEvent(int eventId, string companyId)
    {
        var ht = new Hashtable();
        ht["@Id"] = eventId;
        ht["@Co"] = companyId ?? "";

        DataTable dt = Query(
            "SELECT e.EventId, e.EventTitle, e.EventType, e.EventDate, e.Venue, e.Notes, e.IsClosed " +
            "FROM dbo.tb_event e WHERE e.EventId = @Id AND e.CompanyID = @Co AND e.Del = 0", ht);

        return dt != null && dt.Rows.Count == 1 ? dt.Rows[0] : null;
    }

    public static bool AddEvent(string companyId, string title, string type, DateTime date, string venue, string notes, string user)
    {
        var ht = new Hashtable();
        ht["@Co"] = companyId ?? "";
        ht["@Title"] = title.Trim();
        ht["@Type"] = string.IsNullOrWhiteSpace(type) ? (object)DBNull.Value : type.Trim();
        ht["@Date"] = date.Date;
        ht["@Venue"] = string.IsNullOrWhiteSpace(venue) ? (object)DBNull.Value : venue.Trim();
        ht["@Notes"] = string.IsNullOrWhiteSpace(notes) ? (object)DBNull.Value : notes.Trim();
        ht["@User"] = user ?? "";

        return Run(
            "INSERT INTO dbo.tb_event (CompanyID, EventTitle, EventType, EventDate, Venue, Notes, CreatedBy) " +
            "VALUES (@Co, @Title, @Type, @Date, @Venue, @Notes, @User)", ht);
    }

    public static bool SetClosed(int eventId, string companyId, bool closed)
    {
        var ht = new Hashtable();
        ht["@Id"] = eventId;
        ht["@Co"] = companyId ?? "";
        ht["@Closed"] = closed;

        return Run("UPDATE dbo.tb_event SET IsClosed = @Closed WHERE EventId = @Id AND CompanyID = @Co", ht);
    }

    // The event is hidden (Del = 1); its attendance rows are kept
    public static bool DeleteEvent(int eventId, string companyId)
    {
        var ht = new Hashtable();
        ht["@Id"] = eventId;
        ht["@Co"] = companyId ?? "";

        return Run("UPDATE dbo.tb_event SET Del = 1 WHERE EventId = @Id AND CompanyID = @Co", ht);
    }

    // ---------------- finding the member ----------------

    // What was scanned or typed: the member QR (a URL holding the CNIC), a CNIC, a membership no or part of a name.
    // Returns the matching members (usually exactly one).
    public static DataTable FindMembers(string input, string companyId)
    {
        input = (input ?? "").Trim();

        if (input.Length == 0)
            return null;

        var ht = new Hashtable();
        ht["@Co"] = companyId ?? "";

        string select =
            "SELECT TOP 20 m.memberId AS MemberId, m.MemberShipNo, m.MemberName, m.MemberFatherName, m.CNICNo " +
            "FROM dbo.tb_member_mst m WHERE ISNULL(m.Del,0) = 0 AND m.CompanyID = @Co AND ";

        // CNIC (13 digits, with or without dashes) - also found inside the QR url
        Match c = Regex.Match(input, @"(\d{5})-?(\d{7})-?(\d)");

        if (c.Success)
        {
            ht["@Cnic"] = c.Groups[1].Value + c.Groups[2].Value + c.Groups[3].Value;
            return Query(select + "REPLACE(m.CNICNo, '-', '') = @Cnic ORDER BY m.MemberName", ht);
        }

        // Membership no like 0002-000016
        if (Regex.IsMatch(input, @"^\d{3,5}-\d{3,8}$"))
        {
            ht["@No"] = input;
            return Query(select + "m.MemberShipNo = @No ORDER BY m.MemberName", ht);
        }

        if (input.Length < 3)
            return null;

        ht["@Name"] = "%" + input.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";
        return Query(select + "m.MemberName LIKE @Name ORDER BY m.MemberName", ht);
    }

    public static DataRow GetMember(int memberId, string companyId)
    {
        var ht = new Hashtable();
        ht["@Id"] = memberId;
        ht["@Co"] = companyId ?? "";

        DataTable dt = Query(
            "SELECT m.memberId AS MemberId, m.MemberShipNo, m.MemberName, m.MemberFatherName, m.CNICNo " +
            "FROM dbo.tb_member_mst m WHERE m.memberId = @Id AND m.CompanyID = @Co AND ISNULL(m.Del,0) = 0", ht);

        return dt != null && dt.Rows.Count == 1 ? dt.Rows[0] : null;
    }

    // ---------------- marking ----------------

    public static int Mark(int eventId, string companyId, int memberId, string method, string user)
    {
        var ht = new Hashtable();
        ht["@Ev"] = eventId;
        ht["@Co"] = companyId ?? "";
        ht["@Mem"] = memberId;
        ht["@Method"] = method;
        ht["@User"] = user ?? "";

        // Only inside an open event of this company; a member is never added twice
        string sql =
            "IF NOT EXISTS (SELECT 1 FROM dbo.tb_event WHERE EventId = @Ev AND CompanyID = @Co AND Del = 0 AND IsClosed = 0) " +
            "    SELECT 0 AS R " +
            "ELSE IF EXISTS (SELECT 1 FROM dbo.tb_event_attendance WHERE EventId = @Ev AND MemberId = @Mem) " +
            "    SELECT 2 AS R " +
            "ELSE IF NOT EXISTS (SELECT 1 FROM dbo.tb_member_mst WHERE memberId = @Mem AND CompanyID = @Co AND ISNULL(Del,0) = 0) " +
            "    SELECT 0 AS R " +
            "ELSE BEGIN " +
            "    INSERT INTO dbo.tb_event_attendance (EventId, MemberId, Method, MarkedBy) VALUES (@Ev, @Mem, @Method, @User); " +
            "    SELECT 1 AS R " +
            "END";

        DataTable dt = Query(sql, ht);

        return dt != null && dt.Rows.Count == 1 ? Convert.ToInt32(dt.Rows[0][0]) : Failed;
    }

    public static bool Unmark(int eventId, string companyId, int memberId)
    {
        var ht = new Hashtable();
        ht["@Ev"] = eventId;
        ht["@Co"] = companyId ?? "";
        ht["@Mem"] = memberId;

        return Run(
            "DELETE a FROM dbo.tb_event_attendance a JOIN dbo.tb_event e ON e.EventId = a.EventId " +
            "WHERE a.EventId = @Ev AND a.MemberId = @Mem AND e.CompanyID = @Co AND e.IsClosed = 0", ht);
    }

    // ---------------- lists ----------------

    public static DataTable PresentList(int eventId, string companyId)
    {
        var ht = new Hashtable();
        ht["@Ev"] = eventId;
        ht["@Co"] = companyId ?? "";

        return Query(
            "SELECT m.memberId AS MemberId, m.MemberShipNo, m.MemberName, m.MemberFatherName, m.CNICNo, m.CellNo, " +
            "       a.MarkedOn, a.Method, a.MarkedBy " +
            "FROM dbo.tb_event_attendance a " +
            "JOIN dbo.tb_event e ON e.EventId = a.EventId AND e.CompanyID = @Co " +
            "JOIN dbo.tb_member_mst m ON m.memberId = a.MemberId " +
            "WHERE a.EventId = @Ev ORDER BY a.MarkedOn DESC", ht);
    }

    public static DataTable AbsentList(int eventId, string companyId)
    {
        var ht = new Hashtable();
        ht["@Ev"] = eventId;
        ht["@Co"] = companyId ?? "";

        return Query(
            "SELECT m.memberId AS MemberId, m.MemberShipNo, m.MemberName, m.MemberFatherName, m.CNICNo, m.CellNo " +
            "FROM dbo.tb_member_mst m " +
            "WHERE m.CompanyID = @Co AND " + EligibleSql + " " +
            "  AND EXISTS (SELECT 1 FROM dbo.tb_event e WHERE e.EventId = @Ev AND e.CompanyID = @Co) " +
            "  AND NOT EXISTS (SELECT 1 FROM dbo.tb_event_attendance a WHERE a.EventId = @Ev AND a.MemberId = m.memberId) " +
            "ORDER BY m.MemberName", ht);
    }

    public static int EligibleCount(string companyId)
    {
        var ht = new Hashtable();
        ht["@Co"] = companyId ?? "";

        DataTable dt = Query("SELECT COUNT(*) FROM dbo.tb_member_mst m WHERE m.CompanyID = @Co AND " + EligibleSql, ht);

        return dt != null && dt.Rows.Count == 1 ? Convert.ToInt32(dt.Rows[0][0]) : 0;
    }

    // A list with friendly column titles, ready for clsExcelExport.StreamDataTable
    // fields = columns of the list, headers = their titles in the Excel file
    public static DataTable ToExportTable(DataTable src, string[] fields, string[] headers)
    {
        var dt = new DataTable();

        for (int i = 0; i < fields.Length; i++)
            dt.Columns.Add(headers[i], typeof(string));

        if (src != null)
        {
            foreach (DataRow r in src.Rows)
            {
                var row = dt.NewRow();

                for (int i = 0; i < fields.Length; i++)
                {
                    object v = src.Columns.Contains(fields[i]) ? r[fields[i]] : null;
                    row[i] = v == null || v == DBNull.Value ? "" :
                             (v is DateTime ? ((DateTime)v).ToString("dd-MMM-yyyy HH:mm") : Convert.ToString(v));
                }

                dt.Rows.Add(row);
            }
        }

        return dt;
    }
}