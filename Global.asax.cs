using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Routing;
using System.Web.Security;
using System.Web.SessionState;

namespace PenTech
{
    public class Global : System.Web.HttpApplication
    {
        protected void Application_Start(object sender, EventArgs e)
        {
            RouteConfig.RegisterRoutes(RouteTable.Routes);
        }

        // Web.config denies anonymous users at the root and only allows
        // Default.aspx by name. A request for "/" is authorised as "/" (before
        // IIS maps it to the default document), so it bounced to the login page.
        // Rewrite it to Default.aspx before authorisation runs.
        protected void Application_BeginRequest(object sender, EventArgs e)
        {
            if (Request.AppRelativeCurrentExecutionFilePath == "~/")
            {
                Context.RewritePath("~/Default.aspx", "", Request.QueryString.ToString());
            }
        }
    }
}