/* ==========================================================================
   Double Posted Vouchers Check (Accounts -> Double Posted Vouchers, Admin/VoucherDoublePostCheck.aspx)
   Run once on the website database (KSVJClone). Safe to run again.

   KSVJ has no purchase invoices (the AH Denim page checked those); here the check is on the vouchers (PV, RV, JV).
   A voucher is DOUBLE POSTED when its ledger (Account_Transaction) holds the same line more than once: same voucher,
   same voucher line (VoucherDetailId), same account, same debit and credit. That happens when Post / Save & Lock is
   clicked twice (e.g. RV 128199 of 05-Mar-2022: posted twice, 2 seconds apart) - the account balances then count the
   amount twice.

     sp_Voucher_DoublePost_List     vouchers of a period with repeated ledger lines (one row per voucher) and, second
                                    result, vouchers marked posted that have NO ledger lines at all (for information)
     sp_Voucher_DoublePost_Preview  the ledger lines of the chosen vouchers: Keep (first copy) / Remove (repeated copy)
     sp_Voucher_DoublePost_Fix      removes the repeated copies so each ledger line is there once (the first copy, with its
                                    member / nature tag, stays); every removed line is first saved in
                                    Account_Transaction_DoublePost_Bak (with who and when), and the voucher must still
                                    balance afterwards, otherwise nothing is changed
   Menu entry: "Double Posted Vouchers" (Accounts), same roles as Fiscal Year (admin only).
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO
SET QUOTED_IDENTIFIER ON;
GO

/* backup of every removed ledger line: same columns as Account_Transaction (created empty from it) + who / when */
IF OBJECT_ID('dbo.Account_Transaction_DoublePost_Bak', 'U') IS NULL
BEGIN
    -- (through UNION ALL so the copy has no IDENTITY column)
    SELECT * INTO dbo.Account_Transaction_DoublePost_Bak
    FROM (SELECT * FROM dbo.Account_Transaction WHERE 1 = 0 UNION ALL SELECT * FROM dbo.Account_Transaction WHERE 1 = 0) x;
    ALTER TABLE dbo.Account_Transaction_DoublePost_Bak ADD RemovedOn datetime NULL, RemovedBy varchar(50) NULL;
END
GO

/* chosen voucher ids "1,2,3" -> table (digits and commas only) */
IF OBJECT_ID('dbo.fnVoucherIdList') IS NULL
    EXEC('CREATE FUNCTION dbo.fnVoucherIdList (@Ids varchar(max)) RETURNS @t TABLE (VoucherId bigint PRIMARY KEY) AS BEGIN RETURN END');
GO
ALTER FUNCTION dbo.fnVoucherIdList (@Ids varchar(max))
RETURNS @t TABLE (VoucherId bigint PRIMARY KEY)
AS
BEGIN
    DECLARE @s varchar(max), @p int, @v varchar(30);
    SET @s = REPLACE(ISNULL(@Ids, ''), ' ', '') + ',';

    WHILE LEN(@s) > 0
    BEGIN
        SET @p = CHARINDEX(',', @s);
        SET @v = LEFT(@s, @p - 1);
        SET @s = SUBSTRING(@s, @p + 1, LEN(@s));

        IF @v <> '' AND @v NOT LIKE '%[^0-9]%' AND LEN(@v) <= 18
            AND NOT EXISTS (SELECT 1 FROM @t WHERE VoucherId = CONVERT(bigint, @v))
            INSERT INTO @t VALUES (CONVERT(bigint, @v));
    END
    RETURN;
END
GO

