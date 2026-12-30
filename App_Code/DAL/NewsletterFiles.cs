using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;

// Every file of a newsletter lives in Admin/Documents/News/{id}/.
// The folder is the source of truth, so one newsletter can hold any number of
// files without a DB change (the DocPath column keeps the first file).
public static class NewsletterFiles
{
    public const string BaseFolder = "Documents/News/";

    // Key of the cached public newsletter list (Default.aspx). Admin upload / delete clears it.
    public const string PublicCacheKey = "KSVJ_PublicNewsletters";

    // A deleted newsletter: remove its cached thumbnails and zip from App_Data
    public static void RemoveCaches(HttpServerUtility server, int id)
    {
        try
        {
            foreach (string f in Directory.GetFiles(server.MapPath("~/App_Data/NewsThumbs"), id + "_*.jpg"))
                try { File.Delete(f); } catch { }
        }
        catch { }

        try
        {
            foreach (string f in Directory.GetFiles(server.MapPath("~/App_Data/NewsZips"), "n" + id + "_*.zip"))
                try { File.Delete(f); } catch { }
        }
        catch { }
    }

    public static void ClearPublicCache()
    {
        HttpRuntime.Cache.Remove(PublicCacheKey);
    }

    // App-relative paths ("Documents/News/5/a.pdf"), DocPath first, then by name.
    // The folder is scanned once per request and the answer is remembered (a page asks for the
    // same newsletter several times: popup data, download button, thumbnails).
    public static List<string> GetFiles(HttpServerUtility server, object id, object docPath)
    {
        HttpContext ctx = HttpContext.Current;

        if (ctx == null)
            return ScanFiles(server, id, docPath);

        string key = "nlfiles|" + id + "|" + docPath;
        var cached = ctx.Items[key] as List<string>;

        if (cached == null)
        {
            cached = ScanFiles(server, id, docPath);
            ctx.Items[key] = cached;
        }

        return new List<string>(cached);
    }

    private static List<string> ScanFiles(HttpServerUtility server, object id, object docPath)
    {
        var result = new List<string>();

        string primary = (docPath == null || docPath == DBNull.Value)
            ? "" : docPath.ToString().Trim().Replace("\\", "/").TrimStart('/');

        int newsId;
        if (id != null && id != DBNull.Value && int.TryParse(id.ToString(), out newsId))
        {
            string folder = server.MapPath("~/Admin/" + BaseFolder + newsId);

            if (Directory.Exists(folder))
            {
                result.AddRange(
                    Directory.GetFiles(folder)
                        .Select(Path.GetFileName)
                        .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                        .Select(n => BaseFolder + newsId + "/" + n));
            }
        }

        if (primary.Length > 0 &&
            primary.StartsWith(BaseFolder, StringComparison.OrdinalIgnoreCase) &&
            !primary.Contains(".."))
        {
            int idx = result.FindIndex(p => string.Equals(p, primary, StringComparison.OrdinalIgnoreCase));

            if (idx > 0)
            {
                result.RemoveAt(idx);
                result.Insert(0, primary);
            }
            else if (idx < 0)
            {
                result.Insert(0, primary);
            }
        }

        return result;
    }

    // Thumbnail strip for a newsletter card: images show a real preview,
    // PDF / Excel / Word show a type tile. At most MaxThumbs tiles; the last
    // one becomes "+N" when there are more files. Clicking a tile opens the
    // modal on that file (see js/newsletter-modal.js, data-idx).
    private const int MaxThumbs = 4;

    public static string LinksHtml(System.Web.UI.Page page, object id, object docPath)
    {
        var files = GetFiles(page.Server, id, docPath);
        var sb = new StringBuilder();

        for (int i = 0; i < files.Count && i < MaxThumbs; i++)
        {
            string p = files[i];
            string name = Path.GetFileName(p);
            string ext = Path.GetExtension(p).ToLowerInvariant();
            string url = HttpUtility.HtmlAttributeEncode(page.ResolveUrl("~/Admin/" + p));

            bool isImage = new[] { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".tif", ".tiff" }.Contains(ext);

            string kind, icon, label;
            if (isImage) { kind = "img"; icon = ""; label = ""; }
            else if (ext == ".pdf") { kind = "pdf"; icon = "fa-file-pdf"; label = "PDF"; }
            else if (ext == ".xls" || ext == ".xlsx") { kind = "xls"; icon = "fa-file-excel"; label = "EXCEL"; }
            else { kind = "doc"; icon = "fa-file-word"; label = "WORD"; }

            sb.Append("<a href=\"#\" class=\"newsletter-thumb newsletter-thumb-").Append(kind)
              .Append("\" data-idx=\"").Append(i).Append("\" title=\"")
              .Append(HttpUtility.HtmlAttributeEncode(name)).Append("\">");

            if (isImage)
            {
                // Small cached thumbnail (NewsThumb.ashx) instead of the full-size picture;
                // formats System.Drawing cannot read (webp, tif) keep the original.
                string thumbSrc = url;

                if (ext == ".jpg" || ext == ".jpeg" || ext == ".png" || ext == ".gif" || ext == ".bmp")
                {
                    string[] seg = p.Split('/');   // Documents / News / {id} / {file}

                    if (seg.Length >= 4)
                    {
                        thumbSrc = HttpUtility.HtmlAttributeEncode(
                            page.ResolveUrl("~/NewsThumb.ashx") +
                            "?id=" + seg[2] + "&f=" + HttpUtility.UrlEncode(name) + "&w=200");
                    }
                }

                sb.Append("<img loading=\"lazy\" alt=\"\" src=\"").Append(thumbSrc).Append("\" />");
            }
            else
                sb.Append("<i class=\"fa-regular ").Append(icon).Append("\"></i><span>").Append(label).Append("</span>");

            if (i == MaxThumbs - 1 && files.Count > MaxThumbs)
                sb.Append("<em class=\"newsletter-thumb-more\">+").Append(files.Count - MaxThumbs + 1).Append("</em>");

            sb.Append("</a>");
        }

        return sb.ToString();
    }

