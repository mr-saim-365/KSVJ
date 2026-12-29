using System;
using System.Web.UI;

/// <summary>
/// Booking confirmation. Shows the reference passed from Booking.aspx.
/// Class name MUST match Inherits="Site_ThankYou".
/// </summary>
public partial class Site_ThankYou : Page
{
    protected void Page_Load(object sender, EventArgs e)
    {
        string r = Request.QueryString["ref"];
        if (!string.IsNullOrEmpty(r))
        {
            litRef.Text   = Server.HtmlEncode(r);
            pnlRef.Visible = true;
        }
    }
}
