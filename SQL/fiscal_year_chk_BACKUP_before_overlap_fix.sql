CREATE Procedure [dbo].[FiscalYear_chk]
(
  @dbaction                 varchar(255)	= NULL
, @FiscalYearId				int				= NULL
, @CompanyID				varchar(100)	= NULL
, @YearName					Varchar(100)	= Null
, @StartDate				datetime		= NULL
, @EndDate					datetime		= NULL
, @Active					bit				= NULL
, @LastUpdateUser			varchar(50)		= NULL
, @LastUpdateDate			datetime		= NULL
)
AS

BEGIN

declare	@errornumber		int
		,@errormessage		varchar(255)
		,@lastuser	varchar(50)
		,@DelStartDate	datetime = NULL
		,@DelEndDate	datetime = NULL

-- UPDATE SECTION
if @dbaction = 'update'
   begin
       -- check to see if record exists
      if not exists(select 1 from FiscalYear where FiscalYearId = @FiscalYearId and CompanyID = @CompanyID)
         begin
            select @errornumber = 99999
            select @errormessage = 'Update failed because record does not exist in table.';
            Throw @errornumber, @errormessage,1;
            return @errornumber
         end

		if @Active = '1'
		begin
		if exists(select 1 from FiscalYear where Active = 1 and FiscalYearId <> @FiscalYearId and CompanyID = @CompanyID)
		begin
            select @errornumber = 99999
            select @errormessage = 'You cannot save record with active status because one fiscal period already active.';
            Throw @errornumber, @errormessage,1;
            return @errornumber
         end
		end

		if exists(select 1 from FiscalYear where @StartDate between StartDate and EndDate and FiscalYearId <> @FiscalYearId and CompanyID = @CompanyID)
		begin
            select @errornumber = 99999
            select @errormessage = 'Your given date already have a fiscal year period in record.';
            Throw @errornumber, @errormessage,1;
            return @errornumber
         end

		if exists(select 1 from FiscalYear where @EndDate between StartDate and EndDate and FiscalYearId <> @FiscalYearId and CompanyID = @CompanyID)
		begin
            select @errornumber = 99999
            select @errormessage = 'Your given date already have a fiscal year period in record.';
            Throw @errornumber, @errormessage,1;
            return @errornumber
         end

   end

-- INSERT SECTION
if @dbaction = 'insert'
    begin

		if @Active = '1'
		begin
		if exists(select 1 from FiscalYear where Active = 1 and CompanyID = @CompanyID)
		begin
            select @errornumber = 99999
            select @errormessage = 'You cannot save record with active status because one fiscal period already active.';
            Throw @errornumber, @errormessage,1;
            return @errornumber
         end
		end

		if exists(select 1 from FiscalYear where @StartDate between StartDate and EndDate and CompanyID = @CompanyID)
		begin
            select @errornumber = 99999
            select @errormessage = 'Your given date already have a fiscal year period in record.';
            Throw @errornumber, @errormessage,1;
            return @errornumber
         end

		if exists(select 1 from FiscalYear where @EndDate between StartDate and EndDate and CompanyID = @CompanyID)
		begin
            select @errornumber = 99999
            select @errormessage = 'Your given date already have a fiscal year period in record.';
            Throw @errornumber, @errormessage,1;
            return @errornumber
         end
	end


-- delete SECTION
if @dbaction = 'delete'
   begin

   Select @DelStartDate=StartDate,
		  @DelEndDate=EndDate
   from FiscalYear
   Where FiscalYearId=@FiscalYearId
   and CompanyID=@CompanyID


	  --Check Vouchers
	  if exists(select 1 from VoucherEMaster
				where CompanyID = @CompanyID
				and VoucherDate between @DelStartDate and @DelEndDate)
         begin
            select @errornumber = 99999
            select @errormessage = 'Delete failed because your selected period has vouchers.';
            Throw @errornumber, @errormessage,1;
            return @errornumber
         end

	  -- check to see if record exists
      if not exists(select 1 from FiscalYear where FiscalYearId = @FiscalYearId and CompanyID = @CompanyID )
         begin
            select @errornumber = 99999
            select @errormessage = 'Delete failed because record does not exist.';
            Throw @errornumber, @errormessage,1;
            return @errornumber
         end

   end



--  All is good

return 0
END


