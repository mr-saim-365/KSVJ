using System;
using System.Web;
using System.Web.UI;

// Shown when a member QR code (Login?cnic=...) holds a CNIC that is not in the database.
public partial class MemberNotFound : Page
{
    protected void Page_Load(object sender, EventArgs e)
    {
        Response.Cache.SetCacheability(HttpCacheability.NoCache);
        Response.Cache.SetNoStore();
    }
}
