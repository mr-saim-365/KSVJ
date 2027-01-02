/* ==========================================================================
   Cheque printing (Accounts -> Vouchers List -> payment voucher -> Print Cheque, and Accounts -> Cheque Layout)
   Run once on the website database (KSVJClone). Safe to run again. BACK UP FIRST.
   Adds: tables tb_cheque_layout, tb_cheque_printer, tb_cheque_print,
         procedures sp_Cheque_Layout_Get / _Save / _Image, sp_Cheque_Printer_Save / _Delete, sp_Cheque_List, sp_Cheque_Print_Start,
         menu entry "Cheque Layout" (Admin role only).
   Nothing that exists is changed. All positions are millimetres from the top-left corner of the cheque.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

/* ---------------------------------------------------------------- one layout per bank account (1307*) */
IF OBJECT_ID('dbo.tb_cheque_layout', 'U') IS NULL
CREATE TABLE dbo.tb_cheque_layout
(
     CompanyId     int            NOT NULL
    ,BankAccountId varchar(50)    NOT NULL
    ,WidthMm       decimal(6,2)   NOT NULL
    ,HeightMm      decimal(6,2)   NOT NULL
    ,Fields        nvarchar(max)  NOT NULL            -- JSON: the position of every field
    ,IsReady       bit            NOT NULL CONSTRAINT DF_tb_cheque_layout_IsReady DEFAULT (0)     -- tested on plain paper
    ,Scan          varbinary(max) NULL                -- picture of an empty cheque, only a background on the layout page
    ,UpdatedBy     varchar(100)   NULL
    ,UpdatedOn     datetime       NOT NULL CONSTRAINT DF_tb_cheque_layout_UpdatedOn DEFAULT (GETDATE())
    ,CONSTRAINT PK_tb_cheque_layout PRIMARY KEY (CompanyId, BankAccountId)
);
GO

/* ---------------------------------------------------------------- the printers: how the cheque goes in, and the small correction */
IF OBJECT_ID('dbo.tb_cheque_printer', 'U') IS NULL
CREATE TABLE dbo.tb_cheque_printer
(
     PrinterId   int IDENTITY(1,1) NOT NULL CONSTRAINT PK_tb_cheque_printer PRIMARY KEY
    ,CompanyId   int           NOT NULL
    ,PrinterName nvarchar(100) NOT NULL
    ,PageMode    varchar(10)   NOT NULL            -- cheque = page of the cheque size; A4L / A4C / A4R = A4 page, cheque at the left / centre / right
    ,Turn        int           NOT NULL            -- 0, 90, 270
    ,ShiftX      decimal(6,2)  NOT NULL            -- mm, + = to the right
    ,ShiftY      decimal(6,2)  NOT NULL            -- mm, + = down
);
GO

