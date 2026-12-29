using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

// =================================================================
//  clsmemberSurveyAndContact
//  Converted from VB. For the core Member form, only LoadCountry/
//  LoadState/LoadCity have current callers (From-Country/State/City
//  dropdowns). The survey/education-HQ methods are converted as
//  requested but have no current caller and their stored procedures
//  have not been reviewed - same caveat as clsmembers/clsmemberFeeDetail.
//  Three large commented-out, never-executed method bodies from the
//  original VB (LoadMemberSurvey, LoadMemberMstMemberID,
//  memberWithFamilyName) were dropped entirely - pure dead code.
// =================================================================
public class clsmemberSurveyAndContact : cls_Database
{
    private readonly DateTimeFormatInfo InputFormat = new DateTimeFormatInfo();

    public string ContactUsId { get; set; }
    public string Name { get; set; }
    public string FamilyName { get; set; }
    public string CNICNo { get; set; }
    public string EmailID { get; set; }
    public string ContactNo { get; set; }
    public string Message { get; set; }
    public string ContactDate { get; set; }
    public string ReadUnRead { get; set; }
    public string EductionSurveyID { get; set; }
    public string SurveyDate { get; set; }
    public string MemberID { get; set; }
    public string MemberChildID { get; set; }
    public string FromCountry { get; set; }
    public string FromState { get; set; }
    public string FromCity { get; set; }
    public string LivingCountry { get; set; }
    public string LivingState { get; set; }
    public string LivingCity { get; set; }
    public string PostalAddress { get; set; }
    public string HighestQualification { get; set; }
    public string AreaofSpecialization { get; set; }
    public string Institute { get; set; }
    public string DegreeTitle { get; set; }
    public string Percentage { get; set; }
    public string CurrentProfession { get; set; }
    public string CompanyName { get; set; }
    public string CurrentPosition { get; set; }
    public string ProfessionalExperience { get; set; }
    public string Scholarship { get; set; }
    public string Volunteer { get; set; }
    public string Suggestions { get; set; }
    public string SurveyedBy { get; set; }
    public string MemberWifeID { get; set; }
    public string Locked { get; set; }
    public string Gender { get; set; }
    public string DOB { get; set; }
    public string MemberName { get; set; }
    public string WifeName { get; set; }
    public string ChildName { get; set; }
    public string FamilyID { get; set; }
    public string MemberShipNo { get; set; }
    public string DegreeComplete { get; set; }
    public string CompanyID { get; set; }
    public string HQID { get; set; }
    public string CountryID { get; set; }
    public string StateId { get; set; }
    public string CityID { get; set; }
    public string FromCityId { get; set; }
    public string FromCountryID { get; set; }
    public string FromStateID { get; set; }
    public string LivingCountryId { get; set; }
    public string LivingStateId { get; set; }
    public string LivingCityId { get; set; }
    public string HighestQualificationID { get; set; }
    public string AreaofSpecializationID { get; set; }
    public string DegreeCompleteInYear { get; set; }
    public string SurveyByName { get; set; }

    public clsmemberSurveyAndContact()
    {
        InputFormat.ShortDatePattern = modGeneral.SHORTDATEFORMATDISPLAY;
        InputFormat.LongDatePattern = modGeneral.LONGDATEFORMATDISPLAY;
    }

    private static string SafeStr(SqlDataReader rs, string column)
    {
        return rs[column] == DBNull.Value ? "" : rs[column].ToString();
    }

