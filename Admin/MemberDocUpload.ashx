<%@ WebHandler Language="C#" Class="MemberDocUpload" %>

using System;
using System.IO;
using System.Text;
using System.Web;

// Per-member document manager AJAX endpoint (list / upload / delete), same
// shape as FamilyPhotoUpload.ashx: JSON in/out, session-scoped CompanyID,
// no server-side page state. Files land under
// ~/Admin/Documents/MemberDocs/{memberId}/ and are tracked in the existing
// tb_member_doc table (already has 244 legacy rows) rather than a new one.
// That table has no file-size column, so size is read straight off disk.
public class MemberDocUpload : IHttpHandler, System.Web.SessionState.IRequiresSessionState
{
    public bool IsReusable => false;

    private static readonly string[] AllowedExt =
        { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".jpg", ".jpeg", ".png", ".gif" };

    private const int MaxBytes = 3 * 1024 * 1024; // 3 MB, matches the reference template

    public void ProcessRequest(HttpContext context)
    {
        context.Response.ContentType = "application/json";

        string companyId = context.Session["CompanyId"]?.ToString();
        if (string.IsNullOrEmpty(companyId))
        {
            WriteJson(context, false, "Your session has expired. Please reload the page.");
            return;
        }

        string action = context.Request["action"];

        switch (action)
        {
            case "list":
                HandleList(context, companyId);
                break;
            case "upload":
                HandleUpload(context, companyId);
                break;
            case "delete":
                HandleDelete(context, companyId);
                break;
            case "download":
                HandleDownload(context, companyId);
                break;
            default:
                WriteJson(context, false, "Unknown action.");
                break;
        }
    }

    private void HandleList(HttpContext context, string companyId)
    {
        string memberId = context.Request["memberId"];
        if (string.IsNullOrEmpty(memberId))
        {
            WriteJson(context, false, "Missing memberId.");
            return;
        }

        if (!UploadGuard.MayUseMember(context, memberId))
        {
            WriteJson(context, false, "You are not allowed to use that member's documents.");
            return;
        }

        var docObj = new clsMemberDocument { MemberID = memberId, CompanyID = companyId };
        System.Data.DataSet ds = new System.Data.DataSet();
        System.Data.DataSet all = new System.Data.DataSet();

        if (!docObj.LoadDocuments(ref ds) || !docObj.LoadAllPaths(ref all))
        {
            WriteJson(context, false, string.IsNullOrEmpty(docObj.ErrMessage) ? "Failed to load documents." : docObj.ErrMessage);
            return;
        }

        var items = new System.Collections.Generic.List<string>();

        foreach (System.Data.DataRow row in ds.Tables[0].Rows)
        {
            string path = VirtualDocPath(row["DocPath"].ToString());
            bool exists = path != null && File.Exists(context.Server.MapPath(path));
            string date = row["UploadDate"] == DBNull.Value ? "" : Convert.ToDateTime(row["UploadDate"]).ToString("dd-MMM-yyyy");

            items.Add(DocJson(context, Convert.ToInt32(row["DocId"]), row["DocTitle"].ToString(), path, exists, row["FileExtenstion"].ToString(), date));
        }

        // files that were copied into the member's folder without a database record
        int id;
        if (int.TryParse(memberId, out id))
        {
            var recorded = new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (System.Data.DataRow row in all.Tables[0].Rows)
                recorded.Add(Path.GetFileName(row["DocPath"].ToString()));

            var folder = new DirectoryInfo(context.Server.MapPath("~/Admin/Documents/MemberDocs/" + id + "/"));
            if (folder.Exists)
                foreach (FileInfo f in folder.GetFiles())
                {
                    string ext = f.Extension.ToLowerInvariant();
                    if (recorded.Contains(f.Name) || Array.IndexOf(AllowedExt, ext) < 0) continue;
                    items.Add(DocJson(context, 0, f.Name, "~/Admin/Documents/MemberDocs/" + id + "/" + f.Name, true, ext, f.LastWriteTime.ToString("dd-MMM-yyyy")));
                }
        }

        context.Response.Write("{\"success\":true,\"documents\":[" + string.Join(",", items.ToArray()) + "]}");
    }

    // older rows hold "MemberDocs/2/2.jpg", relative to ~/Admin/Documents/
    private static string VirtualDocPath(string stored)
    {
        if (string.IsNullOrWhiteSpace(stored)) return null;
        stored = stored.Trim().Replace('\\', '/');
        return stored.StartsWith("~/") ? stored : "~/Admin/Documents/" + stored.TrimStart('/');
    }

    private static string DocJson(HttpContext context, int docId, string title, string path, bool exists, string ext, string date)
    {
        int sizeKB = exists ? (int)Math.Ceiling(new FileInfo(context.Server.MapPath(path)).Length / 1024.0) : 0;
        string url = exists
            ? string.Join("/", Array.ConvertAll(VirtualPathUtility.ToAbsolute(path).Split('/'), Uri.EscapeDataString))
            : "";

        return "{\"docId\":" + docId
            + ",\"fileName\":" + JsonString(title)
            + ",\"fileUrl\":" + JsonString(url)
            + ",\"fileExt\":" + JsonString((ext ?? "").ToLowerInvariant())
            + ",\"fileSizeKB\":" + sizeKB
            + ",\"missing\":" + (exists ? "false" : "true")
            + ",\"uploadedDate\":" + JsonString(date) + "}";
    }

