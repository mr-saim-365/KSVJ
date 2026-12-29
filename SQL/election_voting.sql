/* ==========================================================================
   Election: digital voting (Election Voting counter page) and Election Result
   Run once on the website database (KSVJClone). Safe to run again.

   The election tables and the old procedures already exist (tb_Election_*). What is added:
     sp_Election_VoterLookup   find the voter by membership no (full, or the number after the dash) or CNIC, with his vote status
     sp_Election_Ballot        the candidates the voter can choose from (positions that need voting, not withdrawn, opposed)
     sp_Election_CastBallot    ONE transaction: checks everything and saves the voter's entry + his votes (see the rules below)
     sp_Election_Result        turnout, votes per candidate (ranked within the position), list of voters
     tb_Election_Voter_Rule, sp_Election_VoterRule_sel / _upd   who may vote per election year (DOJ / Overseas switches; Member type always may)
   Menu entries: Election Voting, Election Result, Election Voter Setup (given to the roles that have the Election Year menu).

   Rules enforced by sp_Election_CastBallot (the old screen only checked them in the browser, and its duplicate check never
   worked because it compared an empty id):
     - the election year must exist for the company and be open (Active = 0)
     - the voter must be an active member (Status = 0, not deleted), of the Member type, or DOJ / Overseas only when Election Voter Setup allows it for the year (default: not allowed), and may vote only once per election year
     - manual = a paper ballot: only the voter's entry is saved (the paper is counted by hand), no candidates
     - computerized: at least one candidate; every candidate must belong to this election year, not withdrawn, opposed
       (Unopposed = 0) and in a position that needs voting; no more votes in a position than its seats (Sits)
   A unique index (election year, voter) also stops a second entry even if two counters save at the same moment.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

/* ---- one entry per voter and election year (only when the data has no duplicate) ---- */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_Election_Votes_Cast_List_Voter' AND object_id = OBJECT_ID('dbo.tb_Election_Votes_Cast_List'))
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.tb_Election_Votes_Cast_List GROUP BY ElectionYearID, VoterMemberID HAVING COUNT(*) > 1)
        PRINT 'Index UX_Election_Votes_Cast_List_Voter NOT created: some voters have two entries in one election year (the procedure still refuses a second entry).';
    ELSE
        CREATE UNIQUE INDEX UX_Election_Votes_Cast_List_Voter ON dbo.tb_Election_Votes_Cast_List (ElectionYearID, VoterMemberID);
END
GO

/* ---- who may vote: per election year. A Member (type 0) may always vote; DOJ and Overseas only when allowed here (default: not allowed) ---- */
IF OBJECT_ID('dbo.tb_Election_Voter_Rule', 'U') IS NULL
    CREATE TABLE dbo.tb_Election_Voter_Rule
    (
        ElectionYearID  int          NOT NULL CONSTRAINT PK_tb_Election_Voter_Rule PRIMARY KEY,
        AllowDOJ        bit          NOT NULL CONSTRAINT DF_Election_Voter_Rule_DOJ DEFAULT (0),
        AllowOverseas   bit          NOT NULL CONSTRAINT DF_Election_Voter_Rule_Overseas DEFAULT (0),
        LastUpdateUser  varchar(50)  NULL,
        LastUpdateDate  datetime     NULL
    );
GO

