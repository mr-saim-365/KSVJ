using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

public class cls_Users : cls_Database
{
    public string UserId { get; set; }
    public string UserName { get; set; }
    public string UserPassword { get; set; }
    public string FullName { get; set; }

    public string Type { get; set; }        
    public bool IsAuthorized { get; private set; }  

    public string Email { get; set; }
    public string Gender { get; set; }
    public string CountryId { get; set; }
    public string PostCode { get; set; }
    public string City { get; set; }
    public string Address { get; set; }
    public string Phone { get; set; }
    public string CompanyId { get; set; }
    public string BranchId { get; set; }
    public string BranchName { get; set; }
    public string RoleId { get; set; }
    public bool Status { get; set; }
    public string CreateDate { get; set; }
    public string LastUpdateBy { get; set; }
    public string LastUpdateDate { get; set; }
    public string UserType { get; set; }
    public string UserTypeTitle { get; set; }
    public string NewPassword { get; set; }
    public string IsAdmin { get; set; }
    public string MemberOnly { get; set; }   
    public string TypeIds { get; set; }
    public string UserTypeName { get; set; }
    public string CompanyName { get; set; }
    public string CompanyCode { get; set; }
    public string SearchText { get; set; }
    public string RoleName { get; set; }
    public string SalesPersonId { get; set; }
    public string CurrencyCode { get; set; }
    public string IsPrincipal { get; set; }
    public string RoleIDCompanyWise { get; set; }
    public string CurrencyName { get; set; }
    public string ImagePath { get; set; }
    public string ActiveFiscalYearId { get; set; }
    public string FiscalYearId { get; set; }
    public string Active { get; set; }
    public string IsActive { get; set; }
    public string FYDateFrom { get; set; }
    public string FYDateTo { get; set; }
    public string FYName { get; set; }
    public string VendorId { get; set; }
    public string SupplierName { get; set; }
    public string EmployeeId { get; set; }
    public string EmployeeCode { get; set; }
    public string DeletedBy { get; set; }
    public string PageNumber { get; set; }
    public string PageSize { get; set; }
    public string SortColumn { get; set; }
    public string SortDirection { get; set; }
    public int TotalRecords { get; set; }
    public string ProfilePhoto { get; set; }
    public string FileExtenstion { get; set; }
    public string CNICNo { get; set; }

    public string MemberId { get; set; }

    public string MemberShipNo { get; set; }


