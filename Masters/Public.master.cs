using System;
using System.Web.UI;

/// <summary>
/// Public (customer-facing) master page. No login, no admin chrome.
/// Class name MUST match Inherits="PublicMaster".
/// </summary>
public partial class PublicMaster : MasterPage
{
    protected void Page_Load(object sender, EventArgs e)
    {
    }
}
