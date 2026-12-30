//using System;
//using System.Data;
//using System.Data.SqlClient;

//public class clsRoleType : cls_Database
//{
//    public string RoleId { get; set; }
//    public string RoleName { get; set; }
//    public string LastUpdateUser { get; set; }
//    public string LastUpdateDate { get; set; }
//    public string ForMenu { get; set; }
//    public string ForNew { get; set; }
//    public string ForUpdate { get; set; }
//    public string ForPrint { get; set; }
//    public string RoleAccessDetailId { get; set; }
//    public string RoleAccessMasterId { get; set; }
//    public string MenuName { get; set; }
//    public bool IsNew { get; set; }
//    public bool IsDelete { get; set; }
//    public bool IsUpdate { get; set; }
//    public bool IsPrint { get; set; }
//    public string RoleMoreOptionsId { get; set; }
//    public string ButtonName { get; set; }
//    public string LinkButtonName { get; set; }
//    public string ButtonPageName { get; set; }
//    public bool IsAllow { get; set; }
//    public string CompanyID { get; set; }
//    public string RoleIDCompanyWise { get; set; }

//    public string DeletedBy { get; set; }

//    public bool IsMoreOptions { get; set; }

//    public clsRoleType() { }

//    private static string SafeStr(SqlDataReader rs, string column)
//    {
//        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
//    }

//    public bool Load()
//    {
//        SqlDataReader rs = null;
//        try
//        {
//            string strSQL = "exec User_RoleType_sel "
//                          + " @RoleId=" + modGeneral.gFixQuotes(RoleId)
//                          + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);

//            if (!GetData(ref rs, strSQL))
//                return false;

//            if (!rs.Read())
//            {
//                ErrMessage = "There is no data available.";
//                return false;
//            }

//            RoleId = SafeStr(rs, "RoleId");
//            RoleIDCompanyWise = SafeStr(rs, "RoleIDCompanyWise");
//            RoleName = SafeStr(rs, "RoleName");
//            LastUpdateUser = SafeStr(rs, "LastUpdateBy");

//            object rawDate = rs["LastUpdateOn"];
//            if (rawDate != DBNull.Value && DateTime.TryParse(rawDate.ToString(), out DateTime parsedDate))
//                LastUpdateDate = parsedDate.ToString(modGeneral.LONGDATEFORMATDISPLAY);
//            else
//                LastUpdateDate = "";

//            return true;
//        }
//        catch (Exception ex)
//        {
//            ErrMessage = ex.Message;
//            return false;
//        }
//        finally
//        {
//            rs?.Close();
//            CloseDatabase();
//        }
//    }

//    public bool LoadAllRecords(ref DataSet rs)
//    {
//        try
//        {
//            string sSQL = "exec User_RoleType_sel "
//                        + " @RoleId=" + modGeneral.gFixQuotes(RoleId)
//                        + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);

//            return GetDataSet(ref rs, sSQL);
//        }
//        catch (Exception ex)
//        {
//            ErrMessage = ex.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }

//    public bool Add()
//    {
//        SqlDataReader rs = null;
//        try
//        {
//            string sSQL = "exec User_RoleType_ins"
//                        + "  @RoleName =" + modGeneral.gFixQuotes(RoleName)
//                        + ", @CompanyID =" + modGeneral.gFixQuotes(CompanyID)
//                        + ", @RoleIDCompanyWise =" + modGeneral.gFixQuotes(RoleIDCompanyWise)
//                        + ", @LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
//                        + ", @LastUpdateDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT));

//            if (!GetData(ref rs, sSQL))
//                return false;

//            if (!rs.Read())
//            {
//                ErrMessage = "Insert succeeded but no RoleId was returned by the stored procedure.";
//                return false;
//            }

//            RoleId = rs[0] == DBNull.Value ? "" : rs[0].ToString();
//            return true;
//        }
//        catch (Exception ex)
//        {
//            ErrMessage = ex.Message;
//            return false;
//        }
//        finally
//        {
//            rs?.Close();
//            CloseDatabase();
//        }
//    }

