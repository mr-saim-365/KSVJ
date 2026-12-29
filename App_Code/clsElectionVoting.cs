using System;
using System.Collections.Generic;
using System.Data;

// Election Voting counter page and Election Result page. The pages call this class, the class calls the stored procedures
// (SQL/election_voting.sql):
//   sp_Election_VoterLookup   the voter by membership no or CNIC, with his vote status in the election year
//   sp_Election_Ballot        the candidates on the ballot (positions that need voting, not withdrawn, opposed)
//   sp_Election_CastBallot    saves the voter's entry and votes in one transaction, after checking every rule
//   sp_Election_Result        turnout, votes per candidate, list of voters
//   sp_Election_VoterRule_sel / _upd   who may vote per election year (DOJ / Overseas switches)
public class clsElectionVoting : cls_Database
{
    public string CompanyId { get; set; }
    public string ElectionYearId { get; set; }
    public string VoterMemberId { get; set; }
    public string CastingMethod { get; set; }        // "0" manual (paper), "1" computerized
    public string MemberShipNo { get; set; }
    public string CnicNo { get; set; }

    public string VotesCasterListId { get; private set; }

    public bool LookupVoter(ref DataSet ds)
    {
        try
        {
            return GetDataSet(ref ds, "exec sp_Election_VoterLookup"
                + " @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                + ",@ElectionYearID=" + modGeneral.gFixQuotes(ElectionYearId)
                + ",@MemberShipNo=" + modGeneral.gFixQuotes(MemberShipNo)
                + ",@CNICNo=" + modGeneral.gFixQuotes(CnicNo));
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool LoadBallot(ref DataSet ds)
    {
        try
        {
            return GetDataSet(ref ds, "exec sp_Election_Ballot"
                + " @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                + ",@ElectionYearID=" + modGeneral.gFixQuotes(ElectionYearId));
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }

    // candidates: ElectionContributorsID of every chosen candidate (empty for a manual / paper ballot)
    public bool CastBallot(IList<string> candidates)
    {
        VotesCasterListId = "";

        try
        {
            var ds = new DataSet();
            string list = candidates == null ? "" : string.Join(",", candidates);

            // ids are numbers: anything else is refused here before it reaches the SQL text
            foreach (string c in candidates ?? new List<string>())
            {
                int n;
                if (!int.TryParse(c, out n)) { ErrMessage = "The list of candidates is not valid."; return false; }
            }

            if (!GetDataSet(ref ds, "exec sp_Election_CastBallot"
                + " @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                + ",@ElectionYearID=" + modGeneral.gFixQuotes(ElectionYearId)
                + ",@VoterMemberID=" + modGeneral.gFixQuotes(VoterMemberId)
                + ",@CastingMethod=" + modGeneral.gFixQuotes(CastingMethod)
                + ",@Candidates=" + modGeneral.gFixQuotes(list)))
                return false;

            if (ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0)
                VotesCasterListId = Convert.ToString(ds.Tables[0].Rows[0][0]);

            return true;
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }

    // 3 result sets: turnout, candidates with votes, voters
    public bool LoadResult(ref DataSet ds)
    {
        try
        {
            return GetDataSet(ref ds, "exec sp_Election_Result"
                + " @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                + ",@ElectionYearID=" + modGeneral.gFixQuotes(ElectionYearId));
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }

    // hand-counted paper votes and the winners (SQL/election_declare.sql); the procedures refuse a closed year
    public bool SavePaperCount(string contributorId, int votes, string user)
    {
        try
        {
            var p = YearParameters();
            p.Add("@ElectionContributorsID", contributorId);
            p.Add("@Votes", votes);
            p.Add("@User", user);
            return Execute("EXEC sp_Election_PaperCount_save @CompanyID, @ElectionYearID, @ElectionContributorsID, @Votes, @User", p);
        }
        finally { CloseDatabase(); }
    }

    // one row: Elected, EmptySeats
    public bool Declare(ref DataSet ds)
    {
        try { return GetDataSet(ref ds, "EXEC sp_Election_Declare @CompanyID, @ElectionYearID", YearParameters()); }
        finally { CloseDatabase(); }
    }

    public bool CloseYear()
    {
        try { return Execute("EXEC sp_Election_CloseYear @CompanyID, @ElectionYearID", YearParameters()); }
        finally { CloseDatabase(); }
    }

    public bool SetElected(string contributorId, bool elected)
    {
        try
        {
            var p = YearParameters();
            p.Add("@ElectionContributorsID", contributorId);
            p.Add("@Elected", elected);
            return Execute("EXEC sp_Election_SetElected @CompanyID, @ElectionYearID, @ElectionContributorsID, @Elected", p);
        }
        finally { CloseDatabase(); }
    }

    private System.Collections.Hashtable YearParameters()
    {
        return new System.Collections.Hashtable { { "@CompanyID", CompanyId }, { "@ElectionYearID", ElectionYearId } };
    }

    // who may vote, per election year (sp_Election_VoterRule_sel): the years with the DOJ / Overseas switches and the member counts
    public bool LoadVoterRules(ref DataSet ds)
    {
        try
        {
            return GetDataSet(ref ds, "exec sp_Election_VoterRule_sel @CompanyID=" + modGeneral.gFixQuotes(CompanyId));
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }

    public bool SaveVoterRule(bool allowDoj, bool allowOverseas, string user)
    {
        try
        {
            return Execute("exec sp_Election_VoterRule_upd"
                + " @CompanyID=" + modGeneral.gFixQuotes(CompanyId)
                + ",@ElectionYearID=" + modGeneral.gFixQuotes(ElectionYearId)
                + ",@AllowDOJ=" + (allowDoj ? "'1'" : "'0'")
                + ",@AllowOverseas=" + (allowOverseas ? "'1'" : "'0'")
                + ",@User=" + modGeneral.gFixQuotes(user));
        }
        catch (Exception ex) { ErrMessage = ex.Message; return false; }
        finally { CloseDatabase(); }
    }
}
