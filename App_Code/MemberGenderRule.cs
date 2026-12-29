using System;
using System.Collections;

// Business rule: member type decides gender, always.
//   Member            (DughterOfJamat = 0)  -> Male   (Gender = 0)
//   Daughter of Jamat (DughterOfJamat = 1)  -> Female (Gender = 1)
public static class MemberGenderRule
{
    public static string Expected(string dughterOfJamat)
    {
        return dughterOfJamat == "1" ? "1" : "0";
    }

    public static string Text(string dughterOfJamat)
    {
        return Expected(dughterOfJamat) == "1" ? "Female" : "Male";
    }

    // Brings a pending registration (tb_member_mst_temp) in line with the rule before it is approved.
    // Returns true when the gender had to be changed.
    public static bool FixTemp(string memberId, string dughterOfJamat, string currentGender)
    {
        string expected = Expected(dughterOfJamat);

        if ((currentGender ?? "").Trim() == expected)
            return false;

        int id;
        if (!int.TryParse(memberId, out id))
            return false;

        var db = new cls_Database();

        try
        {
            var ht = new Hashtable();
            ht["@MemberID"] = id;
            ht["@Gender"] = expected;

            return db.Execute(
                "UPDATE dbo.tb_member_mst_temp SET Gender = @Gender WHERE memberId = @MemberID",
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