//    public bool Save()
//    {
//        SqlDataReader rs = null;
//        try
//        {
//            string sSQL = "exec User_RoleType_upd"
//                        + "  @RoleId =" + modGeneral.gFixQuotes(RoleId)
//                        + ", @CompanyID =" + modGeneral.gFixQuotes(CompanyID)
//                        + ", @RoleIDCompanyWise =" + modGeneral.gFixQuotes(RoleIDCompanyWise)
//                        + ", @RoleName =" + modGeneral.gFixQuotes(RoleName)
//                        + ", @LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
//                        + ", @LastUpdateDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT));

//            if (!GetData(ref rs, sSQL))
//                return false;

//            if (rs.Read() && rs[0] != DBNull.Value)
//                LastUpdateDate = rs[0].ToString();

//            return true;
//        }
//        catch (Exception ex)
//        {
//            ErrMessage = ex.Message;
//            return false;
//        }
//        finally
//        {
//            rs?.Close();
//            CloseDatabase();
//        }
//    }

//    public bool Delete()
//    {
//        try
//        {
//            string sSQL = "exec User_RoleType_del"
//                        + "  @RoleId =" + modGeneral.gFixQuotes(RoleId)
//                        + ", @DeletedBy =" + modGeneral.gFixQuotes(DeletedBy);

//            return Execute(sSQL);
//        }
//        catch (Exception ex)
//        {
//            ErrMessage = ex.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }

//    public bool LoadMenusForRole(ref DataSet rs)
//    {
//        try
//        {
//            string sSQL = "exec User_RoleAccessMaster_sel "
//                        + " @RoleId=" + modGeneral.gFixQuotes(RoleId)
//                        + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);

//            return GetDataSet(ref rs, sSQL);
//        }
//        catch (Exception ex)
//        {
//            ErrMessage = ex.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }

//    public bool LoadMoreOptionsForRole(ref DataSet rs)
//    {
//        try
//        {
//            string sSQL = "exec User_RoleAccessMaster_Link_sel "
//                        + " @RoleId=" + modGeneral.gFixQuotes(RoleId)
//                        + " ,@ForMenu=" + modGeneral.gFixQuotes(ForMenu);

//            return GetDataSet(ref rs, sSQL);
//        }
//        catch (Exception ex)
//        {
//            ErrMessage = ex.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }

//    public bool LoadMoreOptionsPage()
//    {
//        SqlDataReader rs = null;
//        try
//        {
//            string strSQL = "exec User_RoleMoreOptionsPage_sel "
//                          + " @RoleId=" + modGeneral.gFixQuotes(RoleId)
//                          + " ,@ButtonPageName=" + modGeneral.gFixQuotes(ButtonPageName)
//                          + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);

//            if (!GetData(ref rs, strSQL))
//                return false;

//            if (!rs.Read())
//            {
//                ErrMessage = "There is no data available.";
//                return false;
//            }

//            RoleId = SafeStr(rs, "RoleId");
//            ForMenu = SafeStr(rs, "ForMenu");
//            ButtonPageName = SafeStr(rs, "ButtonPageName");

//            // VB: IsAllow = gFixADONull(...) which coerces string "True"/"False" to Boolean
//            string isAllowStr = SafeStr(rs, "IsAllow");
//            IsAllow = isAllowStr == "1" || isAllowStr.Equals("true", StringComparison.OrdinalIgnoreCase);

//            return true;
//        }
//        catch (Exception ex)
//        {
//            ErrMessage = ex.Message;
//            return false;
//        }
//        finally
//        {
//            rs?.Close();
//            CloseDatabase();
//        }
//    }

//    public bool GetRole(ref DataSet rs)
//    {
//        try
//        {
//            string sSQL = "exec User_GetRole "
//                        + " @RoleId=" + modGeneral.gFixQuotes(RoleId)
//                        + " ,@ForMenu=" + modGeneral.gFixQuotes(ForMenu)
//                        + " ,@ForNew=" + modGeneral.gFixQuotes(ForNew)
//                        + " ,@ForUpdate=" + modGeneral.gFixQuotes(ForUpdate)
//                        + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);

//            return GetDataSet(ref rs, sSQL);
//        }
//        catch (Exception ex)
//        {
//            ErrMessage = ex.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }

