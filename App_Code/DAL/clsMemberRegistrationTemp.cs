using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;


/// <summary>
/// Registration-only insert methods, targeting the *_reg stored procedures
/// which write into the staging (_temp) tables rather than the real member
/// tables. Used by RegisterMember.aspx's Step 5 Submit - nothing here should
/// ever be called from anywhere in MemberManage.aspx, which uses the real
/// (non-_reg, non-_temp) insert methods on clsmembers/clsmemberEducationDetail/
/// clsmemberProfessionalDetail instead.
///
/// Property naming follows the same convention already used by clsmembers:
/// Personal-section fields are bare (DOB, CNICNo, GraveNumber...), Wife-
/// section fields are prefixed with "Wife" (WifeDOB, WifeCNICNo...), and
/// Child-section fields are prefixed with "Child" (ChildDOB, ChildCNICNo...)
/// - several names would otherwise collide across sections in one class.
/// </summary>
public class clsMemberRegistrationTemp : cls_Database
{

    private readonly DateTimeFormatInfo InputFormat = new DateTimeFormatInfo();

    // FIX: InputFormat was never given its ShortDatePattern/LongDatePattern,
    // unlike clsmembers' constructor which sets this explicitly. Without it,
    // DateLit() below parses using .NET's generic default date format
    // instead of this project's real dd-MM-yyyy-style convention - which is
    // exactly what made a normal, correctly-typed date throw "String was
    // not recognized as a valid DateTime."
    public clsMemberRegistrationTemp()
    {
        InputFormat.ShortDatePattern = modGeneral.SHORTDATEFORMATDISPLAY;
        InputFormat.LongDatePattern = modGeneral.LONGDATEFORMATDISPLAY;
    }

    public string MemberID { get; set; }
    public string CompanyID { get; set; }

    // ================================================================
    //  PERSONAL INFO  ->  sp_tb_member_mst_ins_reg  ->  tb_member_mst_temp
    // ================================================================

    public string Mode { get; set; }

    public string QRCode { get; set; }
    public string PicPath { get; set; }
    public string MemberShipNo { get; set; }
    public string MemberName { get; set; }
    public string MemberFatherName { get; set; }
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
    public string FamilyCode { get; set; }
    public string FamilyName { get; set; }
    public string DughterOfJamat { get; set; }
    public string MemberFatherID { get; set; }
    public string TransDate { get; set; }
    public string Title { get; set; }
    public string GraveNumber { get; set; }
    public string MartialStatus { get; set; }
    public string FromCountryID { get; set; }
    public string FromCityID { get; set; }

    public string ReferenceID { get; set; }
    public string ReferenceNum { get; set; }

    public string IsExists { get; set; }

    /// <summary>
    /// Inserts a new pending self-registration into tb_member_mst_temp via
    /// sp_tb_member_mst_ins_reg, reads the new MemberID back, then flags the
    /// row as a fresh registration (NewRegisterationFlag = 1). Done as a
    /// separate follow-up UPDATE rather than editing the stored procedure,
    /// since sp_tb_member_mst_ins_reg's INSERT column list doesn't currently
    /// include NewRegisterationFlag.
    /// </summary>
    public bool InsertMemberMstReg()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_mst_temp "
                        + "  @Mode=" + modGeneral.gFixQuotes(Mode)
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
                        + ", @FromCityID=" + modGeneral.gFixQuotes(FromCityID)
                        + ", @ReferenceID=" + modGeneral.gFixQuotes(ReferenceID)
                        + ", @ReferenceNum =" + modGeneral.gFixQuotes(ReferenceNum);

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

