-- Run this file ON ITS OWN, on the database the site uses.
-- Only change vs the old procedure: @Description nvarchar(500) -> nvarchar(max).
-- (The Description column is already nvarchar(max), so no ALTER TABLE is needed.)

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
