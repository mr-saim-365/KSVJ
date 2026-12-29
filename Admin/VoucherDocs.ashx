<%@ WebHandler Language="C#" Class="VoucherDocs" %>

using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Script.Serialization;
using System.Web.SessionState;

// Documents of a voucher (popup on Admin\VouchersList.aspx): list / upload / view / download / delete.
// Files: ~/Admin/Documents/VoucherDocs/{VoucherId}/, one row each in Account_VoucherDocuments.
// Files copied from the old system have no row: they are registered the first time the voucher's documents are opened.
// Delete hides the row and keeps the file. Staff only.
public class VoucherDocs : IHttpHandler, IRequiresSessionState
{
    private const string Store = "Admin/Documents/VoucherDocs/";
    private const int MaxBytes = 3 * 1024 * 1024;

    private static readonly Dictionary<string, string> Types = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { ".pdf", "application/pdf" }, { ".jpg", "image/jpeg" }, { ".jpeg", "image/jpeg" },
        { ".png", "image/png" }, { ".gif", "image/gif" }, { ".webp", "image/webp" }
    };

    public bool IsReusable { get { return false; } }

    public void ProcessRequest(HttpContext c)
    {
        c.Response.Cache.SetCacheability(HttpCacheability.NoCache);
        string action = c.Request.QueryString["action"] ?? "";
        int companyId, userId;
        string member = Convert.ToString(c.Session["MemberId"]);

        if (!int.TryParse(Convert.ToString(c.Session["CompanyId"]), out companyId) || !int.TryParse(Convert.ToString(c.Session["UserId"]), out userId))
        { Json(c, new { ok = false, message = "Your session has expired. Please reload the page." }); return; }
        if (member.Length > 0 && member != "0")
        { Json(c, new { ok = false, message = "Not allowed." }); return; }

        var db = new cls_Database();
        try
        {
            if (action == "list" || action == "upload")
            {
                int voucherId;
                if (!int.TryParse(c.Request.QueryString["id"], out voucherId) ||
                    Query(db, "SELECT 1 AS X FROM Account_VoucherEMaster WHERE VoucherId=@V AND CompanyId=@C",
                          new Hashtable { { "@V", voucherId }, { "@C", companyId } }).Rows.Count == 0)
                { Json(c, new { ok = false, message = "Voucher not found." }); return; }

                if (action == "list") List(c, db, voucherId);
                else Upload(c, db, voucherId, userId);
                return;
            }

            int docId;
            int.TryParse(c.Request.QueryString["doc"], out docId);
            DataTable doc = Query(db,
                "SELECT d.FilePath, d.OrigFileName FROM Account_VoucherDocuments d " +
                "JOIN Account_VoucherEMaster m ON m.VoucherId = d.VoucherId AND m.CompanyId = @C WHERE d.DocId=@D AND d.IsDeleted=0",
                new Hashtable { { "@D", docId }, { "@C", companyId } });

            if (action == "delete")
            {
                if (c.Request.HttpMethod != "POST" || doc.Rows.Count == 0) { Json(c, new { ok = false, message = "Document not found." }); return; }
                bool done = db.Execute("UPDATE Account_VoucherDocuments SET IsDeleted=1, DeletedBy=@By, DeletedByName=@Name, DeletedDate=GETDATE() WHERE DocId=@D",
                    new Hashtable { { "@D", docId }, { "@By", userId }, { "@Name", Convert.ToString(c.Session["UserName"]) } });
                Json(c, new { ok = done, message = done ? "" : db.ErrMessage });
                return;
            }

            Send(c, doc, action == "download");
        }
        finally { db.CloseDatabase(); }
    }

    private void List(HttpContext c, cls_Database db, int voucherId)
    {
        RegisterOldFiles(c, db, voucherId);

        DataTable rows = Query(db,
            "SELECT DocId, OrigFileName, FileSize, IsImage, UploadedByName, UploadedDate FROM Account_VoucherDocuments " +
            "WHERE VoucherId=@V AND IsDeleted=0 ORDER BY DocId", new Hashtable { { "@V", voucherId } });

        var files = rows.Select().Select(r => new
        {
            DocId = r["DocId"],
            Name = Convert.ToString(r["OrigFileName"]),
            Size = r["FileSize"] is DBNull ? 0L : Convert.ToInt64(r["FileSize"]),
            IsImage = Convert.ToBoolean(r["IsImage"]),
            By = Convert.ToString(r["UploadedByName"]),
            On = Convert.ToDateTime(r["UploadedDate"]).ToString("dd-MMM-yyyy HH:mm")
        }).ToList();

        Json(c, new { ok = true, canEdit = true, files = files });
    }

    private void RegisterOldFiles(HttpContext c, cls_Database db, int voucherId)
    {
        var folder = new DirectoryInfo(c.Server.MapPath("~/" + Store + voucherId));
        if (!folder.Exists) return;

        // deleted rows count as known, so a deleted document does not come back
        var known = new HashSet<string>(
            Query(db, "SELECT FileName FROM Account_VoucherDocuments WHERE VoucherId=@V", new Hashtable { { "@V", voucherId } })
                .Select().Select(r => Convert.ToString(r["FileName"])), StringComparer.OrdinalIgnoreCase);

        foreach (FileInfo file in folder.GetFiles())
            if (Types.ContainsKey(file.Extension) && !known.Contains(file.Name))
                Add(db, voucherId, file.Name, file.Name, file.Extension, file.Length, null, "Old system", file.LastWriteTime);
    }

    private void Upload(HttpContext c, cls_Database db, int voucherId, int userId)
    {
        if (c.Request.HttpMethod != "POST" || c.Request.Files.Count == 0) { Json(c, new { ok = false, message = "No file received." }); return; }

        string folder = c.Server.MapPath("~/" + Store + voucherId);
        var problems = new List<string>();
        int saved = 0;

        for (int i = 0; i < c.Request.Files.Count; i++)
        {
            HttpPostedFile file = c.Request.Files[i];
            string original = Path.GetFileName(file.FileName);
            string ext = Path.GetExtension(original).ToLowerInvariant();

            if (!Types.ContainsKey(ext)) { problems.Add(original + ": only PDF or images are allowed."); continue; }
            if (file.ContentLength == 0 || file.ContentLength > MaxBytes) { problems.Add(original + (file.ContentLength == 0 ? ": the file is empty." : ": larger than 3 MB.")); continue; }
            if (!LooksRight(file.InputStream, ext)) { problems.Add(original + ": the content is not a " + ext.TrimStart('.') + " file."); continue; }

            Directory.CreateDirectory(folder);
            string name = Guid.NewGuid().ToString("N") + ext;
            file.SaveAs(Path.Combine(folder, name));

            if (Add(db, voucherId, name, original, ext, file.ContentLength, userId, Convert.ToString(c.Session["UserName"]), DateTime.Now)) saved++;
            else { File.Delete(Path.Combine(folder, name)); problems.Add(original + ": " + db.ErrMessage); }
        }

        Json(c, new { ok = saved > 0, saved = saved, message = string.Join(" ", problems) });
    }

    private bool Add(cls_Database db, int voucherId, string name, string original, string ext, long size, int? userId, string userName, DateTime on)
    {
        return db.Execute(
            "INSERT INTO Account_VoucherDocuments(VoucherId, PageName, FileName, OrigFileName, FilePath, FileExt, FileSize, IsImage, UploadedBy, UploadedByName, UploadedDate, IsDeleted) " +
            "VALUES (@V, 'VouchersList', @Name, @Orig, @Path, @Ext, @Size, @Img, @By, @ByName, @On, 0)",
            new Hashtable
            {
                { "@V", voucherId }, { "@Name", name }, { "@Orig", original }, { "@Path", Store + voucherId + "/" + name },
                { "@Ext", ext.TrimStart('.').ToLowerInvariant() }, { "@Size", size }, { "@Img", !ext.Equals(".pdf", StringComparison.OrdinalIgnoreCase) },
                { "@By", (object)userId ?? DBNull.Value }, { "@ByName", userName }, { "@On", on }
            });
    }

    private static bool LooksRight(Stream stream, string ext)
    {
        var head = new byte[12];
        int read = stream.Read(head, 0, head.Length);
        stream.Position = 0;
        if (read < 4) return false;
        string text = System.Text.Encoding.ASCII.GetString(head, 0, read);
        switch (ext)
        {
            case ".pdf": return text.StartsWith("%PDF");
            case ".png": return head[0] == 0x89 && head[1] == 'P' && head[2] == 'N' && head[3] == 'G';
            case ".gif": return text.StartsWith("GIF8");
            case ".webp": return text.StartsWith("RIFF") && text.EndsWith("WEBP");
            default: return head[0] == 0xFF && head[1] == 0xD8;
        }
    }

    private void Send(HttpContext c, DataTable doc, bool download)
    {
        string path = doc.Rows.Count == 0 ? "" : Convert.ToString(doc.Rows[0]["FilePath"]).TrimStart('~', '/');
        string root = c.Server.MapPath("~/" + Store);
        string full = path.Length == 0 ? "" : Path.GetFullPath(c.Server.MapPath("~/" + path));

        if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !File.Exists(full) || !Types.ContainsKey(Path.GetExtension(full)))
        { c.Response.StatusCode = 404; c.Response.Write("File not found."); return; }

        string shown = Convert.ToString(doc.Rows[0]["OrigFileName"]);
        c.Response.ContentType = Types[Path.GetExtension(full)];
        c.Response.AddHeader("X-Content-Type-Options", "nosniff");
        c.Response.AddHeader("Content-Disposition", (download ? "attachment" : "inline") + "; filename*=UTF-8''" + Uri.EscapeDataString(shown));
        c.Response.TransmitFile(full);
    }

    private static DataTable Query(cls_Database db, string sql, Hashtable values)
    {
        DataSet ds = new DataSet();
        if (!db.GetDataSet(ref ds, sql, values)) throw new InvalidOperationException(db.ErrMessage);
        return ds.Tables[0];
    }

    private static void Json(HttpContext c, object value)
    {
        c.Response.ContentType = "application/json";
        c.Response.Write(new JavaScriptSerializer().Serialize(value));
    }
}
