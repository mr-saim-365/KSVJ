-- Member emergency contact number (shown on the member ID card).
-- Run once on the database the site uses, BEFORE deploying the code.
-- No stored procedure changes are needed: the code reads / writes this one column directly.

IF COL_LENGTH('dbo.tb_member_mst', 'EmergencyContactNo') IS NULL
    ALTER TABLE dbo.tb_member_mst ADD EmergencyContactNo varchar(30) NULL;
GO

-- check
SELECT TOP 5 MemberID, MemberName, EmergencyContactNo FROM dbo.tb_member_mst;

-- Pending registration / update-request table (same column)
IF COL_LENGTH('dbo.tb_member_mst_temp', 'EmergencyContactNo') IS NULL
    ALTER TABLE dbo.tb_member_mst_temp ADD EmergencyContactNo varchar(30) NULL;
GO