    // includePending = false: only real members count (used when approving, because the registration itself is "pending")
    public bool CheckMemberCNIC(bool includePending = true)
    {
        SqlDataReader rs = null;

        try
        {
            string sSQL = "exec sp_tb_member_mst_chk_cnic "
                        + " @CNICNo=" + modGeneral.gFixQuotes(CNICNo)
                        + ", @IncludePending=" + (includePending ? "1" : "0");

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
            {
                return SafeStr(rs, 0) == "1";
            }

            return false;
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

    public bool UpdateMemberMstPicReg()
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

    // ================================================================
    //  WIFE INFO  ->  sp_tb_member_wife_det_ins_reg  ->  tb_member_wife_det_temp
    // ================================================================

    public string WifeName { get; set; }
    public string WifeFatherName { get; set; }
    public string WifeCellNo { get; set; }
    public string WifeEmailID { get; set; }
    public string WifeCNICNo { get; set; }
    public string WifeBloodGroupID { get; set; }
    public string WifeDOB { get; set; }
    public string WifeGenderID { get; set; }
    public string MemberWifeID { get; set; }
    public string WifeFamilyID { get; set; }
    public string WifeDeathOn { get; set; }
    public string MarriageDate { get; set; }
    public string WifeGraveNumber { get; set; }
    public string WifeMartialStatus { get; set; }
    public string WifeEducationID { get; set; }
    public string IsFatherMember { get; set; }
    public string FatherId { get; set; }

    /// <summary>
    /// Inserts one wife record into tb_member_wife_det_temp. MemberID must
    /// already be set (the new registrant's id from InsertMemberMstReg).
    /// </summary>
    public bool InsertWifeDetReg()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_wife_det_temp "
                        + "  @Mode=" + modGeneral.gFixQuotes(Mode)
                        + ",  @WifeName=" + modGeneral.gFixQuotes(WifeName)
                        + ", @WifeFatherName=" + modGeneral.gFixQuotes(WifeFatherName)
                        + ", @CellNo=" + modGeneral.gFixQuotes(WifeCellNo)
                        + ", @EmailID=" + modGeneral.gFixQuotes(WifeEmailID)
                        + ", @CNICNo=" + modGeneral.gFixQuotes(WifeCNICNo)
                        + ", @BloodGroupID=" + modGeneral.gFixQuotes(WifeBloodGroupID)
                        + ", @DOB=" + DateLit(WifeDOB)
                        + ", @memberId=" + modGeneral.gFixQuotes(MemberID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @FamilyID=" + modGeneral.gFixQuotes(WifeFamilyID)
                        + ", @MarriageDt=" + DateLit(MarriageDate)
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

    // ================================================================
    //  CHILD INFO  ->  sp_tb_member_child_det_ins_reg  ->  tb_member_child_det_temp
    // ================================================================

    public string ChildMemberShipNo { get; set; }
    public string ChildName { get; set; }
    public string ChildGender { get; set; }
    public string ChildDOB { get; set; }
    public string ChildBloodGroupID { get; set; }
    public string ChildCNICNo { get; set; }
    public string BFormNo { get; set; }
    public string MemberChildID { get; set; }
    public string ChildDeathOn { get; set; }
    public string MemberIDAlot { get; set; }
    public string ChildMartialStatus { get; set; }
    public string ChildGraveNumber { get; set; }
    public string ChildEducationID { get; set; }
    public string HusbandId { get; set; }
    public string IsHusbandMember { get; set; }

    /// <summary>
    /// Inserts one child record into tb_member_child_det_temp. MemberID must
    /// already be set. MemberWifeID (the mother) is optional per-record - set
    /// it before calling if this child's mother has already been inserted.
    /// </summary>
    public bool InsertChildDetReg()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_child_det_temp "
                        + "  @Mode=" + modGeneral.gFixQuotes(Mode)
                        + ", @ChildName=" + modGeneral.gFixQuotes(ChildName)
                        + ", @Gender=" + modGeneral.gFixQuotes(ChildGender)
                        + ", @DOB=" + DateLit(ChildDOB)
                        + ", @BloodGroupID=" + modGeneral.gFixQuotes(ChildBloodGroupID)
                        + ", @BFormNo=" + modGeneral.gFixQuotes(BFormNo)
                        + ", @memberId=" + modGeneral.gFixQuotes(MemberID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @memberWifeID=" + modGeneral.gFixQuotes(MemberWifeID)
                        + ", @MemberIDAlot=" + modGeneral.gFixQuotes(MemberIDAlot)
                        + ", @EducationID=" + modGeneral.gFixQuotes(ChildEducationID);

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

    // ================================================================
    //  EDUCATION INFO  ->  sp_tb_member_edu_det_ins_reg  ->  tb_member_edu_det_temp
    // ================================================================

    public string MemberEduID { get; set; }
    public string AcademicYear { get; set; }
    public string HighestQualificationID { get; set; }
    public string AreaofSpecializationID { get; set; }
    public string Institute { get; set; }
    public string DegreeTitle { get; set; }
    public string DegreeComplete { get; set; }
    public string DegreeCompleteInYear { get; set; }
    public string TotalMarks { get; set; }
    public string ObtainMarks { get; set; }
    public string Percentage { get; set; }
    public string Description { get; set; }

    /// <summary>
    /// Inserts one education record into tb_member_edu_det_temp. MemberID
    /// must already be set - MemberWifeID/MemberChildId are optional and
    /// only apply if this specific education record belongs to a wife/child
    /// rather than the primary registrant.
    /// </summary>
    public bool InsertEducationDetReg()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_edu_det_temp "
                         + "  @Mode=" + modGeneral.gFixQuotes(Mode)
                        + ",  @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @MemberWifeID=" + modGeneral.gFixQuotes(MemberWifeID)
                        + ", @MemberChildId=" + modGeneral.gFixQuotes(MemberChildID)
                        + ", @HighestQualificationID=" + modGeneral.gFixQuotes(HighestQualificationID)
                        + ", @AreaofSpecializationID=" + modGeneral.gFixQuotes(AreaofSpecializationID)
            +", @DegreeTitle=" + modGeneral.gFixQuotes(DegreeTitle)
            +", @DegreeCompleteInYear=" + modGeneral.gFixQuotes(DegreeCompleteInYear)
            +", @Description=" + modGeneral.gFixQuotes(Description);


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

    // ================================================================
    //  PROFESSIONAL INFO  ->  sp_tb_member_professional_det_ins_reg
    //  ->  tb_member_professional_det_temp
    // ================================================================

    public string MemberProID { get; set; }
    public string CurrentProfession { get; set; }
    public string CompanyName { get; set; }
    public string CurrentPosition { get; set; }
    public string ProfessionalExperience { get; set; }
    public string EmployeeUnEmployeed { get; set; }

    /// <summary>
    /// Inserts one professional record into tb_member_professional_det_temp.
    /// MemberID must already be set - MemberWifeID/MemberChildID are
    /// optional, same as InsertEducationDetReg above.
    /// </summary>
    public bool InsertProfessionalDetReg()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_professional_det_temp "
                        + "  @Mode=" + modGeneral.gFixQuotes(Mode)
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


    public bool LoadPendingRegistrations(ref DataSet ds)
    {
        try
        {
            string sSQL = "SELECT memberId, MemberTitle, MemberName, EmailID, CNICNo, PicPath, FamilyID "
                        + "FROM tb_member_mst_temp "
                        + "WHERE NewRegisterationFlag = 1 AND CompanyID = " + modGeneral.gFixQuotes(CompanyID) + " "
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

    public bool LoadPendingRegistrationBasicInfo()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "SELECT MemberTitle, MemberName, EmailID FROM tb_member_mst_temp WHERE memberId = " + modGeneral.gFixQuotes(MemberID);
            if (!GetData(ref rs, sSQL))
                return false;
            if (!rs.Read())
            {
                ErrMessage = "Registration record not found.";
                return false;
            }
            Title = SafeStr(rs, 0);
            MemberName = SafeStr(rs, 1);
            EmailID = SafeStr(rs, 2);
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
            FromCityID = SafeStr(rs, "FromCityID");
            DOB = SafeDate(rs, "DOB");
            MemberShipDt = SafeDate(rs, "MemberShipDt");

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
            MemberChildID = SafeStr(rs, "MemberChildID");
            HighestQualificationID = SafeStr(rs, "HighestQualificationID");
            AreaofSpecializationID = SafeStr(rs, "AreaofSpecializationID");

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


    public bool ApproveRegistration()
    {
        SqlDataReader rs = null;

        try
        {
            // one CNIC = one membership: a registration whose CNIC already belongs to a (not deleted) member cannot be approved
            if (CheckMemberCNIC(false))
            {
                ErrMessage = "This CNIC already has a membership. One CNIC can have only one membership.";
                return false;
            }

            string sSQL =
                "exec sp_tb_member_mst_temp_approve " +
                 "@CNICNo=" + modGeneral.gFixQuotes(CNICNo);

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

    public bool DeletePendingRegistration()
    {
        try
        {
            // Order matters: child-referencing tables first, mst_temp last,
            // since wife/child reference memberId which lives on mst_temp.
            string sSQL = "DELETE FROM tb_member_edu_det_temp WHERE memberId = " + modGeneral.gFixQuotes(MemberID) + "; "
                        + "DELETE FROM tb_member_professional_det_temp WHERE memberId = " + modGeneral.gFixQuotes(MemberID) + "; "
                        + "DELETE FROM tb_member_child_det_temp WHERE memberId = " + modGeneral.gFixQuotes(MemberID) + "; "
                        + "DELETE FROM tb_member_wife_det_temp WHERE memberId = " + modGeneral.gFixQuotes(MemberID) + "; "
                        + "DELETE FROM tb_member_mst_temp WHERE memberId = " + modGeneral.gFixQuotes(MemberID);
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

    // ---- Shared helpers ----

    private string DateLit(string dateStr)
    {
        if (string.IsNullOrEmpty(dateStr))
            return "NULL";

        DateTime dt = DateTime.Parse(dateStr, InputFormat);
        return modGeneral.gFixQuotes(dt.ToString(modGeneral.SQLLONGDATEFORMAT));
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

}