    // Streams the newsletter's file (one file) or a zip of all its files.
    // Returns false when the newsletter has no files.
    public static bool SendDownload(HttpContext ctx, int id)
    {
        var files = GetFiles(ctx.Server, id, null);

        if (files.Count == 0)
            return false;

        HttpResponse r = ctx.Response;
        r.Clear();

        if (files.Count == 1)
        {
            string physical = ctx.Server.MapPath("~/Admin/" + files[0]);

            if (!File.Exists(physical))
                return false;

            string name = Path.GetFileName(physical);

            r.ContentType = "application/octet-stream";
            r.AddHeader("Content-Disposition",
                "attachment; filename=\"" + HttpUtility.UrlPathEncode(name) + "\"");
            r.TransmitFile(physical);
        }
        else
        {
            r.ContentType = "application/zip";
            r.AddHeader("Content-Disposition",
                "attachment; filename=\"Newsletter-" + id + ".zip\"");

            string cached = GetCachedZip(ctx, id, files);

            if (cached != null)
            {
                r.TransmitFile(cached);
            }
            else
            {
                // App_Data not writable: build it in memory this once
                using (var ms = new MemoryStream())
                {
                    WriteZip(ctx, files, ms);
                    r.BinaryWrite(ms.ToArray());
                }
            }
        }

        // End now so no page HTML is appended to the download
        r.End();

        return true;
    }

    private static void WriteZip(HttpContext ctx, List<string> files, Stream output)
    {
        using (var zip = new System.IO.Compression.ZipArchive(
            output, System.IO.Compression.ZipArchiveMode.Create, true))
        {
            foreach (string rel in files)
            {
                string physical = ctx.Server.MapPath("~/Admin/" + rel);

                if (!File.Exists(physical))
                    continue;

                var entry = zip.CreateEntry(Path.GetFileName(physical));

                using (var es = entry.Open())
                using (var fs = File.OpenRead(physical))
                {
                    fs.CopyTo(es);
                }
            }
        }
    }

    // The finished zip is kept in App_Data/NewsZips and reused until a file of the newsletter changes
    // (name, size or last write time), so repeated downloads cost nothing. Null = could not cache.
    private static string GetCachedZip(HttpContext ctx, int id, List<string> files)
    {
        try
        {
            var sig = new StringBuilder();

            foreach (string rel in files)
            {
                var fi = new FileInfo(ctx.Server.MapPath("~/Admin/" + rel));

                if (fi.Exists)
                    sig.Append(fi.Name).Append('|').Append(fi.Length).Append('|').Append(fi.LastWriteTimeUtc.Ticks).Append(';');
            }

            string hash;
            using (var sha = System.Security.Cryptography.SHA1.Create())
            {
                byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes(sig.ToString()));
                hash = BitConverter.ToString(h, 0, 6).Replace("-", "").ToLowerInvariant();
            }

            string folder = ctx.Server.MapPath("~/App_Data/NewsZips");
            Directory.CreateDirectory(folder);

            string path = Path.Combine(folder, "n" + id + "_" + hash + ".zip");

            if (File.Exists(path))
                return path;

            // build next to the final name, then rename, so a half-written zip is never served
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";

            using (var fs = new FileStream(temp, FileMode.Create, FileAccess.Write))
            {
                WriteZip(ctx, files, fs);
            }

            try
            {
                File.Move(temp, path);
            }
            catch (IOException)
            {
                // another request finished the same zip first
                try { File.Delete(temp); } catch { }
            }

            // older zips of this newsletter are out of date now
            foreach (string old in Directory.GetFiles(folder, "n" + id + "_*.zip"))
            {
                if (!string.Equals(old, path, StringComparison.OrdinalIgnoreCase))
                {
                    try { File.Delete(old); } catch { }
                }
            }

            return File.Exists(path) ? path : null;
        }
        catch
        {
            return null;
        }
    }

    // JS array literal of resolved URLs, e.g. ['/Admin/a.pdf','/Admin/b.png']
    public static string ToJsArray(IEnumerable<string> urls)
    {
        var sb = new StringBuilder("[");
        bool first = true;

        foreach (string u in urls)
        {
            if (!first) sb.Append(',');
            sb.Append('\'').Append(HttpUtility.JavaScriptStringEncode(u)).Append('\'');
            first = false;
        }

        return sb.Append(']').ToString();
    }
}
