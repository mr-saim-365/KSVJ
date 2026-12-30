using System;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;

public class clsElection : cls_Database
{
    private DateTimeFormatInfo InputFormat = new DateTimeFormatInfo();

    public string ElectionYearID { get; set; }
    public string CompanyID { get; set; }
    public string ElectionYear { get; set; }
    public string StartDate { get; set; }
    public string EndDate { get; set; }
    public string Active { get; set; }
    public string LastUpdateUser { get; set; }
    public string LastUpdateDate { get; set; }
    public string ElectionContributorsID { get; set; }
    public string MemberID { get; set; }
    public string ElectionPositionID { get; set; }
    public string FirstRecommendation { get; set; }
    public string FirstRecommendationId { get; set; }
    public string SecondRecommendation { get; set; }
    public string SecondRecommendationId { get; set; }
    public string FillingDate { get; set; }
    public string NominationFor { get; set; }
    public string ElectionSelectedMemberID { get; set; }
    public string SearchText { get; set; }
    public string ElectionDate { get; set; }
    public string Sits { get; set; }
    public string Elected { get; set; }
    public string Locked { get; set; }
    public string Reason { get; set; }
    public string WithDraw { get; set; }
    public string VotesCasterListID { get; set; }
    public string VoterMemberID { get; set; }
    public string CastingMethod { get; set; }
    public string VotesCastID { get; set; }
    public string Votes { get; set; }
    public string TransDate { get; set; }
    public string Unopposed { get; set; }
    public string Unopposed1 { get; set; }
    public string VotingRequired { get; set; }

    public clsElection()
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

    // FIX: VB used Format(rs("Column"), format) which crashes on DBNull.
    // Replaced with a safe TryParse approach, matching the pattern used in cls_Country.
    private static string SafeDateStr(SqlDataReader rs, string column, string format)
    {
        object raw = rs[column];
        if (raw != DBNull.Value && DateTime.TryParse(raw.ToString(), out DateTime parsed))
            return parsed.ToString(format);
        return "";
    }

