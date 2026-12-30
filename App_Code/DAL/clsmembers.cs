using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

// =================================================================
//  clsmembers - PARTIAL CONVERSION
//
//  The original clsmembers.vb is a large class (~30 methods) covering
//  Members, Wives, Children, Loans, Education Support, Family, and
//  Documents - a separate "Membership Association" domain. Converted
//  here: List page methods, core Member form methods, Photo/QR
//  upload, Wife Detail CRUD, Child Detail CRUD, Make/Link Member, and
//  now Family Management CRUD.
//
//  CAVEAT: sp_tb_member_mst_search/_del/_chk/_sel/_ins/_upd/_upd_pic/
//  _upd_qrcode, sp_tb_member_wife_det_sel/_ins/_upd/_del/_chk,
//  sp_tb_member_child_det_sel/_ins/_upd/_del/_chk/_sel_notMember/
//  _make_member/_link_member, and sp_tb_member_family_mst_chk/_sel/
//  _ins/_upd/_del/_search have all been reviewed (see chat).
//  sp_tb_member_BloodGroup_sel has NOT been reviewed - faithful
//  translation only.
//
//  Still NOT converted (out of scope until their own turn): Loans,
//  Education Support, Documents.
// =================================================================
public class clsmembers : cls_Database
{
    private readonly DateTimeFormatInfo InputFormat = new DateTimeFormatInfo();

    public string CompanyID { get; set; }
    public string MemberID { get; set; }
    public string SearchText { get; set; }
    public string TopN { get; set; } = "200";

    // Core member fields (LoadMemberMst / InsertMemberMst / UpdateMemberMst)
    public string MemberShipNo { get; set; }
    public string MemberName { get; set; }
    public string MemberFatherName { get; set; }
    public string MemberFatherID { get; set; }
    public string PostalAddress { get; set; }
    public string Territory { get; set; }
    public string CellNo { get; set; }
    public string EmergencyContactNo { get; set; }
    public string EmailID { get; set; }
    public string CNICNo { get; set; }
    public string BloodGroupID { get; set; }
    public string BloodGroup { get; set; }
    public string DOB { get; set; }
    public string MemberShipDt { get; set; }
    public string Gender { get; set; }
    public string Status { get; set; }
    public string FamilyID { get; set; }
    public string DeathOn { get; set; }
    public string Remarks { get; set; }
    public string PicPath { get; set; }
    public string QRCode { get; set; }
    public string DughterOfJamat { get; set; }
    public string TransDate { get; set; }
    public string Title { get; set; }
    public string GraveNumber { get; set; }
    public string MartialStatus { get; set; }
    public string FromCountryID { get; set; }
    public string FromStateID { get; set; }
    public string FromCityID { get; set; }
    public string LivingCountryID { get; set; }
    public string LivingStateID { get; set; }
    public string LivingCityID { get; set; }

    public string Amount { get; set; }
    public string ScreenShot { get; set; }

    public int Id { get; set; }
    public string UploadDate { get; set; }

    public string DocTitle { get; set; }

    public string ExecutionDate { get; set; }
    public string Description { get; set; }

    public string DocPath { get; set; }

    public string FileExtenstion { get; set; }

    public string IsBulletNews { get; set; }

    public string PicturePath { get; set; }

    // Wife Detail fields
    public string MemberWifeID { get; set; }
    public string WifeName { get; set; }
    public string WifeFatherName { get; set; }
    public string WifeCellNo { get; set; }
    public string WifeCNICNo { get; set; }
    public string WifeBloodGroupID { get; set; }
    public string WifeDOB { get; set; }
    public string WifeEmailID { get; set; }
    public string WifeGenderID { get; set; }
    public string WifeFamilyID { get; set; }
    public string WifeDeathOn { get; set; }
    public string MarriageDate { get; set; }
    public string FatherId { get; set; }
    public string IsFatherMember { get; set; }

    // Child Detail fields
    public string MemberChildID { get; set; }
    public string ChildMemberShipNo { get; set; }
    public string ChildName { get; set; }
    public string ChildBloodGroupID { get; set; }
    public string BFormNo { get; set; }
    public string ChildDOB { get; set; }
    public string ChildGender { get; set; }
    public string ChildDeathOn { get; set; }
    public string MemberIDAlot { get; set; }
    public string HusbandId { get; set; }
    public string IsHusbandMember { get; set; }
    public string SonMemberShipID { get; set; }

    // Family Management fields
    public string FamilyCode { get; set; }
    public string FamilyName { get; set; }

    // LoadMembersChild (sp_tb_member_child_det_sel_rpt) report filters
    public string Age { get; set; }
    public string ChildNotMember { get; set; }
    public string TransType { get; set; }

    public string ExcludeDOJ { get; set; }

    public clsmembers()
    {
        InputFormat.ShortDatePattern = modGeneral.SHORTDATEFORMATDISPLAY;
        InputFormat.LongDatePattern = modGeneral.LONGDATEFORMATDISPLAY;
    }

    private static string SafeStr(SqlDataReader rs, string column)
    {
        return SafeStr(rs, rs.GetOrdinal(column));
    }

    private static string SafeStr(SqlDataReader rs, int index)
    {
        if (rs.IsDBNull(index))
            return "";

        object val = rs[index];

        if (val is bool b)
            return b ? "1" : "0";

        return val.ToString();
    }

    private static string SafeDate(SqlDataReader rs, string column)
    {
        object raw = rs[column];
        if (raw == DBNull.Value) return "";
        return DateTime.TryParse(raw.ToString(), out DateTime dt)
            ? dt.ToString(modGeneral.SHORTDATEFORMATDISPLAY)
            : "";
    }