//    public bool RoleAccessUpdate()
//    {
//        SqlDataReader rs = null;
//        try
//        {
//            string sSQL = "exec User_RoleAccessUpdate"
//                        + "  @RoleAccessMasterId =" + modGeneral.gFixQuotes(RoleAccessMasterId)
//                        + ", @RoleId =" + modGeneral.gFixQuotes(RoleId)
//                        + ", @IsNew =" + modGeneral.gFixQuotes(IsNew)
//                        + ", @IsDelete =" + modGeneral.gFixQuotes(IsDelete)
//                        + ", @IsUpdate =" + modGeneral.gFixQuotes(IsUpdate)
//                        + ", @LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
//                        + ", @LastUpdateDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT))
//                        + ", @CompanyID =" + modGeneral.gFixQuotes(CompanyID);

//            return GetData(ref rs, sSQL);
//        }
//        catch (Exception ex)
//        {
//            ErrMessage = ex.Message;
//            return false;
//        }
//        finally
//        {
//            rs?.Close();
//            CloseDatabase();
//        }
//    }

//    //public bool RoleAccessUpdate()
//    //{
//    //    SqlDataReader rs = null;
//    //    try
//    //    {
//    //        string sSQL = "exec User_RoleAccessUpdate"
//    //                    + "  @RoleAccessMasterId =" + modGeneral.gFixQuotes(RoleAccessMasterId)
//    //                    + " ,@RoleId =" + modGeneral.gFixQuotes(RoleId)
//    //                    + " ,@IsNew =" + modGeneral.gFixQuotes(IsNew)
//    //                    + " ,@IsDelete =" + modGeneral.gFixQuotes(IsDelete)
//    //                    + " ,@IsUpdate =" + modGeneral.gFixQuotes(IsUpdate)
//    //                    + " ,@LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
//    //                    + " ,@LastUpdateDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT))
//    //                    + " ,@CompanyID =" + modGeneral.gFixQuotes(CompanyID);

//    //        return GetData(ref rs, sSQL);
//    //    }
//    //    catch (Exception ex)
//    //    {
//    //        ErrMessage = ex.Message;
//    //        return false;
//    //    }
//    //    finally
//    //    {
//    //        rs?.Close();
//    //        CloseDatabase();
//    //    }
//    //}

//    public bool RoleAccessMaster_LinkUpdate()
//    {
//        SqlDataReader rs = null;
//        try
//        {
//            string sSQL = "exec User_RoleAccessMaster_LinkUpdate"
//                        + "  @RoleMoreOptionsId =" + modGeneral.gFixQuotes(RoleMoreOptionsId)
//                        + " ,@RoleId =" + modGeneral.gFixQuotes(RoleId)
//                        + " ,@ForMenu =" + modGeneral.gFixQuotes(ForMenu)
//                        + " ,@ButtonName =" + modGeneral.gFixQuotes(ButtonName)
//                        + " ,@LinkButtonName =" + modGeneral.gFixQuotes(LinkButtonName)
//                        + " ,@ButtonPageName =" + modGeneral.gFixQuotes(ButtonPageName)
//                        + " ,@IsAllow =" + modGeneral.gFixQuotes(IsAllow)
//                        + " ,@LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
//                        + " ,@LastUpdateDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT));

//            return GetData(ref rs, sSQL);
//        }
//        catch (Exception ex)
//        {
//            ErrMessage = ex.Message;
//            return false;
//        }
//        finally
//        {
//            rs?.Close();
//            CloseDatabase();
//        }
//    }

//    public bool RoleAccessDelete()
//    {
//        try
//        {
//            string sSQL = "exec User_RoleAccessDelete"
//                        + "  @RoleAccessMasterId =" + modGeneral.gFixQuotes(RoleAccessMasterId)
//                        + " ,@RoleId =" + modGeneral.gFixQuotes(RoleId);

//            return Execute(sSQL);
//        }
//        catch (Exception ex)
//        {
//            ErrMessage = ex.Message;
//            return false;
//        }
//        finally
//        {
//            CloseDatabase();
//        }
//    }
//}

using System;
using System.Data;
using System.Data.SqlClient;

