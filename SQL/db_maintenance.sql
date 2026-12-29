/* ==========================================================================
   Database Maintenance page (Configuration -> Database Maintenance, Admin/DbMaintenance.aspx)
   Ported from AH Denim (its Master_Sp_* procedures). Run once on the website database (KSVJClone). Safe to run again.
   Changes no business data.

     DbMaint_RunLog                  every run of the page (preview or real) - who, when, how long, OK / FAILED, messages
     TableSizeHistory                table sizes per day (filled by "Log table sizes now" and by the full maintenance)
     sp_DbMaint_HealthCheck          read-only: missing indexes, fragmentation, stale statistics, biggest tables, top waits
     sp_DbMaint_UpdateStaleStatistics @DryRun 1 = list only, 0 = UPDATE STATISTICS on the stale tables (light)
     sp_DbMaint_RebuildIndexes       @DryRun 1 = list only, 0 = REORGANIZE 10-30% / REBUILD > 30% fragmented indexes
                                     (a rebuild locks its table while it runs - the page asks for a typed confirmation)
     sp_DbMaint_LogTableSizes        today's table sizes into TableSizeHistory
     sp_DbMaint_RunAll               statistics + indexes + sizes in one call (also for Windows Task Scheduler / SQL Agent:
                                         sqlcmd -S <server> -d KSVJClone -E -Q "EXEC sp_DbMaint_RunAll @DryRun = 0"  weekly, Sunday night)
     sp_DbMaint_DiskReport           read-only: database files, drive free space, fragmentation summary, worst 20 indexes
     sp_DbMaint_BusySessions         number of other sessions running a query / holding a transaction (a rebuild waits for 0)
     sp_DbMaint_RunLog_Add / _List   the run log
   Menu entry: "Database Maintenance" (Configuration), same roles as Fiscal Year (admin only).

   Permissions: the health check / disk report read server views; when the website login lacks VIEW SERVER STATE those
   sections show a message instead of failing. Updating statistics and rebuilding indexes need ALTER on the tables
   (db_owner / db_ddladmin).
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID('dbo.DbMaint_RunLog', 'U') IS NULL
    CREATE TABLE dbo.DbMaint_RunLog (
        RunId       int IDENTITY(1,1) CONSTRAINT PK_DbMaint_RunLog PRIMARY KEY,
        ActionName  varchar(30)   NOT NULL,
        IsDryRun    bit           NOT NULL,
        RunBy       nvarchar(100) NULL,
        StartedOn   datetime      NOT NULL CONSTRAINT DF_DbMaint_RunLog_Started DEFAULT (GETDATE()),
        DurationSec int           NULL,
        Status      varchar(20)   NULL,      -- OK / FAILED
        Messages    nvarchar(max) NULL
    );
GO

IF OBJECT_ID('dbo.TableSizeHistory', 'U') IS NULL
    CREATE TABLE dbo.TableSizeHistory (
        SnapshotDate date          NOT NULL,
        TableName    sysname       NOT NULL,
        RowCounts    bigint        NULL,
        TotalSpaceMB decimal(12,2) NULL,
        UsedSpaceMB  decimal(12,2) NULL,
        CONSTRAINT PK_TableSizeHistory PRIMARY KEY (SnapshotDate, TableName)
    );
GO

/* ---- health check (read-only) ---- */
IF OBJECT_ID('dbo.sp_DbMaint_HealthCheck', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_DbMaint_HealthCheck AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_DbMaint_HealthCheck
AS
BEGIN
    SET NOCOUNT ON;

    -- 1. missing indexes SQL Server has noticed since its last restart (higher impact = bigger win)
    BEGIN TRY
        SELECT TOP 20
            OBJECT_NAME(mid.object_id) AS TableName,
            CAST(migs.avg_total_user_cost * migs.avg_user_impact * (migs.user_seeks + migs.user_scans) AS decimal(18,2)) AS EstimatedImpact,
            migs.user_seeks AS UserSeeks, migs.user_scans AS UserScans,
            mid.equality_columns AS EqualityColumns, mid.inequality_columns AS InequalityColumns, mid.included_columns AS IncludedColumns
        FROM sys.dm_db_missing_index_group_stats migs
        JOIN sys.dm_db_missing_index_groups mig ON migs.group_handle = mig.index_group_handle
        JOIN sys.dm_db_missing_index_details mid ON mig.index_handle = mid.index_handle
        WHERE mid.database_id = DB_ID()
        ORDER BY EstimatedImpact DESC;
    END TRY
    BEGIN CATCH
        PRINT 'Missing indexes not available: ' + ERROR_MESSAGE();
    END CATCH

    -- 2. fragmented indexes: > 30% = REBUILD, 10-30% = REORGANIZE (tiny indexes ignored)
    BEGIN TRY
        SELECT OBJECT_NAME(ips.object_id) AS TableName, i.name AS IndexName,
               CAST(ips.avg_fragmentation_in_percent AS decimal(5,1)) AS FragmentationPercent, ips.page_count AS Pages
        FROM sys.dm_db_index_physical_stats(DB_ID(), NULL, NULL, NULL, 'LIMITED') ips
        JOIN sys.indexes i ON ips.object_id = i.object_id AND ips.index_id = i.index_id
        WHERE ips.page_count > 100 AND ips.avg_fragmentation_in_percent > 10
        ORDER BY ips.avg_fragmentation_in_percent DESC;
    END TRY
    BEGIN CATCH
        PRINT 'Fragmentation not available: ' + ERROR_MESSAGE();
    END CATCH

    -- 3. statistics with changed rows since their last update
    BEGIN TRY
        SELECT OBJECT_NAME(s.object_id) AS TableName, s.name AS StatName,
               STATS_DATE(s.object_id, s.stats_id) AS LastUpdated,
               sp.rows AS RowCounts, sp.rows_sampled AS RowsSampled, sp.modification_counter AS ChangedRows
        FROM sys.stats s
        CROSS APPLY sys.dm_db_stats_properties(s.object_id, s.stats_id) sp
        WHERE OBJECTPROPERTY(s.object_id, 'IsUserTable') = 1
          AND sp.modification_counter > 0
        ORDER BY sp.modification_counter DESC;
    END TRY
    BEGIN CATCH
        PRINT 'Statistics not available: ' + ERROR_MESSAGE();
    END CATCH

    -- 4. biggest tables (rows summed over partitions)
    SELECT TOP 20
        t.name AS TableName,
        SUM(p.rows) AS RowCounts,
        CAST(SUM(a.total_pages) * 8.0 / 1024 AS decimal(12,2)) AS TotalSpaceMB,
        CAST(SUM(a.used_pages) * 8.0 / 1024 AS decimal(12,2)) AS UsedSpaceMB
    FROM sys.tables t
    JOIN sys.indexes i ON t.object_id = i.object_id
    JOIN sys.partitions p ON i.object_id = p.object_id AND i.index_id = p.index_id
    JOIN sys.allocation_units a ON p.partition_id = a.container_id
    WHERE t.is_ms_shipped = 0 AND i.index_id IN (0, 1)
    GROUP BY t.name
    ORDER BY TotalSpaceMB DESC;

    -- 5. what SQL Server waits on most since its last restart (needs VIEW SERVER STATE)
    BEGIN TRY
        SELECT TOP 15 wait_type AS WaitType, CAST(wait_time_ms / 1000.0 AS decimal(18,1)) AS WaitTimeSeconds, waiting_tasks_count AS WaitingTasks
        FROM sys.dm_os_wait_stats
        WHERE wait_type NOT LIKE '%SLEEP%' AND wait_type NOT LIKE 'BROKER%'
          AND wait_type NOT IN ('CLR_SEMAPHORE', 'LAZYWRITER_SLEEP', 'RESOURCE_QUEUE', 'SQLTRACE_BUFFER_FLUSH',
                                'WAITFOR', 'LOGMGR_QUEUE', 'CHECKPOINT_QUEUE', 'REQUEST_FOR_DEADLOCK_SEARCH',
                                'XE_TIMER_EVENT', 'BROKER_TO_FLUSH', 'BROKER_TASK_STOP', 'CLR_MANUAL_EVENT',
                                'CLR_AUTO_EVENT', 'DISPATCHER_QUEUE_SEMAPHORE', 'FT_IFTS_SCHEDULER_IDLE_WAIT',
                                'XE_DISPATCHER_WAIT', 'XE_DISPATCHER_JOIN')
        ORDER BY wait_time_ms DESC;
    END TRY
    BEGIN CATCH
        PRINT 'Wait statistics not available (the database login lacks VIEW SERVER STATE).';
    END CATCH
END
GO

/* ---- stale statistics ---- */
IF OBJECT_ID('dbo.sp_DbMaint_UpdateStaleStatistics', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_DbMaint_UpdateStaleStatistics AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_DbMaint_UpdateStaleStatistics
    @MinModificationRatio float = 0.20,   -- stale when changed rows >= 20% of the rows
    @MinRowCount int = 500,               -- small tables are ignored
    @DryRun bit = 1                       -- 1 = list only, 0 = update them
AS
BEGIN
    SET NOCOUNT ON;

    IF OBJECT_ID('tempdb..#Stale') IS NOT NULL DROP TABLE #Stale;

    SELECT OBJECT_SCHEMA_NAME(s.object_id) AS SchemaName, OBJECT_NAME(s.object_id) AS TableName, s.name AS StatName,
           STATS_DATE(s.object_id, s.stats_id) AS LastUpdated, sp.rows AS RowCounts, sp.modification_counter AS ChangedRows,
           CAST(CAST(sp.modification_counter AS float) / NULLIF(sp.rows, 0) AS decimal(12,2)) AS ChangedRatio
    INTO #Stale
    FROM sys.stats s
    CROSS APPLY sys.dm_db_stats_properties(s.object_id, s.stats_id) sp
    JOIN sys.tables t ON s.object_id = t.object_id
    WHERE t.is_ms_shipped = 0
      AND sp.rows >= @MinRowCount
      AND sp.modification_counter >= sp.rows * @MinModificationRatio;

    -- one UPDATE STATISTICS per table (updates every statistic of that table)
    DECLARE @sql nvarchar(max);
    SET @sql = N'';
    SELECT @sql = @sql + N'UPDATE STATISTICS ' + QUOTENAME(SchemaName) + N'.' + QUOTENAME(TableName) + N';' + CHAR(13) + CHAR(10)
    FROM (SELECT DISTINCT SchemaName, TableName FROM #Stale) x;

    SELECT TableName, StatName, LastUpdated, RowCounts, ChangedRows, ChangedRatio FROM #Stale ORDER BY ChangedRatio DESC;

    IF @DryRun = 1
    BEGIN
        PRINT '--- PREVIEW: nothing executed. Statements that would run: ---';
        PRINT @sql;
    END
    ELSE IF @sql <> N''
    BEGIN
        PRINT '--- Updating statistics ---';
        EXEC sys.sp_executesql @sql;
        PRINT 'Done.';
    END

    DROP TABLE #Stale;
END
GO

/* ---- fragmented indexes ---- */
IF OBJECT_ID('dbo.sp_DbMaint_RebuildIndexes', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_DbMaint_RebuildIndexes AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_DbMaint_RebuildIndexes
    @MinPageCount int = 100,              -- small indexes are ignored
    @ReorganizeThreshold float = 10.0,    -- 10-30% -> REORGANIZE (online, light)
    @RebuildThreshold float = 30.0,       -- > 30% -> REBUILD (locks the table while it runs)
    @DryRun bit = 1                       -- 1 = list only, 0 = run
AS
BEGIN
    SET NOCOUNT ON;

    IF OBJECT_ID('tempdb..#Actions') IS NOT NULL DROP TABLE #Actions;

    SELECT OBJECT_SCHEMA_NAME(ips.object_id) AS SchemaName, OBJECT_NAME(ips.object_id) AS TableName, i.name AS IndexName,
           CAST(ips.avg_fragmentation_in_percent AS decimal(5,1)) AS FragmentationPercent, ips.page_count AS Pages,
           CASE WHEN ips.avg_fragmentation_in_percent > @RebuildThreshold THEN 'REBUILD' ELSE 'REORGANIZE' END AS Action
    INTO #Actions
    FROM sys.dm_db_index_physical_stats(DB_ID(), NULL, NULL, NULL, 'LIMITED') ips
    JOIN sys.indexes i ON ips.object_id = i.object_id AND ips.index_id = i.index_id
    JOIN sys.tables t ON t.object_id = ips.object_id
    WHERE t.is_ms_shipped = 0
      AND ips.page_count > @MinPageCount
      AND ips.avg_fragmentation_in_percent > @ReorganizeThreshold
      AND i.name IS NOT NULL          -- heaps have no index to rebuild
      AND i.is_disabled = 0
      AND ips.alloc_unit_type_desc = 'IN_ROW_DATA';

    DECLARE @n int;
    SELECT @n = COUNT(*) FROM #Actions;
    PRINT CAST(@n AS varchar(10)) + ' index(es) need attention.';

    SELECT TableName, IndexName, FragmentationPercent, Pages, Action FROM #Actions ORDER BY FragmentationPercent DESC;

    DECLARE @sql nvarchar(max);
    SET @sql = N'';
    SELECT @sql = @sql + N'ALTER INDEX ' + QUOTENAME(IndexName) + N' ON ' + QUOTENAME(SchemaName) + N'.' + QUOTENAME(TableName)
                + N' ' + Action + N';' + CHAR(13) + CHAR(10)
    FROM #Actions;

    IF @DryRun = 1
    BEGIN
        PRINT '--- PREVIEW: nothing executed. Statements that would run: ---';
        PRINT @sql;
    END
    ELSE IF @sql <> N''
    BEGIN
        PRINT '--- Reorganizing / rebuilding indexes ---';
        EXEC sys.sp_executesql @sql;
        PRINT 'Done.';
    END

    DROP TABLE #Actions;
END
GO

/* ---- table sizes of today ---- */
IF OBJECT_ID('dbo.sp_DbMaint_LogTableSizes', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_DbMaint_LogTableSizes AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_DbMaint_LogTableSizes
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM dbo.TableSizeHistory WHERE SnapshotDate = CAST(GETDATE() AS date);

    INSERT INTO dbo.TableSizeHistory (SnapshotDate, TableName, RowCounts, TotalSpaceMB, UsedSpaceMB)
    SELECT CAST(GETDATE() AS date), t.name, SUM(p.rows),
           CAST(SUM(a.total_pages) * 8.0 / 1024 AS decimal(12,2)),
           CAST(SUM(a.used_pages) * 8.0 / 1024 AS decimal(12,2))
    FROM sys.tables t
    JOIN sys.indexes i ON t.object_id = i.object_id
    JOIN sys.partitions p ON i.object_id = p.object_id AND i.index_id = p.index_id
    JOIN sys.allocation_units a ON p.partition_id = a.container_id
    WHERE t.is_ms_shipped = 0 AND i.index_id IN (0, 1)
    GROUP BY t.name;

    PRINT CAST(@@ROWCOUNT AS varchar(10)) + ' table sizes logged.';
END
GO

/* ---- everything in one call ---- */
IF OBJECT_ID('dbo.sp_DbMaint_RunAll', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_DbMaint_RunAll AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_DbMaint_RunAll
    @DryRun bit = 1
AS
BEGIN
    SET NOCOUNT ON;

    PRINT '=== Maintenance started: ' + CONVERT(varchar(30), GETDATE(), 120) + ' ===';

    PRINT '--- Step 1: stale statistics ---';
    EXEC dbo.sp_DbMaint_UpdateStaleStatistics @DryRun = @DryRun;

    PRINT '--- Step 2: fragmented indexes ---';
    EXEC dbo.sp_DbMaint_RebuildIndexes @DryRun = @DryRun;

    PRINT '--- Step 3: table sizes ---';
    IF @DryRun = 0
        EXEC dbo.sp_DbMaint_LogTableSizes;
    ELSE
        PRINT '(skipped in preview)';

    PRINT '=== Maintenance finished: ' + CONVERT(varchar(30), GETDATE(), 120) + ' ===';
END
GO

/* ---- disk and fragmentation reports (read-only) ---- */
IF OBJECT_ID('dbo.sp_DbMaint_DiskReport', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_DbMaint_DiskReport AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_DbMaint_DiskReport
    @Part int = 1        -- 1 database files, 2 drive free space, 3 fragmentation summary, 4 worst 20 indexes
AS
BEGIN
    SET NOCOUNT ON;

    IF @Part = 1
        SELECT name AS FileName, type_desc AS FileType, physical_name AS PhysicalPath,
               CAST(size * 8.0 / 1024 AS decimal(12,1)) AS SizeMB,
               CAST(FILEPROPERTY(name, 'SpaceUsed') * 8.0 / 1024 AS decimal(12,1)) AS UsedMB,
               CAST((size - FILEPROPERTY(name, 'SpaceUsed')) * 8.0 / 1024 AS decimal(12,1)) AS FreeInsideFileMB,
               CASE WHEN is_percent_growth = 1 THEN CAST(growth AS varchar(10)) + ' %' ELSE CAST(growth * 8 / 1024 AS varchar(10)) + ' MB' END AS AutoGrowth,
               CASE WHEN max_size = -1 THEN 'Unlimited' ELSE CAST(CAST(max_size * 8.0 / 1024 AS decimal(12,0)) AS varchar(20)) + ' MB' END AS MaxSize
        FROM sys.database_files
        ORDER BY type, file_id;
    ELSE IF @Part = 2
        -- needs VIEW SERVER STATE; the page shows a message when it is refused
        SELECT DISTINCT vs.volume_mount_point AS Drive,
               CAST(vs.total_bytes / 1073741824.0 AS decimal(12,1)) AS TotalGB,
               CAST(vs.available_bytes / 1073741824.0 AS decimal(12,1)) AS FreeGB,
               CAST(vs.available_bytes * 100.0 / vs.total_bytes AS decimal(5,1)) AS FreePercent
        FROM sys.master_files mf
        CROSS APPLY sys.dm_os_volume_stats(mf.database_id, mf.file_id) vs
        WHERE mf.database_id = DB_ID();
    ELSE IF @Part = 3
        SELECT x.FragmentationBand, COUNT(*) AS Indexes, SUM(x.page_count) AS TotalPages
        FROM (SELECT ips.page_count,
                     CASE WHEN ips.avg_fragmentation_in_percent > 30 THEN '3. Over 30% (needs REBUILD)'
                          WHEN ips.avg_fragmentation_in_percent > 10 THEN '2. 10-30% (needs REORGANIZE)'
                          ELSE '1. Under 10% (healthy)' END AS FragmentationBand
              FROM sys.dm_db_index_physical_stats(DB_ID(), NULL, NULL, NULL, 'LIMITED') ips
              WHERE ips.page_count > 100 AND ips.index_id > 0) x
        GROUP BY x.FragmentationBand
        ORDER BY x.FragmentationBand;
    ELSE IF @Part = 4
        SELECT TOP 20 OBJECT_NAME(ips.object_id) AS TableName, i.name AS IndexName,
               CAST(ips.avg_fragmentation_in_percent AS decimal(5,1)) AS FragmentationPercent, ips.page_count AS Pages,
               CAST(ips.page_count * 8.0 / 1024 AS decimal(12,1)) AS SizeMB
        FROM sys.dm_db_index_physical_stats(DB_ID(), NULL, NULL, NULL, 'LIMITED') ips
        JOIN sys.indexes i ON i.object_id = ips.object_id AND i.index_id = ips.index_id
        WHERE ips.page_count > 100 AND ips.avg_fragmentation_in_percent > 10 AND i.name IS NOT NULL
        ORDER BY ips.avg_fragmentation_in_percent DESC;
    ELSE
        RAISERROR('Unknown report part.', 16, 1);
END
GO

/* ---- other sessions busy on this database right now (a rebuild is refused while > 0) ---- */
IF OBJECT_ID('dbo.sp_DbMaint_BusySessions', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_DbMaint_BusySessions AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_DbMaint_BusySessions
AS
BEGIN
    SET NOCOUNT ON;

    -- without VIEW SERVER STATE only the own session is visible: the count is then 0 and the check is skipped
    SELECT COUNT(*) AS BusySessions
    FROM sys.dm_exec_sessions s
    WHERE s.is_user_process = 1 AND s.session_id <> @@SPID AND s.database_id = DB_ID()
      AND (s.open_transaction_count > 0 OR EXISTS (SELECT 1 FROM sys.dm_exec_requests q WHERE q.session_id = s.session_id));
END
GO

/* ---- run log ---- */
IF OBJECT_ID('dbo.sp_DbMaint_RunLog_Add', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_DbMaint_RunLog_Add AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_DbMaint_RunLog_Add
    @ActionName  varchar(30),
    @IsDryRun    bit,
    @RunBy       nvarchar(100) = NULL,
    @StartedOn   datetime = NULL,
    @DurationSec int = NULL,
    @Status      varchar(20) = NULL,
    @Messages    nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.DbMaint_RunLog (ActionName, IsDryRun, RunBy, StartedOn, DurationSec, Status, Messages)
    VALUES (@ActionName, @IsDryRun, @RunBy, ISNULL(@StartedOn, GETDATE()), @DurationSec, @Status, @Messages);
END
GO

IF OBJECT_ID('dbo.sp_DbMaint_RunLog_List', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_DbMaint_RunLog_List AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_DbMaint_RunLog_List
    @Top int = 30
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (@Top) StartedOn, ActionName, CASE IsDryRun WHEN 1 THEN 'Preview' ELSE 'RUN' END AS Mode,
           RunBy, DurationSec, Status
    FROM dbo.DbMaint_RunLog
    ORDER BY RunId DESC;
END
GO

/* ---- menu entry: Configuration -> Database Maintenance, roles of Fiscal Year (admin) ---- */
DECLARE @f varchar(100), @n varchar(100), @c varchar(100), @g varchar(100);
DECLARE @cols nvarchar(max), @sel nvarchar(max), @sql nvarchar(max);
SELECT @f = 'DbMaintenance.aspx', @n = 'Database Maintenance', @c = 'FiscalYear.aspx', @g = 'Admin';

SELECT @cols = STUFF((SELECT ', ' + QUOTENAME(c.name) FROM sys.columns c
                      WHERE c.object_id = OBJECT_ID('dbo.User_RoleAccessDetail') AND c.is_identity = 0 AND c.is_computed = 0
                        AND c.name <> 'RoleAccessMasterId' ORDER BY c.column_id FOR XML PATH('')), 1, 2, ''),
       @sel  = STUFF((SELECT ', d.' + QUOTENAME(c.name) FROM sys.columns c
                      WHERE c.object_id = OBJECT_ID('dbo.User_RoleAccessDetail') AND c.is_identity = 0 AND c.is_computed = 0
                        AND c.name <> 'RoleAccessMasterId' ORDER BY c.column_id FOR XML PATH('')), 1, 2, '');

IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = @c)
    RAISERROR('%s not found in User_RoleAccessMaster - menu entry %s NOT added.', 16, 1, @c, @f);
ELSE
BEGIN
    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT @n, @f, '', '', '', @g, 28, s.CompanyID
    FROM dbo.User_RoleAccessMaster s
    WHERE s.ForMenu = @c
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x WHERE x.ForMenu = @f AND x.CompanyID = s.CompanyID);

    SET @sql = N'
    INSERT INTO dbo.User_RoleAccessDetail (RoleAccessMasterId, ' + @cols + N')
    SELECT n.RoleAccessMasterId, ' + @sel + N'
    FROM dbo.User_RoleAccessMaster n
    JOIN dbo.User_RoleAccessMaster s ON s.ForMenu = @c AND s.CompanyID = n.CompanyID
    JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = s.RoleAccessMasterId
    WHERE n.ForMenu = @f
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessDetail x
                      WHERE x.RoleAccessMasterId = n.RoleAccessMasterId AND x.RoleId = d.RoleId);';
    EXEC sys.sp_executesql @sql, N'@c varchar(100), @f varchar(100)', @c = @c, @f = @f;
END
GO

-- check
SELECT m.ForMenu, m.MenuName, m.GroupName, m.CompanyID, COUNT(d.RoleId) AS Roles
FROM dbo.User_RoleAccessMaster m
LEFT JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId
WHERE m.ForMenu IN ('FiscalYear.aspx', 'DbMaintenance.aspx')
GROUP BY m.ForMenu, m.MenuName, m.GroupName, m.CompanyID;
GO

SET NOEXEC OFF;
GO
