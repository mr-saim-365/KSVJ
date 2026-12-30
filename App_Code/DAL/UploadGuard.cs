using System;
using System.Web;

// Checks shared by the upload handlers (FamilyPhotoUpload.ashx, MemberDocUpload.ashx).
// Both take an id from the request and use it in a folder path, so:
//   - the id must be a plain positive number (no "..\" or other path text), and
//   - a member login (RoleId 15) may only work on their own record.
public static class UploadGuard
{
    public static bool IsId(string value)
    {
        int n;
        return int.TryParse(value, out n) && n > 0;
    }

    public static bool IsMemberLogin(HttpContext ctx)
    {
        return Convert.ToString(ctx.Session["RoleId"]) == "15";
    }

    public static string OwnMemberId(HttpContext ctx)
    {
        return Convert.ToString(ctx.Session["MemberId"]);
    }

    // true when this login may work on that member's record
    public static bool MayUseMember(HttpContext ctx, string memberId)
    {
        if (!IsId(memberId))
            return false;

        return !IsMemberLogin(ctx) || memberId == OwnMemberId(ctx);
    }
}
