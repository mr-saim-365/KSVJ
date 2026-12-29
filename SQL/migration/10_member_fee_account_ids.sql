USE [KSVJClone];
GO
/* ==========================================================================
   STEP 10 (UNDO) - member fee receipts: put the account id back to the old id
   The ids are copied as they are, so tb_member_monthly_fee.AccountID must hold the old (= current) account ids again.
   An earlier version of the migration had translated them (1306001 -> 130060001). tb_member_monthly_fee.PreviousAccountID
   holds the old value of every translated row; rows added later with a new id are translated back through Account_IdMap.
   RUN THIS BEFORE 99_rollback.sql (it needs Account_IdMap and PreviousAccountID). Safe to run twice.
   ========================================================================== */
SET NOCOUNT ON;
SET XACT_ABORT ON;

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.tb_member_monthly_fee_bak_ids') IS NULL
    SELECT AccountID, PreviousAccountID, Id = IDENTITY(int,1,1), BackedUpOn = GETDATE()
    INTO dbo.tb_member_monthly_fee_bak_ids
    FROM dbo.tb_member_monthly_fee WHERE 1 = 0;
GO

BEGIN TRY
    BEGIN TRAN;

    DECLARE @a int = 0, @b int = 0;

    IF COL_LENGTH('dbo.tb_member_monthly_fee', 'PreviousAccountID') IS NOT NULL
    BEGIN
        UPDATE f SET f.AccountID = f.PreviousAccountID, f.PreviousAccountID = NULL
        FROM dbo.tb_member_monthly_fee f
        WHERE f.PreviousAccountID IS NOT NULL;
        SET @a = @@ROWCOUNT;
    END

    -- rows that carry a new id without a saved previous id
    IF OBJECT_ID('dbo.Account_IdMap') IS NOT NULL
    BEGIN
        UPDATE f SET f.AccountID = m.OldAccountID
        FROM dbo.tb_member_monthly_fee f
        JOIN dbo.Account_IdMap m ON m.NewAccountID = f.AccountID AND m.NewCompanyID = 1
        WHERE m.OldAccountID <> m.NewAccountID;
        SET @b = @@ROWCOUNT;
    END

    COMMIT TRAN;
    SELECT 'Fee rows put back from PreviousAccountID' AS What, @a AS Rows
    UNION ALL SELECT 'Fee rows put back through Account_IdMap', @b;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRAN;
    DECLARE @Err nvarchar(2000) = ERROR_MESSAGE();
    THROW 50010, @Err, 1;
END CATCH
GO

SELECT AccountID, COUNT(*) AS FeeRows FROM dbo.tb_member_monthly_fee
WHERE NULLIF(AccountID, '') IS NOT NULL GROUP BY AccountID ORDER BY COUNT(*) DESC;
GO

SET NOEXEC OFF;
GO