    /// <summary>
    /// Returns the SQL literal for a date string using InputFormat, or the
    /// literal text NULL (unquoted) when blank.
    /// </summary>
    private string DateLit(string dateStr)
    {
        if (string.IsNullOrEmpty(dateStr))
            return "NULL";

        DateTime dt = DateTime.Parse(dateStr, InputFormat);
        return modGeneral.gFixQuotes(dt.ToString(modGeneral.SQLLONGDATEFORMAT));
    }

    //public bool SearchRecordsMemberMst(ref DataSet rs)
    //{
    //    try
    //    {
    //        string sSQL = "exec sp_tb_member_mst_search "
    //                    + " @SearchText=" + modGeneral.gFixQuotes(SearchText)
    //                    + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID)
    //                    + " ,@TopN=" + modGeneral.gFixQuotes(TopN);

    //        return GetDataSet(ref rs, sSQL);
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


    // =========================================================
    // EMERGENCY CONTACT (column tb_member_mst.EmergencyContactNo)
    // Read / written directly, so the member stored procedures stay unchanged.
    // Both methods are safe if the column has not been added yet.
    // =========================================================

    public string LoadEmergencyContact()
    {
        SqlDataReader rs = null;

        try
        {
            var ht = new System.Collections.Hashtable();
            ht["@MemberID"] = Convert.ToInt32(MemberID);

            if (!GetData(ref rs,
                "SELECT EmergencyContactNo FROM dbo.tb_member_mst WHERE MemberID = @MemberID",
                ht))
            {
                return "";
            }

            if (rs.Read() && rs[0] != DBNull.Value)
                return rs[0].ToString().Trim();

            return "";
        }
        catch
        {
            return "";
        }
        finally
        {
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool SaveEmergencyContact()
    {
        try
        {
            var ht = new System.Collections.Hashtable();
            ht["@MemberID"] = Convert.ToInt32(MemberID);
            ht["@No"] = string.IsNullOrWhiteSpace(EmergencyContactNo)
                ? (object)DBNull.Value
                : EmergencyContactNo.Trim();

            return Execute(
                "UPDATE dbo.tb_member_mst SET EmergencyContactNo = @No WHERE MemberID = @MemberID",
                ht);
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

    public bool SearchRecordsMemberMst(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_mst_search "
                        + " @SearchText=" + modGeneral.gFixQuotes(SearchText)
                        + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + " ,@MemberID=" + modGeneral.gFixQuotes(string.IsNullOrEmpty(MemberID) ? "0" : MemberID);
                      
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

    /// <summary>
    /// Member List: one page of the search. With sp_tb_member_mst_search_paged
    /// (SQL/member_list_paging.sql) only that page is read from the database. Until the script
    /// is run on a database the full list is read with the old procedure and cut to one page
    /// here, so the page still gets only pageSize rows.
    /// pageNo comes back as the page really returned (the last page when it was too high).
    /// </summary>
    public bool SearchRecordsMemberMstPaged(ref DataSet rs, ref int pageNo, int pageSize, out int totalRows)
    {
        totalRows = 0;

        if (pageSize < 1) pageSize = 24;
        if (pageNo < 1) pageNo = 1;

        bool ok;

        try
        {
            var ht = new System.Collections.Hashtable();
            ht["@SearchText"] = SearchText ?? "";
            ht["@CompanyID"] = CompanyID ?? "";
            ht["@MemberID"] = string.IsNullOrEmpty(MemberID) ? "0" : MemberID;
            ht["@PageNo"] = pageNo;
            ht["@PageSize"] = pageSize;

            ok = GetDataSet(ref rs,
                "exec sp_tb_member_mst_search_paged @SearchText=@SearchText, @CompanyID=@CompanyID, "
                + "@MemberID=@MemberID, @PageNo=@PageNo, @PageSize=@PageSize",
                ht);
        }
        catch (Exception ex)
        {
            ErrMessage = ex.Message;
            ok = false;
        }
        finally
        {
            CloseDatabase();
        }

        if (ok && rs != null && rs.Tables.Count >= 2 && rs.Tables[1].Rows.Count > 0)
        {
            totalRows = Convert.ToInt32(rs.Tables[1].Rows[0]["TotalRows"]);
            pageNo = Convert.ToInt32(rs.Tables[1].Rows[0]["PageNo"]);
            return true;
        }

        // any other error than "the procedure is not there yet" is a real error
        if (!ok && (ErrMessage ?? "").IndexOf("sp_tb_member_mst_search_paged", StringComparison.OrdinalIgnoreCase) < 0)
            return false;

        // the paged procedure is not on this database yet: full list, one page of it
        DataSet all = new DataSet();

        if (!SearchRecordsMemberMst(ref all))
            return false;

        DataTable full = all.Tables.Count > 0 ? all.Tables[0] : new DataTable();
        totalRows = full.Rows.Count;

        int lastPage = totalRows == 0 ? 1 : (totalRows + pageSize - 1) / pageSize;
        if (pageNo > lastPage) pageNo = lastPage;

        DataTable page = full.Clone();
        int first = (pageNo - 1) * pageSize;

        for (int i = first; i < first + pageSize && i < totalRows; i++)
            page.ImportRow(full.Rows[i]);

        rs = new DataSet();
        rs.Tables.Add(page);

        return true;
    }

    /// <summary>
    /// Soft delete - sp_tb_member_mst_del sets Del = '1' rather than removing the
    /// row (confirmed by sp_tb_member_mst_search's own "AND a.Del = '0'" filter).
    /// It also calls sp_tb_member_mst_chk internally, which has been reviewed.
    /// </summary>
    public bool DeleteMemberMst()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_mst_del "
                        + "  @MemberID =" + modGeneral.gFixQuotes(MemberID)
                        + ", @CompanyID =" + modGeneral.gFixQuotes(CompanyID);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                MemberID = SafeStr(rs, 0);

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

    /// <summary>
    /// Loads the core member record. NOTE: sp_tb_member_mst_sel actually returns
    /// TWO result sets (member info, then a separate child-detail result set) -
    /// only the first is read here, matching the original VB's LoadMemberMst
    /// (which never touched the second result set either).
    /// </summary>
    public bool LoadMemberMst()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec sp_tb_member_mst_sel "
                          + " @MemberID=" + modGeneral.gFixQuotes(MemberID)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            MemberID = SafeStr(rs, "memberId");
            CompanyID = SafeStr(rs, "CompanyID");
            MemberShipNo = SafeStr(rs, "MemberShipNo");
            MemberName = SafeStr(rs, "MemberName");
            EmailID = SafeStr(rs, "EmailID");
            MemberFatherName = SafeStr(rs, "MemberFatherName");
            MemberFatherID = SafeStr(rs, "FatherMemberID");
            PostalAddress = SafeStr(rs, "PostalAddress");
            Territory = SafeStr(rs, "Territory");
            CellNo = SafeStr(rs, "CellNo");
            CNICNo = SafeStr(rs, "CNICNo");
            BloodGroupID = SafeStr(rs, "BloodGroupID");
            Gender = SafeStr(rs, "Gender");
            Status = SafeStr(rs, "Status");
            FamilyID = SafeStr(rs, "FamilyID");
            Remarks = SafeStr(rs, "Remarks");
            PicPath = SafeStr(rs, "PicPath");
            QRCode = SafeStr(rs, "QRCode");
            DughterOfJamat = SafeStr(rs, "DughterOfJamat");
            Title = SafeStr(rs, "MemberTitle");
            GraveNumber = SafeStr(rs, "GraveNumber");
            MartialStatus = SafeStr(rs, "MaritalStatus");
            FromCountryID = SafeStr(rs, "FromCountryID");
            FromStateID = SafeStr(rs, "FromStateID");
            FromCityID = SafeStr(rs, "FromCityID");
            LivingCountryID = SafeStr(rs, "LivingCountryID");
            LivingStateID = SafeStr(rs, "LivingStateID");
            LivingCityID = SafeStr(rs, "LivingCityID");

            DOB = SafeDate(rs, "DOB");
            MemberShipDt = SafeDate(rs, "MemberShipDt");
            DeathOn = SafeDate(rs, "DeathOn");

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

    /// <summary>
    /// NOTE: @MemberShipNo is accepted by sp_tb_member_mst_ins but NEVER used in
    /// the actual INSERT - the SP always computes its own membership number
    /// internally (family code + next sequence, or a special prefix for the
    /// "DOJ" member type). Whatever is sent here is silently ignored on insert.
    /// The new MemberID (not MemberShipNo) is returned and set here.
    /// </summary>
    public bool InsertMemberMst()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_mst_ins "
                        + "  @MemberShipNo=" + modGeneral.gFixQuotes(MemberShipNo)
                        + ", @MemberName=" + modGeneral.gFixQuotes(MemberName)
                        + ", @MemberFatherName=" + modGeneral.gFixQuotes(MemberFatherName)
                        + ", @PostalAddress=" + modGeneral.gFixQuotes(PostalAddress)
                        + ", @Territory=" + modGeneral.gFixQuotes(Territory)
                        + ", @CellNo=" + modGeneral.gFixQuotes(CellNo)
                        + ", @EmailID=" + modGeneral.gFixQuotes(EmailID)
                        + ", @CNICNo=" + modGeneral.gFixQuotes(CNICNo)
                        + ", @BloodGroupID=" + modGeneral.gFixQuotes(BloodGroupID)
                        + ", @DOB=" + DateLit(DOB)
                        + ", @MemberShipDt=" + DateLit(MemberShipDt)
                        + ", @Gender=" + modGeneral.gFixQuotes(Gender)
                        + ", @Status=" + modGeneral.gFixQuotes(Status)
                        + ", @FamilyID=" + modGeneral.gFixQuotes(FamilyID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @DeathOn=" + DateLit(DeathOn)
                        + ", @Remarks=" + modGeneral.gFixQuotes(Remarks)
                        + ", @DughterofJamat=" + modGeneral.gFixQuotes(DughterOfJamat)
                        + ", @MemberFatherID=" + modGeneral.gFixQuotes(MemberFatherID)
                        + ", @TransDate=" + DateLit(TransDate)
                        + ", @MemberTitle=" + modGeneral.gFixQuotes(Title)
                        + ", @GraveNumber=" + modGeneral.gFixQuotes(GraveNumber)
                        + ", @MaritalStatus=" + modGeneral.gFixQuotes(MartialStatus)
                        + ", @FromCountryID=" + modGeneral.gFixQuotes(FromCountryID)
                        + ", @FromStateID=" + modGeneral.gFixQuotes(FromStateID)
                        + ", @FromCityID=" + modGeneral.gFixQuotes(FromCityID)
                        + ", @LivingCountryID=" + modGeneral.gFixQuotes(LivingCountryID)
                        + ", @LivingStateID=" + modGeneral.gFixQuotes(LivingStateID)
                        + ", @LivingCityID=" + modGeneral.gFixQuotes(LivingCityID);

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no MemberID was returned by the stored procedure.";
                return false;
            }

            MemberID = SafeStr(rs, 0);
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

    public bool InsertTransactionHistory()
    {
        SqlDataReader rs = null;

        try
        {
            string amountValue = string.IsNullOrEmpty(Amount)
                ? "NULL"
                : modGeneral.gFixQuotes(Amount);

            string sSQL = "exec sp_memberTransactionHistorySS_ins "
                        + " @MemberId=" + modGeneral.gFixQuotes(MemberID)
                        + ", @MemberName=" + modGeneral.gFixQuotes(MemberName)
                        + ", @MemberFatherName=" + modGeneral.gFixQuotes(MemberFatherName)
                        + ", @FamilyID=" + modGeneral.gFixQuotes(FamilyID)
                        + ", @Amount=" + amountValue
                        + ", @ScreenShot=" + modGeneral.gFixQuotes(ScreenShot);

            if (!GetData(ref rs, sSQL))
                return false;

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

    public bool LoadTransactionHistory(ref DataSet ds)
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL =
                "exec sp_TransactionHistorySS_sel";

            if (!GetData(ref rs, sSQL))
                return false;

            DataTable dt = new DataTable();
            dt.Load(rs);

            ds.Tables.Add(dt);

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

    public bool InsertNewsLetter()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec sp_tb_NewsLetter_ins "
                        + " @Id=" + modGeneral.gFixQuotes(Id)
                        + ", @MemberId=" + modGeneral.gFixQuotes(MemberID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @TransDate=" + modGeneral.gFixQuotes(TransDate)
                        + ", @UploadDate=" + modGeneral.gFixQuotes(UploadDate)
                        + ", @ExecutionDate=" + modGeneral.gFixQuotes(ExecutionDate)
                        + ", @DocTitle=" + modGeneral.gFixQuotes(DocTitle)
                        + ", @DocPath=" + modGeneral.gFixQuotes(DocPath)
                        + ", @FileExtenstion=" + modGeneral.gFixQuotes(FileExtenstion)
                        + ", @IsBulletNews=" + modGeneral.gFixQuotes(IsBulletNews)
                        + ", @Description=" + modGeneral.gFixQuotes(Description)
                        + ", @PicturePath=" + modGeneral.gFixQuotes(PicturePath);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs != null && rs.Read())
            {
                Id = Convert.ToInt32(rs["Id"]);
            }

            return Id > 0;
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

    public bool UpdateNewsLetterPaths()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL =
                  "exec sp_tb_NewsLetter_update_paths "
                + " @Id=" + modGeneral.gFixQuotes(Id)
                + ", @DocPath=" + modGeneral.gFixQuotes(DocPath)
                + ", @PicturePath=" + modGeneral.gFixQuotes(PicturePath);

            if (!GetData(ref rs, sSQL))
                return false;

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

    public bool DeleteNewsLetter()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec sp_tb_NewsLetter_del "
                        + " @Id=" + modGeneral.gFixQuotes(Id);

            if (!GetData(ref rs, sSQL))
                return false;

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

    public bool LoadNewsLetter(ref DataSet ds)
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec sp_tb_NewsLetter_sel "
                        + " @CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            if (!GetData(ref rs, sSQL))
                return false;

            DataTable dt = new DataTable();
            dt.Load(rs);

            ds.Tables.Add(dt);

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

    public bool DeleteTransactionHistory()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL =
                "exec sp_TransactionHistorySS_del "
                + " @MemberId=" + modGeneral.gFixQuotes(MemberID)
                + ", @ScreenShot=" + modGeneral.gFixQuotes(ScreenShot);

            if (!GetData(ref rs, sSQL))
                return false;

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

    /// <summary>
    /// KNOWN ISSUE (flagged, not fixed here): sp_tb_member_mst_upd unconditionally
    /// sets Del = '0' on every update, which will silently reactivate a
    /// soft-deleted member if this is ever called on one. Not an issue through
    /// this page today since the list/load path only surfaces Del=0 members.
    /// </summary>
    public bool UpdateMemberMst()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_mst_upd "
                        + "  @memberId=" + modGeneral.gFixQuotes(MemberID)
                        + ", @MemberShipNo=" + modGeneral.gFixQuotes(MemberShipNo)
                        + ", @MemberName=" + modGeneral.gFixQuotes(MemberName)
                        + ", @MemberFatherName=" + modGeneral.gFixQuotes(MemberFatherName)
                        + ", @PostalAddress=" + modGeneral.gFixQuotes(PostalAddress)
                        + ", @Territory=" + modGeneral.gFixQuotes(Territory)
                        + ", @CellNo=" + modGeneral.gFixQuotes(CellNo)
                        + ", @EmailID=" + modGeneral.gFixQuotes(EmailID)
                        + ", @CNICNo=" + modGeneral.gFixQuotes(CNICNo)
                        + ", @BloodGroupid=" + modGeneral.gFixQuotes(BloodGroupID)
                        + ", @DOB=" + DateLit(DOB)
                        + ", @MemberShipDt=" + DateLit(MemberShipDt)
                        + ", @Gender=" + modGeneral.gFixQuotes(Gender)
                        + ", @Status=" + modGeneral.gFixQuotes(Status)
                        + ", @FamilyID=" + modGeneral.gFixQuotes(FamilyID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @DeathOn=" + DateLit(DeathOn)
                        + ", @Remarks=" + modGeneral.gFixQuotes(Remarks)
                        + ", @DughterofJamat=" + modGeneral.gFixQuotes(DughterOfJamat)
                        + ", @MemberFatherID=" + modGeneral.gFixQuotes(MemberFatherID)
                        + ", @MemberTitle=" + modGeneral.gFixQuotes(Title)
                        + ", @GraveNumber=" + modGeneral.gFixQuotes(GraveNumber)
                        + ", @MaritalStatus=" + modGeneral.gFixQuotes(MartialStatus)
                        + ", @FromCountryID=" + modGeneral.gFixQuotes(FromCountryID)
                        + ", @FromStateID=" + modGeneral.gFixQuotes(FromStateID)
                        + ", @FromCityID=" + modGeneral.gFixQuotes(FromCityID)
                        + ", @LivingCountryID=" + modGeneral.gFixQuotes(LivingCountryID)
                        + ", @LivingStateID=" + modGeneral.gFixQuotes(LivingStateID)
                        + ", @LivingCityID=" + modGeneral.gFixQuotes(LivingCityID);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                MemberID = SafeStr(rs, 0);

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

    public bool SearchFamilyName(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_family_mst "
                        + " @FamilyID=" + modGeneral.gFixQuotes(FamilyID)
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

    public bool SearchBloodGroup(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_BloodGroup_sel "
                        + " @BloodGroupID=" + modGeneral.gFixQuotes(BloodGroupID)
                        + " ,@BloodGroup=" + modGeneral.gFixQuotes(BloodGroup);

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

    public bool UpdateMemberMstPic()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_mst_upd_pic "
                        + "  @memberId=" + modGeneral.gFixQuotes(MemberID)
                        + ", @PicPath=" + modGeneral.gFixQuotes(PicPath);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                MemberID = SafeStr(rs, 0);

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

    public bool UpdateQRCode()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_mst_upd_qrcode "
                        + "  @memberId=" + modGeneral.gFixQuotes(MemberID)
                        + ", @QRCode=" + modGeneral.gFixQuotes(QRCode);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                MemberID = SafeStr(rs, 0);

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

    /// <summary>
    /// Populates a "member picker" dropdown (used for the wife's own father,
    /// when he's also a registered member). Reuses sp_tb_member_mst_sel, which
    /// already returns a computed MemberWithFamilyName column. Uses this
    /// object's own MemberShipNo/MemberID/CNICNo as optional filters, matching
    /// the original VB (blank by default, so effectively lists everyone).
    /// NOTE: like LoadMemberMst, this SP returns two result sets - only
    /// ds.Tables[0] (the member list) is relevant here.
    /// </summary>
    public bool LoadMemberIDDataSet(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_mst_sel "
                        + " @MemberShipNo=" + modGeneral.gFixQuotes(MemberShipNo)
                        + ", @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @CNICNo=" + modGeneral.gFixQuotes(CNICNo)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID);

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

    public bool LoadMemberDropDown(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_mst_sel_dropdown "
                        + " @MemberShipNo=" + modGeneral.gFixQuotes(MemberShipNo)
                        + ", @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @FamilyId=" + modGeneral.gFixQuotes(FamilyID);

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


    /// <summary>Lists all (non soft-deleted) wife records for a given member.</summary>
    public bool SearchFamilyNameWife(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_wife_det_sel "
                        + " @memberId=" + modGeneral.gFixQuotes(MemberID)
                        + " ,@memberwifeId=" + modGeneral.gFixQuotes(MemberWifeID)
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

    public bool LoadMemberWife()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec sp_tb_member_wife_det_sel "
                          + " @memberwifeId=" + modGeneral.gFixQuotes(MemberWifeID)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            MemberWifeID = SafeStr(rs, "memberwifeId");
            MemberID = SafeStr(rs, "memberId");
            CompanyID = SafeStr(rs, "CompanyID");
            WifeName = SafeStr(rs, "WifeName");
            WifeFatherName = SafeStr(rs, "WifeFatherName");
            WifeCellNo = SafeStr(rs, "CellNo");
            WifeEmailID = SafeStr(rs, "EmailID");
            WifeCNICNo = SafeStr(rs, "CNICNo");
            WifeBloodGroupID = SafeStr(rs, "BloodGroupID");
            WifeGenderID = SafeStr(rs, "Gender");
            WifeFamilyID = SafeStr(rs, "FamilyID");
            GraveNumber = SafeStr(rs, "GraveNumber");
            MartialStatus = SafeStr(rs, "MaritalStatus");
            FatherId = SafeStr(rs, "FatherID");
            IsFatherMember = SafeStr(rs, "IsFatherMember");

            WifeDOB = SafeDate(rs, "DOB");
            WifeDeathOn = SafeDate(rs, "DeathOn");
            MarriageDate = SafeDate(rs, "MarriageDt");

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

    public bool InsertWifeDet()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_wife_det_ins "
                        + "  @WifeName=" + modGeneral.gFixQuotes(WifeName)
                        + ", @WifeFatherName=" + modGeneral.gFixQuotes(WifeFatherName)
                        + ", @CellNo=" + modGeneral.gFixQuotes(WifeCellNo)
                        + ", @EmailID=" + modGeneral.gFixQuotes(WifeEmailID)
                        + ", @CNICNo=" + modGeneral.gFixQuotes(WifeCNICNo)
                        + ", @BloodGroupID=" + modGeneral.gFixQuotes(WifeBloodGroupID)
                        + ", @DOB=" + DateLit(WifeDOB)
                        + ", @Gender=" + modGeneral.gFixQuotes(WifeGenderID)
                        + ", @memberId=" + modGeneral.gFixQuotes(MemberID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @FamilyID=" + modGeneral.gFixQuotes(WifeFamilyID)
                        + ", @DeathOn=" + DateLit(WifeDeathOn)
                        + ", @Del=" + modGeneral.gFixQuotes("0")
                        + ", @MarriageDt=" + DateLit(MarriageDate)
                        + ", @GraveNumber=" + modGeneral.gFixQuotes(GraveNumber)
                        + ", @MaritalStatus=" + modGeneral.gFixQuotes(MartialStatus)
                        + ", @IsFatherMember=" + modGeneral.gFixQuotes(IsFatherMember)
                        + ", @FatherID=" + modGeneral.gFixQuotes(FatherId);

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no MemberWifeID was returned by the stored procedure.";
                return false;
            }

            MemberWifeID = SafeStr(rs, 0);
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

    public bool UpdateWifeDet()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_wife_det_upd "
                        + "  @WifeName=" + modGeneral.gFixQuotes(WifeName)
                        + ", @WifeFatherName=" + modGeneral.gFixQuotes(WifeFatherName)
                        + ", @CellNo=" + modGeneral.gFixQuotes(WifeCellNo)
                        + ", @EmailID=" + modGeneral.gFixQuotes(WifeEmailID)
                        + ", @CNICNo=" + modGeneral.gFixQuotes(WifeCNICNo)
                        + ", @BloodGroupid=" + modGeneral.gFixQuotes(WifeBloodGroupID)
                        + ", @DOB=" + DateLit(WifeDOB)
                        + ", @Gender=" + modGeneral.gFixQuotes(WifeGenderID)
                        + ", @memberwifeId=" + modGeneral.gFixQuotes(MemberWifeID)
                        + ", @memberId=" + modGeneral.gFixQuotes(MemberID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @FamilyID=" + modGeneral.gFixQuotes(WifeFamilyID)
                        + ", @DeathOn=" + DateLit(WifeDeathOn)
                        + ", @MarriageDt=" + DateLit(MarriageDate)
                        + ", @GraveNumber=" + modGeneral.gFixQuotes(GraveNumber)
                        + ", @MaritalStatus=" + modGeneral.gFixQuotes(MartialStatus)
                        + ", @IsFatherMember=" + modGeneral.gFixQuotes(IsFatherMember)
                        + ", @FatherId=" + modGeneral.gFixQuotes(FatherId);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                MemberWifeID = SafeStr(rs, 0);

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

    public bool UpdateMemberWifePic()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_wife_det_upd_pic "
                        + " @memberwifeId=" + modGeneral.gFixQuotes(MemberWifeID)
                        + ", @PicPath=" + modGeneral.gFixQuotes(PicPath);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                MemberWifeID = SafeStr(rs, 0);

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

    /// <summary>
    /// Soft delete (fixed) - sp_tb_member_wife_det_del now sets Del='1' instead
    /// of the original hard DELETE, matching the table's existing Del column.
    /// Uses GetData (not Execute) since the fixed SP now returns a result set.
    /// </summary>
    public bool DeleteMemberWife()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_wife_det_del "
                        + "  @memberwifeId=" + modGeneral.gFixQuotes(MemberWifeID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            if (!GetData(ref rs, sSQL))
                return false;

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

    /// <summary>Lists all children for a given member (core list grid).</summary>
    public bool SearchFamilyChildDet(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_child_det_sel "
                        + " @memberId=" + modGeneral.gFixQuotes(MemberID)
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

    /// <summary>
    /// Lists a member's children who are not yet linked to their own member
    /// record (MemberIDAlot IS NULL) - used for "child, if applicable"
    /// pickers (e.g. on the Loan Approval form).
    /// </summary>
    public bool SearchFamilyChildDetNotMember(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_child_det_sel_notMember "
                        + " @memberId=" + modGeneral.gFixQuotes(MemberID)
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

    /// <summary>
    /// Ported from the old VB.NET clsmembers.LoadMembers - the member list with dues for the
    /// "Members Dues Detail" report. DuesPosition: "" = all (sp_tb_member_mst_sel),
    /// "1" = dues equal to 0 (_rpt), "2" = dues greater than 0 (_rpt1), "3" = dues less than 0 (_rpt2).
    /// </summary>
    public string DuesPosition { get; set; }

    public bool LoadMembers(ref DataSet rs)
    {
        try
        {
            string sp;

            switch (DuesPosition ?? "")
            {
                case "1": sp = "sp_tb_member_mst_sel_rpt"; break;
                case "2": sp = "sp_tb_member_mst_sel_rpt1"; break;
                case "3": sp = "sp_tb_member_mst_sel_rpt2"; break;
                default: sp = "sp_tb_member_mst_sel"; break;
            }

            string sSQL = "exec " + sp
                        + " @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + " ,@FamilyID=" + modGeneral.gFixQuotes(FamilyID)
                        + " ,@BloodGroupID=" + modGeneral.gFixQuotes(BloodGroupID)
                        + " ,@ActiveInActive=" + modGeneral.gFixQuotes(Status)
                        + " ,@DaughterOfJammat=" + modGeneral.gFixQuotes(DughterOfJamat)
                        + " ,@DuesPosition=" + modGeneral.gFixQuotes(DuesPosition)
                        + " ,@MaritalStatus=" + modGeneral.gFixQuotes(MartialStatus)
                        + " ,@TransType=" + modGeneral.gFixQuotes(TransType);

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

    /// <summary>
    /// Ported from the old VB.NET clsmembers.LoadMembersChild - the
    /// "Over 18 Children" report. Set Age="18" + Gender="0" (male) +
    /// ChildNotMember="True" for children eligible to become their own
    /// member record; FamilyID/BloodGroupID/Status/TransType are optional
    /// narrowing filters the SP also accepts.
    /// </summary>
    public bool LoadMembersChild(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_child_det_sel_rpt "
                        + " @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + " ,@FamilyID=" + modGeneral.gFixQuotes(FamilyID)
                        + " ,@BloodGroupID=" + modGeneral.gFixQuotes(BloodGroupID)
                        + " ,@ActiveInActive=" + modGeneral.gFixQuotes(Status)
                        + " ,@Gender=" + modGeneral.gFixQuotes(Gender)
                        + " ,@Age18=" + modGeneral.gFixQuotes(Age)
                        + " ,@ChildNotMember=" + modGeneral.gFixQuotes(ChildNotMember)
                        + " ,@TransType=" + modGeneral.gFixQuotes(TransType);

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

    public bool LoadChildDet()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec sp_tb_member_child_det_sel "
                          + " @memberChildId=" + modGeneral.gFixQuotes(MemberChildID)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            MemberChildID = SafeStr(rs, "memberChildId");
            MemberID = SafeStr(rs, "memberId");
            CompanyID = SafeStr(rs, "CompanyID");
            ChildMemberShipNo = SafeStr(rs, "ChildMemberShipNo");
            ChildName = SafeStr(rs, "ChildName");
            ChildBloodGroupID = SafeStr(rs, "BloodGroupID");
            BFormNo = SafeStr(rs, "BFormNo");
            ChildGender = SafeStr(rs, "Gender");
            MemberWifeID = SafeStr(rs, "memberwifeId");
            MemberIDAlot = SafeStr(rs, "MemberIDAlot");
            MartialStatus = SafeStr(rs, "MaritalStatus");
            GraveNumber = SafeStr(rs, "GraveNumber");
            HusbandId = SafeStr(rs, "HusbandId");
            IsHusbandMember = SafeStr(rs, "IsHusbandMember");

            ChildDOB = SafeDate(rs, "DOB");
            ChildDeathOn = SafeDate(rs, "DeathOn");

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

    public bool InsertChildDet()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_child_det_ins "
                        + "  @ChildMemberShipNo=" + modGeneral.gFixQuotes(ChildMemberShipNo)
                        + ", @ChildName=" + modGeneral.gFixQuotes(ChildName)
                        + ", @Gender=" + modGeneral.gFixQuotes(ChildGender)
                        + ", @DOB=" + DateLit(ChildDOB)
                        + ", @BloodGroupID=" + modGeneral.gFixQuotes(ChildBloodGroupID)
                        + ", @CNICNo=" + modGeneral.gFixQuotes(CNICNo)
                        + ", @BFormNo=" + modGeneral.gFixQuotes(BFormNo)
                        + ", @memberId=" + modGeneral.gFixQuotes(MemberID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @DeathOn=" + DateLit(ChildDeathOn)
                        + ", @memberWifeID=" + modGeneral.gFixQuotes(MemberWifeID)
                        + ", @MemberIDAlot=" + modGeneral.gFixQuotes(MemberIDAlot)
                        + ", @MaritalStatus=" + modGeneral.gFixQuotes(MartialStatus)
                        + ", @GraveNumber=" + modGeneral.gFixQuotes(GraveNumber)
                        + ", @HusbandId=" + modGeneral.gFixQuotes(HusbandId)
                        + ", @IsHusbandMember=" + modGeneral.gFixQuotes(IsHusbandMember);

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no MemberChildID was returned by the stored procedure.";
                return false;
            }

            MemberChildID = SafeStr(rs, 0);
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

    public bool UpdateChildDet()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_child_det_upd "
                        + "  @ChildName=" + modGeneral.gFixQuotes(ChildName)
                        + ", @Gender=" + modGeneral.gFixQuotes(ChildGender)
                        + ", @DOB=" + DateLit(ChildDOB)
                        + ", @BloodGroupID=" + modGeneral.gFixQuotes(ChildBloodGroupID)
                        + ", @CNICNo=" + modGeneral.gFixQuotes(CNICNo)
                        + ", @BFormNo=" + modGeneral.gFixQuotes(BFormNo)
                        + ", @memberChildId=" + modGeneral.gFixQuotes(MemberChildID)
                        + ", @memberId=" + modGeneral.gFixQuotes(MemberID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @DeathOn=" + DateLit(ChildDeathOn)
                        + ", @memberWifeID=" + modGeneral.gFixQuotes(MemberWifeID)
                        + ", @MemberIDAlot=" + modGeneral.gFixQuotes(MemberIDAlot)
                        + ", @MaritalStatus=" + modGeneral.gFixQuotes(MartialStatus)
                        + ", @GraveNumber=" + modGeneral.gFixQuotes(GraveNumber)
                        + ", @HusbandId=" + modGeneral.gFixQuotes(HusbandId)
                        + ", @IsHusbandMember=" + modGeneral.gFixQuotes(IsHusbandMember);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                MemberChildID = SafeStr(rs, 0);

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

    public bool UpdateMemberChildPic()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec sp_tb_member_child_det_upd_pic "
                        + " @memberChildId=" + modGeneral.gFixQuotes(MemberChildID)
                        + ", @PicPath=" + modGeneral.gFixQuotes(PicPath);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                MemberChildID = SafeStr(rs, 0);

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

    /// <summary>
    /// Hard delete - unlike Wife Detail, tb_member_child_det has no Del column
    /// at all (confirmed via its INSERT column list), so there's no soft-delete
    /// infrastructure to convert to here.
    /// </summary>
    public bool DeleteChildDet()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_child_det_del "
                        + "  @memberChildId=" + modGeneral.gFixQuotes(MemberChildID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            if (!GetData(ref rs, sSQL))
                return false;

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

    /// <summary>
    /// Converts an eligible child (male, 18+) into their own member record.
    /// FamilyID/DughterOfJamat/Status/TransDate are inherited from the parent
    /// member, matching the original. Now guarded server-side (sp_tb_member_
    /// child_det_make_member) against converting the same child twice.
    /// </summary>
    public bool MakeMember()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_child_det_make_member "
                        + "  @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @MemberChildId=" + modGeneral.gFixQuotes(MemberChildID)
                        + ", @TransDate=" + DateLit(TransDate)
                        + ", @FamilyID=" + modGeneral.gFixQuotes(FamilyID)
                        + ", @DughterOfJamat=" + modGeneral.gFixQuotes(DughterOfJamat)
                        + ", @Status=" + modGeneral.gFixQuotes(Status)
                        + ", @MaritalStatus=" + modGeneral.gFixQuotes(MartialStatus);

            if (!GetData(ref rs, sSQL))
                return false;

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

    /// <summary>
    /// Links this child record to an existing, already-registered member
    /// (SonMemberShipID) rather than creating a new one. Now validated
    /// server-side (sp_tb_member_child_det_link_member) - existence checks
    /// on both sides plus a check the target member isn't already linked
    /// elsewhere; the original had no validation at all.
    /// </summary>
    public bool LinkMember()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_child_det_link_member "
                        + "  @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @MemberChildId=" + modGeneral.gFixQuotes(MemberChildID)
                        + ", @TransDate=" + DateLit(TransDate)
                        + ", @SonMemberShipID=" + modGeneral.gFixQuotes(SonMemberShipID);

            if (!GetData(ref rs, sSQL))
                return false;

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

    // ---- Family Management ----

    public bool SearchFamilyList(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_family_mst_search "
                        + " @SearchText=" + modGeneral.gFixQuotes(SearchText)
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

    public bool LoadFamily()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec sp_tb_member_family_mst_sel "
                          + " @FamilyID=" + modGeneral.gFixQuotes(FamilyID)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            FamilyID = SafeStr(rs, "FamilyID");
            FamilyName = SafeStr(rs, "FamilyName");
            FamilyCode = SafeStr(rs, "FamilyCode");
            CompanyID = SafeStr(rs, "CompanyID");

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

    /// <summary>
    /// NOTE: @FamilyCode is accepted but never used by sp_tb_member_family_mst_ins
    /// - the code is always auto-generated server-side. Sent here for
    /// completeness/parameter-shape parity only; whatever value is set has no
    /// effect on the inserted row.
    /// </summary>
    public bool InsertFamily()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_family_mst_ins "
                        + " @FamilyName=" + modGeneral.gFixQuotes(FamilyName)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @FamilyCode=" + modGeneral.gFixQuotes(FamilyCode);

            if (!GetData(ref rs, sSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no FamilyID was returned by the stored procedure.";
                return false;
            }

            FamilyID = SafeStr(rs, 0);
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

    public bool UpdateFamily()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_family_mst_upd "
                        + " @FamilyID=" + modGeneral.gFixQuotes(FamilyID)
                        + ", @FamilyName=" + modGeneral.gFixQuotes(FamilyName)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @FamilyCode=" + modGeneral.gFixQuotes(FamilyCode);

            if (!GetData(ref rs, sSQL))
                return false;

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

    /// <summary>
    /// Hard delete. Guarded server-side (sp_tb_member_family_mst_chk) against
    /// deleting a family still referenced by any member.
    /// </summary>
    public bool DeleteFamily()
    {
        // refused when used; otherwise moved to the recycle bin (clsRecycleBin)
        var bin = new clsRecycleBin();
        if (bin.Remove("family", FamilyID)) return true;
        ErrMessage = bin.ErrMessage;
        return false;
    }

    public bool LoadWifeDetDataSet(ref DataSet ds)
    {
        try
        {
            string strSQL = "exec sp_tb_member_wife_det_sel "
                          + " @memberId=" + modGeneral.gFixQuotes(MemberID)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID);
            return GetDataSet(ref ds, strSQL);
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }
    public bool LoadChildDetDataSet(ref DataSet ds)
    {
        try
        {
            string strSQL = "exec sp_tb_member_child_det_sel "
                          + " @memberId=" + modGeneral.gFixQuotes(MemberID)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID);
            return GetDataSet(ref ds, strSQL);
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool LoadProfessionalDetDataSet(ref DataSet ds)
    {
        try
        {
            string strSQL = "exec sp_tb_member_professional_det_sel "
                          + " @MemberID=" + modGeneral.gFixQuotes(MemberID)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID);
            return GetDataSet(ref ds, strSQL);
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool LoadEducationDetDataSet(ref DataSet ds)
    {
        try
        {
            string strSQL = "exec sp_tb_member_edu_det_sel "
                          + " @MemberID=" + modGeneral.gFixQuotes(MemberID)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID);
            return GetDataSet(ref ds, strSQL);
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }


    public bool LoadMembersGraveYardList(ref DataSet ds)
    {
        try
        {
            string strSQL = "exec sp_tb_member_mst_sel_graveyard ";

            return GetDataSet(ref ds, strSQL);
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }
}