IF OBJECT_ID('dbo.sp_Election_VoterRule_sel', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Election_VoterRule_sel AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Election_VoterRule_sel
(
    @CompanyID varchar(50)
)
AS
BEGIN
    SET NOCOUNT ON;

    -- every election year of the company (the open ones first) with the rule and the number of active members of each type
    SELECT y.ElectionYearID, y.ElectionYear, y.ElectionDate
         , IsOpen = CASE WHEN ISNULL(y.Active, 0) = 0 THEN 1 ELSE 0 END
         , AllowDOJ = CONVERT(int, ISNULL(r.AllowDOJ, 0)), AllowOverseas = CONVERT(int, ISNULL(r.AllowOverseas, 0))
         , Members  = (SELECT COUNT(*) FROM dbo.tb_member_mst m WHERE CONVERT(varchar(50), m.CompanyID) = @CompanyID AND ISNULL(m.Del, 0) = 0 AND CONVERT(varchar(5), m.Status) = '0' AND CONVERT(varchar(5), m.DughterOfJamat) = '0')
         , DOJ      = (SELECT COUNT(*) FROM dbo.tb_member_mst m WHERE CONVERT(varchar(50), m.CompanyID) = @CompanyID AND ISNULL(m.Del, 0) = 0 AND CONVERT(varchar(5), m.Status) = '0' AND CONVERT(varchar(5), m.DughterOfJamat) = '1')
         , Overseas = (SELECT COUNT(*) FROM dbo.tb_member_mst m WHERE CONVERT(varchar(50), m.CompanyID) = @CompanyID AND ISNULL(m.Del, 0) = 0 AND CONVERT(varchar(5), m.Status) = '0' AND CONVERT(varchar(5), m.DughterOfJamat) = '2')
         , Voters   = (SELECT COUNT(*) FROM dbo.tb_Election_Votes_Cast_List l WHERE l.ElectionYearID = y.ElectionYearID)
         , r.LastUpdateUser, r.LastUpdateDate
    FROM dbo.tb_Election_Years y
    LEFT JOIN dbo.tb_Election_Voter_Rule r ON r.ElectionYearID = y.ElectionYearID
    WHERE CONVERT(varchar(50), y.CompanyID) = @CompanyID
    ORDER BY CASE WHEN ISNULL(y.Active, 0) = 0 THEN 0 ELSE 1 END, y.ElectionYearID DESC;
END
GO

IF OBJECT_ID('dbo.sp_Election_VoterRule_upd', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Election_VoterRule_upd AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Election_VoterRule_upd
(
    @CompanyID      varchar(50),
    @ElectionYearID varchar(50),
    @AllowDOJ       varchar(5),
    @AllowOverseas  varchar(5),
    @User           varchar(50) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @y int = CONVERT(int, @ElectionYearID), @doj bit = CASE WHEN @AllowDOJ IN ('1', 'True') THEN 1 ELSE 0 END,
            @ov bit = CASE WHEN @AllowOverseas IN ('1', 'True') THEN 1 ELSE 0 END;

    IF NOT EXISTS (SELECT 1 FROM dbo.tb_Election_Years WHERE ElectionYearID = @y AND CONVERT(varchar(50), CompanyID) = @CompanyID)
        THROW 50011, 'This election year does not exist.', 1;

    IF EXISTS (SELECT 1 FROM dbo.tb_Election_Voter_Rule WHERE ElectionYearID = @y)
        UPDATE dbo.tb_Election_Voter_Rule SET AllowDOJ = @doj, AllowOverseas = @ov, LastUpdateUser = @User, LastUpdateDate = GETDATE() WHERE ElectionYearID = @y;
    ELSE
        INSERT dbo.tb_Election_Voter_Rule (ElectionYearID, AllowDOJ, AllowOverseas, LastUpdateUser, LastUpdateDate) VALUES (@y, @doj, @ov, @User, GETDATE());
END
GO

/* ---- 1 voter lookup ---- */
IF OBJECT_ID('dbo.sp_Election_VoterLookup', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Election_VoterLookup AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Election_VoterLookup
(
    @CompanyID     varchar(50),
    @ElectionYearID varchar(50),
    @MemberShipNo  varchar(100) = NULL,
    @CNICNo        varchar(100) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    SET @MemberShipNo = LTRIM(RTRIM(ISNULL(@MemberShipNo, '')));
    SET @CNICNo = LTRIM(RTRIM(ISNULL(@CNICNo, '')));

    IF @MemberShipNo = '' AND @CNICNo = ''
        RETURN;

    SELECT TOP 10
           m.memberId, m.MemberShipNo, m.MemberTitle, m.MemberName, m.MemberFatherName, m.CNICNo, m.CellNo, m.PicPath
         , Family = fam.FamilyName
         , MemberType = CASE CONVERT(varchar(5), m.DughterOfJamat) WHEN '0' THEN 'Member' WHEN '1' THEN 'DOJ' WHEN '2' THEN 'Overseas' ELSE '' END
         , IsActive = CASE WHEN CONVERT(varchar(5), m.Status) = '0' THEN 1 ELSE 0 END
         , CanVote = CASE WHEN CONVERT(varchar(5), m.Status) = '0' AND (CONVERT(varchar(5), m.DughterOfJamat) = '0' OR (CONVERT(varchar(5), m.DughterOfJamat) = '1' AND ISNULL(r.AllowDOJ, 0) = 1) OR (CONVERT(varchar(5), m.DughterOfJamat) = '2' AND ISNULL(r.AllowOverseas, 0) = 1)) THEN 1 ELSE 0 END     -- active, and Member type (or DOJ / Overseas when allowed for this election year)
         , Dues = CONVERT(numeric(18, 0), ISNULL(dbo.GetMemberFeeStatus(m.memberId, m.CompanyID, 21), 0))
         , VotesCasterListID = l.VotesCasterListID
         , CastingMethod = CASE CONVERT(varchar(5), l.CastingMethod) WHEN '1' THEN 'Computerized' WHEN '0' THEN 'Manual' ELSE '' END
         , VotedAt = l.TransDate
    FROM dbo.tb_member_mst m
    LEFT JOIN dbo.tb_member_family_mst fam ON fam.FamilyID = m.FamilyID
    LEFT JOIN dbo.tb_Election_Voter_Rule r ON CONVERT(varchar(50), r.ElectionYearID) = @ElectionYearID
    LEFT JOIN dbo.tb_Election_Votes_Cast_List l ON l.VoterMemberID = m.memberId
                                               AND CONVERT(varchar(50), l.ElectionYearID) = @ElectionYearID
    WHERE CONVERT(varchar(50), m.CompanyID) = @CompanyID AND ISNULL(m.Del, 0) = 0
      AND (   (@MemberShipNo <> '' AND (m.MemberShipNo = @MemberShipNo OR m.MemberShipNo LIKE '%-' + @MemberShipNo))
           OR (@CNICNo <> '' AND dbo.fn_CnicKey(m.CNICNo) = dbo.fn_CnicKey(@CNICNo)) )
    ORDER BY m.MemberShipNo;
END
GO

/* ---- 2 the ballot ---- */
IF OBJECT_ID('dbo.sp_Election_Ballot', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Election_Ballot AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Election_Ballot
(
    @CompanyID      varchar(50),
    @ElectionYearID varchar(50)
)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT p.ElectionPositionID, p.PositionName, Sits = ISNULL(p.Sits, 1), OrderID = ISNULL(p.OrderID, 0)
         , c.ElectionContributorsID
         , m.MemberShipNo, m.MemberName, m.MemberFatherName, Family = fam.FamilyName, m.PicPath
    FROM dbo.tb_Election_Position p
    JOIN dbo.tb_Election_Years y ON y.ElectionYearID = p.ElectionYearID
    JOIN dbo.tb_Election_Contributors c ON c.ElectionPositionID = p.ElectionPositionID AND c.ElectionYearID = p.ElectionYearID
    JOIN dbo.tb_member_mst m ON m.memberId = c.MemberID
    LEFT JOIN dbo.tb_member_family_mst fam ON fam.FamilyID = m.FamilyID
    WHERE CONVERT(varchar(50), p.ElectionYearID) = @ElectionYearID AND CONVERT(varchar(50), y.CompanyID) = @CompanyID
      AND p.VotingRequired = 1
      AND c.Withdraw IS NULL
      AND ISNULL(CONVERT(varchar(5), c.Unopposed), '0') IN ('0', 'False')
    ORDER BY ISNULL(p.OrderID, 0), p.PositionName, m.MemberName;
END
GO

/* ---- 3 cast the ballot (one transaction) ---- */
IF OBJECT_ID('dbo.sp_Election_CastBallot', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Election_CastBallot AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Election_CastBallot
(
    @CompanyID       varchar(50),
    @ElectionYearID  varchar(50),
    @VoterMemberID   varchar(50),
    @CastingMethod   varchar(5),                 -- 0 manual (paper), 1 computerized
    @Candidates      varchar(max) = NULL         -- comma separated ElectionContributorsID (computerized only)
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @year int, @voter int, @method int, @listId int, @cnt int, @msg nvarchar(300);

    IF ISNUMERIC(@ElectionYearID) = 0 OR ISNUMERIC(@VoterMemberID) = 0 OR ISNUMERIC(@CompanyID) = 0
        THROW 50001, 'Election year, voter and company are required.', 1;

    SET @year = CONVERT(int, @ElectionYearID);
    SET @voter = CONVERT(int, @VoterMemberID);
    SET @method = CASE WHEN @CastingMethod = '1' THEN 1 ELSE 0 END;

    IF NOT EXISTS (SELECT 1 FROM dbo.tb_Election_Years WHERE ElectionYearID = @year AND CONVERT(varchar(50), CompanyID) = @CompanyID)
        THROW 50002, 'This election year does not exist.', 1;

    IF EXISTS (SELECT 1 FROM dbo.tb_Election_Years WHERE ElectionYearID = @year AND ISNULL(Active, 0) <> 0)
        THROW 50003, 'This election year is closed (not active): voting is not allowed.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.tb_member_mst WHERE memberId = @voter AND CONVERT(varchar(50), CompanyID) = @CompanyID
                   AND ISNULL(Del, 0) = 0 AND CONVERT(varchar(5), Status) = '0')
        THROW 50004, 'The voter is not an active member.', 1;

    -- Member type may always vote; DOJ / Overseas only when the Election Voter Setup allows them for this election year
    IF NOT EXISTS (SELECT 1 FROM dbo.tb_member_mst m
                   LEFT JOIN dbo.tb_Election_Voter_Rule r ON r.ElectionYearID = @year
                   WHERE m.memberId = @voter
                     AND (CONVERT(varchar(5), m.DughterOfJamat) = '0'
                          OR (CONVERT(varchar(5), m.DughterOfJamat) = '1' AND ISNULL(r.AllowDOJ, 0) = 1)
                          OR (CONVERT(varchar(5), m.DughterOfJamat) = '2' AND ISNULL(r.AllowOverseas, 0) = 1)))
        THROW 50010, 'This member type is not allowed to vote in this election year (see Election Voter Setup).', 1;

    -- the candidates: parsed into a table (a comma list, no function needed)
    CREATE TABLE #C (ElectionContributorsID int PRIMARY KEY);

    IF @method = 1
    BEGIN
        DECLARE @s varchar(max) = ISNULL(@Candidates, ''), @p int, @tok varchar(30);

        WHILE LEN(@s) > 0
        BEGIN
            SET @p = CHARINDEX(',', @s);
            SET @tok = LTRIM(RTRIM(CASE WHEN @p = 0 THEN @s ELSE LEFT(@s, @p - 1) END));
            SET @s = CASE WHEN @p = 0 THEN '' ELSE SUBSTRING(@s, @p + 1, LEN(@s)) END;

            IF @tok <> ''
            BEGIN
                IF ISNUMERIC(@tok) = 0
                    THROW 50005, 'The list of candidates is not valid.', 1;

                IF NOT EXISTS (SELECT 1 FROM #C WHERE ElectionContributorsID = CONVERT(int, @tok))
                    INSERT #C VALUES (CONVERT(int, @tok));
            END
        END

        SELECT @cnt = COUNT(*) FROM #C;

        IF @cnt = 0
            THROW 50006, 'Select at least one candidate.', 1;

        -- every candidate must be a valid choice of this election year
        IF EXISTS (SELECT 1 FROM #C x
                   WHERE NOT EXISTS (SELECT 1
                                     FROM dbo.tb_Election_Contributors c
                                     JOIN dbo.tb_Election_Position p ON p.ElectionPositionID = c.ElectionPositionID
                                     WHERE c.ElectionContributorsID = x.ElectionContributorsID AND c.ElectionYearID = @year
                                       AND p.ElectionYearID = @year AND p.VotingRequired = 1
                                       AND c.Withdraw IS NULL AND ISNULL(CONVERT(varchar(5), c.Unopposed), '0') IN ('0', 'False')))
            THROW 50007, 'A selected candidate is not on the ballot of this election year (withdrawn, unopposed or another year).', 1;

        -- no more votes in a position than its seats
        SELECT TOP 1 @msg = 'You can select at most ' + CONVERT(varchar(10), ISNULL(p.Sits, 1)) + ' member(s) for ' + p.PositionName + ', ' + CONVERT(varchar(10), COUNT(*)) + ' were selected.'
        FROM #C x
        JOIN dbo.tb_Election_Contributors c ON c.ElectionContributorsID = x.ElectionContributorsID
        JOIN dbo.tb_Election_Position p ON p.ElectionPositionID = c.ElectionPositionID
        GROUP BY p.ElectionPositionID, p.PositionName, p.Sits
        HAVING COUNT(*) > ISNULL(p.Sits, 1);

        IF @msg IS NOT NULL
            THROW 50008, @msg, 1;
    END

    BEGIN TRAN;

    IF EXISTS (SELECT 1 FROM dbo.tb_Election_Votes_Cast_List WITH (UPDLOCK, HOLDLOCK)
               WHERE ElectionYearID = @year AND VoterMemberID = @voter)
    BEGIN
        ROLLBACK TRAN;
        THROW 50009, 'This member has already voted in this election year.', 1;
    END

    INSERT INTO dbo.tb_Election_Votes_Cast_List (CompanyID, ElectionYearID, VoterMemberID, CastingMethod, TransDate)
    VALUES (CONVERT(int, @CompanyID), @year, @voter, @method, GETDATE());

    SET @listId = SCOPE_IDENTITY();

    IF @method = 1
        INSERT INTO dbo.tb_Election_Votes_Cast (VotesCasterListID, CompanyID, ElectionYearID, VoterMemberID, CastingMethod, ElectionContributorsID, ElectionPositionID, Votes)
        SELECT @listId, CONVERT(int, @CompanyID), @year, @voter, 1, c.ElectionContributorsID, c.ElectionPositionID, 1
        FROM #C x JOIN dbo.tb_Election_Contributors c ON c.ElectionContributorsID = x.ElectionContributorsID;

    COMMIT TRAN;

    SELECT VotesCasterListID = @listId;
END
GO

/* ---- 4 result ---- */
IF OBJECT_ID('dbo.sp_Election_Result', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Election_Result AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Election_Result
(
    @CompanyID      varchar(50),
    @ElectionYearID varchar(50)
)
AS
BEGIN
    SET NOCOUNT ON;

    -- 1 turnout
    SELECT Voters      = COUNT(*)
         , Computerized = SUM(CASE WHEN CONVERT(varchar(5), l.CastingMethod) = '1' THEN 1 ELSE 0 END)
         , Manual       = SUM(CASE WHEN CONVERT(varchar(5), l.CastingMethod) = '0' THEN 1 ELSE 0 END)
         , ActiveMembers = (SELECT COUNT(*) FROM dbo.tb_member_mst m LEFT JOIN dbo.tb_Election_Voter_Rule r ON CONVERT(varchar(50), r.ElectionYearID) = @ElectionYearID
                            WHERE CONVERT(varchar(50), m.CompanyID) = @CompanyID AND ISNULL(m.Del, 0) = 0 AND CONVERT(varchar(5), m.Status) = '0'     -- members who may vote in this year
                              AND (CONVERT(varchar(5), m.DughterOfJamat) = '0' OR (CONVERT(varchar(5), m.DughterOfJamat) = '1' AND ISNULL(r.AllowDOJ, 0) = 1) OR (CONVERT(varchar(5), m.DughterOfJamat) = '2' AND ISNULL(r.AllowOverseas, 0) = 1)))
    FROM dbo.tb_Election_Votes_Cast_List l
    WHERE CONVERT(varchar(50), l.ElectionYearID) = @ElectionYearID;     -- (old rows carry another CompanyID: the election year is the filter)

    -- 2 the candidates of every position with their votes (computerized votes), ranked inside the position
    SELECT p.ElectionPositionID, p.PositionName, Sits = ISNULL(p.Sits, 1), OrderID = ISNULL(p.OrderID, 0)
         , VotingRequired = CASE WHEN p.VotingRequired = 1 THEN 'Opposed' ELSE 'Unopposed' END
         , c.ElectionContributorsID, m.MemberShipNo, m.MemberName, m.MemberFatherName, Family = fam.FamilyName, m.PicPath
         , Unopposed = CASE WHEN ISNULL(CONVERT(varchar(5), c.Unopposed), '0') IN ('1', 'True') THEN 'Yes' ELSE 'No' END
         , Withdrawn = CASE WHEN c.Withdraw IS NULL THEN 'No' ELSE 'Yes' END
         , Elected = CASE WHEN ISNULL(CONVERT(varchar(5), c.Elected), '0') IN ('1', 'True') THEN 'Yes' ELSE 'No' END
         , Votes = (SELECT COUNT(*) FROM dbo.tb_Election_Votes_Cast v WHERE v.ElectionContributorsID = c.ElectionContributorsID AND v.ElectionYearID = c.ElectionYearID)
    FROM dbo.tb_Election_Position p
    JOIN dbo.tb_Election_Years y ON y.ElectionYearID = p.ElectionYearID
    JOIN dbo.tb_Election_Contributors c ON c.ElectionPositionID = p.ElectionPositionID AND c.ElectionYearID = p.ElectionYearID
    JOIN dbo.tb_member_mst m ON m.memberId = c.MemberID
    LEFT JOIN dbo.tb_member_family_mst fam ON fam.FamilyID = m.FamilyID
    WHERE CONVERT(varchar(50), p.ElectionYearID) = @ElectionYearID AND CONVERT(varchar(50), y.CompanyID) = @CompanyID
    ORDER BY ISNULL(p.OrderID, 0), p.PositionName,
             (SELECT COUNT(*) FROM dbo.tb_Election_Votes_Cast v WHERE v.ElectionContributorsID = c.ElectionContributorsID AND v.ElectionYearID = c.ElectionYearID) DESC, m.MemberName;

    -- 3 who voted (not for whom)
    SELECT l.VotesCasterListID, m.MemberShipNo, m.MemberName, m.MemberFatherName, Family = fam.FamilyName
         , Method = CASE CONVERT(varchar(5), l.CastingMethod) WHEN '1' THEN 'Computerized' WHEN '0' THEN 'Manual' ELSE '' END
         , VotedAt = l.TransDate
    FROM dbo.tb_Election_Votes_Cast_List l
    JOIN dbo.tb_member_mst m ON m.memberId = l.VoterMemberID
    LEFT JOIN dbo.tb_member_family_mst fam ON fam.FamilyID = m.FamilyID
    WHERE CONVERT(varchar(50), l.ElectionYearID) = @ElectionYearID
    ORDER BY l.TransDate, l.VotesCasterListID;
END
GO

/* ---- menu entries (same roles as the Election Year menu) ---- */
IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = 'ElectionYear.aspx')
    RAISERROR('ElectionYear.aspx not found in User_RoleAccessMaster - menu entries NOT added.', 16, 1)
ELSE
BEGIN
    DECLARE @pages TABLE (Title varchar(100), Page varchar(100), Ord int);
    INSERT @pages VALUES ('Election Voting', 'ElectionVoting.aspx', 1), ('Election Result', 'ElectionResult.aspx', 2), ('Election Voter Setup', 'ElectionVoterSetup.aspx', 3);

    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT p.Title, p.Page, '', '', '', s.GroupName, ISNULL(s.Sort, 0) + p.Ord, s.CompanyID
    FROM dbo.User_RoleAccessMaster s CROSS JOIN @pages p
    WHERE s.ForMenu = 'ElectionYear.aspx'
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x WHERE x.ForMenu = p.Page AND x.CompanyID = s.CompanyID);

    DECLARE @cols nvarchar(max), @sel nvarchar(max);

    SELECT @cols = STUFF((SELECT ', ' + QUOTENAME(c.name) FROM sys.columns c
                          WHERE c.object_id = OBJECT_ID('dbo.User_RoleAccessDetail') AND c.is_identity = 0 AND c.is_computed = 0
                            AND c.name <> 'RoleAccessMasterId' ORDER BY c.column_id FOR XML PATH('')), 1, 2, ''),
           @sel  = STUFF((SELECT ', d.' + QUOTENAME(c.name) FROM sys.columns c
                          WHERE c.object_id = OBJECT_ID('dbo.User_RoleAccessDetail') AND c.is_identity = 0 AND c.is_computed = 0
                            AND c.name <> 'RoleAccessMasterId' ORDER BY c.column_id FOR XML PATH('')), 1, 2, '');

    DECLARE @sql nvarchar(max) = N'
    INSERT INTO dbo.User_RoleAccessDetail (RoleAccessMasterId, ' + @cols + N')
    SELECT n.RoleAccessMasterId, ' + @sel + N'
    FROM dbo.User_RoleAccessMaster n
    JOIN dbo.User_RoleAccessMaster s ON s.ForMenu = ''ElectionYear.aspx'' AND s.CompanyID = n.CompanyID
    JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = s.RoleAccessMasterId
    WHERE n.ForMenu IN (''ElectionVoting.aspx'', ''ElectionResult.aspx'', ''ElectionVoterSetup.aspx'')
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessDetail x
                      WHERE x.RoleAccessMasterId = n.RoleAccessMasterId AND x.RoleId = d.RoleId);';
    EXEC sys.sp_executesql @sql;
END
GO

-- check
SELECT m.ForMenu, m.MenuName, m.GroupName, m.CompanyID, COUNT(d.RoleId) AS Roles
FROM dbo.User_RoleAccessMaster m
LEFT JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId
WHERE m.ForMenu IN ('ElectionYear.aspx', 'ElectionVoting.aspx', 'ElectionResult.aspx', 'ElectionVoterSetup.aspx')
GROUP BY m.ForMenu, m.MenuName, m.GroupName, m.CompanyID;
GO

SET NOEXEC OFF;
GO
