using System;
using System.Collections;
using System.Data.SqlClient;

// Emergency contact number of a member, kept in its own column so that the member
// stored procedures stay unchanged:
//   tb_member_mst.EmergencyContactNo        (live member)
//   tb_member_mst_temp.EmergencyContactNo   (pending registration / update request)
// Approving a registration runs sp_tb_member_mst_temp_approve, which does not know this
// column, so the approval page copies the number to the live member itself.
// Every method is safe if the columns have not been added yet (see SQL/server_changes.sql).
public static class MemberEmergencyContact
{
    // memberId: the temp row's memberId
    public static string GetTemp(string memberId)
    {
        int id;
        if (!int.TryParse(memberId, out id))
            return "";

        var db = new cls_Database();
        SqlDataReader rs = null;

        try
        {
            var ht = new Hashtable();
            ht["@MemberID"] = id;

            if (!db.GetData(ref rs,
                "SELECT EmergencyContactNo FROM dbo.tb_member_mst_temp WHERE memberId = @MemberID",
                ht))
            {
                return "";
            }

            return rs.Read() && rs[0] != DBNull.Value ? rs[0].ToString().Trim() : "";
        }
        catch
        {
            return "";
        }
        finally
        {
            rs?.Close();
            db.CloseDatabase();
        }
    }

    public static bool SetTemp(string memberId, string number)
    {
        int id;
        if (!int.TryParse(memberId, out id))
            return false;

        var db = new cls_Database();

        try
        {
            var ht = new Hashtable();
            ht["@MemberID"] = id;
            ht["@No"] = string.IsNullOrWhiteSpace(number) ? (object)DBNull.Value : number.Trim();

            return db.Execute(
                "UPDATE dbo.tb_member_mst_temp SET EmergencyContactNo = @No WHERE memberId = @MemberID",
                ht);
        }
        catch
        {
            return false;
        }
        finally
        {
            db.CloseDatabase();
        }
    }

    // After approval: put the number on the live member (matched by CNIC).
    // A blank number never overwrites a number that is already there.
    public static bool SetMasterByCnic(string cnic, string number)
    {
        if (string.IsNullOrWhiteSpace(cnic) || string.IsNullOrWhiteSpace(number))
            return true;

        var db = new cls_Database();

        try
        {
            var ht = new Hashtable();
            ht["@Cnic"] = cnic.Trim();
            ht["@No"] = number.Trim();

            return db.Execute(
                "UPDATE dbo.tb_member_mst SET EmergencyContactNo = @No " +
                "WHERE REPLACE(CNICNo, '-', '') = REPLACE(@Cnic, '-', '')",
                ht);
        }
        catch
        {
            return false;
        }
        finally
        {
            db.CloseDatabase();
        }
    }
}
