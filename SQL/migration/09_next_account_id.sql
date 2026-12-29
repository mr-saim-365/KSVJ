USE [KSVJClone];
GO
/* ==========================================================================
   STEP 09 - dbo.GetNextAccountID  (the function the chart-of-accounts screen uses to propose the next account id)
   The ids are copied as they are, so the function is the ORIGINAL one of the old database (lengths 2, 4, 7, 10).
   Run it AFTER the migration (it also puts the original back on a server where an earlier version changed it).
   ========================================================================== */
IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO
ALTER FUNCTION [dbo].[GetNextAccountID] (@AccountID Varchar(100)=NULL, @CompanyId varchar(100)=NULL, @TotLevel Int=Null)
Returns varchar(4000)
As

Begin

declare @strValue varchar(4000),
	@rtnValue varchar(4000)



set @rtnValue =''

select @rtnValue =(SELECT Case When @TotLevel=1  Then
		IsNull((Select Max(CONVERT(NUMERIC(18,0), AccountID))+1 from Account_Master1 a where Len(AccountID)=2 and Left(a.AccountID,1)=Left(z.AccountID,1) and TotLevel=@TotLevel+1 and a.companyID=@CompanyID
		), Convert(Numeric(18,0),(AccountID+'1'))) else  
		Case When @TotLevel=2  Then
		IsNull((Select Max(CONVERT(NUMERIC(18,0), AccountID))+1 from Account_Master1 a where Len(AccountID)=4 and Left(a.AccountID,2)=Left(z.AccountID,2) and TotLevel=@TotLevel+1 and a.companyID=@CompanyID
		), Convert(Numeric(18,0),(AccountID+'01'))) else  
		Case When @TotLevel=3  Then
		IsNull((Select Max(CONVERT(NUMERIC(18,0), AccountID))+1 from Account_Master1 a where Len(AccountID)=7 and  Left(a.AccountID,4)=Left(z.AccountID,4) and TotLevel=@TotLevel+1 and a.companyID=@CompanyID
		), Convert(Numeric(18,0),(AccountID+'001'))) else  
		Case When @TotLevel=4  Then 
		IsNull((Select Max(CONVERT(NUMERIC(18,0), AccountID))+1 from Account_Master1 a where Len(AccountID)=10 and Left(a.AccountID,7)=Left(z.AccountID,7) and TotLevel=@TotLevel+1 and a.companyID=@CompanyID
		), Convert(Numeric(18,0),(AccountID+'001'))) else 
		Case When @TotLevel=5  Then 
		IsNull((Select Max(CONVERT(NUMERIC(18,0), AccountID))+1 from Account_Master1 a where Len(AccountID)=13 and Left(a.AccountID,10)=Left(z.AccountID,10) and TotLevel=@TotLevel+1 and a.companyID=@CompanyID
		), Convert(Numeric(18,0),(AccountID+'001'))) else Max(CONVERT(NUMERIC(18,0), AccountID)+1)  
		End End End End End)
from Account_Master1 z
Where AccountID=@AccountID and CompanyID=@CompanyID
gROUP BY ACCOUNTid, TotLevel

--	set @rtnValue =  substring(@rtnValue,3,len(@rtnValue))

	return (@rtnValue)
	
End
GO

SET NOEXEC OFF;
GO