    public cls_Users() { }


    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    public bool Load()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec User_mst_sel "
                          + " @UserId=" + modGeneral.gFixQuotes(UserId)
                          + " , @CompanyID=" + modGeneral.gFixQuotes(CompanyId);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available in users.";
                return false;
            }

            UserId = SafeStr(rs, "UserId");
            UserName = SafeStr(rs, "UserName");
            UserPassword = "";   // the stored password is never loaded
            FullName = SafeStr(rs, "FullName");
            Gender = SafeStr(rs, "Gender");
            Email = SafeStr(rs, "Email");
            CNICNo = SafeStr(rs, "CNICNo");
            CountryId = SafeStr(rs, "CountryId");
            City = SafeStr(rs, "CityId");
            PostCode = SafeStr(rs, "PostCode");
            Address = SafeStr(rs, "UserAddress");
            Phone = SafeStr(rs, "Phone");
            CompanyId = SafeStr(rs, "CompanyId");
            RoleId = SafeStr(rs, "RoleId");
            IsActive = SafeStr(rs, "IsActive");
            BranchId = SafeStr(rs, "BranchId");
            BranchName = SafeStr(rs, "BranchName");
            CompanyName = SafeStr(rs, "CompanyName");
            VendorId = SafeStr(rs, "VendorId");
            EmployeeId = SafeStr(rs, "EmployeeId");
            IsPrincipal = SafeStr(rs, "IsPrincipal");
            IsAdmin = SafeStr(rs, "IsSuperAdmin");
            ImagePath = SafeStr(rs, "ImagePath");
            ProfilePhoto = SafeStr(rs, "ProfilePhoto");
            FileExtenstion = SafeStr(rs, "FileExtenstion");

            object rawDate = rs["LastUpdatedOn"];
            if (rawDate != DBNull.Value && DateTime.TryParse(rawDate.ToString(), out DateTime parsedDate))
                LastUpdateDate = parsedDate.ToString(modGeneral.SHORTDATEFORMATDISPLAY);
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
            string sSQL = "exec User_mst_sel "
                        + " @UserId=" + modGeneral.gFixQuotes(UserId)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyId);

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
            string sSQL = "exec User_mst_ins"
                        + " @UserName =" + modGeneral.gFixQuotes(UserName)
                        + ", @UserPassword =" + modGeneral.gFixQuotes(PasswordHasher.ForStorage(UserPassword))
                        + ", @FullName =" + modGeneral.gFixQuotes(FullName)
                        + ", @Email =" + modGeneral.gFixQuotes(Email)
                        + ", @Gender =" + modGeneral.gFixQuotes(Gender)
                        + ", @CountryId =" + modGeneral.gFixQuotes(CountryId)
                        + ", @CityId =" + modGeneral.gFixQuotes(City)
                        + ", @PostCode =" + modGeneral.gFixQuotes(PostCode)
                        + ", @Phone =" + modGeneral.gFixQuotes(Phone)
                        + ", @CompanyId =" + modGeneral.gFixQuotes(CompanyId)
                        + ", @BranchId =" + modGeneral.gFixQuotes(BranchId)
                        + ", @VendorId =" + modGeneral.gFixQuotes(VendorId)
                        + ", @RoleId =" + modGeneral.gFixQuotes(RoleId)
                        + ", @Status =" + modGeneral.gFixQuotes(IsActive)
                        + ", @EmployeeId =" + modGeneral.gFixQuotes(EmployeeId)
                        + ", @IsPrincipal =" + modGeneral.gFixQuotes(IsPrincipal)
                        + ", @ProfilePhoto =" + modGeneral.gFixQuotes(ProfilePhoto)
                        + ", @FileExtenstion =" + modGeneral.gFixQuotes(FileExtenstion)
                        + ", @CreatedBy =" + modGeneral.gFixQuotes(LastUpdateBy)
                        + ", @CNICNo =" + modGeneral.gFixQuotes(CNICNo)
                        + ", @MemberId =" + modGeneral.gFixQuotes(MemberId)
                        + ", @MembershipNo =" + modGeneral.gFixQuotes(MemberShipNo);


            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no UserId was returned by the stored procedure.";
                return false;
            }

            UserId = rs[0] == DBNull.Value ? "" : rs[0].ToString();

            new clsAppActivityHistory().LogActivity(
                "User_mst",
                UserId,
                "Created",
                LastUpdateBy,
                $"Created user '{UserName}'");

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

    //public bool Add()
    //{
    //    SqlDataReader rs = null;
    //    try
    //    {
    //        string sSQL = "exec User_mst_ins"
    //                    + "  @UserName =" + modGeneral.gFixQuotes(UserName)
    //                    + ", @UserPassword =" + modGeneral.gFixQuotes(PasswordHasher.ForStorage(UserPassword))
    //                    + ", @FullName =" + modGeneral.gFixQuotes(FullName)
    //                    + ", @Email =" + modGeneral.gFixQuotes(Email)
    //                    + ", @Gender =" + modGeneral.gFixQuotes(Gender)
    //                    + ", @CountryId =" + modGeneral.gFixQuotes(CountryId)
    //                    + ", @CityId =" + modGeneral.gFixQuotes(City)
    //                    + ", @PostCode =" + modGeneral.gFixQuotes(PostCode)
    //                    + ", @Phone =" + modGeneral.gFixQuotes(Phone)
    //                    + ", @CompanyId =" + modGeneral.gFixQuotes(CompanyId)
    //                    + ", @BranchId =" + modGeneral.gFixQuotes(BranchId)
    //                    + ", @VendorId =" + modGeneral.gFixQuotes(VendorId)
    //                    + ", @RoleId =" + modGeneral.gFixQuotes(RoleId)
    //                    + ", @Status =" + modGeneral.gFixQuotes(IsActive)
    //                    //+ ", @EmployeeCode =" + modGeneral.gFixQuotes(EmployeeCode)
    //                    + ", @EmployeeId =" + modGeneral.gFixQuotes(EmployeeId)
    //                    + ", @IsPrincipal =" + modGeneral.gFixQuotes(IsPrincipal)
    //                    + ", @ProfilePhoto =" + modGeneral.gFixQuotes(ProfilePhoto)
    //                    + ", @FileExtenstion =" + modGeneral.gFixQuotes(FileExtenstion)
    //                    +", @CreatedBy =" + modGeneral.gFixQuotes(LastUpdateBy);


    //        if (!GetData(ref rs, sSQL))
    //            return false;

    //        if (!rs.Read())
    //        {
    //            ErrMessage = "Insert succeeded but no UserId was returned by the stored procedure.";
    //            return false;
    //        }

    //        UserId = rs[0] == DBNull.Value ? "" : rs[0].ToString();
    //        new clsAppActivityHistory().LogActivity(
    //"User_mst", UserId, "Created", LastUpdateBy, $"Created user '{UserName}'");
    //        return true;
    //    }
    //    catch (Exception ex)
    //    {
    //        ErrMessage = ex.Message;
    //        return false;
    //    }
    //    finally
    //    {
    //        rs?.Close();
    //        CloseDatabase();
    //    }
    //}

    public bool Save()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec User_mst_upd"
                        + "  @UserId =" + modGeneral.gFixQuotes(UserId)
                        + ", @UserName =" + modGeneral.gFixQuotes(UserName)
                        + ", @FullName =" + modGeneral.gFixQuotes(FullName)
                        + ", @Email =" + modGeneral.gFixQuotes(Email)
                        + ", @Gender =" + modGeneral.gFixQuotes(Gender)
                        + ", @CountryId =" + modGeneral.gFixQuotes(CountryId)
                        + ", @CityId =" + modGeneral.gFixQuotes(City)
                        + ", @PostCode =" + modGeneral.gFixQuotes(PostCode)
                        + ", @VendorId =" + modGeneral.gFixQuotes(VendorId)
                        + ", @Phone =" + modGeneral.gFixQuotes(Phone)
                        + ", @CompanyID =" + modGeneral.gFixQuotes(CompanyId)
                        + ", @BranchId =" + modGeneral.gFixQuotes(BranchId)
                        + ", @RoleId =" + modGeneral.gFixQuotes(RoleId)
                        + ", @Status =" + modGeneral.gFixQuotes(IsActive)
                        //+ ", @EmployeeCode =" + modGeneral.gFixQuotes(EmployeeCode)
                        + ", @EmployeeId =" + modGeneral.gFixQuotes(EmployeeId)
                        + ", @IsPrincipal =" + modGeneral.gFixQuotes(IsPrincipal)
                        + ", @ProfilePhoto =" + modGeneral.gFixQuotes(ProfilePhoto)
                        + ", @FileExtenstion =" + modGeneral.gFixQuotes(FileExtenstion)
                        + ", @LastUpdateBy =" + modGeneral.gFixQuotes(LastUpdateBy);
                        

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read() && rs[0] != DBNull.Value)
                LastUpdateDate = rs[0].ToString();

            new clsAppActivityHistory().LogActivity(
    "User_mst", UserId, "Updated", LastUpdateBy, $"Updated user '{UserName}'");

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
            string sSQL = "exec User_mst_del"
                        + "  @UserId =" + modGeneral.gFixQuotes(UserId)
                        + ", @DeletedBy =" + modGeneral.gFixQuotes(DeletedBy);

            bool rtn = Execute(sSQL);

            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "Delete failed for UserId " + UserId + ".";

            if (rtn)
            {
                new clsAppActivityHistory().LogActivity(
                    "User_mst", UserId, "Deleted", DeletedBy, $"Deleted user '{UserName}' (UserId={UserId})");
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

    public bool CheckLogin()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec User_mst_CheckLogin "
                          + " @UserName=" + modGeneral.gFixQuotes(UserName);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "Invalid user name or password.";
                return false;
            }

            UserId = SafeStr(rs, "UserId");
            UserName = SafeStr(rs, "UserName");
            UserPassword = SafeStr(rs, "UserPassword");
            UserType = SafeStr(rs, "UserType");
            UserTypeTitle = SafeStr(rs, "UserTypeTitle");
            FullName = SafeStr(rs, "FullName");
            CompanyId = SafeStr(rs, "CompanyId");
            CountryId = SafeStr(rs, "CountryId");
            RoleId = SafeStr(rs, "RoleId");
            CompanyName = SafeStr(rs, "CompanyName");
            CompanyCode = SafeStr(rs, "CompanyCode");


            bool.TryParse(SafeStr(rs, "Status"), out bool statusVal);
            Status = statusVal;

            SalesPersonId = SafeStr(rs, "SalesPersonId");
            CurrencyCode = SafeStr(rs, "CurrencyCode");
            CurrencyName = SafeStr(rs, "CurrencyName");
            UserTypeName = SafeStr(rs, "UserTypeName");
            LastUpdateBy = SafeStr(rs, "LastUpdateBy");
            ImagePath = SafeStr(rs, "ImagePath");
            SupplierName = SafeStr(rs, "SupplierName");
            BranchId = SafeStr(rs, "BranchId");
            BranchName = SafeStr(rs, "BranchName");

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


    public bool CheckLoginPW(bool isUsernameLogin)
    {
        SqlDataReader rs = null;
        try
        {
            // 1) Find the account(s) for this user name / CNIC and check the typed password in code
            //    (passwords may be old XOR format or the new salted hash - see PasswordHasher).
            string verifiedStored = FindVerifiedStoredPassword(isUsernameLogin);

            if (verifiedStored == null)
            {
                ErrMessage = "Invalid user name or password.";
                return false;
            }

            return LoadLoginRow(isUsernameLogin, verifiedStored);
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

    // Sign-in without a typed password (passkey): the account is already proven by the passkey, so the same
    // login row (and the same active / role checks of the procedure) is loaded from the stored password value.
    public bool CheckLoginByUserId(int userId)
    {
        SqlDataReader rs = null;
        string stored;
        bool byUserName;

        try
        {
            var ht = new System.Collections.Hashtable();
            ht["@Id"] = userId;

            if (!GetData(ref rs, "SELECT UserName, CNICNo, UserPassword, MemberId FROM dbo.User_mst WHERE UserId = @Id", ht) || !rs.Read())
            {
                ErrMessage = "Account not found.";
                return false;
            }

            UserName = SafeStr(rs, "UserName");
            CNICNo = SafeStr(rs, "CNICNo");
            stored = rs["UserPassword"] == DBNull.Value ? "" : Convert.ToString(rs["UserPassword"]);

            int memberId;
            // a member account signs in by CNIC, any other account by user name (as on the login page)
            byUserName = !(int.TryParse(SafeStr(rs, "MemberId"), out memberId) && memberId > 0 && !string.IsNullOrEmpty(CNICNo));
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

        if (!LoadLoginRow(byUserName, stored))
            return false;

        // never sign in a different account than the one the passkey belongs to
        if (UserId != userId.ToString())
        {
            ErrMessage = "Account mismatch.";
            return false;
        }

        return true;
    }

    private bool LoadLoginRow(bool isUsernameLogin, string verifiedStored)
    {
        SqlDataReader rs = null;
        try
        {
            // 2) Load the full login row. The procedure still compares the password in SQL, so it is
            //    given the stored value of the account that was just verified.
            string strSQL = "exec User_mst_CheckLogin "
                 + (isUsernameLogin
                       ? " @UserName=" + modGeneral.gFixQuotes(UserName)
                       : " @CNICNo=" + modGeneral.gFixQuotes(CNICNo))
                 + " ,@UserPassword=" + modGeneral.gFixQuotes(verifiedStored);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "Invalid user name or password.";
                return false;
            }

            UserId = SafeStr(rs, "UserId");
            UserName = SafeStr(rs, "UserName");
            UserPassword = "";   // never keep the stored password around
            UserType = SafeStr(rs, "UserType");
            UserTypeTitle = SafeStr(rs, "UserTypeTitle");
            FullName = SafeStr(rs, "FullName");
            CompanyId = SafeStr(rs, "CompanyId");
            CountryId = SafeStr(rs, "CountryId");
            RoleId = SafeStr(rs, "RoleId");
            IsAdmin = SafeStr(rs, "IsSuperAdmin");
            CompanyName = SafeStr(rs, "CompanyName");
            CompanyCode = SafeStr(rs, "CompanyCode");
            bool.TryParse(SafeStr(rs, "Status"), out bool statusVal);
            Status = statusVal;
            CNICNo = SafeStr(rs, "CNICNo");
            CurrencyCode = SafeStr(rs, "CurrencyCode");
            CurrencyName = SafeStr(rs, "CurrencyName");
            UserTypeName = SafeStr(rs, "UserTypeName");
            LastUpdateBy = SafeStr(rs, "LastUpdatedBy");
            ImagePath = SafeStr(rs, "ProfilePhoto");
            BranchId = SafeStr(rs, "BranchId");
            BranchName = SafeStr(rs, "BranchName");
            Email = SafeStr(rs, "Email");
            MemberId = SafeStr(rs, "MemberId");
            MemberShipNo = SafeStr(rs, "MemberShipNo");
            //ActiveFiscalYearId = SafeStr(rs, "ActiveFiscalYearId");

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

    // Returns the stored password value of the account whose password matches UserPassword (the typed
    // one), or null. An old-format password is upgraded to the new hash when hashing is switched on.
    private string FindVerifiedStoredPassword(bool isUsernameLogin)
    {
        var accounts = new System.Collections.Generic.List<string[]>();   // { UserId, stored password }
        SqlDataReader rs = null;

        try
        {
            var ht = new System.Collections.Hashtable();
            ht["@Key"] = (isUsernameLogin ? UserName : CNICNo) ?? "";

            string sql = isUsernameLogin
                ? "SELECT UserId, UserPassword FROM dbo.User_mst WHERE UserName = @Key"
                : "SELECT UserId, UserPassword FROM dbo.User_mst WHERE CNICNo = @Key";

            if (!GetData(ref rs, sql, ht))
                return null;

            while (rs.Read())
            {
                accounts.Add(new[]
                {
                    Convert.ToString(rs["UserId"]),
                    rs["UserPassword"] == DBNull.Value ? "" : Convert.ToString(rs["UserPassword"])
                });
            }
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }

        foreach (string[] account in accounts)
        {
            if (!PasswordHasher.Verify(UserPassword, account[1]))
                continue;

            string stored = account[1];

            if (PasswordHasher.Enabled && !PasswordHasher.IsHashed(stored))
            {
                string upgraded = PasswordHasher.Hash(UserPassword);

                var up = new System.Collections.Hashtable();
                up["@Pw"] = upgraded;
                up["@UserId"] = Convert.ToInt32(account[0]);

                // If this fails the account simply keeps its old value and still works.
                if (Execute("UPDATE dbo.User_mst SET UserPassword = @Pw WHERE UserId = @UserId", up))
                    stored = upgraded;

                CloseDatabase();
            }

            return stored;
        }

        return null;
    }

    //public bool CheckLoginPW(bool isAdmin)
    //{
    //    SqlDataReader rs = null;
    //    try
    //    {
    //        string strSQL = "exec User_mst_CheckLogin "
    //                      + " @UserName=" + modGeneral.gFixQuotes(UserName)
    //                      + " ,@UserPassword=" + modGeneral.gFixQuotes(Encrypt(UserPassword));

    //        if (!GetData(ref rs, strSQL))
    //            return false;

    //        if (!rs.Read())
    //        {
    //            ErrMessage = "Invalid user name or password.";
    //            return false;
    //        }

    //        UserId = SafeStr(rs, "UserId");
    //        UserName = SafeStr(rs, "UserName");
    //        UserPassword = SafeStr(rs, "UserPassword");
    //        UserType = SafeStr(rs, "UserType");
    //        UserTypeTitle = SafeStr(rs, "UserTypeTitle");
    //        FullName = SafeStr(rs, "FullName");
    //        CompanyId = SafeStr(rs, "CompanyId");
    //        CountryId = SafeStr(rs, "CountryId");
    //        RoleId = SafeStr(rs, "RoleId");
    //        IsAdmin = SafeStr(rs, "IsSuperAdmin");
    //        CompanyName = SafeStr(rs, "CompanyName");
    //        CompanyCode = SafeStr(rs, "CompanyCode");

    //        bool.TryParse(SafeStr(rs, "Status"), out bool statusVal);
    //        Status = statusVal;

    //        CurrencyCode = SafeStr(rs, "CurrencyCode");
    //        CurrencyName = SafeStr(rs, "CurrencyName");
    //        UserTypeName = SafeStr(rs, "UserTypeName");
    //        LastUpdateBy = SafeStr(rs, "LastUpdatedBy");    
    //        ImagePath = SafeStr(rs, "ProfilePhoto");    
    //        BranchId = SafeStr(rs, "BranchId");
    //        BranchName = SafeStr(rs, "BranchName");
    //        Email = SafeStr(rs, "Email");
    //        MemberId = SafeStr(rs, "MemberId");
    //        MemberShipNo = SafeStr(rs, "MemberShipNo");

    //        return true;
    //    }
    //    catch (Exception ex)
    //    {
    //        ErrMessage = ex.Message;
    //        return false;
    //    }
    //    finally
    //    {
    //        rs?.Close();
    //        CloseDatabase();
    //    }
    //}


    // The old procedure compares the current password in SQL; with salted hashes that is not possible.
    // So the current password is checked here, and the procedure is handed the stored value.
    private string LoadStoredPassword()
    {
        SqlDataReader rs = null;

        try
        {
            var ht = new System.Collections.Hashtable();
            ht["@UserId"] = Convert.ToInt32(UserId);

            if (!GetData(ref rs, "SELECT UserPassword FROM dbo.User_mst WHERE UserId = @UserId", ht))
                return null;

            if (!rs.Read())
                return null;

            return rs[0] == DBNull.Value ? "" : Convert.ToString(rs[0]);
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool ChangePassword()
    {
        try
        {
            string stored = LoadStoredPassword();

            if (stored == null || !PasswordHasher.Verify(UserPassword, stored))
            {
                ErrMessage = "Current password is incorrect.";
                return false;
            }

            string newValue = PasswordHasher.ForStorage(NewPassword);

            string sSQL = "exec User_mst_ChangePassword "
                        + "  @UserId = " + modGeneral.gFixQuotes(UserId)
                        + ", @CurrentPassword = " + modGeneral.gFixQuotes(stored)
                        + ", @UserNewPassword = " + modGeneral.gFixQuotes(newValue);

            bool rtn = Execute(sSQL);

            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "ChangePassword failed for UserId " + UserId + ".";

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

    // Forced change after a sign-in with a weak password (ForceChangePassword.aspx). The user has
    // just proved the current password at sign-in, so it is not asked again; the stored value is
    // handed to the same procedure as ChangePassword().
    public bool ForceChangePassword()
    {
        try
        {
            string stored = LoadStoredPassword();

            if (stored == null)
            {
                ErrMessage = "Your account could not be found. Please sign in again.";
                return false;
            }

            string newValue = PasswordHasher.ForStorage(NewPassword);

            string sSQL = "exec User_mst_ChangePassword "
                        + "  @UserId = " + modGeneral.gFixQuotes(UserId)
                        + ", @CurrentPassword = " + modGeneral.gFixQuotes(stored)
                        + ", @UserNewPassword = " + modGeneral.gFixQuotes(newValue);

            bool rtn = Execute(sSQL);

            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "ChangePassword failed for UserId " + UserId + ".";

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

    public bool ResetPassword()
    {
        try
        {
            string encryptedNew = PasswordHasher.ForStorage(NewPassword);

            string sSQL = "exec User_mst_ResetPassword "
                        + "  @UserId = " + modGeneral.gFixQuotes(UserId)
                        + ", @NewPassword = " + modGeneral.gFixQuotes(encryptedNew)
                        + ", @ResetBy = " + modGeneral.gFixQuotes(LastUpdateBy);

            bool rtn = Execute(sSQL);

            if (!rtn && string.IsNullOrEmpty(ErrMessage))
                ErrMessage = "ResetPassword failed for UserId " + UserId + ".";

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

    public bool FindForPasswordReset(bool isUsernameLogin)
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec User_mst_FindForPasswordReset "
                        + (isUsernameLogin
                            ? " @UserName=" + modGeneral.gFixQuotes(UserName)
                            : " @CNICNo=" + modGeneral.gFixQuotes(CNICNo));

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "No account was found.";
                return false;
            }

            UserId = SafeStr(rs, "UserId");
            UserName = SafeStr(rs, "UserName");
            FullName = SafeStr(rs, "FullName");
            Email = SafeStr(rs, "Email");
            CNICNo = SafeStr(rs, "CNICNo");
            MemberId = SafeStr(rs, "MemberId");
            CompanyId = SafeStr(rs, "CompanyId");
            IsActive = SafeStr(rs, "IsActive");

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

    //public bool ChangePassword()
    //{
    //    try
    //    {
    //        NewPassword = Encrypt(NewPassword);
    //        UserPassword = Encrypt(UserPassword);

    //        string sSQL = "exec User_mst_ChangePassword "
    //                    + "  @UserID = " + modGeneral.gFixQuotes(UserId)
    //                    + ", @UserNewPassword = " + modGeneral.gFixQuotes(NewPassword);

    //        bool rtn = Execute(sSQL);

    //        if (!rtn && string.IsNullOrEmpty(ErrMessage))
    //            ErrMessage = "ChangePassword failed for UserId " + UserId + ".";

    //        return rtn;
    //    }
    //    catch (Exception ex)
    //    {
    //        ErrMessage = ex.Message;
    //        return false;
    //    }
    //    finally
    //    {
    //        CloseDatabase();
    //    }
    //}

    public bool SearchUsers(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec User_mst_search "
                        + "  @Type=" + modGeneral.gFixQuotes(Type)
                        + ", @SearchText=" + modGeneral.gFixQuotes(SearchText)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                        + ", @LoggedInUserId=" + modGeneral.gFixQuotes(UserId)
                        + ", @RoleId=" + modGeneral.gFixQuotes(RoleId)
                        + ", @PageNumber=" + modGeneral.gFixQuotes(string.IsNullOrEmpty(PageNumber) ? "1" : PageNumber)
                        + ", @PageSize=" + modGeneral.gFixQuotes(string.IsNullOrEmpty(PageSize) ? "25" : PageSize)
                        + ", @SortColumn=" + modGeneral.gFixQuotes(string.IsNullOrEmpty(SortColumn) ? "FullName" : SortColumn)
                        + ", @SortDirection=" + modGeneral.gFixQuotes(string.IsNullOrEmpty(SortDirection) ? "ASC" : SortDirection);

            if (!GetDataSet(ref rs, sSQL))
                return false;

            // Tables[0] is always the meta row the SP sends first: IsAuthorized, TotalRecords.
            // Tables[1], the actual paged data, only exists when the SP's own
            // authorization check passed - see User_mst_search.sql.
            if (rs.Tables.Count > 0 && rs.Tables[0].Rows.Count > 0)
            {
                DataRow meta = rs.Tables[0].Rows[0];

                IsAuthorized = meta.Table.Columns.Contains("IsAuthorized")
                               && meta["IsAuthorized"] != DBNull.Value
                               && Convert.ToBoolean(meta["IsAuthorized"]);

                TotalRecords = meta.Table.Columns.Contains("TotalRecords") && meta["TotalRecords"] != DBNull.Value
                               ? Convert.ToInt32(meta["TotalRecords"])
                               : 0;
            }
            else
            {
                IsAuthorized = false;
                TotalRecords = 0;
            }

            return true;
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

    public bool LoadBySalesPerson()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec User_mst_BySalesPerson "
                          + "  @UserId=" + modGeneral.gFixQuotes(UserId)
                          + " ,@SalesPersonId=" + modGeneral.gFixQuotes(SalesPersonId);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available in users.";
                return false;
            }

            UserId = SafeStr(rs, "UserId");
            UserName = SafeStr(rs, "UserName");
            UserPassword = "";   // the stored password is never loaded
            FullName = SafeStr(rs, "FullName");
            Gender = SafeStr(rs, "Gender");
            Email = SafeStr(rs, "Email");
            CountryId = SafeStr(rs, "CountryId");
            Phone = SafeStr(rs, "Phone");
            CompanyId = SafeStr(rs, "CompanyId");
            RoleId = SafeStr(rs, "RoleId");

            // FIX: same bool.TryParse pattern — VB assigned Status from a string via gFixADONull
            bool.TryParse(SafeStr(rs, "Status"), out bool statusVal);
            Status = statusVal;

            UserTypeName = SafeStr(rs, "UserTypeName");
            RoleName = SafeStr(rs, "RoleName");
            CompanyName = SafeStr(rs, "CompanyName");
            LastUpdateBy = SafeStr(rs, "LastUpdateBy");

            // FIX: VB used Format(rs("LastUpdateDate"), LONGDATEFORMATDISPLAY) which crashes on DBNull.
            object rawDate = rs["LastUpdateDate"];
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
}