public class clsRoleType : cls_Database
{
    public string RoleId { get; set; }
    public string RoleName { get; set; }
    public string LastUpdateUser { get; set; }
    public string LastUpdateDate { get; set; }
    public string ForMenu { get; set; }
    public string ForNew { get; set; }
    public string ForUpdate { get; set; }
    public string ForPrint { get; set; }
    public string RoleAccessDetailId { get; set; }
    public string RoleAccessMasterId { get; set; }
    public string MenuName { get; set; }
    public bool IsNew { get; set; }
    public bool IsDelete { get; set; }
    public bool IsUpdate { get; set; }
    public bool IsPrint { get; set; }
    public string RoleMoreOptionsId { get; set; }
    public string ButtonName { get; set; }
    public string LinkButtonName { get; set; }
    public string ButtonPageName { get; set; }
    public bool IsAllow { get; set; }
    public string CompanyID { get; set; }
    public string RoleIDCompanyWise { get; set; }

    public string DeletedBy { get; set; }

    public bool IsMoreOptions { get; set; }

    public clsRoleType() { }

    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    public bool Load()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec User_RoleType_sel "
                          + " @RoleId=" + modGeneral.gFixQuotes(RoleId)
                          + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            RoleId = SafeStr(rs, "RoleId");
            RoleIDCompanyWise = SafeStr(rs, "RoleIDCompanyWise");
            RoleName = SafeStr(rs, "RoleName");
            // FIX: the SP returns columns LastUpdateBy/LastUpdateOn, not LastUpdateUser/LastUpdateDate.
            LastUpdateUser = SafeStr(rs, "LastUpdateBy");

