USE [KSVJClone];
GO
/* ==========================================================================
   STEP 12 (UNDO) - put the stored procedures back to their original text
   An earlier version of the migration replaced old account ids typed in procedures (financial statements, health checks,
   voucher drop-downs ...) by the new longer ids. The ids are copied as they are now, so the procedures must keep the
   original text. The original text of each procedure is in dbo.Migration_ProcBackup (saved before it was changed).
   - PREVIEW first (@Confirm = 'NO', the default): lists what would be put back.
   - With @Confirm = 'YES': every saved procedure is restored with ALTER (the oldest saved text of a procedure is used).
   The two report procedures of step 13 are not touched here (step 13 is run again afterwards).
   RUN THIS BEFORE 99_rollback.sql. Safe to run twice.
   ========================================================================== */
SET NOCOUNT ON;

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

DECLARE @Confirm varchar(3) = 'NO';      -- change to 'YES' to restore the procedures

IF OBJECT_ID('dbo.Migration_ProcBackup') IS NULL
BEGIN
    SELECT 'Nothing to put back: dbo.Migration_ProcBackup does not exist (step 12 was never run here).' AS Message;
    RETURN;
END

IF OBJECT_ID('tempdb..#undo') IS NOT NULL DROP TABLE #undo;
SELECT b.ProcName, Definition = b.Definition
INTO #undo
FROM dbo.Migration_ProcBackup b
WHERE b.ProcName NOT LIKE '% before step 13'
  AND b.BackupId = (SELECT MIN(x.BackupId) FROM dbo.Migration_ProcBackup x WHERE x.ProcName = b.ProcName);

SELECT u.ProcName, CASE WHEN OBJECT_ID('dbo.' + u.ProcName) IS NULL THEN 'procedure not found - skipped' ELSE 'will be restored' END AS Action
FROM #undo u ORDER BY u.ProcName;

IF @Confirm <> 'YES'
BEGIN
    SELECT 'PREVIEW ONLY - nothing changed. Set @Confirm = YES at the top and run again.' AS Message;
    RETURN;
END

DECLARE @name sysname, @def nvarchar(max), @pos int, @ok int = 0, @fail int = 0;
DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT ProcName, Definition FROM #undo WHERE OBJECT_ID('dbo.' + ProcName) IS NOT NULL;
OPEN c;
FETCH NEXT FROM c INTO @name, @def;
WHILE @@FETCH_STATUS = 0
BEGIN
    -- header: the first CREATE that is followed (after any white space) by PROC / FUNC / VIEW becomes ALTER
    SET @pos = CHARINDEX('CREATE', @def);
    WHILE @pos > 0
    BEGIN
        IF LEFT(LTRIM(REPLACE(REPLACE(REPLACE(SUBSTRING(@def, @pos + 6, 40), CHAR(9), ' '), CHAR(13), ' '), CHAR(10), ' ')), 4) IN ('PROC', 'FUNC', 'VIEW')
            BREAK;
        SET @pos = CHARINDEX('CREATE', @def, @pos + 6);
    END
    IF @pos > 0 SET @def = STUFF(@def, @pos, 6, 'ALTER ');

    BEGIN TRY
        EXEC sys.sp_executesql @def;
        SET @ok += 1;
    END TRY
    BEGIN CATCH
        SET @fail += 1;
        PRINT 'FAILED: ' + @name + ' - ' + ERROR_MESSAGE();
    END CATCH
    FETCH NEXT FROM c INTO @name, @def;
END
CLOSE c; DEALLOCATE c;

SELECT @ok AS ProceduresRestored, @fail AS Failed;
GO

SET NOEXEC OFF;
GO