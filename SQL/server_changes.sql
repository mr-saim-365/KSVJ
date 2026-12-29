/* ==========================================================================
   KSVJ - database changes for the server (run in this order, once)
   Run the whole file in SQL Server Management Studio on the database the
   website uses (select the database in the toolbar first). Safe to run again.

   1. tb_NewsLetter.Description  -> nvarchar(max)   (long newsletter text)
   2. sp_tb_NewsLetter_ins       -> @Description nvarchar(max)
   3. tb_member_mst.EmergencyContactNo column       (ID card emergency number)
      tb_member_mst_temp.EmergencyContactNo           (same, for registrations / update requests)

   4. "Member ID Card" menu entry in User_RoleAccessMaster / User_RoleAccessDetail
      (copied from the Member List entry, same roles and access)
   ========================================================================== */


/* ---- 1. Newsletter description column ---- */
IF EXISTS (SELECT 1 FROM INFORMATION_SCHEMA.COLUMNS
           WHERE TABLE_NAME = 'tb_NewsLetter' AND COLUMN_NAME = 'Description'
             AND CHARACTER_MAXIMUM_LENGTH <> -1)
    ALTER TABLE dbo.tb_NewsLetter ALTER COLUMN [Description] nvarchar(max) NULL;
GO


/* ---- 2. Newsletter insert procedure ---- */
ALTER PROCEDURE [dbo].[sp_tb_NewsLetter_ins]
(
     @Id                  int = NULL
    ,@MemberId            int = NULL
    ,@CompanyID           varchar(100) = NULL
    ,@TransDate           datetime = NULL
    ,@UploadDate          datetime = NULL
    ,@ExecutionDate       datetime = NULL
    ,@DocTitle            varchar(500) = NULL
    ,@DocPath             nvarchar(400) = NULL
    ,@FileExtenstion      varchar(50) = NULL
    ,@IsBulletNews        varchar(100) = NULL
    ,@Description         nvarchar(max) = NULL      -- was nvarchar(500)
    ,@PicturePath         nvarchar(400) = NULL
)
AS
BEGIN

    SET NOCOUNT ON;

    DECLARE
         @errornumber int
        ,@errormessage varchar(255)
        ,@dbaction varchar(255)
        ,@rtn int
        ,@NewId int;


    SET @dbaction = 'insert';


    EXEC @rtn = sp_tb_NewsLetter_chk
          @dbaction = @dbaction
        , @Id = @Id;


    IF @rtn != 0
    BEGIN
        RETURN @rtn;
    END;


    BEGIN TRAN;


    INSERT INTO tb_NewsLetter
    (
          CompanyID
        , TransDate
        , UploadDate
        , ExecutionDate
        , DocTitle
        , DocPath
        , FileExtenstion
        , IsBulletNews
        , Description
        , PicturePath
    )
    VALUES
    (
          @CompanyID
        , @TransDate
        , @UploadDate
        , @ExecutionDate
        , @DocTitle
        , @DocPath
        , @FileExtenstion
        , @IsBulletNews
        , @Description
        , @PicturePath
    );


    IF @@ERROR != 0
    BEGIN
        ROLLBACK TRAN;

        THROW 99999,
              'An error has occurred inserting data into the table',
              1;

        RETURN 99999;
    END;


    SET @NewId = CONVERT(int, SCOPE_IDENTITY());


    COMMIT TRAN;


    -- Return generated newsletter ID
    SELECT @NewId AS Id;


    RETURN 0;

END
GO


/* ---- 3. Member emergency contact column ---- */
IF COL_LENGTH('dbo.tb_member_mst', 'EmergencyContactNo') IS NULL
    ALTER TABLE dbo.tb_member_mst ADD EmergencyContactNo varchar(30) NULL;
GO


/* ---- 3b. Same column on the pending registration / update-request table ---- */
IF COL_LENGTH('dbo.tb_member_mst_temp', 'EmergencyContactNo') IS NULL
    ALTER TABLE dbo.tb_member_mst_temp ADD EmergencyContactNo varchar(30) NULL;
GO


/* ---- 4. "Member ID Card" menu entry (role access) ----
   Copies the Member List menu entry: same group, same companies, and the same
   roles with the same access flags. So everyone who sees Member List (staff and
   the member role) also sees ID Card; change per role later on the Role Access
   screen if needed. Safe to run again (it never inserts twice). */
IF NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster WHERE ForMenu = 'MemberList.aspx')
    RAISERROR('MemberList.aspx not found in User_RoleAccessMaster - menu entry NOT added.', 16, 1)
ELSE
BEGIN
    INSERT INTO dbo.User_RoleAccessMaster (MenuName, ForMenu, ForNew, ForUpdate, ForDelete, GroupName, Sort, CompanyID)
    SELECT 'Member ID Card', 'MemberIdCard.aspx', '', '', '', s.GroupName, ISNULL(s.Sort, 0) + 1, s.CompanyID
    FROM dbo.User_RoleAccessMaster s
    WHERE s.ForMenu = 'MemberList.aspx'
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessMaster x
                      WHERE x.ForMenu = 'MemberIdCard.aspx' AND x.CompanyID = s.CompanyID);

    -- copy every column of the Member List role rows (the detail table has more columns on some databases,
    -- e.g. LastUpdateBy NOT NULL); only the menu id changes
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
    JOIN dbo.User_RoleAccessMaster s ON s.ForMenu = ''MemberList.aspx'' AND s.CompanyID = n.CompanyID
    JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = s.RoleAccessMasterId
    WHERE n.ForMenu = ''MemberIdCard.aspx''
      AND NOT EXISTS (SELECT 1 FROM dbo.User_RoleAccessDetail x
                      WHERE x.RoleAccessMasterId = n.RoleAccessMasterId AND x.RoleId = d.RoleId);';
    EXEC sys.sp_executesql @sql;
END
GO

-- check: the new menu entry and the roles that got it
SELECT m.RoleAccessMasterId, m.MenuName, m.ForMenu, m.GroupName, m.Sort, m.CompanyID,
       d.RoleId, d.IsNew, d.IsUpdate, d.IsDelete
FROM dbo.User_RoleAccessMaster m
LEFT JOIN dbo.User_RoleAccessDetail d ON d.RoleAccessMasterId = m.RoleAccessMasterId
WHERE m.ForMenu IN ('MemberList.aspx', 'MemberIdCard.aspx')
ORDER BY m.CompanyID, m.ForMenu, d.RoleId;
GO


/* ---- check (optional) ---- */
SELECT TABLE_NAME, COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH
FROM INFORMATION_SCHEMA.COLUMNS
WHERE (TABLE_NAME = 'tb_NewsLetter' AND COLUMN_NAME = 'Description')
   OR (TABLE_NAME IN ('tb_member_mst', 'tb_member_mst_temp') AND COLUMN_NAME = 'EmergencyContactNo');
-- expected: Description = -1 (max), EmergencyContactNo = 30 (two rows: tb_member_mst and tb_member_mst_temp)
GO