    public bool SearchElectionYear(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_Election_Years_search "
                        + " @SearchText=" + modGeneral.gFixQuotes(SearchText)
                        + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            bool rtn = GetDataSet(ref rs, sSQL);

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

    public bool LoadElectionYearActive(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_Election_Years_sel "
                        + " @ElectionYearID=" + modGeneral.gFixQuotes(ElectionYearID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + ", @Active=" + modGeneral.gFixQuotes(Active);

            bool rtn = GetDataSet(ref rs, sSQL);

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

    public bool LoadMemeberVoteCastingDetail(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec tb_member_voting_det "
                        + " @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID);

            bool rtn = GetDataSet(ref rs, sSQL);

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

    public bool LoadElectionYear()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec sp_tb_Election_Years_sel "
                          + " @ElectionYearID=" + modGeneral.gFixQuotes(ElectionYearID)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                          + ", @Active=" + modGeneral.gFixQuotes(Active);

            bool bRtn = GetData(ref rs, strSQL);

            if (bRtn)
            {
                if (rs.Read())
                {
                    ElectionYearID = SafeStr(rs, "ElectionYearID");
                    CompanyID = SafeStr(rs, "CompanyID");
                    ElectionYear = SafeStr(rs, "ElectionYear");
                    Active = SafeStr(rs, "Active");

                    ElectionDate = SafeDateStr(rs, "ElectionDate", modGeneral.SHORTDATEFORMATDISPLAY);
                    StartDate = SafeDateStr(rs, "StartDate", modGeneral.SHORTDATEFORMATDISPLAY);
                    EndDate = SafeDateStr(rs, "EndDate", modGeneral.SHORTDATEFORMATDISPLAY);

                    return true;
                }
                else
                {
                    ErrMessage = "There is no data available.";
                    return false;
                }
            }
            else
            {
                return false;
            }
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

    public bool UpdateElectionYear()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_Election_Years_upd "
                        + "  @ElectionYearID =" + modGeneral.gFixQuotes(ElectionYearID)
                        + ",  @CompanyID =" + modGeneral.gFixQuotes(CompanyID)
                        + ",  @ElectionYear =" + modGeneral.gFixQuotes(ElectionYear);

            sSQL += !string.IsNullOrEmpty(StartDate)
                ? ", @StartDate= " + modGeneral.gFixQuotes(DateTime.Parse(StartDate, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT))
                : ", @StartDate=NULL";

            sSQL += !string.IsNullOrEmpty(EndDate)
                ? ", @EndDate= " + modGeneral.gFixQuotes(DateTime.Parse(EndDate, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT))
                : ", @EndDate=NULL";

            sSQL += !string.IsNullOrEmpty(ElectionDate)
                ? ", @ElectionDate= " + modGeneral.gFixQuotes(DateTime.Parse(ElectionDate, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT))
                : ", @ElectionDate=NULL";

            sSQL += ",  @Active=" + modGeneral.gFixQuotes(Active);

            bool rtn = GetData(ref rs, sSQL);

            if (rtn)
            {
                if (rs.Read())
                    ElectionYearID = SafeStr(rs, 0);
            }
            else
            {
                return false;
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
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool InsertElectionVoterList()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec tb_Election_Votes_Cast_List_ins "
                        + "  @ElectionYearID =" + modGeneral.gFixQuotes(ElectionYearID)
                        + ",  @CompanyID =" + modGeneral.gFixQuotes(CompanyID)
                        + ",  @VoterMemberID =" + modGeneral.gFixQuotes(VoterMemberID)
                        + ",  @CastingMethod=" + modGeneral.gFixQuotes(CastingMethod)
                        + ",  @TransDate=" + modGeneral.gFixQuotes(TransDate);

            bool rtn = GetData(ref rs, sSQL);

            if (rtn)
            {
                if (rs.Read())
                    VotesCasterListID = SafeStr(rs, 0);
            }
            else
            {
                return false;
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
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool InsertElectionVoteCast()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec tb_Election_Votes_Cast_ins "
                        + "  @ElectionYearID =" + modGeneral.gFixQuotes(ElectionYearID)
                        + ",  @CompanyID =" + modGeneral.gFixQuotes(CompanyID)
                        + ",  @VoterMemberID =" + modGeneral.gFixQuotes(VoterMemberID)
                        + ",  @CastingMethod=" + modGeneral.gFixQuotes(CastingMethod)
                        + ",  @ElectionContributorsID=" + modGeneral.gFixQuotes(ElectionContributorsID)
                        + ",  @ElectionPositionID=" + modGeneral.gFixQuotes(ElectionPositionID)
                        + ",  @VotesCasterListID=" + modGeneral.gFixQuotes(VotesCasterListID)
                        + ",  @Votes=" + modGeneral.gFixQuotes(Votes);

            bool rtn = GetData(ref rs, sSQL);

            if (rtn)
            {
                if (rs.Read())
                    VotesCastID = SafeStr(rs, 0);
            }
            else
            {
                return false;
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
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool InsertElectionYear()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_Election_Years_ins "
                        + "  @CompanyID =" + modGeneral.gFixQuotes(CompanyID)
                        + ",  @ElectionYear =" + modGeneral.gFixQuotes(ElectionYear);

            sSQL += !string.IsNullOrEmpty(StartDate)
                ? ", @StartDate= " + modGeneral.gFixQuotes(DateTime.Parse(StartDate, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT))
                : ", @StartDate=NULL";

            sSQL += !string.IsNullOrEmpty(EndDate)
                ? ", @EndDate= " + modGeneral.gFixQuotes(DateTime.Parse(EndDate, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT))
                : ", @EndDate=NULL";

            sSQL += !string.IsNullOrEmpty(ElectionDate)
                ? ", @ElectionDate= " + modGeneral.gFixQuotes(DateTime.Parse(ElectionDate, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT))
                : ", @ElectionDate=NULL";

            sSQL += ",  @Active=" + modGeneral.gFixQuotes(Active);

            bool rtn = GetData(ref rs, sSQL);

            if (rtn)
            {
                if (rs.Read())
                    ElectionYearID = SafeStr(rs, 0);
            }
            else
            {
                return false;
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
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool DeleteElectionYear()
    {
        // refused when used; otherwise moved to the recycle bin (clsRecycleBin)
        var bin = new clsRecycleBin();
        if (bin.Remove("electionyear", ElectionYearID)) return true;
        ErrMessage = bin.ErrMessage;
        return false;
    }

    public bool SearchElectionPosition(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_Election_Position_search "
                        + " @SearchText=" + modGeneral.gFixQuotes(SearchText)
                        + " ,@ElectionYearID=" + modGeneral.gFixQuotes(ElectionYearID);

            bool rtn = GetDataSet(ref rs, sSQL);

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

    public bool LoadElectionPositions(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_Election_Position_sel "
                        + " @ElectionPositionID=" + modGeneral.gFixQuotes(ElectionPositionID)
                        + " ,@ElectionYearID=" + modGeneral.gFixQuotes(ElectionYearID);

            bool rtn = GetDataSet(ref rs, sSQL);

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

    public bool LoadElectionPosition()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec sp_tb_Election_Position_sel "
                          + " @ElectionPositionID=" + modGeneral.gFixQuotes(ElectionPositionID);

            bool bRtn = GetData(ref rs, strSQL);

            if (bRtn)
            {
                if (rs.Read())
                {
                    ElectionPositionID = SafeStr(rs, "ElectionPositionID");
                    Sits = SafeStr(rs, "Sits");
                    ElectionYearID = SafeStr(rs, "ElectionYearID");
                    VotingRequired = SafeStr(rs, "VotingRequired");
                    NominationFor = SafeStr(rs, "PositionName");

                    return true;
                }
                else
                {
                    ErrMessage = "There is no data available.";
                    return false;
                }
            }
            else
            {
                return false;
            }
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

    public bool UpdateElectionPosition()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_Election_Position_upd "
                        + "  @ElectionPositionID =" + modGeneral.gFixQuotes(ElectionPositionID)
                        + ",  @PositionName =" + modGeneral.gFixQuotes(NominationFor)
                        + ",  @Sits =" + modGeneral.gFixQuotes(Sits)
                        + ",  @VotingRequired =" + modGeneral.gFixQuotes(VotingRequired)
                        + ",  @ElectionYearID =" + modGeneral.gFixQuotes(ElectionYearID);

            bool rtn = GetData(ref rs, sSQL);

            if (rtn)
            {
                if (rs.Read())
                    ElectionPositionID = SafeStr(rs, 0);
            }
            else
            {
                return false;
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
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool InsertElectionPosition()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_Election_Position_ins "
                        + "  @ElectionPositionID =" + modGeneral.gFixQuotes(ElectionPositionID)
                        + " , @PositionName =" + modGeneral.gFixQuotes(NominationFor)
                        + ",  @Sits =" + modGeneral.gFixQuotes(Sits)
                        + ",  @VotingRequired =" + modGeneral.gFixQuotes(VotingRequired)
                        + ",  @ElectionYearID =" + modGeneral.gFixQuotes(ElectionYearID);

            bool rtn = GetData(ref rs, sSQL);

            if (rtn)
            {
                if (rs.Read())
                    ElectionPositionID = SafeStr(rs, 0);
            }
            else
            {
                return false;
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
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool DeleteElectionPosition()
    {
        // refused when used; otherwise moved to the recycle bin (clsRecycleBin)
        var bin = new clsRecycleBin();
        if (bin.Remove("electionposition", ElectionPositionID)) return true;
        ErrMessage = bin.ErrMessage;
        return false;
    }

    public bool SearchElectionContributors(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_Election_Contributors_sel "
                        + " @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + " ,@ElectionYearID=" + modGeneral.gFixQuotes(ElectionYearID)
                        + " ,@Unopposed=" + modGeneral.gFixQuotes(Unopposed);

            bool rtn = GetDataSet(ref rs, sSQL);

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

    public bool SearchElectionContributorsForVote(ref DataSet rs)
    {
        try
        {
            string sSQL = "exec sp_tb_Election_Contributors_Vote_sel "
                        + " @MemberID=" + modGeneral.gFixQuotes(MemberID)
                        + " ,@CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                        + " ,@ElectionYearID=" + modGeneral.gFixQuotes(ElectionYearID)
                        + " ,@Unopposed=" + modGeneral.gFixQuotes(Unopposed)
                        + " ,@ElectionPositionID=" + modGeneral.gFixQuotes(ElectionPositionID);

            bool rtn = GetDataSet(ref rs, sSQL);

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

    public bool LoadElectionContributors()
    {
        SqlDataReader rs = null;
        try
        {
            string strSQL = "exec sp_tb_Election_Contributors_sel "
                          + " @ElectionContributorsID=" + modGeneral.gFixQuotes(ElectionContributorsID)
                          + ", @CompanyID=" + modGeneral.gFixQuotes(CompanyID)
                          + ", @MemberID=" + modGeneral.gFixQuotes(MemberID);

            bool bRtn = GetData(ref rs, strSQL);

            if (bRtn)
            {
                if (rs.Read())
                {
                    ElectionContributorsID = SafeStr(rs, "ElectionContributorsID");
                    CompanyID = SafeStr(rs, "CompanyID");
                    MemberID = SafeStr(rs, "MemberID");
                    ElectionYearID = SafeStr(rs, "ElectionYearID");
                    ElectionYear = SafeStr(rs, "ElectionYear");
                    Elected = SafeStr(rs, "Elected");
                    Locked = SafeStr(rs, "Locked");
                    Reason = SafeStr(rs, "Reason");
                    FirstRecommendationId = SafeStr(rs, "RecommendedMemberID1");
                    SecondRecommendationId = SafeStr(rs, "RecommendedMemberID2");
                    NominationFor = SafeStr(rs, "ElectionPositionID");
                    Unopposed1 = SafeStr(rs, "Unopposed1");

                    WithDraw = SafeDateStr(rs, "Withdraw", modGeneral.SHORTDATEFORMATDISPLAY);
                    FillingDate = SafeDateStr(rs, "FillingDate", modGeneral.SHORTDATEFORMATDISPLAY);

                    return true;
                }
                else
                {
                    ErrMessage = "There is no data available.";
                    return false;
                }
            }
            else
            {
                return false;
            }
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

    public bool InsertElectionContributors()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_Election_Contributors_ins "
                        + "  @ElectionYearID =" + modGeneral.gFixQuotes(ElectionYearID)
                        + ",  @ElectionPositionID =" + modGeneral.gFixQuotes(NominationFor)
                        + ",  @MemberID =" + modGeneral.gFixQuotes(MemberID)
                        + ",  @Reason =" + modGeneral.gFixQuotes(Reason)
                        + ",  @Unopposed =" + modGeneral.gFixQuotes(Unopposed);

            sSQL += !string.IsNullOrEmpty(WithDraw)
                ? ", @WithDraw= " + modGeneral.gFixQuotes(DateTime.Parse(WithDraw, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT))
                : ", @WithDraw=NULL";

            sSQL += !string.IsNullOrEmpty(FillingDate)
                ? ", @FillingDate= " + modGeneral.gFixQuotes(DateTime.Parse(FillingDate, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT))
                : ", @FillingDate=NULL";

            sSQL += ",  @RecommendedMemberID1=" + modGeneral.gFixQuotes(FirstRecommendationId)
                  + ",  @RecommendedMemberID2=" + modGeneral.gFixQuotes(SecondRecommendationId);

            bool rtn = GetData(ref rs, sSQL);

            if (rtn)
            {
                if (rs.Read())
                    ElectionContributorsID = SafeStr(rs, 0);
            }
            else
            {
                return false;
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
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool UpdateElectionContributors()
    {
        SqlDataReader rs = null;
        try
        {
            string sSQL = "exec sp_tb_Election_Contributors_upd "
                        + "  @ElectionContributorsID =" + modGeneral.gFixQuotes(ElectionContributorsID)
                        + ",  @ElectionYearID =" + modGeneral.gFixQuotes(ElectionYearID)
                        + ",  @ElectionPositionID =" + modGeneral.gFixQuotes(NominationFor)
                        + ",  @MemberID =" + modGeneral.gFixQuotes(MemberID)
                        + ",  @Reason =" + modGeneral.gFixQuotes(Reason)
                        + ",  @Unopposed =" + modGeneral.gFixQuotes(Unopposed);

            sSQL += !string.IsNullOrEmpty(WithDraw)
                ? ", @WithDraw= " + modGeneral.gFixQuotes(DateTime.Parse(WithDraw, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT))
                : ", @WithDraw=NULL";

            sSQL += !string.IsNullOrEmpty(FillingDate)
                ? ", @FillingDate= " + modGeneral.gFixQuotes(DateTime.Parse(FillingDate, InputFormat).ToString(modGeneral.SQLLONGDATEFORMAT))
                : ", @FillingDate=NULL";

            sSQL += ",  @RecommendedMemberID1=" + modGeneral.gFixQuotes(FirstRecommendationId)
                  + ",  @RecommendedMemberID2=" + modGeneral.gFixQuotes(SecondRecommendationId);

            bool rtn = GetData(ref rs, sSQL);

            if (rtn)
            {
                if (rs.Read())
                    ElectionContributorsID = SafeStr(rs, 0);
            }
            else
            {
                return false;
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
            rs?.Close();
            CloseDatabase();
        }
    }

    public bool DeleteElectionContributor()
    {
        // refused when used; otherwise moved to the recycle bin (clsRecycleBin)
        var bin = new clsRecycleBin();
        if (bin.Remove("contributor", ElectionContributorsID)) return true;
        ErrMessage = bin.ErrMessage;
        return false;
    }
}