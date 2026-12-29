/* ==========================================================================
   New registration / update information: one CNIC = one membership
   Run once on the website database (KSVJClone) AFTER member_cnic_unique.sql (needs dbo.fn_CnicKey). Safe to run again.

   Every registration (Mode NEW) and every update request (Mode UPD, and UPLOAD when the admin applies it) goes through
   sp_tb_member_mst_temp. A guard at the top of that procedure refuses a CNIC that
     - already belongs to another member (not deleted), or
     - belongs to a registration that is waiting for approval,
   with a clear message. dbo.fn_CnicKey ignores dashes / spaces; 'N/A' and incomplete numbers are never treated as duplicates;
   a member whose CNIC is not changed can still send an update (the old duplicates in the data do not block him).
   Only the guard block was added to the procedure; nothing else in it changed.
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.fn_CnicKey', 'FN') IS NULL
BEGIN
    RAISERROR('Run member_cnic_unique.sql first (dbo.fn_CnicKey is missing). Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO
/*====================================================================
  6) MASTER  (COPY | UPD | UPLOAD)  -- unchanged logic; cascades DEL via
     each detail UPLOAD's delete step
====================================================================*/
ALTER PROCEDURE [dbo].[sp_tb_member_mst_temp]
(
     @Mode              varchar(20)  = NULL   -- COPY | UPD | UPLOAD
    ,@memberId          varchar(500) = NULL
    ,@MemberShipNo      varchar(500) = NULL
    ,@MemberName        varchar(500) = NULL
    ,@MemberFatherName  varchar(500) = NULL
    ,@PostalAddress     varchar(500) = NULL
    ,@CellNo            varchar(500) = NULL
    ,@EmailID           varchar(500) = NULL
    ,@CNICNo            varchar(500) = NULL
    ,@BloodGroupid      varchar(500) = NULL
    ,@DOB               varchar(500) = NULL
	,@TransDate               varchar(500) = NULL
    ,@MemberShipDt      varchar(500) = NULL
    ,@Gender            varchar(500) = NULL
    ,@Status            varchar(500) = NULL
    ,@FamilyID          varchar(500) = NULL
    ,@CompanyID         varchar(500) = NULL
    ,@PicPath           varchar(500) = NULL
    ,@DughterofJamat    varchar(100) = NULL
    ,@MemberFatherID    varchar(100) = NULL
    ,@MemberTitle       varchar(100) = NULL
    ,@MaritalStatus     varchar(100) = NULL
    ,@EducationID       varchar(100) = NULL
    ,@OccupationID      varchar(100) = NULL
    ,@FromCountryID     varchar(500) = NULL
    ,@FromCityID        varchar(500) = NULL
	,@ReferenceID        varchar(500) = NULL
	,@ReferenceNum    varchar(500) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @err varchar(2000);
    DECLARE @rtn int, @dbaction varchar(255);

    ------------------------------------------------------------------ one CNIC = one membership
    -- NEW (registration), UPD (update request), UPLOAD (update request applied): the CNIC must not belong to another member
    -- (not deleted) nor to a registration that is waiting for approval. dbo.fn_CnicKey ignores dashes / spaces and returns NULL for
    -- 'N/A' and incomplete numbers. A member whose CNIC is not changed can still send an update (old duplicates do not block him).
    IF @Mode IN ('NEW', 'UPD', 'UPLOAD')
    BEGIN
        DECLARE @ck varchar(13), @isReg bit, @self varchar(20), @oNo varchar(100), @oName varchar(500), @cm varchar(400);

        SET @isReg = CASE WHEN @Mode = 'NEW' THEN 1
                          WHEN EXISTS (SELECT 1 FROM dbo.tb_member_mst_temp WHERE memberId = @memberId AND NewRegisterationFlag = 1) THEN 1
                          ELSE 0 END;
        SET @ck   = dbo.fn_CnicKey(CASE WHEN @Mode = 'UPLOAD' THEN (SELECT CNICNo FROM dbo.tb_member_mst_temp WHERE memberId = @memberId) ELSE @CNICNo END);
        SET @self = CASE WHEN @isReg = 1 THEN '' ELSE CONVERT(varchar(20), @memberId) END;

        IF @ck IS NOT NULL AND @isReg = 0
           AND EXISTS (SELECT 1 FROM dbo.tb_member_mst WHERE CONVERT(varchar(20), memberId) = @self AND dbo.fn_CnicKey(CNICNo) = @ck)
            SET @ck = NULL;     -- CNIC not changed

        IF @ck IS NOT NULL
        BEGIN
            SELECT TOP 1 @oNo = MemberShipNo, @oName = MemberName
            FROM dbo.tb_member_mst
            WHERE Del = '0' AND dbo.fn_CnicKey(CNICNo) = @ck AND CONVERT(varchar(20), memberId) <> @self
            ORDER BY memberId;

            IF @oNo IS NOT NULL
            BEGIN
                SET @cm = 'This CNIC already has a membership (' + @oNo + ' - ' + ISNULL(@oName, '') + '). One CNIC can have only one membership.';
                ;THROW 99990, @cm, 1;
            END

            IF EXISTS (SELECT 1 FROM dbo.tb_member_mst_temp
                       WHERE NewRegisterationFlag = 1 AND dbo.fn_CnicKey(CNICNo) = @ck
                         AND CONVERT(varchar(20), memberId) <> CASE WHEN @isReg = 1 THEN ISNULL(@memberId, '') ELSE '' END)
            BEGIN
                ;THROW 99990, 'A registration with this CNIC is already waiting for approval. One CNIC can have only one membership.', 1;
            END
        END
    END

    ------------------------------------------------------------------ COPY (stage)
    IF @Mode = 'COPY'
    BEGIN
        BEGIN TRY
            IF EXISTS (SELECT 1 FROM dbo.tb_member_mst_temp WHERE MemberID = @memberId)
                RETURN 0;   -- already staged; resume existing edit

            INSERT INTO dbo.tb_member_mst_temp
            (
                memberId, CompanyID, TransDate, MemberShipDt, MemberShipNo, MemberTitle,
                MemberName, MemberFatherName, FatherMemberID, FamilyID, FromCountryID,
                FromCityID, PostalAddress, CellNo, EmailID, CNICNo, BloodGroupID,
                 DOB, Gender, Status,PicPath, QRCode, Del,DughterOfJamat,
                MaritalStatus, Age18, Age18Dt,CurrentCountry,
                CurrentCity, IsUpdatedFlag, NewRegisterationFlag
            )
            SELECT
                memberId, CompanyID, TransDate, MemberShipDt, MemberShipNo, MemberTitle,
                MemberName, MemberFatherName, FatherMemberID, FamilyID, FromCountryID,
                FromCityID,PostalAddress, CellNo, EmailID, CNICNo, BloodGroupID,
                DOB, Gender, Status, PicPath, QRCode, Del, DughterOfJamat,MaritalStatus,
                DATEDIFF(YEAR, DOB, GETDATE()) -
                    CASE
                        WHEN DATEPART(MONTH, DOB) > DATEPART(MONTH, GETDATE())
                          OR (DATEPART(MONTH, DOB) = DATEPART(MONTH, GETDATE())
                              AND DATEPART(DAY, DOB) > DATEPART(DAY, GETDATE()))
                        THEN 1 ELSE 0
                    END,
                CASE WHEN DOB IS NOT NULL THEN DATEADD(YEAR, 18, DOB) - 1 ELSE NULL END,
                 CurrentCountry, CurrentCity,
                IsUpdatedFlag, NewRegisterationFlag
            FROM dbo.tb_member_mst
            WHERE memberId = @memberId;

            DELETE FROM tb_member_edu_det_temp          WHERE memberId = @memberId;
            DELETE FROM tb_member_professional_det_temp WHERE memberId = @memberId;
            DELETE FROM tb_member_wife_det_temp         WHERE memberId = @memberId;
            DELETE FROM tb_member_child_det_temp        WHERE memberId = @memberId;

            EXEC dbo.sp_tb_member_wife_det_temp         @MemberID = @memberId, @Mode = 'COPY';
            EXEC dbo.sp_tb_member_child_det_temp        @MemberID = @memberId, @Mode = 'COPY';
            --EXEC dbo.sp_tb_member_living_det_temp       @MemberID = @memberId, @Mode = 'COPY';
            EXEC dbo.sp_tb_member_professional_det_temp @MemberID = @memberId, @Mode = 'COPY';
            EXEC dbo.sp_tb_member_edu_det_temp          @MemberID = @memberId, @Mode = 'COPY';

            RETURN 0;
        END TRY
        BEGIN CATCH
            SET @err = 'MASTER COPY error: ' + ERROR_MESSAGE();
            ;THROW 99991, @err, 1;
        END CATCH
    END

    ------------------------------------------------------------------ UPD (edit temp)
    IF @Mode = 'UPD'
    BEGIN
        --SET @dbaction = 'update';
        --EXEC @rtn = sp_tb_member_mst_chk
        --      @dbaction=@dbaction, @memberId=@memberId, @MemberShipNo=@MemberShipNo
        --    , @MemberName=@MemberName, @MemberFatherName=@MemberFatherName
        --    , @PostalAddress=@PostalAddress,@CellNo=@CellNo
        --    , @EmailID=@EmailID, @CNICNo=@CNICNo, @BloodGroupid=@BloodGroupid
        --    , @DOB=@DOB, @MemberShipDt=@MemberShipDt, @Gender=@Gender, @Status=@Status
        --    , @FamilyID=@FamilyID, @CompanyID=@CompanyID,@PicPath=@PicPath;

        --IF @rtn != 0
        --    RETURN @rtn;

        BEGIN TRY
            BEGIN TRAN;
            UPDATE tb_member_mst_temp SET
                 MemberShipNo     = @MemberShipNo
                ,MemberName       = @MemberName
                ,MemberFatherName = @MemberFatherName
                ,PostalAddress    = @PostalAddress
                ,CellNo           = @CellNo
                ,EmailID          = @EmailID
                ,CNICNo           = @CNICNo
                ,BloodGroupID     = @BloodGroupID
                ,DOB              = @DOB
                ,MemberShipDt     = @MemberShipDt
                ,Gender           = @Gender
                ,Status           = @Status
                ,FamilyID         = @FamilyID
                ,CompanyID        = @CompanyID
                --,PicPath        = @PicPath
                ,Del              = '0'
                ,DughterofJamat   = @DughterofJamat
                ,FatherMemberID   = @MemberFatherID
                ,MemberTitle      = @MemberTitle
                ,MaritalStatus    = @MaritalStatus
                ,FromCountryID    = @FromCountryID
                ,FromCityID       = @FromCityID
            WHERE memberId = @memberId;

            ---- cascade MaritalStatus to child TEMP (not live)
            --IF EXISTS (
            --    SELECT 1
            --    FROM tb_member_mst_temp a
            --    JOIN tb_member_child_det_temp b ON a.memberChildID = b.memberChildId
            --    WHERE a.memberId = @memberId
            --      AND a.MaritalStatus <> b.MaritalStatus
            --      AND a.CompanyID = b.CompanyID
            --)
            --BEGIN
            --    UPDATE b SET b.MaritalStatus = @MaritalStatus
            --    FROM tb_member_mst_temp a
            --    JOIN tb_member_child_det_temp b ON a.memberChildID = b.memberChildId
            --    WHERE a.memberId = @memberId
            --      AND a.MaritalStatus <> b.MaritalStatus
            --      AND a.CompanyID = b.CompanyID;
            --END

            COMMIT TRAN;
            SELECT @memberId;
            RETURN 0;
        END TRY
        BEGIN CATCH
            IF @@TRANCOUNT > 0 ROLLBACK TRAN;
            SET @err = 'MASTER UPD error: ' + ERROR_MESSAGE();
            ;THROW 99992, @err, 1;
        END CATCH
    END

    
    ------------------------------------------------------------------ UPD (edit temp)
    IF @Mode = 'NEW'
    BEGIN TRY
        BEGIN TRAN;

		    DECLARE @NewMemberID INT;

    -- Get next MemberID from sequence
    SET @NewMemberID = NEXT VALUE FOR dbo.MemberTempSequence;

            INSERT INTO tb_member_mst_temp
            (
                  memberId,MemberName, MemberFatherName
                ,PostalAddress, CellNo, EmailID, CNICNo
                ,BloodGroupID, DOB, MemberShipDt, Gender
                ,Status,FamilyID, CompanyID, TransDate
                --, PicPath
                ,Del, DughterofJamat, FatherMemberID, MemberTitle
                ,MaritalStatus, FromCountryID, FromCityID,ReferenceID,ReferenceNum,NewRegisterationFlag
            )
            VALUES
            (
                 @NewMemberID,@MemberName
                ,@MemberFatherName, @PostalAddress, @CellNo
                ,@EmailID, @CNICNo, @BloodGroupID, @DOB
                ,@MemberShipDt, @Gender, @Status,@FamilyID, @CompanyID, @TransDate
                --,@PicPath
                ,'0', @DughterofJamat, @MemberFatherID, @MemberTitle
                ,@MaritalStatus, @FromCountryID, @FromCityID,@ReferenceID,@ReferenceNum,'1'
            );

    COMMIT TRAN;
    --SELECT MemberId=@@IDENTITY;

	-- Return the newly generated MemberID
    SELECT MemberId = @NewMemberID;

    RETURN 0;
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRAN;
    SET @err = 'MASTER INS error: ' + ERROR_MESSAGE();
    ;THROW 99991, @err, 1;
END CATCH

    ------------------------------------------------------------------ UPLOAD (master row only)
    -- NOTE: master-only now. The cascade of detail UPLOADs and the temp
    -- cleanup are done by the orchestrator sp_tb_member_mst_temp_upload,
    -- which calls this proc as one of the six.
    IF @Mode = 'UPLOAD'
    BEGIN
        BEGIN TRY
            UPDATE L
            SET  L.MemberShipNo     = T.MemberShipNo
                ,L.MemberName       = T.MemberName
                ,L.MemberFatherName = T.MemberFatherName
                ,L.PostalAddress    = T.PostalAddress
                ,L.CellNo           = T.CellNo
                ,L.EmailID          = T.EmailID
                ,L.CNICNo           = T.CNICNo
                ,L.BloodGroupID     = T.BloodGroupID
                ,L.DOB              = T.DOB
                ,L.MemberShipDt     = T.MemberShipDt
                ,L.Gender           = T.Gender
                ,L.Status           = T.Status
                ,L.FamilyID         = T.FamilyID
                ,L.CompanyID        = T.CompanyID
                ,L.Del              = T.Del
                ,L.DughterOfJamat   = T.DughterOfJamat
                ,L.FatherMemberID   = T.FatherMemberID
                ,L.MemberTitle      = T.MemberTitle
                ,L.MaritalStatus    = T.MaritalStatus
                ,L.FromCountryID    = T.FromCountryID
                ,L.FromCityID       = T.FromCityID
                ,L.PicPath        = T.PicPath   
            FROM dbo.tb_member_mst L
            INNER JOIN dbo.tb_member_mst_temp T ON T.memberId = L.memberId
            WHERE T.memberId = @memberId;

            RETURN 0;
        END TRY
        BEGIN CATCH
            SET @err = 'MASTER UPLOAD error: ' + ERROR_MESSAGE();
            ;THROW 99993, @err, 1;
        END CATCH
    END

    ;THROW 99998, 'Invalid @Mode. Use COPY, UPD or UPLOAD.', 1;
END
GO

SET NOEXEC OFF;
GO
