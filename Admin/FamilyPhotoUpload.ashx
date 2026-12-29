<%@ WebHandler Language="C#" Class="FamilyPhotoUpload" %>

using System;
using System.IO;
using System.Web;

// Minimal, silent AJAX endpoint shared by the Admin and Member areas.
// Attaches a photo to an already-saved record - a wife or child row, or a
// member's own profile photo/QR code. It deliberately does no business
// validation of its own; for wife/child rows the record itself is saved
// first (via the existing wizard save logic, same as Next/+), so this only
// ever needs to know: which type, which id, which file.
public class FamilyPhotoUpload : IHttpHandler, System.Web.SessionState.IRequiresSessionState
{
    public bool IsReusable => false;

    public void ProcessRequest(HttpContext context)
    {
        context.Response.ContentType = "application/json";

        string companyId = context.Session["CompanyId"]?.ToString();
        if (string.IsNullOrEmpty(companyId))
        {
            WriteJson(context, false, "Your session has expired. Please reload the page.");
            return;
        }

        string type = context.Request.Form["type"];
        string id = context.Request.Form["id"];
        HttpPostedFile file = context.Request.Files["photo"];

        if (type != "wife" && type != "child" && type != "member" && type != "memberqr")
        {
            WriteJson(context, false, "Unknown photo type.");
            return;
        }

        if (string.IsNullOrEmpty(id) || id == "0")
        {
            WriteJson(context, false, "That record has not been saved yet.");
            return;
        }

        // The id goes into a folder path: it must be a plain number
        if (!UploadGuard.IsId(id))
        {
            WriteJson(context, false, "Invalid record.");
            return;
        }

        // A member login may only change their own photo, or their own wife / children
        if (UploadGuard.IsMemberLogin(context))
        {
            string own = UploadGuard.OwnMemberId(context);
            bool allowed;

            if (type == "wife")
            {
                var w = new clsmembers { MemberWifeID = id, CompanyID = companyId };
                allowed = w.LoadMemberWife() && w.MemberID == own;
            }
            else if (type == "child")
            {
                var c = new clsmembers { MemberChildID = id, CompanyID = companyId };
                allowed = c.LoadChildDet() && c.MemberID == own;
            }
            else
            {
                allowed = id == own;
            }

            if (!allowed)
            {
                WriteJson(context, false, "You are not allowed to change that photo.");
                return;
            }
        }

        if (file == null || file.ContentLength == 0)
        {
            WriteJson(context, false, "No photo file received.");
            return;
        }

        string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".gif")
        {
            WriteJson(context, false, "Photo must be a JPG, PNG, or GIF image.");
            return;
        }

        const int maxBytes = 2 * 1024 * 1024;
        if (file.ContentLength > maxBytes)
        {
            WriteJson(context, false, "Photo is too large (max 2MB).");
            return;
        }

        string folderName;
        switch (type)
        {
            case "wife": folderName = "MemberWifeImages"; break;
            case "child": folderName = "MemberChildImages"; break;
            default: folderName = "MemberImages"; break; // member / memberqr share the member's own folder
        }

        string physicalFolder = context.Server.MapPath("~/Admin/Documents/" + folderName + "/" + id + "/");

        if (!Directory.Exists(physicalFolder))
            Directory.CreateDirectory(physicalFolder);

        // "member" and "memberqr" share a folder (the member's own), so the QR
        // needs its own suffix or it would overwrite the profile photo (and
        // vice versa) whenever both use the bare "<id><ext>" filename.
        string fileName = (type == "memberqr" ? id + "_qr" : id) + ext.ToUpperInvariant();
        string physicalPath = Path.Combine(physicalFolder, fileName);
        file.SaveAs(physicalPath);

        // Rooted with "~/Admin/" (not a bare relative fragment) so it resolves
        // correctly no matter which area's page later renders it - Admin's
        // GetImageSrc/ResolveUrl calls already handle a "~/"-rooted path from
        // any context; a bare fragment only resolved correctly by coincidence
        // when read from a page that also happened to live under ~/Admin/.
        string picPath = "~/Admin/Documents/" + folderName + "/" + id + "/" + fileName;

        var memberObj = new clsmembers
        {
            CompanyID = companyId,
            MemberID = id,
            PicPath = picPath,
            QRCode = picPath
        };

        bool success;

        switch (type)
        {
            case "wife":
                memberObj.MemberWifeID = id;
                success = memberObj.UpdateMemberWifePic();
                break;
            case "child":
                memberObj.MemberChildID = id;
                success = memberObj.UpdateMemberChildPic();
                break;
            case "memberqr":
                success = memberObj.UpdateQRCode();
                break;
            default:
                success = memberObj.UpdateMemberMstPic();
                break;
        }

        if (!success)
        {
            WriteJson(context, false, string.IsNullOrEmpty(memberObj.ErrMessage) ? "Failed to save photo." : memberObj.ErrMessage);
            return;
        }

        WriteJson(context, true, null, VirtualPathUtility.ToAbsolute(picPath));
    }

    private static void WriteJson(HttpContext context, bool success, string message, string picUrl = null)
    {
        string json = "{"
            + "\"success\":" + (success ? "true" : "false") + ","
            + "\"message\":" + JsonString(message) + ","
            + "\"picUrl\":" + JsonString(picUrl)
            + "}";

        context.Response.Write(json);
    }

    private static string JsonString(string value)
    {
        if (value == null) return "null";
        return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", "\\n") + "\"";
    }
}
