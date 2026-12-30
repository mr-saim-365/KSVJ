using System;
using System.Web.UI;
using System.Data;

public class clsBasePage : System.Web.UI.Page
{
    protected void ShowToast(string message, string type)
    {
        message = message.Replace("\\", "\\\\");
        message = message.Replace("'", "\\'");
        message = message.Replace("\r\n", "<br/>");
        message = message.Replace("\n", "<br/>");

        string title = "";
        switch (type.ToLower())
        {
            case "success":
                title = "Success";
                break;
            case "error":
                title = "Error";
                break;
            case "warning":
                title = "Warning";
                break;
            case "info":
                title = "Information";
                break;
        }

        string script = string.Format(
            "toastr.{0}('{1}','{2}');",
            type,
            message,
            title
        );

        ScriptManager.RegisterStartupScript(
            this,
            this.GetType(),
            Guid.NewGuid().ToString(),
            script,
            true
        );
    }
}