    private void HandleUpload(HttpContext context, string companyId)
    {
        string memberId = context.Request.Form["memberId"];
        int memberNo;
        if (!int.TryParse(memberId, out memberNo) || memberNo <= 0)
        {
            WriteJson(context, false, "That member has not been saved yet.");
            return;
        }

        if (!UploadGuard.MayUseMember(context, memberId))
        {
            WriteJson(context, false, "You are not allowed to use that member's documents.");
            return;
        }

        HttpPostedFile file = context.Request.Files["file"];
        if (file == null || file.ContentLength == 0)
        {
            WriteJson(context, false, "No file received.");
            return;
        }

        string ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (Array.IndexOf(AllowedExt, ext) < 0)
        {
            WriteJson(context, false, "File must be a Word, Excel, PDF, or image file.");
            return;
        }

        if (file.ContentLength > MaxBytes)
        {
            WriteJson(context, false, "File is too large (max 3MB).");
            return;
        }

        string title = (context.Request.Form["title"] ?? "").Trim();
        if (title.Length == 0) title = Path.GetFileNameWithoutExtension(file.FileName);
        if (title.Length > 200) title = title.Substring(0, 200);

        var docObj = new clsMemberDocument
        {
            MemberID = memberId,
            CompanyID = companyId,
            FileName = title,
            FileExt = ext,
            FileSizeKB = (int)Math.Ceiling(file.ContentLength / 1024.0)
        };

        if (!docObj.InsertDocument())
        {
            WriteJson(context, false, string.IsNullOrEmpty(docObj.ErrMessage) ? "Failed to save document record." : docObj.ErrMessage);
            return;
        }

        string physicalFolder = context.Server.MapPath("~/Admin/Documents/MemberDocs/" + memberId + "/");
        if (!Directory.Exists(physicalFolder))
            Directory.CreateDirectory(physicalFolder);

        // Stored filename is the DocID (unique, collision-free) - the
        // original name the user uploaded is kept in FileName for display.
        string storedFileName = "d" + docObj.DocID + ext;   // "d": older files are named after the member number
        string physicalPath = Path.Combine(physicalFolder, storedFileName);
        file.SaveAs(physicalPath);

        docObj.FilePath = "MemberDocs/" + memberId + "/" + storedFileName;
        if (!docObj.UpdateDocumentPath())
        {
            WriteJson(context, false, string.IsNullOrEmpty(docObj.ErrMessage) ? "File saved but the record could not be updated." : docObj.ErrMessage);
            return;
        }

        WriteJson(context, true, null);
    }

    private void HandleDelete(HttpContext context, string companyId)
    {
        string docIdStr = context.Request["docId"];
        if (!int.TryParse(docIdStr, out int docId))
        {
            WriteJson(context, false, "Missing or invalid docId.");
            return;
        }

        var docObj = new clsMemberDocument { DocID = docId, CompanyID = companyId };

        if (UploadGuard.IsMemberLogin(context) && !docObj.IsOwnedBy(UploadGuard.OwnMemberId(context)))
        {
            WriteJson(context, false, "You are not allowed to delete that document.");
            return;
        }
        if (!docObj.DeleteDocument())
        {
            WriteJson(context, false, string.IsNullOrEmpty(docObj.ErrMessage) ? "Failed to delete document." : docObj.ErrMessage);
            return;
        }

        WriteJson(context, true, null);
    }

    private void HandleDownload(HttpContext context, string companyId)
    {
        if (!int.TryParse(context.Request["docId"], out int docId))
        {
            context.Response.StatusCode = 400;
            context.Response.Write("Missing or invalid docId.");
            return;
        }

        var docObj = new clsMemberDocument { DocID = docId, CompanyID = companyId };

        if (UploadGuard.IsMemberLogin(context) && !docObj.IsOwnedBy(UploadGuard.OwnMemberId(context)))
        {
            context.Response.StatusCode = 403;
            context.Response.Write("You are not allowed to download that document.");
            return;
        }
        if (!docObj.LoadDocumentByID())
        {
            context.Response.StatusCode = 404;
            context.Response.Write(string.IsNullOrEmpty(docObj.ErrMessage) ? "Document not found." : docObj.ErrMessage);
            return;
        }

        string virtualPath = VirtualDocPath(docObj.FilePath);
        string physicalPath = virtualPath == null ? "" : context.Server.MapPath(virtualPath);
        if (!File.Exists(physicalPath))
        {
            context.Response.StatusCode = 404;
            context.Response.Write("File is missing from disk.");
            return;
        }

        context.Response.ContentType = ContentTypeFor(docObj.FileExt);
        context.Response.AppendHeader(
            "Content-Disposition",
            "attachment; filename=\"" + DownloadName(docObj.FileName, physicalPath) + "\"");
        context.Response.TransmitFile(physicalPath);
    }

    // the title, made safe for a file name, with the file's own extension
    private static string DownloadName(string title, string physicalPath)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) title = title.Replace(c, ' ');
        string ext = Path.GetExtension(physicalPath);
        return title.EndsWith(ext, StringComparison.OrdinalIgnoreCase) ? title : title + ext;
    }

    private static string ContentTypeFor(string ext)
    {
        switch ((ext ?? "").ToLowerInvariant())
        {
            case ".pdf": return "application/pdf";
            case ".doc": return "application/msword";
            case ".docx": return "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
            case ".xls": return "application/vnd.ms-excel";
            case ".xlsx": return "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            case ".jpg":
            case ".jpeg": return "image/jpeg";
            case ".png": return "image/png";
            case ".gif": return "image/gif";
            default: return "application/octet-stream";
        }
    }

    private static void WriteJson(HttpContext context, bool success, string message)
    {
        context.Response.Write("{\"success\":" + (success ? "true" : "false") + ",\"message\":" + JsonString(message) + "}");
    }

    private static string JsonString(string value)
    {
        return value == null ? "null" : HttpUtility.JavaScriptStringEncode(value, true);
    }
}
