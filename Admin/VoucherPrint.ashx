<%@ WebHandler Language="C#" Class="VoucherPrintHandler" %>

using System;
using System.Data;
using System.IO;
using System.Web;
using System.Web.SessionState;

// Printed voucher: VoucherPrint.ashx?id=<voucher no>            the page (&print=1 opens the print dialog)
//                  VoucherPrint.ashx?id=<voucher no>&pdf=1       a PDF file
// Staff only (login required, a member login is refused); the voucher must belong to the company of the login.
public class VoucherPrintHandler : IHttpHandler, IReadOnlySessionState
{
    public bool IsReusable { get { return false; } }

    public void ProcessRequest(HttpContext ctx)
    {
        string userId = Convert.ToString(ctx.Session["UserId"]);
        string company = Convert.ToString(ctx.Session["CompanyId"]);
        string member = Convert.ToString(ctx.Session["MemberId"]);

        if (string.IsNullOrWhiteSpace(userId) || userId == "0")
        {
            ctx.Response.Redirect("~/Login.aspx?ReturnUrl=" + HttpUtility.UrlEncode(ctx.Request.RawUrl), true);
            return;
        }

        if (!string.IsNullOrEmpty(member) && member != "0")
        {
            ctx.Response.StatusCode = 403;
            ctx.Response.Write("Not allowed.");
            return;
        }

        string id = (ctx.Request.QueryString["id"] ?? "").Trim();
        long n;

        if (!long.TryParse(id, out n))
        {
            ctx.Response.StatusCode = 400;
            ctx.Response.Write("Voucher number missing.");
            return;
        }

        var ds = new DataSet();
        var svc = new clsVoucherEntry { CompanyId = company, UserId = userId };

        if (!svc.LoadVoucher(n.ToString(), ref ds) || ds.Tables.Count < 2 || ds.Tables[0].Rows.Count == 0)
        {
            ctx.Response.StatusCode = 404;
            ctx.Response.Write("Voucher not found.");
            return;
        }

        bool pdf = ctx.Request.QueryString["pdf"] == "1";
        string printedBy = Convert.ToString(ctx.Session["AdminName"]);

        if (string.IsNullOrWhiteSpace(printedBy))
            printedBy = Convert.ToString(ctx.Session["UserName"]);

        string html = VoucherPrintHtml.Build(ds, "Kathiawar Sunni Vohra Jamat",
            "553/C, Haji Suleman Haji Omer Street, Adamjee Nagar, K.C.H.S. Karachi-75350", printedBy,
            !pdf && ctx.Request.QueryString["print"] == "1");

        if (!pdf)
        {
            ctx.Response.ContentType = "text/html";
            ctx.Response.Write(html);
            return;
        }

        var converter = new SelectPdf.HtmlToPdf();
        converter.Options.CssMediaType = SelectPdf.HtmlToPdfCssMediaType.Print;
        converter.Options.PdfPageSize = SelectPdf.PdfPageSize.A4;
        converter.Options.PdfPageOrientation = SelectPdf.PdfPageOrientation.Portrait;
        converter.Options.MarginTop = 15;
        converter.Options.MarginBottom = 15;
        converter.Options.MarginLeft = 15;
        converter.Options.MarginRight = 15;
        converter.Options.WebPageWidth = 780;
        converter.Options.AutoFitWidth = SelectPdf.HtmlToPdfPageFitMode.ShrinkOnly;

        SelectPdf.PdfDocument doc = converter.ConvertHtmlString(html);
        byte[] bytes;

        try { bytes = doc.Save(); }
        finally { doc.Close(); }

        ctx.Response.Clear();
        ctx.Response.ContentType = "application/pdf";
        ctx.Response.AddHeader("Content-Disposition", "attachment; filename=\"Voucher-" + n + ".pdf\"");
        ctx.Response.BinaryWrite(bytes);
        ctx.Response.End();
    }
}
