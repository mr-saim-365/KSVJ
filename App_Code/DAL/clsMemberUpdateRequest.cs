using System;
using System.Data.SqlClient;
using System.Globalization;
using System.Data;
// =================================================================
//  clsMemberUpdateRequest - member self-service update workflow.
//
//  Step 1 only, per current direction: on Dashboard load, if the
//  logged-in session is member-scoped, snapshot their current real
//  data into the _temp tables (sp_tb_member_mst_ins_temp cascades
//  into Wife/Child/Living/Professional/Education _temp tables
//  automatically - one call covers all five). The proc itself
//  no-ops if a snapshot already exists for this member, so calling
//  it on every dashboard visit is safe and cheap.
// =================================================================
public class clsMemberUpdateRequest : cls_Database
{
    private readonly DateTimeFormatInfo InputFormat = new DateTimeFormatInfo();
    public string CompanyID { get; set; }
    public string MemberID { get; set; }
    public string SearchText { get; set; }
    public string TopN { get; set; } = "200";

    public string Mode { get; set; }
    public string MemberShipNo { get; set; }
    public string MemberName { get; set; }
    public string MemberFatherName { get; set; }
    public string MemberFatherID { get; set; }
    public string PostalAddress { get; set; }
    public string CellNo { get; set; }
    public string EmailID { get; set; }
    public string CNICNo { get; set; }
    public string BloodGroupID { get; set; }
    public string BloodGroup { get; set; }
    public string DOB { get; set; }
    public string MemberShipDt { get; set; }
    public string Gender { get; set; }
    public string Status { get; set; }
    public string FamilyID { get; set; }
    public string PicPath { get; set; }
    public string QRCode { get; set; }
    public string DughterOfJamat { get; set; }
    public string TransDate { get; set; }
    public string Title { get; set; }
    public string MartialStatus { get; set; }
    public string FromCountryID { get; set; }
    public string FromStateID { get; set; }
    public string FromCityID { get; set; }

    public string IsUpdatedFlag { get; set; }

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

    public string WifeGraveNumber { get; set; }
    public string WifeMartialStatus { get; set; }
    public string WifeEducationID { get; set; }


    // Child Detail fields
    public string MemberChildID { get; set; }
    public string ChildMemberShipNo { get; set; }
    public string ChildName { get; set; }
    public string ChildBloodGroupID { get; set; }
    public string BFormNo { get; set; }
    public string ChildDOB { get; set; }
    public string ChildGender { get; set; }
    public string MemberIDAlot { get; set; }
    public string HusbandId { get; set; }
    public string IsHusbandMember { get; set; }
    public string SonMemberShipID { get; set; }

    public string ChildCNICNo { get; set; }
    public string ChildMartialStatus { get; set; }
    public string ChildEducationID { get; set; }


    // Family Management fields
    public string FamilyCode { get; set; }
    public string FamilyName { get; set; }


    //Professional Details
    public string MemberProID { get; set; }

    public string CurrentProfession { get; set; }
    public string CompanyName { get; set; }
    public string CurrentPosition { get; set; }
    public string ProfessionalExperience { get; set; }
    public string EmployeeUnEmployeed { get; set; }

    //Member Edu Details
    public string MemberEduID { get; set; }
    public string MemberChildId { get; set; }
    public string HighestQualificationID { get; set; }
    public string AreaofSpecializationID { get; set; }
    public string DegreeTitle { get; set; }
    public string DegreeCompleteInYear { get; set; }
    public string Description { get; set; }


    public clsMemberUpdateRequest()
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


    private string DateLit(string dateStr)
    {
        if (string.IsNullOrEmpty(dateStr))
            return "NULL";

        DateTime dt = DateTime.Parse(dateStr, InputFormat);
        return modGeneral.gFixQuotes(dt.ToString(modGeneral.SQLLONGDATEFORMAT));
    }

    /// <summary>
    /// Ensures a _temp snapshot exists for this member (across all five
    /// related tables). Safe to call every time - the SP itself checks
    /// for an existing row and returns immediately if one is already there.
    /// </summary>
    public bool EnsureSnapshotExists()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_mst_temp" +
                 " @Mode=" + modGeneral.gFixQuotes(Mode)
                 + ", @MemberID=" + modGeneral.gFixQuotes(MemberID);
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