/* ---- list ---- */
IF OBJECT_ID('dbo.sp_Voucher_DoublePost_List', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Voucher_DoublePost_List AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Voucher_DoublePost_List
    @CompanyID   varchar(20) = NULL,
    @DateFrom    varchar(20) = NULL,       -- yyyy-MM-dd, voucher date
    @DateTo      varchar(20) = NULL,
    @VoucherType varchar(10) = NULL        -- PV / RV / JV, empty = all
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @from datetime, @to datetime;
    SET @from = CASE WHEN ISDATE(@DateFrom) = 1 THEN CONVERT(datetime, @DateFrom, 120) ELSE '19000101' END;
    SET @to   = CASE WHEN ISDATE(@DateTo) = 1 THEN DATEADD(DAY, 1, CONVERT(datetime, @DateTo, 120)) ELSE '99991231' END;
    SET @VoucherType = ISNULL(@VoucherType, '');

    -- 1. vouchers with repeated ledger lines
    SELECT m.VoucherId, m.VoucherType, m.VoucherDate, m.Narration,
           fy.YearName AS FiscalYear,
           CASE WHEN dbo.fnFiscalYearIsOpen(CONVERT(varchar(50), m.CompanyId), m.FiscalYearId) = 1 THEN 'Open' ELSE 'Closed' END AS FiscalYearStatus,
           l.LedgerLines, l.RepeatedLines, l.RepeatedDebit,
           (SELECT SUM(ISNULL(d.Debit, 0) + ISNULL(d.Credit, 0)) FROM dbo.Account_VoucherEDetail d WHERE d.VoucherId = m.VoucherId) AS VoucherAmount,
           l.FirstPostedOn, l.LastPostedOn
    FROM dbo.Account_VoucherEMaster m
    JOIN (SELECT x.VoucherId,
                 COUNT(*) AS LedgerLines,
                 SUM(CASE WHEN x.Copy > 1 THEN 1 ELSE 0 END) AS RepeatedLines,
                 SUM(CASE WHEN x.Copy > 1 THEN ISNULL(x.Debit, 0) ELSE 0 END) AS RepeatedDebit,
                 MIN(x.LastUpdateDate) AS FirstPostedOn, MAX(x.LastUpdateDate) AS LastPostedOn
          FROM (SELECT t.VoucherId, t.Debit, t.LastUpdateDate,
                       ROW_NUMBER() OVER (PARTITION BY t.VoucherId, t.VoucherDetailId, t.AccountIDNew, t.Debit, t.Credit
                                          ORDER BY t.AccountTransactionId) AS Copy
                FROM dbo.Account_Transaction t
                WHERE t.VoucherId IS NOT NULL
                  AND (CONVERT(varchar(20), t.CompanyId) = @CompanyID OR ISNULL(@CompanyID, '') IN ('', '0'))) x
          GROUP BY x.VoucherId
          HAVING SUM(CASE WHEN x.Copy > 1 THEN 1 ELSE 0 END) > 0) l ON l.VoucherId = m.VoucherId
    LEFT JOIN dbo.FiscalYear fy ON fy.FiscalYearId = m.FiscalYearId
    WHERE m.VoucherDate >= @from AND m.VoucherDate < @to
      AND (@VoucherType = '' OR m.VoucherType = @VoucherType)
      AND (CONVERT(varchar(20), m.CompanyId) = @CompanyID OR ISNULL(@CompanyID, '') IN ('', '0'))
    ORDER BY m.VoucherDate, m.VoucherId;

    -- 2. information: marked posted, but nothing in the ledger
    SELECT m.VoucherId, m.VoucherType, m.VoucherDate, m.Narration,
           (SELECT SUM(ISNULL(d.Debit, 0) + ISNULL(d.Credit, 0)) FROM dbo.Account_VoucherEDetail d WHERE d.VoucherId = m.VoucherId) AS VoucherAmount
    FROM dbo.Account_VoucherEMaster m
    WHERE ISNULL(m.IsPost, 0) = 1
      AND m.VoucherDate >= @from AND m.VoucherDate < @to
      AND (@VoucherType = '' OR m.VoucherType = @VoucherType)
      AND (CONVERT(varchar(20), m.CompanyId) = @CompanyID OR ISNULL(@CompanyID, '') IN ('', '0'))
      AND NOT EXISTS (SELECT 1 FROM dbo.Account_Transaction t WHERE t.VoucherId = m.VoucherId)
    ORDER BY m.VoucherDate, m.VoucherId;
END
GO

/* ---- preview of the chosen vouchers ---- */
IF OBJECT_ID('dbo.sp_Voucher_DoublePost_Preview', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Voucher_DoublePost_Preview AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Voucher_DoublePost_Preview
    @CompanyID  varchar(20) = NULL,
    @VoucherIds varchar(max) = NULL        -- "1,2,3"
AS
BEGIN
    SET NOCOUNT ON;

    SELECT x.VoucherId, x.VoucherType, x.AccountTransactionId AS LedgerId, x.VoucherDetailId AS VoucherLine,
           x.AccountIDNew AS AccountId, a.AccountTitle AS AccountName, x.Debit, x.Credit, x.PostedOn, x.PostedBy,
           CASE WHEN x.Copy > 1 THEN 'Remove (repeated copy)' ELSE 'Keep' END AS WhatHappens
    FROM (SELECT t.VoucherId, t.TransTag AS VoucherType, t.AccountTransactionId, t.VoucherDetailId, t.AccountIDNew,
                 t.Debit, t.Credit, t.LastUpdateDate AS PostedOn, t.LastUpdateUser AS PostedBy, t.CompanyId,
                 ROW_NUMBER() OVER (PARTITION BY t.VoucherId, t.VoucherDetailId, t.AccountIDNew, t.Debit, t.Credit
                                    ORDER BY t.AccountTransactionId) AS Copy
          FROM dbo.Account_Transaction t
          JOIN dbo.fnVoucherIdList(@VoucherIds) v ON v.VoucherId = t.VoucherId
          WHERE CONVERT(varchar(20), t.CompanyId) = @CompanyID OR ISNULL(@CompanyID, '') IN ('', '0')) x
    LEFT JOIN dbo.Account_Master1 a ON a.AccountID = x.AccountIDNew AND a.CompanyID = x.CompanyId
    ORDER BY x.VoucherId, x.VoucherDetailId, x.AccountTransactionId;
END
GO

/* ---- fix: keep each ledger line once ---- */
IF OBJECT_ID('dbo.sp_Voucher_DoublePost_Fix', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Voucher_DoublePost_Fix AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Voucher_DoublePost_Fix
    @CompanyID  varchar(20) = NULL,
    @VoucherIds varchar(max) = NULL,       -- "1,2,3"
    @UserId     varchar(50) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @r TABLE (VoucherId bigint, Result varchar(10), Message varchar(300), LinesRemoved int, AmountRemoved decimal(18,2));
    DECLARE @v bigint, @n int, @amt decimal(18,2), @diff decimal(18,2);

    DECLARE c CURSOR LOCAL FAST_FORWARD FOR SELECT VoucherId FROM dbo.fnVoucherIdList(@VoucherIds);
    OPEN c;
    FETCH NEXT FROM c INTO @v;
    WHILE @@FETCH_STATUS = 0
    BEGIN
        BEGIN TRY
            BEGIN TRAN;

            IF OBJECT_ID('tempdb..#rm') IS NOT NULL DROP TABLE #rm;

            SELECT x.AccountTransactionId, x.Debit
            INTO #rm
            FROM (SELECT t.AccountTransactionId, t.Debit,
                         ROW_NUMBER() OVER (PARTITION BY t.VoucherId, t.VoucherDetailId, t.AccountIDNew, t.Debit, t.Credit
                                            ORDER BY t.AccountTransactionId) AS Copy
                  FROM dbo.Account_Transaction t WITH (UPDLOCK, HOLDLOCK)
                  WHERE t.VoucherId = @v
                    AND (CONVERT(varchar(20), t.CompanyId) = @CompanyID OR ISNULL(@CompanyID, '') IN ('', '0'))) x
            WHERE x.Copy > 1;

            SELECT @n = COUNT(*), @amt = SUM(ISNULL(Debit, 0)) FROM #rm;

            IF @n = 0
            BEGIN
                COMMIT;
                INSERT INTO @r VALUES (@v, 'OK', 'Nothing repeated in the ledger of this voucher (already fixed?).', 0, 0);
            END
            ELSE
            BEGIN
                INSERT INTO dbo.Account_Transaction_DoublePost_Bak
                SELECT t.*, GETDATE(), @UserId
                FROM dbo.Account_Transaction t JOIN #rm r ON r.AccountTransactionId = t.AccountTransactionId;

                DELETE t FROM dbo.Account_Transaction t JOIN #rm r ON r.AccountTransactionId = t.AccountTransactionId;

                SELECT @diff = ROUND(SUM(ISNULL(Debit, 0)) - SUM(ISNULL(Credit, 0)), 2) FROM dbo.Account_Transaction WHERE VoucherId = @v;

                IF ISNULL(@diff, 0) <> 0
                BEGIN
                    ROLLBACK;
                    INSERT INTO @r VALUES (@v, 'ERR', 'Not changed: after removing the repeated lines the voucher would not balance (debit - credit = '
                                               + CONVERT(varchar(30), @diff) + '). Check it on the Vouchers List.', 0, 0);
                END
                ELSE
                BEGIN
                    COMMIT;
                    INSERT INTO @r VALUES (@v, 'OK', 'Repeated ledger lines removed; each line is now posted once.', @n, @amt);
                END
            END

            DROP TABLE #rm;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK;
            INSERT INTO @r VALUES (@v, 'ERR', LEFT(ERROR_MESSAGE(), 300), 0, 0);
        END CATCH

        FETCH NEXT FROM c INTO @v;
    END
    CLOSE c;
    DEALLOCATE c;

    SELECT VoucherId, Result, Message, LinesRemoved, AmountRemoved FROM @r ORDER BY VoucherId;
END
GO

/* ---- menu entry: Accounts -> Double Posted Vouchers, roles of Fiscal Year (admin) ---- */
DECLARE @f varchar(100), @n varchar(100), @c varchar(100);
DECLARE @cols nvarchar(max), @sel nvarchar(max), @sql nvarchar(max);
SELECT @f = 'VoucherDoublePostCheck.aspx', @n = 'Double Posted Vouchers', @c = 'FiscalYear.aspx';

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
    SELECT @n, @f, '', '', '', s.GroupName, ISNULL(s.Sort, 0) + 1, s.CompanyID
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

-- check: menu entry, and the double posted vouchers found now
SELECT m.ForMenu, m.MenuName, m.GroupName, m.CompanyID, COUNT(d.RoleId) AS Roles
FROM dbo.User_RoleAccessMaster m
LEFT JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId
WHERE m.ForMenu IN ('FiscalYear.aspx', 'VoucherDoublePostCheck.aspx')
GROUP BY m.ForMenu, m.MenuName, m.GroupName, m.CompanyID;

EXEC dbo.sp_Voucher_DoublePost_List;
GO

SET NOEXEC OFF;
GO
