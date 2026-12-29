<%@ WebHandler Language="C#" Class="NewsThumb" %>

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web;

// Small square thumbnail of a newsletter picture, for the cards on the public home page and
// the admin list. Cards used to load the original pictures (up to 5 MB each) to show 64 px tiles.
//   NewsThumb.ashx?id=5&f=photo.jpg&w=200
// - only files that exist in Admin/Documents/News/{id}/ (id must be a number, f a plain file name)
// - JPEG, cached on disk in App_Data/NewsThumbs; rebuilt when the original changes
// - formats System.Drawing cannot read (webp, tif) are redirected to the original
public class NewsThumb : IHttpHandler
{
    public bool IsReusable => true;

    private static readonly string[] Supported = { ".jpg", ".jpeg", ".png", ".gif", ".bmp" };

    public void ProcessRequest(HttpContext context)
    {
        string idText = context.Request.QueryString["id"];
        string file = Path.GetFileName(context.Request.QueryString["f"] ?? "");

        int id;
        if (!int.TryParse(idText, out id) || id <= 0 || string.IsNullOrEmpty(file))
        {
            NotFound(context);
            return;
        }

        int size;
        if (!int.TryParse(context.Request.QueryString["w"], out size))
            size = 200;

        size = Math.Max(64, Math.Min(400, size));

        string folder = Path.GetFullPath(context.Server.MapPath("~/Admin/Documents/News/" + id));
        string original = Path.GetFullPath(Path.Combine(folder, file));

        // must stay inside the newsletter's own folder
        if (!original.StartsWith(folder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ||
            !File.Exists(original))
        {
            NotFound(context);
            return;
        }

        string ext = Path.GetExtension(original).ToLowerInvariant();

        if (Array.IndexOf(Supported, ext) < 0)
        {
            context.Response.Redirect(
                VirtualPathUtility.ToAbsolute("~/Admin/Documents/News/" + id + "/" + Uri.EscapeDataString(file)),
                false);
            context.ApplicationInstance.CompleteRequest();
            return;
        }

        string cacheFolder = context.Server.MapPath("~/App_Data/NewsThumbs");
        string cachePath = Path.Combine(cacheFolder, id + "_" + size + "_" + Signature(original) + ".jpg");

        context.Response.ContentType = "image/jpeg";
        context.Response.Cache.SetCacheability(HttpCacheability.Public);
        context.Response.Cache.SetExpires(DateTime.UtcNow.AddDays(7));

        if (File.Exists(cachePath))
        {
            context.Response.TransmitFile(cachePath);
            return;
        }

        byte[] jpeg = MakeThumb(original, size);

        try
        {
            Directory.CreateDirectory(cacheFolder);

            // drop older thumbnails of the same picture, then keep the new one
            foreach (string old in Directory.GetFiles(cacheFolder, id + "_" + size + "_*.jpg"))
            {
                try { File.Delete(old); } catch { }
            }

            File.WriteAllBytes(cachePath, jpeg);
        }
        catch
        {
            // cache folder not writable: still answer, just without caching on disk
        }

        context.Response.BinaryWrite(jpeg);
    }

    // file name + size + last write time: a replaced picture gets a new thumbnail
    private static string Signature(string path)
    {
        var info = new FileInfo(path);
        string text = info.Name.ToLowerInvariant() + "|" + info.Length + "|" + info.LastWriteTimeUtc.Ticks;

        using (var sha = SHA1.Create())
        {
            byte[] h = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
            var sb = new StringBuilder();
            for (int i = 0; i < 6; i++) sb.Append(h[i].ToString("x2"));
            return sb.ToString();
        }
    }

    // square "cover" crop, JPEG quality 80
    private static byte[] MakeThumb(string path, int size)
    {
        using (var fs = File.OpenRead(path))
        using (var src = Image.FromStream(fs, false, false))
        using (var bmp = new Bitmap(size, size))
        using (var g = Graphics.FromImage(bmp))
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.White);

            int side = Math.Min(src.Width, src.Height);
            var crop = new Rectangle((src.Width - side) / 2, (src.Height - side) / 2, side, side);

            g.DrawImage(src, new Rectangle(0, 0, size, size), crop, GraphicsUnit.Pixel);

            ImageCodecInfo codec = null;
            foreach (ImageCodecInfo c in ImageCodecInfo.GetImageEncoders())
            {
                if (c.MimeType == "image/jpeg") { codec = c; break; }
            }

            using (var ms = new MemoryStream())
            using (var ep = new EncoderParameters(1))
            {
                ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 80L);
                bmp.Save(ms, codec, ep);
                return ms.ToArray();
            }
        }
    }

    private static void NotFound(HttpContext context)
    {
        context.Response.StatusCode = 404;
        context.Response.Write("Not found.");
    }
}
