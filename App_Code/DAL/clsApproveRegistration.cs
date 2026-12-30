using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web;
using System.Data;
/// <summary>
/// Summary description for clsApproveRegistration
/// </summary>
public class clsApproveRegistration : cls_Database
{

    private readonly DateTimeFormatInfo InputFormat = new DateTimeFormatInfo();

    
    public string Mode { get; set; }
    public string CompanyID { get; set; }
    public string MemberID { get; set; }
    public string SearchText { get; set; }
    public string TopN { get; set; } = "200";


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
    public string DeathOn { get; set; }
    public string PicPath { get; set; }
    public string QRCode { get; set; }
    public string DughterOfJamat { get; set; }
    public string TransDate { get; set; }
    public string Title { get; set; }
    public string MartialStatus { get; set; }
    public string FromCountryID { get; set; }
    public string FromCityID { get; set; }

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


    public clsApproveRegistration() 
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
            MemberChildId = SafeStr(rs, "MemberChildId");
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

}