/* ---------------------------------------------------------------- every cheque printed */
IF OBJECT_ID('dbo.tb_cheque_print', 'U') IS NULL
CREATE TABLE dbo.tb_cheque_print
(
     PrintId       int IDENTITY(1,1) NOT NULL CONSTRAINT PK_tb_cheque_print PRIMARY KEY
    ,CompanyId     int           NOT NULL
    ,VoucherId     bigint        NOT NULL
    ,BankAccountId varchar(50)   NOT NULL
    ,ChequeNo      varchar(50)   NOT NULL
    ,ChequeDate    date          NOT NULL
    ,Payee         nvarchar(200) NOT NULL
    ,Amount        decimal(18,2) NOT NULL
    ,Crossed       bit           NOT NULL
    ,IsReprint     bit           NOT NULL
    ,Reason        nvarchar(300) NULL
    ,PrintedBy     varchar(100)  NULL
    ,PrintedOn     datetime      NOT NULL CONSTRAINT DF_tb_cheque_print_PrintedOn DEFAULT (GETDATE())
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_tb_cheque_print_Cheque' AND object_id = OBJECT_ID('dbo.tb_cheque_print'))
    CREATE INDEX IX_tb_cheque_print_Cheque ON dbo.tb_cheque_print (CompanyId, BankAccountId, ChequeNo, PrintId DESC);
GO

/* ---------------------------------------------------------------- 1 = bank accounts, 2 = the layout of @BankAccountId, 3 = printers */
IF OBJECT_ID('dbo.sp_Cheque_Layout_Get', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Cheque_Layout_Get AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Cheque_Layout_Get
(
     @CompanyID     int
    ,@BankAccountId varchar(50) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT a.AccountID, a.AccountTitle, State = CASE WHEN l.BankAccountId IS NULL THEN 'no layout' WHEN l.IsReady = 1 THEN 'ready' ELSE 'not tested' END
    FROM dbo.Account_Master1 a
    LEFT JOIN dbo.tb_cheque_layout l ON l.CompanyId = a.CompanyID AND l.BankAccountId = a.AccountID
    WHERE a.CompanyID = @CompanyID AND a.AccountID LIKE '1307%' AND a.IsHeadAccount = 'N' AND a.IsActive = 'Y'
    ORDER BY a.AccountID;

    SELECT WidthMm, HeightMm, Fields, IsReady, Scan, UpdatedBy, UpdatedOn
    FROM dbo.tb_cheque_layout WHERE CompanyId = @CompanyID AND BankAccountId = @BankAccountId;

    SELECT PrinterId, PrinterName, PageMode, Turn, ShiftX, ShiftY
    FROM dbo.tb_cheque_printer WHERE CompanyId = @CompanyID ORDER BY PrinterName;
END
GO

IF OBJECT_ID('dbo.sp_Cheque_Layout_Save', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Cheque_Layout_Save AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Cheque_Layout_Save
(
     @CompanyID     int
    ,@BankAccountId varchar(50)
    ,@WidthMm       decimal(6,2)
    ,@HeightMm      decimal(6,2)
    ,@Fields        nvarchar(max)
    ,@IsReady       bit
    ,@UserName      varchar(100) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Account_Master1 WHERE CompanyID = @CompanyID AND AccountID = @BankAccountId AND AccountID LIKE '1307%' AND IsHeadAccount = 'N')
    BEGIN
        RAISERROR('Choose a bank account.', 16, 1);
        RETURN;
    END

    UPDATE dbo.tb_cheque_layout
    SET WidthMm = @WidthMm, HeightMm = @HeightMm, Fields = @Fields, IsReady = @IsReady, UpdatedBy = @UserName, UpdatedOn = GETDATE()
    WHERE CompanyId = @CompanyID AND BankAccountId = @BankAccountId;

    IF @@ROWCOUNT = 0
        INSERT INTO dbo.tb_cheque_layout (CompanyId, BankAccountId, WidthMm, HeightMm, Fields, IsReady, UpdatedBy)
        VALUES (@CompanyID, @BankAccountId, @WidthMm, @HeightMm, @Fields, @IsReady, @UserName);
END
GO

/* the scan (after the layout is saved); an empty value removes it */
IF OBJECT_ID('dbo.sp_Cheque_Layout_Image', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Cheque_Layout_Image AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Cheque_Layout_Image
(
     @CompanyID     int
    ,@BankAccountId varchar(50)
    ,@Scan          varbinary(max)
)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.tb_cheque_layout SET Scan = CASE WHEN DATALENGTH(@Scan) > 0 THEN @Scan END
    WHERE CompanyId = @CompanyID AND BankAccountId = @BankAccountId;
END
GO

/* ---------------------------------------------------------------- printers */
IF OBJECT_ID('dbo.sp_Cheque_Printer_Save', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Cheque_Printer_Save AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Cheque_Printer_Save
(
     @CompanyID   int
    ,@PrinterId   int            -- 0 = new
    ,@PrinterName nvarchar(100)
    ,@PageMode    varchar(10)
    ,@Turn        int
    ,@ShiftX      decimal(6,2)
    ,@ShiftY      decimal(6,2)
)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.tb_cheque_printer
    SET PrinterName = @PrinterName, PageMode = @PageMode, Turn = @Turn, ShiftX = @ShiftX, ShiftY = @ShiftY
    WHERE PrinterId = @PrinterId AND CompanyId = @CompanyID;

    IF @@ROWCOUNT = 0
    BEGIN
        INSERT INTO dbo.tb_cheque_printer (CompanyId, PrinterName, PageMode, Turn, ShiftX, ShiftY)
        VALUES (@CompanyID, @PrinterName, @PageMode, @Turn, @ShiftX, @ShiftY);
        SET @PrinterId = CONVERT(int, SCOPE_IDENTITY());
    END

    SELECT PrinterId = @PrinterId;
END
GO

IF OBJECT_ID('dbo.sp_Cheque_Printer_Delete', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Cheque_Printer_Delete AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Cheque_Printer_Delete
(
     @CompanyID int
    ,@PrinterId int
)
AS
BEGIN
    SET NOCOUNT ON;
    DELETE FROM dbo.tb_cheque_printer WHERE PrinterId = @PrinterId AND CompanyId = @CompanyID;
END
GO

/* ---------------------------------------------------------------- the cheques of one payment voucher
   1 = header, 2 = one row per cheque number (lines with the same number are one cheque), 3 = earlier prints, 4 = payee names used before */
IF OBJECT_ID('dbo.sp_Cheque_List', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Cheque_List AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Cheque_List
(
     @CompanyID int
    ,@VoucherId bigint
)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Bank varchar(50), @Date date;
    SELECT @Bank = AccountIDNew, @Date = VoucherDate FROM dbo.Account_VoucherEMaster WHERE CompanyId = @CompanyID AND VoucherId = @VoucherId;

    SELECT m.VoucherId, m.VoucherType, m.VoucherDate, IsPost = CONVERT(bit, ISNULL(m.IsPost, 0)), m.Narration,
           BankAccountId = ISNULL(m.AccountIDNew, ''), BankAccountTitle = ISNULL(a.AccountTitle, ''),
           HasLayout = CONVERT(bit, CASE WHEN l.BankAccountId IS NULL THEN 0 ELSE 1 END), IsReady = ISNULL(l.IsReady, 0)
    FROM dbo.Account_VoucherEMaster m
    LEFT JOIN dbo.Account_Master1 a ON a.CompanyID = m.CompanyId AND a.AccountID = m.AccountIDNew
    LEFT JOIN dbo.tb_cheque_layout l ON l.CompanyId = m.CompanyId AND l.BankAccountId = m.AccountIDNew
    WHERE m.CompanyId = @CompanyID AND m.VoucherId = @VoucherId;

    SELECT ChequeNo = LTRIM(RTRIM(d.ChequeNo)), Lines = COUNT(*), Amount = CONVERT(decimal(18,2), SUM(ISNULL(d.Debit, 0))),
           Dates = COUNT(DISTINCT CASE WHEN d.ChequeDate > '19000101' THEN CONVERT(date, d.ChequeDate) END),
           ChequeDate = ISNULL(MAX(CASE WHEN d.ChequeDate > '19000101' THEN CONVERT(date, d.ChequeDate) END), @Date)     -- no cheque date = the voucher date
    FROM dbo.Account_VoucherEDetail d
    WHERE d.CompanyId = @CompanyID AND d.VoucherId = @VoucherId
      AND LTRIM(RTRIM(ISNULL(d.ChequeNo, ''))) NOT IN ('', '0', 'Cash', 'Online', 'Adv Adj')
    GROUP BY LTRIM(RTRIM(d.ChequeNo))
    HAVING SUM(ISNULL(d.Debit, 0)) > 0
    ORDER BY LTRIM(RTRIM(d.ChequeNo));

    SELECT p.PrintId, p.ChequeNo, p.VoucherId, p.ChequeDate, p.Payee, p.Amount, p.IsReprint, Reason = ISNULL(p.Reason, ''), p.PrintedBy, p.PrintedOn
    FROM dbo.tb_cheque_print p
    WHERE p.CompanyId = @CompanyID AND p.BankAccountId = @Bank
      AND p.ChequeNo IN (SELECT LTRIM(RTRIM(d.ChequeNo)) FROM dbo.Account_VoucherEDetail d WHERE d.CompanyId = @CompanyID AND d.VoucherId = @VoucherId)
    ORDER BY p.PrintId DESC;

    SELECT TOP 300 Payee FROM dbo.tb_cheque_print WHERE CompanyId = @CompanyID GROUP BY Payee ORDER BY MAX(PrintId) DESC;
END
GO

/* ---------------------------------------------------------------- just before the PDF is given: checks again and writes the history
   Result: OK / PRINTED (already printed, a reprint needs a reason) / CHANGED / NOTREADY / BUSY
   Two users at the same time cannot both get the first print (application lock per cheque). */
IF OBJECT_ID('dbo.sp_Cheque_Print_Start', 'P') IS NULL EXEC('CREATE PROCEDURE dbo.sp_Cheque_Print_Start AS RETURN 0');
GO
ALTER PROCEDURE dbo.sp_Cheque_Print_Start
(
     @CompanyID  int
    ,@VoucherId  bigint
    ,@ChequeNo   varchar(50)
    ,@ChequeDate date              -- what is on the PDF: must still be what the voucher says
    ,@Amount     decimal(18,2)
    ,@Payee      nvarchar(200)
    ,@Crossed    bit
    ,@Reason     nvarchar(300) = NULL
    ,@UserName   varchar(100)  = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Result varchar(20) = 'CHANGED', @Bank varchar(50), @VDate date, @Now decimal(18,2), @NowDate date, @Before bit = 0, @Lock int, @Res nvarchar(255);
    SET @Reason = NULLIF(LTRIM(RTRIM(@Reason)), '');

    SELECT @Bank = AccountIDNew FROM dbo.Account_VoucherEMaster WHERE CompanyId = @CompanyID AND VoucherId = @VoucherId;

    BEGIN TRAN;

    SET @Res = N'cheque_print_' + CONVERT(nvarchar(20), @CompanyID) + N'_' + ISNULL(@Bank, '') + N'_' + @ChequeNo;
    EXEC @Lock = sys.sp_getapplock @Resource = @Res, @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;

    IF @Lock < 0
        SET @Result = 'BUSY';
    ELSE IF NOT EXISTS (SELECT 1 FROM dbo.tb_cheque_layout WHERE CompanyId = @CompanyID AND BankAccountId = @Bank AND IsReady = 1)
        SET @Result = 'NOTREADY';
    ELSE
    BEGIN
        -- posted payment voucher, paid from the same bank account, same amount and date as on the PDF
        SELECT @VDate = m.VoucherDate FROM dbo.Account_VoucherEMaster m
        WHERE m.CompanyId = @CompanyID AND m.VoucherId = @VoucherId AND m.VoucherType = 'PV' AND m.IsPost = 1 AND m.AccountIDNew = @Bank AND @Bank LIKE '1307%';

        SELECT @Now = SUM(ISNULL(d.Debit, 0)), @NowDate = ISNULL(MAX(CASE WHEN d.ChequeDate > '19000101' THEN CONVERT(date, d.ChequeDate) END), @VDate)
        FROM dbo.Account_VoucherEDetail d
        WHERE d.CompanyId = @CompanyID AND d.VoucherId = @VoucherId AND LTRIM(RTRIM(d.ChequeNo)) = @ChequeNo;

        IF @VDate IS NOT NULL AND @Now = @Amount AND @NowDate = @ChequeDate
        BEGIN
            IF EXISTS (SELECT 1 FROM dbo.tb_cheque_print WHERE CompanyId = @CompanyID AND BankAccountId = @Bank AND ChequeNo = @ChequeNo)
                SET @Before = 1;

            IF @Before = 1 AND @Reason IS NULL
                SET @Result = 'PRINTED';
            ELSE
            BEGIN
                INSERT INTO dbo.tb_cheque_print (CompanyId, VoucherId, BankAccountId, ChequeNo, ChequeDate, Payee, Amount, Crossed, IsReprint, Reason, PrintedBy)
                VALUES (@CompanyID, @VoucherId, @Bank, @ChequeNo, @ChequeDate, @Payee, @Amount, @Crossed, @Before, CASE WHEN @Before = 1 THEN @Reason END, @UserName);
                SET @Result = 'OK';
            END
        END
    END

    COMMIT TRAN;

    SELECT Result = @Result;
END
GO

/* ---------------------------------------------------------------- menu entry: Accounts -> Cheque Layout, Admin role (1) only.
   Print Cheque has no menu entry: it opens from the voucher, for the roles that have Vouchers List. */
IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = 'VouchersList.aspx')
    RAISERROR('VouchersList.aspx not found in User_RoleAccessMaster - menu entry NOT added.', 16, 1)
ELSE
BEGIN
    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT 'Cheque Layout', 'ChequeLayout.aspx', s.ForNew, s.ForUpdate, s.ForDelete, s.GroupName, ISNULL(s.Sort, 0) + 1, s.CompanyID
    FROM dbo.User_RoleAccessMaster s
    WHERE s.ForMenu = 'VouchersList.aspx'
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x WHERE x.ForMenu = 'ChequeLayout.aspx' AND x.CompanyID = s.CompanyID);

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
    JOIN dbo.User_RoleAccessMaster s ON s.ForMenu = ''VouchersList.aspx'' AND s.CompanyID = n.CompanyID
    JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = s.RoleAccessMasterId
    WHERE n.ForMenu = ''ChequeLayout.aspx''
      AND d.RoleId = 1
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessDetail x
                      WHERE x.RoleAccessMasterId = n.RoleAccessMasterId AND x.RoleId = d.RoleId);';
    EXEC sys.sp_executesql @sql;
END
GO

-- check: the menu entry (Roles must be 1 or more), then the bank accounts that can have a layout
SELECT m.ForMenu, m.MenuName, m.CompanyID, COUNT(d.RoleId) AS Roles
FROM dbo.User_RoleAccessMaster m
LEFT JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId
WHERE m.ForMenu = 'ChequeLayout.aspx'
GROUP BY m.ForMenu, m.MenuName, m.CompanyID;

EXEC dbo.sp_Cheque_Layout_Get @CompanyID = 1;
GO

SET NOEXEC OFF;
GO
