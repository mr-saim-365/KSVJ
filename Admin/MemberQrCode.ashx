<%@ WebHandler Language="C#" Class="MemberQrCode" %>

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Web;

// Generates a member's QR code on demand as a real PNG response (not an
// inline base64 blob), so pages listing many members - MemberList's card
// grid - can lazy-load one <img> per card instead of the server rendering
// every member's QR bitmap on every page load.
public class MemberQrCode : IHttpHandler
{
    public bool IsReusable => true;

    public void ProcessRequest(HttpContext context)
    {
        string cnic = context.Request.QueryString["cnic"];

        context.Response.ContentType = "image/png";
        context.Response.Cache.SetCacheability(HttpCacheability.Public);
        context.Response.Cache.SetExpires(DateTime.UtcNow.AddDays(7));
        context.Response.Cache.SetLastModified(DateTime.UtcNow);

        string content = QRHelper.MemberContentUrl(cnic);

        using (Bitmap bmp = QRCodeGenerator.GenerateQRCode(content))
        {
            bmp.Save(context.Response.OutputStream, ImageFormat.Png);
        }
    }
}
