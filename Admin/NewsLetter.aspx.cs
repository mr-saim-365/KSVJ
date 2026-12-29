using System;
using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;


public partial class Admin_NewsLetter : System.Web.UI.Page
{

    private string CurrentRoleId => Session["RoleId"]?.ToString();
    protected bool IsAdmin => CurrentRoleId == "1";

    private string CurrentCompanyId => Session["CompanyId"]?.ToString();


    // =========================================================
    // UPLOAD SETTINGS
    // =========================================================

    // Folder (relative to /Admin/) where every newsletter file is saved:
    // Admin/Documents/News/{id}/
    private const string NewsBaseFolder = "Documents/News/";

    // Limits per upload: 5 MB per file, 10 files, 25 MB in total.
    // NOTE: web.config maxRequestLength (28 MB) must stay above MaxTotalSizeBytes.
    private const int MaxFileSizeBytes = 5 * 1024 * 1024;
    private const int MaxFiles = 10;
    private const int MaxTotalSizeBytes = 25 * 1024 * 1024;

    private static readonly string[] ImageExtensions =
    {
        ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".tif", ".tiff"
    };

    private static readonly string[] DocumentExtensions =
    {
        ".pdf",
        ".doc", ".docx",
        ".xls", ".xlsx"
    };

    private static bool IsImageExtension(string ext)
    {
        return !string.IsNullOrEmpty(ext) &&
               ImageExtensions.Contains(ext.ToLowerInvariant());
    }

    private static bool IsDocumentExtension(string ext)
    {
        return !string.IsNullOrEmpty(ext) &&
               DocumentExtensions.Contains(ext.ToLowerInvariant());
    }

