USE [KSVJClone];
GO
/* ==========================================================================
   STEP 01 - helper tables (the "previous id  <->  new id" cross reference)
   Safe to run more than once.

   Migration_Log       what ran, when, how many rows
   Account_IdMap       one row per migrated account: old (previous) id and new id
   FiscalYear_IdMap    one row per migrated fiscal year: old id and new id (same number)
   FiscalYearOB.PreviousAccountID   new column: the previous account id of an opening balance row
   Account_Master1.TotLevel, Level1 .. Level6   computed columns: kept at the original id lengths (1, 2, 4, 7, 10 digits)
   ========================================================================== */
SET NOCOUNT ON;

IF OBJECT_ID('dbo.Migration_Log') IS NULL
    CREATE TABLE dbo.Migration_Log
    (
        LogId      int IDENTITY(1,1) CONSTRAINT PK_Migration_Log PRIMARY KEY,
        Step       varchar(60)   NOT NULL,
        RunOn      datetime      NOT NULL CONSTRAINT DF_Migration_Log_RunOn DEFAULT (GETDATE()),
        RunBy      sysname       NOT NULL CONSTRAINT DF_Migration_Log_RunBy DEFAULT (SUSER_SNAME()),
        RowsCopied int           NULL,
        Note       nvarchar(500) NULL
    );
GO

IF OBJECT_ID('dbo.Account_IdMap') IS NULL
    CREATE TABLE dbo.Account_IdMap
    (
        MapId          int IDENTITY(1,1) CONSTRAINT PK_Account_IdMap PRIMARY KEY,
        OldCompanyID   int          NOT NULL,
        NewCompanyID   int          NOT NULL,
        OldAccountID   varchar(16)  NOT NULL,      -- previous account id (1 to 10 digits)
        NewAccountID   varchar(16)  NOT NULL,      -- new account id (the same as the old id: ids are copied as they are)
        AccountTitle   varchar(80)  NULL,
        IsHeadAccount  varchar(1)   NULL,
        OldParentID    varchar(11)  NULL,
        NewParentID    varchar(11)  NULL,
        OldTotLevel    int          NULL,
        NewTotLevel    int          NULL,
        IdRule         varchar(200) NULL,          -- how the new id was produced
        MigratedOn     datetime     NOT NULL CONSTRAINT DF_Account_IdMap_On DEFAULT (GETDATE()),
        CONSTRAINT UQ_Account_IdMap_Old UNIQUE (OldCompanyID, OldAccountID),
        CONSTRAINT UQ_Account_IdMap_New UNIQUE (NewCompanyID, NewAccountID)
    );
GO

IF OBJECT_ID('dbo.FiscalYear_IdMap') IS NULL
    CREATE TABLE dbo.FiscalYear_IdMap
    (
        OldCompanyID   int          NOT NULL,
        OldFiscalYearId int         NOT NULL,
        NewCompanyID   int          NOT NULL,
        NewFiscalYearId int         NOT NULL,
        YearName       varchar(100) NULL,
        MigratedOn     datetime     NOT NULL CONSTRAINT DF_FiscalYear_IdMap_On DEFAULT (GETDATE()),
        CONSTRAINT PK_FiscalYear_IdMap PRIMARY KEY (OldCompanyID, OldFiscalYearId)
    );
GO

IF COL_LENGTH('dbo.FiscalYearOB', 'PreviousAccountID') IS NULL
    ALTER TABLE dbo.FiscalYearOB ADD PreviousAccountID varchar(16) NULL;
GO

-- Account_Master1.TotLevel and Level1..Level6 are COMPUTED columns: they work out the level from the LENGTH of AccountID
-- (1, 2, 4, 7, 10 digits - the ids are copied as they are). An earlier version of this migration changed them for longer ids;
-- they are put back to the original definition of the old database (same as [KSVJ].dbo.Account_Master1).
-- (Nothing writes to computed columns, so step 03 does not insert them.)
IF EXISTS (SELECT 1 FROM sys.computed_columns
           WHERE object_id = OBJECT_ID('dbo.Account_Master1') AND name = 'TotLevel' AND definition NOT LIKE '%(14)%')
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.Account_Master1 WHERE LEN(AccountID) NOT IN (1, 2, 4, 7, 10, 13, 14))
    BEGIN
        RAISERROR('Account_Master1 still has accounts with the longer ids of the earlier version: run 99_rollback.sql first, then this step. Nothing changed.', 16, 1);
        RETURN;
    END

    -- two indexes (step 07) carry TotLevel: drop them, they are created again below
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_Master1_Parent' AND object_id = OBJECT_ID('dbo.Account_Master1'))
        DROP INDEX IX_Account_Master1_Parent ON dbo.Account_Master1;
    IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_Master1_Head' AND object_id = OBJECT_ID('dbo.Account_Master1'))
        DROP INDEX IX_Account_Master1_Head ON dbo.Account_Master1;

    ALTER TABLE dbo.Account_Master1 DROP COLUMN Level6, Level5, Level4, Level3, Level2, Level1, TotLevel;

    ALTER TABLE dbo.Account_Master1 ADD
        TotLevel AS (CASE LEN([AccountID]) WHEN 1 THEN 1 WHEN 2 THEN 2 WHEN 4 THEN 3 WHEN 7 THEN 4 WHEN 10 THEN 5 WHEN 14 THEN 6 END),
        Level1   AS (CASE WHEN LEN([AccountID]) > 1  THEN SUBSTRING([AccountID], 1, 1)  END),
        Level2   AS (CASE WHEN LEN([AccountID]) >= 2  THEN SUBSTRING([AccountID], 1, 2)  END),
        Level3   AS (CASE WHEN LEN([AccountID]) >= 4  THEN SUBSTRING([AccountID], 1, 4)  END),
        Level4   AS (CASE WHEN LEN([AccountID]) >= 7  THEN SUBSTRING([AccountID], 1, 7)  END),
        Level5   AS (CASE WHEN LEN([AccountID]) >= 10 THEN SUBSTRING([AccountID], 1, 10) END),
        Level6   AS (CASE WHEN LEN([AccountID]) >= 13 THEN SUBSTRING([AccountID], 1, 14) END);

    EXEC (N'CREATE NONCLUSTERED INDEX IX_Account_Master1_Parent ON dbo.Account_Master1 (CompanyID, IsChildOf) INCLUDE (AccountTitle, IsHeadAccount, IsActive, TotLevel, nature);');
    EXEC (N'CREATE NONCLUSTERED INDEX IX_Account_Master1_Head ON dbo.Account_Master1 (CompanyID, IsHeadAccount, IsActive) INCLUDE (AccountTitle, TotLevel, nature, Type);');
END
GO
INSERT INTO dbo.Migration_Log (Step, Note)
SELECT '01_prepare', 'helper tables ready'
WHERE NOT EXISTS (SELECT 1 FROM dbo.Migration_Log WHERE Step = '01_prepare');
GO
PRINT 'Step 01 done: Migration_Log, Account_IdMap, FiscalYear_IdMap, FiscalYearOB.PreviousAccountID are ready.';
GO
