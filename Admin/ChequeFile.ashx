<%@ WebHandler Language="C#" Class="ChequeFileHandler" %>

using System;
using System.Web;
using System.Web.SessionState;

// The cheque PDF that ChequePrint.aspx / ChequeLayout.aspx has just made, from the session of the same user.
public class ChequeFileHandler : IHttpHandler, IReadOnlySessionState
{
    public bool IsReusable { get { return false; } }

    public void ProcessRequest(HttpContext ctx)
    {
        string token = ctx.Request.QueryString["t"] ?? "";
        byte[] pdf = ctx.Session["ChequePdfBytes"] as byte[];

        ctx.Response.Cache.SetCacheability(HttpCacheability.NoCache);
        ctx.Response.Cache.SetNoStore();

        if (token.Length == 0 || pdf == null || token != Convert.ToString(ctx.Session["ChequePdfToken"]))
        {
            ctx.Response.StatusCode = 404;
            ctx.Response.ContentType = "text/plain";
            ctx.Response.Write("This cheque file is no longer available. Open the voucher and create it again.");
            return;
        }

        ctx.Response.ContentType = "application/pdf";
        ctx.Response.AddHeader("Content-Disposition", "inline; filename=\"Cheque.pdf\"");
        ctx.Response.BinaryWrite(pdf);
    }
}