    public bool InsertMemberMstReq()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_mst_temp "
                        + " @Mode=" + modGeneral.gFixQuotes(Mode)
                        + ",  @MemberShipNo=" + modGeneral.gFixQuotes(MemberShipNo)
                        + ", @MemberName=" + modGeneral.gFixQuotes(MemberName)
                        + ", @MemberFatherName=" + modGeneral.gFixQuotes(MemberFatherName)
                        + ", @PostalAddress=" + modGeneral.gFixQuotes(PostalAddress)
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
                        + ", @DughterofJamat=" + modGeneral.gFixQuotes(DughterOfJamat)
                        + ", @MemberFatherID=" + modGeneral.gFixQuotes(MemberFatherID)
                        + ", @TransDate=" + DateLit(TransDate)
                        + ", @MemberTitle=" + modGeneral.gFixQuotes(Title)
                        + ", @MaritalStatus=" + modGeneral.gFixQuotes(MartialStatus)
                        + ", @FromCountryID=" + modGeneral.gFixQuotes(FromCountryID)
                        + ", @FromCityID=" + modGeneral.gFixQuotes(FromCityID);

            if (!GetData(ref rs, sSQL))
                return false;
            if (!rs.Read())
            {
                ErrMessage = "Insert succeeded but no MemberID was returned by the stored procedure.";
                return false;
            }
            MemberID = SafeStr(rs, 0);
            // NewRegisterationFlag is now set directly by sp_tb_member_mst_ins_reg's
            // own INSERT statement (Option 1) - no follow-up UPDATE needed.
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



    public bool UpdateMemberMstReq()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_mst_temp "
                          + " @Mode=" + modGeneral.gFixQuotes(Mode)
                        + ",  @memberId=" + modGeneral.gFixQuotes(MemberID)
                        + ", @MemberShipNo=" + modGeneral.gFixQuotes(MemberShipNo)
                        + ", @MemberName=" + modGeneral.gFixQuotes(MemberName)
                        + ", @MemberFatherName=" + modGeneral.gFixQuotes(MemberFatherName)
                        + ", @PostalAddress=" + modGeneral.gFixQuotes(PostalAddress)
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
                        + ", @DughterofJamat=" + modGeneral.gFixQuotes(DughterOfJamat)
                        + ", @MemberFatherID=" + modGeneral.gFixQuotes(MemberFatherID)
                        + ", @MemberTitle=" + modGeneral.gFixQuotes(Title)
                        + ", @MaritalStatus=" + modGeneral.gFixQuotes(MartialStatus)
                        + ", @FromCountryID=" + modGeneral.gFixQuotes(FromCountryID)
                        + ", @FromCityID=" + modGeneral.gFixQuotes(FromCityID);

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