    private static string SafeStr(SqlDataReader rs, int index)
    {
        return rs[index] == DBNull.Value ? "" : rs[index].ToString();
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

    public bool LoadSurveyDetail()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec sp_tb_member_eduction_survey_sel "
                          + " @MemberID=" + modGeneral.gFixQuotes(MemberID)
                          + ", @EductionSurveyID=" + modGeneral.gFixQuotes(EductionSurveyID);

            if (!GetData(ref rs, strSQL))
                return false;

            if (!rs.Read())
            {
                ErrMessage = "There is no data available.";
                return false;
            }

            EductionSurveyID = SafeStr(rs, "EductionSurveyID");
            ReadUnRead = SafeStr(rs, "ReadUnRead");
            SurveyedBy = SafeStr(rs, "SurveyedBy");
            SurveyByName = SafeStr(rs, "SurveyByName");
            MemberID = SafeStr(rs, "MemberID");
            MemberShipNo = SafeStr(rs, "MemberShipNo");
            MemberName = SafeStr(rs, "MemberName");
            MemberWifeID = SafeStr(rs, "MemberWifeID");
            WifeName = SafeStr(rs, "WifeName");
            MemberChildID = SafeStr(rs, "MemberChildID");
            ChildName = SafeStr(rs, "ChildName");
            FamilyID = SafeStr(rs, "FamilyID");
            FamilyName = SafeStr(rs, "FamilyName");
            Gender = SafeStr(rs, "Gender");
            CNICNo = SafeStr(rs, "CNICNo");
            EmailID = SafeStr(rs, "EmailID");
            ContactNo = SafeStr(rs, "ContactNo");
            FromCountryID = SafeStr(rs, "FromCountryID");
            FromStateID = SafeStr(rs, "FromStateID");
            FromCityId = SafeStr(rs, "FromCityID");
            LivingCountryId = SafeStr(rs, "LivingCountryID");
            LivingStateId = SafeStr(rs, "LivingStateID");
            LivingCityId = SafeStr(rs, "LivingCityID");
            PostalAddress = SafeStr(rs, "PostalAddress");
            HighestQualificationID = SafeStr(rs, "HighestQualificationID");
            AreaofSpecializationID = SafeStr(rs, "AreaofSpecializationID");
            Institute = SafeStr(rs, "Institute");
            DegreeTitle = SafeStr(rs, "DegreeTitle");
            DegreeComplete = SafeStr(rs, "DegreeComplete");
            DegreeCompleteInYear = SafeStr(rs, "DegreeCompleteInYear");
            Percentage = SafeStr(rs, "Percentage");
            CurrentProfession = SafeStr(rs, "CurrentProfession");
            CompanyName = SafeStr(rs, "CompanyName");
            CurrentPosition = SafeStr(rs, "CurrentPosition");
            ProfessionalExperience = SafeStr(rs, "ProfessionalExperience");
            Scholarship = SafeStr(rs, "Scholarship");
            Volunteer = SafeStr(rs, "Volunteer");
            Suggestions = SafeStr(rs, "Suggestions");
            Locked = SafeStr(rs, "Locked");

            SurveyDate = SafeDate(rs, "SurveyDate");
            DOB = SafeDate(rs, "DOB");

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

    public bool LoadMemberSurveyReport(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_eduction_survey_sel "
                        + " @memberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @MemberWifeID=" + modGeneral.gFixQuotes(MemberWifeID)
                        + ", @EductionSurveyID=" + modGeneral.gFixQuotes(EductionSurveyID)
                        + ", @MemberChildID=" + modGeneral.gFixQuotes(MemberChildID)
                        + ", @FamilyID=" + modGeneral.gFixQuotes(FamilyID)
                        + ", @Gender=" + modGeneral.gFixQuotes(Gender)
                        + ", @SurveyedBy=" + modGeneral.gFixQuotes(SurveyedBy);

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

    public bool InsertSurveyDetail()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_eduction_survey_ins "
                        + " @SurveyedBy=" + modGeneral.gFixQuotes(SurveyedBy)
                        + ", @SurveyByName=" + modGeneral.gFixQuotes(SurveyByName)
                        + ", @ReadUnRead=" + modGeneral.gFixQuotes(ReadUnRead)
                        + ", @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @MemberShipNo=" + modGeneral.gFixQuotes(MemberShipNo)
                        + ", @MemberName=" + modGeneral.gFixQuotes(MemberName)
                        + ", @MemberWifeID=" + modGeneral.gFixQuotes(MemberWifeID)
                        + ", @WifeName=" + modGeneral.gFixQuotes(WifeName)
                        + ", @MemberChildID=" + modGeneral.gFixQuotes(MemberChildID)
                        + ", @ChildName=" + modGeneral.gFixQuotes(ChildName)
                        + ", @FamilyID=" + modGeneral.gFixQuotes(FamilyID)
                        + ", @FamilyName=" + modGeneral.gFixQuotes(FamilyName)
                        + ", @Gender=" + modGeneral.gFixQuotes(Gender)
                        + ", @EmailID=" + modGeneral.gFixQuotes(EmailID)
                        + ", @ContactNo=" + modGeneral.gFixQuotes(ContactNo)
                        + ", @FromCountryID=" + modGeneral.gFixQuotes(FromCountryID)
                        + ", @FromStateID=" + modGeneral.gFixQuotes(FromStateID)
                        + ", @FromCityID=" + modGeneral.gFixQuotes(FromCityId)
                        + ", @LivingCountryID=" + modGeneral.gFixQuotes(LivingCountryId)
                        + ", @LivingStateID=" + modGeneral.gFixQuotes(LivingStateId)
                        + ", @LivingCityID=" + modGeneral.gFixQuotes(LivingCityId)
                        + ", @PostalAddress=" + modGeneral.gFixQuotes(PostalAddress)
                        + ", @HighestQualificationID=" + modGeneral.gFixQuotes(HighestQualificationID)
                        + ", @AreaofSpecializationID=" + modGeneral.gFixQuotes(AreaofSpecializationID)
                        + ", @Institute=" + modGeneral.gFixQuotes(Institute)
                        + ", @DegreeTitle=" + modGeneral.gFixQuotes(DegreeTitle)
                        + ", @DegreeCompleteInYear=" + modGeneral.gFixQuotes(DegreeCompleteInYear)
                        + ", @DegreeComplete=" + modGeneral.gFixQuotes(DegreeComplete)
                        + ", @Percentage=" + modGeneral.gFixQuotes(Percentage)
                        + ", @CurrentProfession=" + modGeneral.gFixQuotes(CurrentProfession)
                        + ", @CompanyName=" + modGeneral.gFixQuotes(CompanyName)
                        + ", @CurrentPosition=" + modGeneral.gFixQuotes(CurrentPosition)
                        + ", @ProfessionalExperience=" + modGeneral.gFixQuotes(ProfessionalExperience)
                        + ", @Scholarship=" + modGeneral.gFixQuotes(Scholarship)
                        + ", @Volunteer=" + modGeneral.gFixQuotes(Volunteer)
                        + ", @Suggestions=" + modGeneral.gFixQuotes(Suggestions)
                        + ", @Locked=" + modGeneral.gFixQuotes(Locked)
                        + ", @CNICNo=" + modGeneral.gFixQuotes(CNICNo)
                        + ", @SurveyDate=" + modGeneral.gFixQuotes(SurveyDate)
                        + ", @DOB=" + DateLit(DOB);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                EductionSurveyID = SafeStr(rs, 0);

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

    public bool UpdateSurveyDetail()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_member_eduction_survey_upd "
                        + " @EductionSurveyID=" + modGeneral.gFixQuotes(EductionSurveyID)
                        + ", @SurveyedBy=" + modGeneral.gFixQuotes(SurveyedBy)
                        + ", @SurveyByName=" + modGeneral.gFixQuotes(SurveyByName)
                        + ", @ReadUnRead=" + modGeneral.gFixQuotes(ReadUnRead)
                        + ", @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @MemberShipNo=" + modGeneral.gFixQuotes(MemberShipNo)
                        + ", @MemberName=" + modGeneral.gFixQuotes(MemberName)
                        + ", @MemberWifeID=" + modGeneral.gFixQuotes(MemberWifeID)
                        + ", @WifeName=" + modGeneral.gFixQuotes(WifeName)
                        + ", @MemberChildID=" + modGeneral.gFixQuotes(MemberChildID)
                        + ", @FamilyID=" + modGeneral.gFixQuotes(FamilyID)
                        + ", @FamilyName=" + modGeneral.gFixQuotes(FamilyName)
                        + ", @ChildName=" + modGeneral.gFixQuotes(ChildName)
                        + ", @Gender=" + modGeneral.gFixQuotes(Gender)
                        + ", @EmailID=" + modGeneral.gFixQuotes(EmailID)
                        + ", @ContactNo=" + modGeneral.gFixQuotes(ContactNo)
                        + ", @FromCountryID=" + modGeneral.gFixQuotes(FromCountryID)
                        + ", @FromStateID=" + modGeneral.gFixQuotes(FromStateID)
                        + ", @FromCityID=" + modGeneral.gFixQuotes(FromCityId)
                        + ", @LivingCountryID=" + modGeneral.gFixQuotes(LivingCountryId)
                        + ", @LivingStateID=" + modGeneral.gFixQuotes(LivingStateId)
                        + ", @LivingCityID=" + modGeneral.gFixQuotes(LivingCityId)
                        + ", @PostalAddress=" + modGeneral.gFixQuotes(PostalAddress)
                        + ", @HighestQualificationID=" + modGeneral.gFixQuotes(HighestQualificationID)
                        + ", @AreaofSpecializationID=" + modGeneral.gFixQuotes(AreaofSpecializationID)
                        + ", @Institute=" + modGeneral.gFixQuotes(Institute)
                        + ", @DegreeTitle=" + modGeneral.gFixQuotes(DegreeTitle)
                        + ", @DegreeComplete=" + modGeneral.gFixQuotes(DegreeComplete)
                        + ", @DegreeCompleteInYear=" + modGeneral.gFixQuotes(DegreeCompleteInYear)
                        + ", @Percentage=" + modGeneral.gFixQuotes(Percentage)
                        + ", @CurrentProfession=" + modGeneral.gFixQuotes(CurrentProfession)
                        + ", @CompanyName=" + modGeneral.gFixQuotes(CompanyName)
                        + ", @CurrentPosition=" + modGeneral.gFixQuotes(CurrentPosition)
                        + ", @ProfessionalExperience=" + modGeneral.gFixQuotes(ProfessionalExperience)
                        + ", @Scholarship=" + modGeneral.gFixQuotes(Scholarship)
                        + ", @Volunteer=" + modGeneral.gFixQuotes(Volunteer)
                        + ", @Suggestions=" + modGeneral.gFixQuotes(Suggestions)
                        + ", @Locked=" + modGeneral.gFixQuotes(Locked)
                        + ", @CNICNo=" + modGeneral.gFixQuotes(CNICNo)
                        + ", @SurveyDate=" + modGeneral.gFixQuotes(SurveyDate)
                        + ", @DOB=" + DateLit(DOB);

            if (!GetData(ref rs, sSQL))
                return false;

            if (rs.Read())
                EductionSurveyID = SafeStr(rs, 0);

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

    public bool LoadHQ(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_education_HQ_sel";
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

    public bool LoadHQSP(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_member_education_HQSP_sel "
                        + " @HQID=" + modGeneral.gFixQuotes(HQID);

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

    public bool LoadCountry(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec Country_mst_sel";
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

    //public bool LoadState(ref DataSet rs)
    //{
    //    try
    //    {
    //        string sSQL = "exec sp_StateMaster_sel "
    //                    + " @CountryID=" + modGeneral.gFixQuotes(CountryID);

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

    public bool LoadCity(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec City_mst_sel "
                          + " @CountryID=" + modGeneral.gFixQuotes(CountryID);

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
}