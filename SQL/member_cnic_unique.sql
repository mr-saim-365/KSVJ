/* ==========================================================================
   One CNIC = one membership, and "Delete" only tags the member
   Run once on the website database (KSVJClone). Safe to run again. BACK UP FIRST.

   1. dbo.fn_CnicKey        the 13 digits of a CNIC ("42201-1234567-1" -> 4220112345671); NULL when it is not 13 digits, so
                            placeholders such as 'N/A' or half-filled numbers are never treated as a duplicate.
   2. sp_tb_member_mst_chk  (called by the member add / edit / delete procedures)
        insert : refused when another member (not deleted) already has the same CNIC
        update : refused when the CNIC is CHANGED to one that another member already has (a member whose CNIC is not changed
                 can still be edited, so the old duplicates in the data do not block the work on them)
        delete : "Delete" only sets Del = '1' (the record and its fee / wife / child history stay in the database);
                 the old rule "refuse when the member has fee, wife or child records" belonged to a real delete and is removed
   3. sp_tb_member_mst_chk_cnic  (registration form) : same rule, deleted members are not counted.
   Members that were already saved twice with the same CNIC are listed at the end (clean them up from Member Manage).
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.fn_CnicKey', 'FN') IS NOT NULL DROP FUNCTION dbo.fn_CnicKey;
GO
CREATE FUNCTION dbo.fn_CnicKey (@c varchar(100))
RETURNS varchar(13)
AS
BEGIN
    DECLARE @d varchar(100) = REPLACE(REPLACE(REPLACE(ISNULL(@c, ''), '-', ''), ' ', ''), '.', '');
    RETURN CASE WHEN LEN(@d) = 13 AND @d NOT LIKE '%[^0-9]%' THEN @d END;
END
GO

ALTER Procedure [dbo].[sp_tb_member_mst_chk]
(
	 @dbaction varchar(255)
     ,@memberId        Varchar(500)=NULL
     ,@MemberShipNo        Varchar(500)=NULL
     ,@MemberName        Varchar(500)=NULL
     ,@MemberFatherName        Varchar(500)=NULL
     ,@PostalAddress        Varchar(500)=NULL
     ,@Territory        Varchar(500)=NULL
     ,@CellNo        Varchar(500)=NULL
     ,@EmailID        Varchar(500)=NULL
     ,@CNICNo        Varchar(500)=NULL
     ,@BloodGroupID        Varchar(500)=NULL
     ,@DOB        Varchar(500)=NULL
     ,@MemberShipDt        Varchar(500)=NULL
     ,@Gender        Varchar(500)=NULL
     ,@Status        Varchar(500)=NULL
     ,@FamilyID        Varchar(500)=NULL
     ,@CompanyID        Varchar(500)=NULL
     ,@DeathOn        Varchar(500)=NULL
     ,@Remarks        Varchar(500)=NULL
     ,@PicPath        Varchar(500)=NULL
	 ,@QRCode		  varchar(500)=NULL
) as


Begin
declare	@errornumber		int,
         @errormessage varchar(400),
         @newKey varchar(13),
         @otherNo varchar(100),
         @otherName varchar(500)

set @newKey = dbo.fn_CnicKey(@CNICNo)


if @dbaction = 'update'
  begin

     if not exists(select 1 from tb_member_mst where memberid = @memberId )
     begin
         select @errornumber = 99999
         select @errormessage = 'Update failed because record does not exist in table.';
         Throw @errornumber, @errormessage,1;
         return @errornumber
     end

     -- one CNIC = one membership: only when the CNIC is changed to one that another (not deleted) member already has
     if @newKey is not null
        and isnull(dbo.fn_CnicKey((select CNICNo from tb_member_mst where memberid = @memberId)), '') <> @newKey
     begin
         select top 1 @otherNo = MemberShipNo, @otherName = MemberName
         from tb_member_mst
         where Del = '0' and memberId <> @memberId and dbo.fn_CnicKey(CNICNo) = @newKey
         order by memberId

         if @otherNo is not null
         begin
             select @errornumber = 99999
             select @errormessage = 'This CNIC already has a membership (' + @otherNo + ' - ' + isnull(@otherName, '') + '). One CNIC can have only one membership.';
             Throw @errornumber, @errormessage,1;
             return @errornumber
         end
     end
   end

if @dbaction = 'updatePic'
  begin

     if not exists(select 1 from tb_member_mst where memberid = @memberId )
     begin
         select @errornumber = 99999
         select @errormessage = 'Update failed because record does not exist in table.';
         Throw @errornumber, @errormessage,1;
         return @errornumber
     end
   end

   if @dbaction = 'updateQRCode'
  begin

     if not exists(select 1 from tb_member_mst where memberid = @memberId )
     begin
         select @errornumber = 99999
         select @errormessage = 'Update failed because record does not exist in table.';
         Throw @errornumber, @errormessage,1;
         return @errornumber
     end
   end

if @dbaction = 'insert'

 begin
	-- insert
	set @dbaction = 'insert'

     if exists ( select 1 from tb_member_mst where  memberid = @memberId )
     begin
         select @errornumber = 99999
         select @errormessage = 'Insert failed because record already exists in table.';
         Throw @errornumber, @errormessage,1;
         return @errornumber
     end

     -- one CNIC = one membership
     if @newKey is not null
     begin
         select top 1 @otherNo = MemberShipNo, @otherName = MemberName
         from tb_member_mst
         where Del = '0' and dbo.fn_CnicKey(CNICNo) = @newKey
         order by memberId

         if @otherNo is not null
         begin
             select @errornumber = 99999
             select @errormessage = 'This CNIC already has a membership (' + @otherNo + ' - ' + isnull(@otherName, '') + '). One CNIC can have only one membership.';
             Throw @errornumber, @errormessage,1;
             return @errornumber
         end
     end
 end


if @dbaction = 'delete'

 begin
     -- "Delete" only tags the member (Del = '1'); fee / wife / child history stays in the database, so it is allowed
     -- for members that have such records too.
     if not exists ( select 1 from tb_member_mst where  memberid = @memberId and CompanyID=@CompanyID )
     begin
         select @errornumber = 99999
         select @errormessage = 'Delete failed because record does not exist in table.';
         Throw @errornumber, @errormessage,1;
         return @errornumber
     end
 end


return 0
End
GO

ALTER PROCEDURE [dbo].[sp_tb_member_mst_chk_cnic]
    @CNICNo VARCHAR(100)
   ,@IncludePending BIT = 1      -- 1 = also registrations waiting for approval (registration form); 0 = members only (approval)
AS
BEGIN
    SET NOCOUNT ON;

    -- registration form: is there already a (not deleted) member, or a registration waiting for approval, with this CNIC?
    IF dbo.fn_CnicKey(@CNICNo) IS NOT NULL
       AND (EXISTS (SELECT 1 FROM tb_member_mst WHERE Del = '0' AND dbo.fn_CnicKey(CNICNo) = dbo.fn_CnicKey(@CNICNo))
            OR (@IncludePending = 1 AND EXISTS (SELECT 1 FROM tb_member_mst_temp WHERE NewRegisterationFlag = 1 AND dbo.fn_CnicKey(CNICNo) = dbo.fn_CnicKey(@CNICNo))))
        SELECT 1 AS IsExists;
    ELSE IF dbo.fn_CnicKey(@CNICNo) IS NULL
       AND ISNULL(@CNICNo, '') NOT IN ('', 'N/A')
       AND EXISTS (SELECT 1 FROM tb_member_mst WHERE Del = '0' AND CNICNo = @CNICNo)
        SELECT 1 AS IsExists;
    ELSE
        SELECT 0 AS IsExists;
END
GO

-- members that already share a CNIC (not changed by this script): clean them up from Member Manage
SELECT DuplicateCNIC = m.CNICNo, m.memberId, m.MemberShipNo, m.MemberName, m.Status, m.DughterOfJamat
FROM tb_member_mst m
WHERE m.Del = '0' AND dbo.fn_CnicKey(m.CNICNo) IN
      (SELECT dbo.fn_CnicKey(CNICNo) FROM tb_member_mst WHERE Del = '0' AND dbo.fn_CnicKey(CNICNo) IS NOT NULL
       GROUP BY dbo.fn_CnicKey(CNICNo) HAVING COUNT(*) > 1)
ORDER BY dbo.fn_CnicKey(m.CNICNo), m.memberId;
GO

SET NOEXEC OFF;
GO