    public bool UpdateFlagColumn()
    {
        SqlDataReader rs = null;
        try
        {
      
            string sSQL = "UPDATE tb_member_mst_temp "
                        + "SET IsUpdatedFlag = " + modGeneral.gFixQuotes(IsUpdatedFlag) + " "
                        + "WHERE MemberID = " + modGeneral.gFixQuotes(MemberID);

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


    public bool UpdateMemberMstPicReq()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_mst_upd_pic_data "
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

    public bool DeleteMemberMst()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec sp_tb_member_mst_temp " +
                          " @MemberID = " + modGeneral.gFixQuotes(MemberID)
                           + ", @Mode= " + modGeneral.gFixQuotes(Mode);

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
    public bool InsertWifeDetReq()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_wife_det_temp "
                        + " @Mode=" + modGeneral.gFixQuotes(Mode)
                        + ",  @WifeName=" + modGeneral.gFixQuotes(WifeName)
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
                        + ", @MarriageDt=" + DateLit(MarriageDate)
                        + ", @GraveNumber=" + modGeneral.gFixQuotes(WifeGraveNumber)
                        + ", @MaritalStatus=" + modGeneral.gFixQuotes(WifeMartialStatus)
                        + ", @EducationID=" + modGeneral.gFixQuotes(WifeEducationID)
                        + ", @IsFatherMember=" + modGeneral.gFixQuotes(IsFatherMember)
                        + ", @FatherID=" + modGeneral.gFixQuotes(FatherId);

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


    public bool UpdateWifeDet()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_wife_det_temp "
                         + " @Mode=" + modGeneral.gFixQuotes(Mode)
                        + ",  @WifeName=" + modGeneral.gFixQuotes(WifeName)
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
            string sSQL = "exec sp_tb_member_wife_det_upd_pic_temp "
                        + " @memberWifeId=" + modGeneral.gFixQuotes(MemberWifeID)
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
    public bool DeleteMemberWifeDet()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec sp_tb_member_wife_det_temp " +
                          " @MemberWifeID = " + modGeneral.gFixQuotes(MemberWifeID)
                            + ", @Mode= " + modGeneral.gFixQuotes(Mode);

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

    public bool InsertChildDetReq()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_child_det_temp "
                         + " @Mode=" + modGeneral.gFixQuotes(Mode)
                        + ", @ChildMemberShipNo=" + modGeneral.gFixQuotes(ChildMemberShipNo)
                        + ", @ChildName=" + modGeneral.gFixQuotes(ChildName)
                        + ", @Gender=" + modGeneral.gFixQuotes(ChildGender)
                        + ", @DOB=" + DateLit(ChildDOB)
                        + ", @BloodGroupID=" + modGeneral.gFixQuotes(ChildBloodGroupID)
                        + ", @CNICNo=" + modGeneral.gFixQuotes(ChildCNICNo)
                        + ", @BFormNo=" + modGeneral.gFixQuotes(BFormNo)
                        + ", @memberId=" + modGeneral.gFixQuotes(MemberID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @memberWifeID=" + modGeneral.gFixQuotes(MemberWifeID)
                        + ", @MemberIDAlot=" + modGeneral.gFixQuotes(MemberIDAlot)
                        + ", @MaritalStatus=" + modGeneral.gFixQuotes(ChildMartialStatus)
                        + ", @EducationID=" + modGeneral.gFixQuotes(ChildEducationID)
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

    public bool UpdateChildDet()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_child_det_temp "
                        + " @Mode=" + modGeneral.gFixQuotes(Mode)
                        + ",  @ChildName=" + modGeneral.gFixQuotes(ChildName)
                        + ", @Gender=" + modGeneral.gFixQuotes(ChildGender)
                        + ", @DOB=" + DateLit(ChildDOB)
                        + ", @BloodGroupID=" + modGeneral.gFixQuotes(ChildBloodGroupID)
                        + ", @CNICNo=" + modGeneral.gFixQuotes(CNICNo)
                        + ", @BFormNo=" + modGeneral.gFixQuotes(BFormNo)
                        + ", @memberChildId=" + modGeneral.gFixQuotes(MemberChildID)
                        + ", @memberId=" + modGeneral.gFixQuotes(MemberID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @memberWifeID=" + modGeneral.gFixQuotes(MemberWifeID)
                        + ", @MemberIDAlot=" + modGeneral.gFixQuotes(MemberIDAlot)
                        + ", @MaritalStatus=" + modGeneral.gFixQuotes(MartialStatus)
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
            string sSQL = "exec sp_tb_member_child_det_upd_pic_temp "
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

    public bool DeleteMemberChildDet()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec sp_tb_member_child_det_temp " +
                          " @memberChildId = " + modGeneral.gFixQuotes(MemberChildID) 
                            + ", @Mode= " + modGeneral.gFixQuotes(Mode);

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
    public bool InsertEducationDetReq()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_edu_det_temp "
                        + " @Mode=" + modGeneral.gFixQuotes(Mode)
                        + ",  @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @MemberWifeID=" + modGeneral.gFixQuotes(MemberWifeID)
                        + ", @MemberChildId=" + modGeneral.gFixQuotes(MemberChildID)
                        + ", @HighestQualificationID=" + modGeneral.gFixQuotes(HighestQualificationID)
                        + ", @AreaofSpecializationID=" + modGeneral.gFixQuotes(AreaofSpecializationID)
                        + ", @DegreeTitle=" + modGeneral.gFixQuotes(DegreeTitle)
                        + ", @DegreeCompleteInYear=" + modGeneral.gFixQuotes(DegreeCompleteInYear)
                        + ", @Description=" + modGeneral.gFixQuotes(Description);

            if (!GetData(ref rs, sSQL))
                return false;
            if (rs.Read())
                MemberEduID = SafeStr(rs, 0);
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

    public bool UpdateMemberEducationDet()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_edu_det_temp "
                         + " @Mode=" + modGeneral.gFixQuotes(Mode)
                        + ", @MemberEduID=" + modGeneral.gFixQuotes(MemberEduID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @MemberWifeID=" + modGeneral.gFixQuotes(MemberWifeID)
                        + ", @MemberChildId=" + modGeneral.gFixQuotes(MemberChildId)
                        + ", @HighestQualificationID=" + modGeneral.gFixQuotes(HighestQualificationID)
                        + ", @AreaofSpecializationID=" + modGeneral.gFixQuotes(AreaofSpecializationID)
                        + ", @DegreeTitle=" + modGeneral.gFixQuotes(DegreeTitle)
                        + ", @DegreeCompleteInYear=" + modGeneral.gFixQuotes(DegreeCompleteInYear)
                        + ", @Description=" + modGeneral.gFixQuotes(Description);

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

    public bool DeleteMemberEducationDet()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_edu_det_temp " 
                  + " @Mode= " + modGeneral.gFixQuotes(Mode)
                  + ", @MemberEduID = " + modGeneral.gFixQuotes(MemberEduID);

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

    public bool InsertProfessionalDetReq()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_professional_det_temp "
                        + " @Mode=" + modGeneral.gFixQuotes(Mode)
                        + ",  @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @MemberWifeID=" + modGeneral.gFixQuotes(MemberWifeID)
                        + ", @MemberChildID=" + modGeneral.gFixQuotes(MemberChildID)
                        + ", @CurrentProfession=" + modGeneral.gFixQuotes(CurrentProfession)
                        + ", @CompanyName=" + modGeneral.gFixQuotes(CompanyName)
                        + ", @CurrentPosition=" + modGeneral.gFixQuotes(CurrentPosition)
                        + ", @ProfessionalExperience=" + modGeneral.gFixQuotes(ProfessionalExperience)
                        + ", @EmployeeUnEmployeed=" + modGeneral.gFixQuotes(EmployeeUnEmployeed);

            if (!GetData(ref rs, sSQL))
                return false;
            if (rs.Read())
                MemberProID = SafeStr(rs, 0);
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

    public bool UpdateMemberProfessionalDet()
    {
        SqlDataReader rs = null;
        try
        {
            // FIX: original had a stray leading comma right after the
            // procedure name (syntax error) - removed here.
            string sSQL = "exec sp_tb_member_professional_det_temp "
                        + " @Mode=" + modGeneral.gFixQuotes(Mode)
                        + ", @MemberProID=" + modGeneral.gFixQuotes(MemberProID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @MemberWifeID=" + modGeneral.gFixQuotes(MemberWifeID)
                        + ", @MemberChildID=" + modGeneral.gFixQuotes(MemberChildID)
                        + ", @CurrentProfession=" + modGeneral.gFixQuotes(CurrentProfession)
                        + ", @CompanyName=" + modGeneral.gFixQuotes(CompanyName)
                        + ", @CurrentPosition=" + modGeneral.gFixQuotes(CurrentPosition)
                        + ", @ProfessionalExperience=" + modGeneral.gFixQuotes(ProfessionalExperience)
                        + ", @EmployeeUnEmployeed=" + modGeneral.gFixQuotes(EmployeeUnEmployeed);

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

    public bool DeleteMemberProfessionalDet()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec sp_tb_member_professional_det_temp "
                + " @Mode= " + modGeneral.gFixQuotes(Mode)
            + ", @MemberProID= " + modGeneral.gFixQuotes(MemberProID);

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

    public bool LoadMemberMst()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec sp_tb_member_mst_temp_sel "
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
            CellNo = SafeStr(rs, "CellNo");
            CNICNo = SafeStr(rs, "CNICNo");
            BloodGroupID = SafeStr(rs, "BloodGroupID");
            Gender = SafeStr(rs, "Gender");
            Status = SafeStr(rs, "Status");
            FamilyID = SafeStr(rs, "FamilyID");
            PicPath = SafeStr(rs, "PicPath");
            QRCode = SafeStr(rs, "QRCode");
            DughterOfJamat = SafeStr(rs, "DughterOfJamat");
            Title = SafeStr(rs, "MemberTitle");
            MartialStatus = SafeStr(rs, "MaritalStatus");
            FromCountryID = SafeStr(rs, "FromCountryID");
            FromStateID = SafeStr(rs, "FromStateID");
            FromCityID = SafeStr(rs, "FromCityID");
            DOB = SafeDate(rs, "DOB");
            MemberShipDt = SafeDate(rs, "MemberShipDt");
            IsUpdatedFlag = SafeStr(rs, "IsUpdatedFlag");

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


    public bool LoadMemberWife()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec sp_tb_member_wife_det_temp_sel "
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

    public bool LoadChildDet()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec sp_tb_member_child_det_temp_sel "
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
            HusbandId = SafeStr(rs, "HusbandId");
            IsHusbandMember = SafeStr(rs, "IsHusbandMember");
            ChildDOB = SafeDate(rs, "DOB");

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

    public bool LoadMemberProfessionalDet()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec sp_tb_member_professional_det_temp_sel "
                          + " @MemberID=" + modGeneral.gFixQuotes(MemberID)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                          + ", @MemberProID=" + modGeneral.gFixQuotes(MemberProID);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            MemberProID = SafeStr(rs, "MemberProID");
            CompanyID = SafeStr(rs, "CompanyID");
            MemberID = SafeStr(rs, "MemberID");
            MemberWifeID = SafeStr(rs, "MemberWifeID");
            MemberChildID = SafeStr(rs, "MemberChildID");
            CurrentProfession = SafeStr(rs, "CurrentProfession");
            CompanyName = SafeStr(rs, "CompanyName");
            CurrentPosition = SafeStr(rs, "CurrentPosition");
            ProfessionalExperience = SafeStr(rs, "ProfessionalExperience");
            EmployeeUnEmployeed = SafeStr(rs, "EmployeeUnEmployeed");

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

    public bool LoadMemberEducationDet()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec sp_tb_member_edu_det_temp_sel "
                          + " @MemberID=" + modGeneral.gFixQuotes(MemberID)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                          + ", @MemberEduID=" + modGeneral.gFixQuotes(MemberEduID);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            MemberEduID = SafeStr(rs, "MemberEduID");
            CompanyID = SafeStr(rs, "CompanyID");
            MemberID = SafeStr(rs, "MemberID");
            MemberWifeID = SafeStr(rs, "MemberWifeID");
            MemberChildId = SafeStr(rs, "MemberChildId");
            HighestQualificationID = SafeStr(rs, "HighestQualificationID");
            AreaofSpecializationID = SafeStr(rs, "AreaofSpecializationID");
            DegreeTitle = SafeStr(rs, "DegreeTitle");
            DegreeCompleteInYear = SafeStr(rs, "DegreeCompleteInYear");
            Description = SafeStr(rs, "Description");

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

    public bool LoadWifeDetDataSet(ref DataSet ds)
    {
        try
        {
            string strSQL = "exec sp_tb_member_wife_det_temp_sel "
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
            string strSQL = "exec sp_tb_member_child_det_temp_sel "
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
            string strSQL = "exec sp_tb_member_professional_det_temp_sel "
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
            string strSQL = "exec sp_tb_member_edu_det_temp_sel "
                          + " @MemberID=" + modGeneral.gFixQuotes(MemberID)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID);
            return GetDataSet(ref ds, strSQL);
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }


    public bool LoadUpdateRequests(ref DataSet ds)
    {
        try
        {
            string sSQL = "SELECT memberId, MemberTitle, MemberName, MemberShipNo, CNICNo, PicPath, FamilyID "
                        + "FROM tb_member_mst_temp "
                        + "WHERE IsUpdatedFlag = 1 AND CompanyID = " + modGeneral.gFixQuotes(CompanyID) + " "
                        + "ORDER BY memberId DESC";
            return GetDataSet(ref ds, sSQL);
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


    public bool UploadReq()
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL =
                "exec sp_tb_member_mst_temp_upload " +
                "@MemberID=" + modGeneral.gFixQuotes(MemberID);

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

    public bool RunCountQuery(string sql, ref DataSet ds)
    {
        try { return GetDataSet(ref ds, sql); }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }

    //public bool LoadUpdateRequestsBasicInfo()
    //{
    //    SqlDataReader rs = null;
    //    try
    //    {
    //        string sSQL = "SELECT MemberTitle, MemberName, EmailID FROM tb_member_mst_temp WHERE memberId = " + modGeneral.gFixQuotes(MemberID);
    //        if (!GetData(ref rs, sSQL))
    //            return false;
    //        if (!rs.Read())
    //        {
    //            ErrMessage = "Registration record not found.";
    //            return false;
    //        }
    //        Title = SafeStr(rs, 0);
    //        MemberName = SafeStr(rs, 1);
    //        EmailID = SafeStr(rs, 2);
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
}