            object rawDate = rs["LastUpdateOn"];
            if (rawDate != DBNull.Value && DateTime.TryParse(rawDate.ToString(), out DateTime parsedDate))
                LastUpdateDate = parsedDate.ToString(modGeneral.LONGDATEFORMATDISPLAY);
            else
                LastUpdateDate = "";

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool LoadAllRecords(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec User_RoleType_sel "
                        + " @RoleId=" + modGeneral.gFixQuotes(RoleId)
                        + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            return GetDataSet(ref rs, sSQL);
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            CloseDatabase();
        }
    }

    public bool Add()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec User_RoleType_ins"
                        + "  @RoleName =" + modGeneral.gFixQuotes(RoleName)
                        + ", @CompanyID =" + modGeneral.gFixQuotes(CompanyID)
                        + ", @RoleIDCompanyWise =" + modGeneral.gFixQuotes(RoleIDCompanyWise)
                        + ", @LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
                        + ", @LastUpdateDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT));

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no RoleId was returned by the stored procedure.";
                return false;
            }

            RoleId = rs[0] == DBNull.Value ? "" : rs[0].ToString();

            new clsAppActivityHistory().LogActivity(
                "User_RoleType", RoleId, "Created", LastUpdateUser, $"Created role '{RoleName}'");

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool Save()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec User_RoleType_upd"
                        + "  @RoleId =" + modGeneral.gFixQuotes(RoleId)
                        + ", @CompanyID =" + modGeneral.gFixQuotes(CompanyID)
                        + ", @RoleIDCompanyWise =" + modGeneral.gFixQuotes(RoleIDCompanyWise)
                        + ", @RoleName =" + modGeneral.gFixQuotes(RoleName)
                        + ", @LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
                        + ", @LastUpdateDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT));

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read() && rs[0] != DBNull.Value)
                LastUpdateDate = rs[0].ToString();

            new clsAppActivityHistory().LogActivity(
                "User_RoleType", RoleId, "Updated", LastUpdateUser, $"Updated role '{RoleName}'");

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool Delete()
    {
        try
        {
            string sSQL = "exec User_RoleType_del"
                        + "  @RoleId =" + modGeneral.gFixQuotes(RoleId)
                        + ", @DeletedBy =" + modGeneral.gFixQuotes(DeletedBy);

            bool rtn = Execute(sSQL);

            if (rtn)
            {
                new clsAppActivityHistory().LogActivity(
                    "User_RoleType", RoleId, "Deleted", DeletedBy, $"Deleted role '{RoleName}' (RoleId={RoleId})");
            }

            return rtn;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            CloseDatabase();
        }
    }

    public bool LoadMenusForRole(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec User_RoleAccessMaster_sel "
                        + " @RoleId=" + modGeneral.gFixQuotes(RoleId)
                        + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            return GetDataSet(ref rs, sSQL);
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            CloseDatabase();
        }
    }

    public bool LoadMoreOptionsForRole(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec User_RoleAccessMaster_Link_sel "
                        + " @RoleId=" + modGeneral.gFixQuotes(RoleId)
                        + " ,@ForMenu=" + modGeneral.gFixQuotes(ForMenu);

            return GetDataSet(ref rs, sSQL);
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            CloseDatabase();
        }
    }

    public bool LoadMoreOptionsPage()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec User_RoleMoreOptionsPage_sel "
                          + " @RoleId=" + modGeneral.gFixQuotes(RoleId)
                          + " ,@ButtonPageName=" + modGeneral.gFixQuotes(ButtonPageName)
                          + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            RoleId = SafeStr(rs, "RoleId");
            ForMenu = SafeStr(rs, "ForMenu");
            ButtonPageName = SafeStr(rs, "ButtonPageName");

            string isAllowStr = SafeStr(rs, "IsAllow");
            IsAllow = isAllowStr == "1" || isAllowStr.Equals("true", StringComparison.OrdinalIgnoreCase);

            return true;
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool GetRole(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec User_GetRole "
                        + " @RoleId=" + modGeneral.gFixQuotes(RoleId)
                        + " ,@ForMenu=" + modGeneral.gFixQuotes(ForMenu)
                        + " ,@ForNew=" + modGeneral.gFixQuotes(ForNew)
                        + " ,@ForUpdate=" + modGeneral.gFixQuotes(ForUpdate)
                        + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            return GetDataSet(ref rs, sSQL);
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            CloseDatabase();
        }
    }

    public bool RoleAccessUpdate()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec User_RoleAccessUpdate"
                        + "  @RoleAccessMasterId =" + modGeneral.gFixQuotes(RoleAccessMasterId)
                        + ", @RoleId =" + modGeneral.gFixQuotes(RoleId)
                        + ", @IsNew =" + modGeneral.gFixQuotes(IsNew)
                        + ", @IsDelete =" + modGeneral.gFixQuotes(IsDelete)
                        + ", @IsUpdate =" + modGeneral.gFixQuotes(IsUpdate)
                        + ", @LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
                        + ", @LastUpdateDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT))
                        + ", @CompanyID =" + modGeneral.gFixQuotes(CompanyID);

            return GetData(ref rs, sSQL);
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool RoleAccessMaster_LinkUpdate()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec User_RoleAccessMaster_LinkUpdate"
                        + "  @RoleMoreOptionsId =" + modGeneral.gFixQuotes(RoleMoreOptionsId)
                        + " ,@RoleId =" + modGeneral.gFixQuotes(RoleId)
                        + " ,@ForMenu =" + modGeneral.gFixQuotes(ForMenu)
                        + " ,@ButtonName =" + modGeneral.gFixQuotes(ButtonName)
                        + " ,@LinkButtonName =" + modGeneral.gFixQuotes(LinkButtonName)
                        + " ,@ButtonPageName =" + modGeneral.gFixQuotes(ButtonPageName)
                        + " ,@IsAllow =" + modGeneral.gFixQuotes(IsAllow)
                        + " ,@LastUpdateUser =" + modGeneral.gFixQuotes(LastUpdateUser)
                        + " ,@LastUpdateDate =" + modGeneral.gFixQuotes(DateTime.Now.ToString(modGeneral.SQLLONGDATEFORMAT));

            return GetData(ref rs, sSQL);
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool RoleAccessDelete()
    {
        try
        {
            string sSQL = "exec User_RoleAccessDelete"
                        + "  @RoleAccessMasterId =" + modGeneral.gFixQuotes(RoleAccessMasterId)
                        + " ,@RoleId =" + modGeneral.gFixQuotes(RoleId);

            return Execute(sSQL);
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            return false;
        }
        finally
        {
            CloseDatabase();
        }
    }
}