    private static string GetContentType(string fileName)
    {
        switch (Path.GetExtension(fileName).ToLowerInvariant())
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
            case ".bmp": return "image/bmp";
            case ".webp": return "image/webp";
            case ".tif":
            case ".tiff": return "image/tiff";
            default: return "application/octet-stream";
        }
    }


    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            bool isAdmin = IsAdmin;

            pnlAdminUpload.Visible = isAdmin;

            // Show today's date (Pakistan time) in the Date field
            txtDate.Text =
                TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
                    DateTime.UtcNow,
                    "Pakistan Standard Time")
                .ToString("dd-MM-yyyy");

            LoadNewsLetter();

            if (Session["NewsLetterDownloadError"] != null)
            {
                string message =
                    Session["NewsLetterDownloadError"].ToString();

                Session.Remove("NewsLetterDownloadError");

                toastrError(message);
            }

            // Upload success
            if (Session["NewsLetterUploadSuccess"] != null)
            {
                string message =
                    Session["NewsLetterUploadSuccess"].ToString();

                Session.Remove("NewsLetterUploadSuccess");

                toastrSuccess(message);
            }

            // Delete success
            if (Session["NewsLetterDeleteSuccess"] != null)
            {
                string message =
                    Session["NewsLetterDeleteSuccess"].ToString();

                Session.Remove("NewsLetterDeleteSuccess");

                toastrSuccess(message);
            }
        }
    }

    // =========================================================
    // PAGING (community newsletters table)
    // =========================================================

    private const int PageSize = 10;

    private int CurrentPage
    {
        get { return ViewState["NewsPage"] is int p ? p : 0; }
        set { ViewState["NewsPage"] = value; }
    }

    // Keeps S.NO running across pages
    protected int RowOffset => CurrentPage * PageSize;

    protected void btnPrevPage_Click(object sender, EventArgs e)
    {
        CurrentPage--;
        LoadNewsLetter();
    }

    protected void btnNextPage_Click(object sender, EventArgs e)
    {
        CurrentPage++;
        LoadNewsLetter();
    }

    private void LoadNewsLetter()
    {
        var obj = new clsmembers
        {
            CompanyID = CurrentCompanyId
        };

        DataSet ds = new DataSet();


        if (!obj.LoadNewsLetter(ref ds))
        {
            toastrError(
                string.IsNullOrEmpty(obj.ErrMessage)
                    ? "Failed to load news letter."
                    : obj.ErrMessage
            );

            return;
        }


        if (ds.Tables.Count == 0 ||
            ds.Tables[0].Rows.Count == 0)
        {
            rptBulletNews.DataSource = null;
            rptBulletNews.DataBind();

            rptNewsLetter.DataSource = null;
            rptNewsLetter.DataBind();

            pnlNoNewsLetter.Visible = true;

            return;
        }


        DataTable dt = ds.Tables[0];


        // Latest first (Id breaks ties between same-second uploads)
        DataView bulletView = dt.DefaultView;

        bulletView.RowFilter = "IsBulletNews = 1";
        bulletView.Sort = "UploadDate DESC, Id DESC";


        rptBulletNews.DataSource = bulletView;
        rptBulletNews.DataBind();

        DataView allView = dt.DefaultView;

        allView.RowFilter = "IsBulletNews = 0";
        allView.Sort = "UploadDate DESC, Id DESC";

        var paged = new PagedDataSource
        {
            DataSource = allView,
            AllowPaging = true,
            PageSize = PageSize
        };

        CurrentPage = Math.Max(0, Math.Min(CurrentPage, paged.PageCount - 1));
        paged.CurrentPageIndex = CurrentPage;

        rptNewsLetter.DataSource = paged;
        rptNewsLetter.DataBind();

        pnlPager.Visible = paged.PageCount > 1;
        lblPageInfo.Text =
            "Page " + (CurrentPage + 1) + " of " + paged.PageCount +
            " (" + allView.Count + " records)";
        btnPrevPage.Enabled = !paged.IsFirstPage;
        btnNextPage.Enabled = !paged.IsLastPage;


        pnlNoNewsLetter.Visible = false;
    }

    protected void rptBulletNews_ItemDataBound(
      object sender,
      RepeaterItemEventArgs e)
    {
        if (e.Item.ItemType != ListItemType.Item &&
            e.Item.ItemType != ListItemType.AlternatingItem)
        {
            return;
        }

        DataRowView row = e.Item.DataItem as DataRowView;

        if (row == null)
            return;


        // =========================================================
        // DOCUMENT PATH
        // =========================================================

        string docPath = "";

        if (row.DataView.Table.Columns.Contains("DocPath") &&
            row["DocPath"] != DBNull.Value)
        {
            docPath = row["DocPath"].ToString().Trim();
        }

        string docUrls = GetDocUrlsJs(row, docPath, out int fileCount);


        // =========================================================
        // VIEW BUTTON
        // Opens modal instead of opening document in new page
        // =========================================================

        HtmlAnchor btnViewBullet = e.Item.FindControl("btnViewBullet") as HtmlAnchor;

        if (btnViewBullet != null)
        {
            string title = Convert.ToString(row["DocTitle"]);
            string uploadDate = row["UploadDate"] == DBNull.Value
                ? "" : Convert.ToDateTime(row["UploadDate"]).ToString("dd-MMM-yyyy, HH:mm:ss");
            string description = Convert.ToString(row["Description"]);

            btnViewBullet.HRef = "#";
            btnViewBullet.Attributes["onclick"] =
                "showNewsletterModal(" +
                "'" + HttpUtility.JavaScriptStringEncode(title) + "'," +
                "'" + HttpUtility.JavaScriptStringEncode(uploadDate) + "'," +
                "'" + HttpUtility.JavaScriptStringEncode(description) + "'," +
                docUrls +
                "); return false;";
        }


        // =========================================================
        // DOWNLOAD
        // One file: downloads it. Several files: downloads one zip.
        // =========================================================

        LinkButton btnDownloadBullet =
            e.Item.FindControl("btnDownloadBullet") as LinkButton;

        if (btnDownloadBullet != null)
        {
            btnDownloadBullet.Visible = fileCount >= 1;
        }


        // =========================================================
        // DELETE BUTTON
        // =========================================================

        LinkButton btnDeleteBullet =
            e.Item.FindControl("btnDeleteBullet") as LinkButton;

        if (btnDeleteBullet != null)
        {
            btnDeleteBullet.Visible = IsAdmin;
        }
    }

    protected void rptNewsLetter_ItemDataBound(
        object sender,
        RepeaterItemEventArgs e)
    {
        if (e.Item.ItemType != ListItemType.Item &&
            e.Item.ItemType != ListItemType.AlternatingItem)
        {
            return;
        }

        DataRowView row =
            e.Item.DataItem as DataRowView;

        if (row == null)
            return;


        // =========================================================
        // TABLE ROW
        // =========================================================

        HtmlTableRow tr =
            e.Item.FindControl("newsletterRow") as HtmlTableRow;


        // =========================================================
        // PICTURE
        // =========================================================

        Image img =
            e.Item.FindControl("imgNewsLetterPicture") as Image;

        string picturePath = "";

        if (row.DataView.Table.Columns.Contains("PicturePath") &&
            row["PicturePath"] != DBNull.Value)
        {
            picturePath =
                row["PicturePath"]
                    .ToString()
                    .Trim();
        }

        if (img != null)
        {
            if (!string.IsNullOrWhiteSpace(picturePath))
            {
                img.ImageUrl =
                    ResolveUrl("~/Admin/" + picturePath);
            }
            else
            {
                img.ImageUrl =
                    ResolveUrl("~/Images/avatar.jpg");
            }
        }


        // =========================================================
        // DOCUMENT
        // =========================================================

        string docPath = "";

        if (row.DataView.Table.Columns.Contains("DocPath") &&
            row["DocPath"] != DBNull.Value)
        {
            docPath =
                row["DocPath"].ToString().Trim();
        }

        string docUrls = GetDocUrlsJs(row, docPath, out int fileCount);


        // =========================================================
        // MODAL DATA
        // =========================================================

        string title =
            Convert.ToString(row["DocTitle"]);

        string uploadDate =
            row["UploadDate"] == DBNull.Value
                ? ""
                : Convert.ToDateTime(row["UploadDate"])
                    .ToString("dd-MMM-yyyy, HH:mm:ss");


        string description =
            Convert.ToString(row["Description"]);

        string pictureUrl =
            string.IsNullOrWhiteSpace(picturePath)
                ? ""
                : ResolveUrl("~/Admin/" + picturePath);


        // =========================================================
        // COMMON MODAL JAVASCRIPT
        // =========================================================

        string js =
            "showNewsletterModal(" +
            "'" + HttpUtility.JavaScriptStringEncode(title) + "'," +
            "'" + HttpUtility.JavaScriptStringEncode(uploadDate) + "'," +
            "'" + HttpUtility.JavaScriptStringEncode(description) + "'," +
            docUrls +
            ");";

        //if (tr != null)
        //{
        //    tr.Attributes["onclick"] = js;
        //}


        // =========================================================
        // VIEW BUTTON
        // Clicking View also opens the same modal
        // =========================================================

        HtmlAnchor btnView =
            e.Item.FindControl("btnView") as HtmlAnchor;

        if (btnView != null)
        {
            btnView.HRef = "#";

            btnView.Attributes["onclick"] =
                "event.stopPropagation();" +
                js +
                "return false;";
        }


        LinkButton btnDownload =
            e.Item.FindControl("btnDownload") as LinkButton;

        if (btnDownload != null)
        {
            btnDownload.Visible = fileCount >= 1;
        }


        // =========================================================
        // DELETE BUTTON
        // =========================================================

        LinkButton btnDelete =
            e.Item.FindControl("btnDelete") as LinkButton;

        if (btnDelete != null)
        {
            btnDelete.Visible = IsAdmin;
        }
    }

    // JS array literal with the URLs of every file of this newsletter.
    private string GetDocUrlsJs(DataRowView row, string docPath, out int fileCount)
    {
        object id = row.DataView.Table.Columns.Contains("Id") ? row["Id"] : null;

        var urls =
            NewsletterFiles.GetFiles(Server, id, docPath)
                .Select(p => ResolveUrl("~/Admin/" + p))
                .ToList();

        fileCount = urls.Count;

        return NewsletterFiles.ToJsArray(urls);
    }

    private void ShowDownloadError(string message)
    {
        Session["NewsLetterDownloadError"] = message;

        Response.Redirect(Request.RawUrl, false);

        HttpContext.Current.ApplicationInstance.CompleteRequest();
    }

    protected void DownloadNewsLetter(
        object sender,
        CommandEventArgs e)
    {
        if (e.CommandName != "Download")
            return;

        // CommandArgument = newsletter id.
        // One file -> that file; several files -> one zip of all of them.
        if (!int.TryParse(e.CommandArgument?.ToString(), out int newsId) ||
            !NewsletterFiles.SendDownload(HttpContext.Current, newsId))
        {
            ShowDownloadError("No document attached.");
        }
    }


    private static void CleanupUpload(string filePhysicalPath, string idFolderPhysicalPath)
    {
        try
        {
            if (!string.IsNullOrWhiteSpace(filePhysicalPath) &&
                File.Exists(filePhysicalPath))
            {
                File.Delete(filePhysicalPath);
            }
        }
        catch
        {
            // cleanup is best effort
        }
    }

    private static void CleanupUploads(
        System.Collections.Generic.IEnumerable<string> filePhysicalPaths,
        string idFolderPhysicalPath)
    {
        foreach (string path in filePhysicalPaths)
        {
            CleanupUpload(path, idFolderPhysicalPath);
        }

        try
        {
            if (Directory.Exists(idFolderPhysicalPath) &&
                !Directory.EnumerateFileSystemEntries(idFolderPhysicalPath).Any())
            {
                Directory.Delete(idFolderPhysicalPath);
            }
        }
        catch
        {
            // cleanup is best effort
        }
    }

    protected void btnUploadNewsLetter_Click(
        object sender,
        EventArgs e)
    {
        if (!IsAdmin)
        {
            toastrError(
                "You are not authorized to upload news letters.");

            return;
        }


        // =========================================================
        // BULLETIN
        // =========================================================

        int isBulletNews =
            chkBulletInNews.Checked ? 1 : 0;


        if (isBulletNews == 1 &&
            string.IsNullOrWhiteSpace(txtNewsLetterTitle.Text))
        {
            toastrError(
                "Please enter the news letter title.");

            return;
        }


        if (txtNewsLetterDescription.Text.Length > 4000)
        {
            toastrError(
                "Description must not exceed 4000 characters.");

            return;
        }

        // Every selected file (AllowMultiple); empty slots are skipped
        var postedFiles =
            fuNewsLetterFile.PostedFiles
                .Where(f => f != null && f.ContentLength > 0 &&
                            !string.IsNullOrWhiteSpace(f.FileName))
                .ToList();

        string fileExtension = null;

        if (postedFiles.Count > MaxFiles)
        {
            toastrError(
                "You can upload at most " + MaxFiles + " files at a time.");

            return;
        }

        long totalSize = 0;

        foreach (HttpPostedFile pf in postedFiles)
        {
            string ext =
                Path.GetExtension(pf.FileName).ToLowerInvariant();

            if (!IsDocumentExtension(ext) && !IsImageExtension(ext))
            {
                toastrError(
                    "Only Excel, Word, PDF and image files are allowed.");

                return;
            }

            if (pf.ContentLength > MaxFileSizeBytes)
            {
                toastrError(
                    Path.GetFileName(pf.FileName) +
                    " exceeds " +
                    (MaxFileSizeBytes / (1024 * 1024)) + " MB.");

                return;
            }

            totalSize += pf.ContentLength;
        }

        if (totalSize > MaxTotalSizeBytes)
        {
            toastrError(
                "Total size must not exceed " +
                (MaxTotalSizeBytes / (1024 * 1024)) + " MB.");

            return;
        }

        if (postedFiles.Count > 0)
        {
            fileExtension =
                Path.GetExtension(postedFiles[0].FileName).ToLowerInvariant();
        }


        // =========================================================
        // DATABASE VALUES
        // =========================================================

        string newsLetterTitle =
            isBulletNews == 1
                ? txtNewsLetterTitle.Text.Trim()
                : null;


        DateTime pakistanTime =
            TimeZoneInfo.ConvertTimeBySystemTimeZoneId(
                DateTime.UtcNow,
                "Pakistan Standard Time");


        var obj = new clsmembers
        {
            CompanyID =
                CurrentCompanyId,

            TransDate =
                pakistanTime.ToString(
                    "yyyy-MM-dd HH:mm:ss"),

            UploadDate =
                pakistanTime.ToString(
                    "yyyy-MM-dd HH:mm:ss"),

            DocTitle =
                newsLetterTitle,

            // Description is not allowed for bulletin news
            Description =
                isBulletNews == 1
                    ? ""
                    : txtNewsLetterDescription.Text.Trim(),

            DocPath =
                null,

            FileExtenstion =
                fileExtension,

            IsBulletNews =
                isBulletNews.ToString(),

            PicturePath =
                null
        };


        if (!obj.InsertNewsLetter())
        {
            toastrError(
                string.IsNullOrEmpty(obj.ErrMessage)
                    ? "Failed to create news letter."
                    : obj.ErrMessage);

            return;
        }

        int newsletterId = obj.Id;


        // DB value   : Documents/News/{id}/
        // Physical   : Admin/Documents/News/{id}/
        string relativeIdFolder =
            NewsBaseFolder +
            newsletterId +
            "/";

        string physicalIdFolder =
            Server.MapPath(
                "~/Admin/" + relativeIdFolder);


        string docPath = null;

        // Everything saved so far, for cleanup if something fails
        var savedFiles = new System.Collections.Generic.List<string>();


        try
        {
            if (postedFiles.Count > 0)
            {
                if (!Directory.Exists(physicalIdFolder))
                {
                    Directory.CreateDirectory(physicalIdFolder);
                }

                foreach (HttpPostedFile pf in postedFiles)
                {
                    // Keep original filename; add _2, _3 ... if the name repeats
                    string fileName =
                        Path.GetFileName(pf.FileName);

                    string baseName =
                        Path.GetFileNameWithoutExtension(fileName);

                    string ext =
                        Path.GetExtension(fileName);

                    int copy = 2;

                    while (File.Exists(
                        Path.Combine(physicalIdFolder, fileName)))
                    {
                        fileName = baseName + "_" + copy++ + ext;
                    }

                    string filePhysicalPath =
                        Path.Combine(physicalIdFolder, fileName);

                    pf.SaveAs(filePhysicalPath);

                    savedFiles.Add(filePhysicalPath);

                    // DocPath keeps the first file
                    if (docPath == null)
                    {
                        docPath =
                            relativeIdFolder +
                            fileName;
                    }
                }
            }

            var updateObj =
                new clsmembers
                {
                    Id =
                        newsletterId,

                    DocPath =
                        docPath,

                };


            if (!updateObj.UpdateNewsLetterPaths())
            {
                CleanupUploads(savedFiles, physicalIdFolder);

                // Remove the half-created record
                new clsmembers { Id = newsletterId }.DeleteNewsLetter();

                toastrError(
                    string.IsNullOrEmpty(
                        updateObj.ErrMessage)
                        ? "Failed to save newsletter file path."
                        : updateObj.ErrMessage);

                return;
            }

            NewsletterFiles.ClearPublicCache();   // the public home page list must show the new newsletter

            Session["NewsLetterUploadSuccess"] =
                "News letter uploaded successfully.";


            Response.Redirect(
                Request.RawUrl,
                false);


            HttpContext.Current.ApplicationInstance
                .CompleteRequest();
        }
        catch (Exception ex)
        {
            CleanupUploads(savedFiles, physicalIdFolder);

            // Remove the half-created record
            new clsmembers { Id = newsletterId }.DeleteNewsLetter();

            toastrError(
                ex.Message);
        }
    }

    protected void DeleteNewsLetter(
      object sender,
      CommandEventArgs e)
    {
        if (e.CommandName != "Delete")
            return;

        if (!IsAdmin)
        {
            toastrError("You are not authorized to delete news letters.");
            return;
        }

        if (!int.TryParse(
                e.CommandArgument?.ToString(),
                out int docId))
        {
            toastrError("Invalid news letter.");
            return;
        }

        try
        {
            // =========================================
            // GET NEWSLETTER RECORD
            // =========================================

            var loadObj = new clsmembers
            {
                CompanyID = CurrentCompanyId
            };

            DataSet ds = new DataSet();

            if (!loadObj.LoadNewsLetter(ref ds))
            {
                toastrError(
                    string.IsNullOrEmpty(loadObj.ErrMessage)
                        ? "Failed to find news letter."
                        : loadObj.ErrMessage
                );

                return;
            }

            if (ds.Tables.Count == 0 ||
                ds.Tables[0].Rows.Count == 0)
            {
                toastrError("News letter not found.");
                return;
            }

            DataRow[] rows =
                ds.Tables[0].Select("Id = " + docId);

            if (rows.Length == 0)
            {
                toastrError("News letter not found.");
                return;
            }

            string docPath =
                rows[0]["DocPath"]?.ToString();

            string picturePath =
                ds.Tables[0].Columns.Contains("PicturePath")
                    ? rows[0]["PicturePath"]?.ToString()
                    : null;


            var obj = new clsmembers
            {
                Id = docId
            };

            var bin = new clsRecycleBin();
            if (!bin.Remove("newsletter", docId.ToString()))
            {
                toastrError(
                    bin.ErrMessage);

                return;
            }

            // The files stay: the newsletter can be restored from the recycle bin.
            // Prevent delete from being repeated on refresh
            NewsletterFiles.ClearPublicCache();   // and must stop showing a deleted one
            NewsletterFiles.RemoveCaches(Server, docId);

            Session["NewsLetterDeleteSuccess"] =
                "News letter deleted successfully.";

            Response.Redirect(
                Request.RawUrl,
                false
            );

            HttpContext.Current.ApplicationInstance
                .CompleteRequest();
        }
        catch (Exception ex)
        {
            toastrError(ex.Message);
        }
    }

    private void DeletePhysicalFile(string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
            return;

        string normalizedPath =
            relativePath.Replace("\\", "/").TrimStart('/');

        // Allow files only inside Documents/News/
        if (normalizedPath.Contains("..") ||
            !normalizedPath.StartsWith(
                NewsBaseFolder,
                StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string physicalPath =
            Server.MapPath("~/Admin/" + normalizedPath);

        CleanupUpload(
            physicalPath,
            Path.GetDirectoryName(physicalPath));
    }

    private void toastrSuccess(string message)
    {
        string script = $"toastr.success('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        System.Web.UI.ScriptManager.RegisterStartupScript(this, GetType(), "toastrSuccess_" + Guid.NewGuid(), script, true);
    }

    private void toastrError(string message)
    {
        string script = $"toastr.error('{System.Web.HttpUtility.JavaScriptStringEncode(message)}');";
        System.Web.UI.ScriptManager.RegisterStartupScript(this, GetType(), "toastrError_" + Guid.NewGuid(), script, true);
    }
}
