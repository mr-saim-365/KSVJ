<%@ WebHandler Language="C#" Class="MemberUpdatePhotoUpload" %>

using System;
using System.IO;
using System.Web;

// Photo upload for the Update-Information flow. Saves through
// clsMemberUpdateRequest (temp/request tables), never the live tables.
public class MemberUpdatePhotoUpload : IHttpHandler, System.Web.SessionState.IRequiresSessionState
{
    public bool IsReusable => false;

    public void ProcessRequest(HttpContext context)
    {
        context.Response.ContentType = "application/json";

        string companyId = context.Session["CompanyId"]?.ToString();
        string sessionMemberId = context.Session["MemberId"]?.ToString();
        if (string.IsNullOrEmpty(companyId) || string.IsNullOrEmpty(sessionMemberId))
        {
            WriteJson(context, false, "Your session has expired. Please reload the page.");
            return;
        }

        string type = context.Request.Form["type"];
        string id = context.Request.Form["id"];
        HttpPostedFile file = context.Request.Files["photo"];

        if (type != "member" && type != "wife" && type != "child")
        {
            WriteJson(context, false, "Unknown photo type.");
            return;
        }
        if (string.IsNullOrEmpty(id) || id == "0")
        {
            WriteJson(context, false, "That record has not been saved yet.");
            return;
        }
        // A member may only change their OWN profile photo.
        if (type == "member" && id != sessionMemberId)
        {
            WriteJson(context, false, "Not allowed.");
            return;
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
        if (file.ContentLength > 2 * 1024 * 1024)
        {
            WriteJson(context, false, "Photo is too large (max 2MB).");
            return;
        }

        string folderName;
        switch (type)
        {
            case "wife": folderName = "MemberWifeImages"; break;
            case "child": folderName = "MemberChildImages"; break;
            default: folderName = "MemberImages"; break;
        }

        string physicalFolder = context.Server.MapPath("~/Admin/Documents/" + folderName + "/" + id + "/");
        if (!Directory.Exists(physicalFolder))
            Directory.CreateDirectory(physicalFolder);

        string fileName = id + ext.ToUpperInvariant();
        file.SaveAs(Path.Combine(physicalFolder, fileName));

        string picPath = "~/Admin/Documents/" + folderName + "/" + id + "/" + fileName;

        var req = new clsMemberUpdateRequest { CompanyID = companyId, PicPath = picPath };
        bool success;
        switch (type)
        {
            case "wife":
                req.MemberWifeID = id;
                success = req.UpdateMemberWifePic();   // <-- add this to clsMemberUpdateRequest
                break;
            case "child":
                req.MemberChildID = id;
                success = req.UpdateMemberChildPic();
                break;
            default:
                req.MemberID = id;
                success = req.UpdateMemberMstPicReq();
                break;
        }

        if (!success)
        {
            WriteJson(context, false, string.IsNullOrEmpty(req.ErrMessage) ? "Failed to save photo." : req.ErrMessage);
            return;
        }

        WriteJson(context, true, null, VirtualPathUtility.ToAbsolute(picPath));
    }

    private static void WriteJson(HttpContext context, bool success, string message, string picUrl = null)
    {
        context.Response.Write("{\"success\":" + (success ? "true" : "false")
            + ",\"message\":" + JsonString(message)
            + ",\"picUrl\":" + JsonString(picUrl) + "}");
    }

    private static string JsonString(string v)
    {
        if (v == null) return "null";
        return "\"" + v.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "").Replace("\n", "\\n") + "\"";
    }
}