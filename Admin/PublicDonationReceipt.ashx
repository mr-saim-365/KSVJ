<%@ WebHandler Language="C#" Class="PublicDonationReceipt" %>

using System;
using System.Data;
using System.IO;
using System.Web;
using System.Web.SessionState;

/// <summary>
/// Streams a public-donation receipt from ~/App_Data/PublicDonationReceipts/ to a logged-in admin.
///   PublicDonationReceipt.ashx?id=5        -> shown in the browser (image / PDF)
///   PublicDonationReceipt.ashx?id=5&dl=1   -> downloaded
/// The file name always comes from the database, never from the URL, so no other file can be requested.
/// </summary>
public class PublicDonationReceipt : IHttpHandler, IReadOnlySessionState
{
    public void ProcessRequest(HttpContext context)
    {
        HttpResponse res = context.Response;

        // same login check the admin pages rely on
        if (context.Session == null || context.Session["UserId"] == null ||
            string.IsNullOrWhiteSpace(Convert.ToString(context.Session["UserId"])))
        {
            res.StatusCode = 403;
            res.Write("Not authorised.");
            return;
        }

        int id;
        if (!int.TryParse(context.Request.QueryString["id"], out id) || id <= 0)
        {
            NotFound(res);
            return;
        }

        cls_PublicDonation donation = new cls_PublicDonation { DonationID = id.ToString() };
        DataSet ds = new DataSet();

        if (!donation.LoadReceipt(ref ds) || ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
        {
            NotFound(res);
            return;
        }

        DataRow row = ds.Tables[0].Rows[0];
        string fileName = Path.GetFileName(Convert.ToString(row["ReceiptFile"]));   // strips any path parts
        string reference = Convert.ToString(row["ReferenceNo"]);

        if (string.IsNullOrWhiteSpace(fileName))
        {
            NotFound(res);
            return;
        }

        string fullPath = Path.Combine(context.Server.MapPath("~/Admin/Documents/PublicDonationReceipts/"), fileName);

        // receipts saved in the earlier locations
        if (!File.Exists(fullPath))
            fullPath = Path.Combine(context.Server.MapPath("~/App_Data/PublicDonationReceipts/"), fileName);

        if (!File.Exists(fullPath))
            fullPath = Path.Combine(context.Server.MapPath("~/Uploads/PublicDonationReceipts/"), fileName);

        if (!File.Exists(fullPath))
        {
            NotFound(res);
            return;
        }

        string ext = Path.GetExtension(fileName).ToLowerInvariant();
        string contentType;

        switch (ext)
        {
            case ".jpg":
            case ".jpeg": contentType = "image/jpeg"; break;
            case ".png": contentType = "image/png"; break;
            case ".gif": contentType = "image/gif"; break;
            case ".pdf": contentType = "application/pdf"; break;
            default:
                NotFound(res);
                return;
        }

        foreach (char c in Path.GetInvalidFileNameChars())
            reference = reference.Replace(c, '-');

        string downloadName = "Receipt-" + (string.IsNullOrWhiteSpace(reference) ? id.ToString() : reference) + ext;
        bool download = context.Request.QueryString["dl"] == "1";

        res.Clear();
        res.ContentType = contentType;
        res.AddHeader("Content-Disposition", (download ? "attachment" : "inline") + "; filename=\"" + downloadName + "\"");
        res.AddHeader("X-Content-Type-Options", "nosniff");
        res.Cache.SetCacheability(HttpCacheability.Private);
        res.Cache.SetNoStore();
        res.TransmitFile(fullPath);
    }

    private static void NotFound(HttpResponse res)
    {
        res.StatusCode = 404;
        res.Write("Receipt not found.");
    }

    public bool IsReusable
    {
        get { return false; }
    }
}
