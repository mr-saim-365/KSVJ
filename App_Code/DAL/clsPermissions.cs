using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web;

/// <summary>
/// Summary description for clsPermissions
/// </summary>
public class clsPermissions : cls_Database
{
    public static bool RoleHasMoreOption(string roleId, string forMenu, string buttonName)
    {
        var checker = new clsPermissions();
        return checker.CheckRoleHasMoreOption(roleId, forMenu, buttonName);
    }

    private bool CheckRoleHasMoreOption(string roleId, string forMenu, string buttonName)
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec User_RoleAccessMaster_Link_sel "
                        + "  @RoleId=" + modGeneral.gFixQuotes(roleId)
                        + ", @ForMenu=" + modGeneral.gFixQuotes(forMenu);

            if (!GetData(ref rs, sSQL))
                return false;

            while (rs.Read())
            {
                string btn = rs["ButtonName"] == DBNull.Value ? "" : rs["ButtonName"].ToString();
                string linkBtn = rs["LinkButtonName"] == DBNull.Value ? "" : rs["LinkButtonName"].ToString();
                bool isAllow = rs["IsAllow"] != DBNull.Value && Convert.ToBoolean(rs["IsAllow"]);

                if (isAllow && (btn == buttonName || linkBtn == buttonName))
                    return true;
            }

            return false;
        }
        catch
        {
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }
}