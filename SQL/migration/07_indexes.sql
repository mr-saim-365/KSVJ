USE [KSVJClone];
GO
/* ==========================================================================
   STEP 07 - indexes for the accounting tables
   The new database only had primary keys on these tables. These are the indexes of the old database
   (same keys) plus a few for the new columns (FiscalYearId, previous account id).
   Safe to run more than once: an index is only created when it does not exist.
   Run it after the data is copied (steps 02 to 06); building indexes on filled tables is quicker.
   ========================================================================== */
SET NOCOUNT ON;

-- ---------------------------------------------------------------- Account_Master1
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_Master1_Parent' AND object_id = OBJECT_ID('dbo.Account_Master1'))
    CREATE NONCLUSTERED INDEX IX_Account_Master1_Parent
    ON dbo.Account_Master1 (CompanyID, IsChildOf) INCLUDE (AccountTitle, IsHeadAccount, IsActive, TotLevel, nature);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_Master1_Head' AND object_id = OBJECT_ID('dbo.Account_Master1'))
    CREATE NONCLUSTERED INDEX IX_Account_Master1_Head
    ON dbo.Account_Master1 (CompanyID, IsHeadAccount, IsActive) INCLUDE (AccountTitle, TotLevel, nature, Type);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_Master1_PreviousId' AND object_id = OBJECT_ID('dbo.Account_Master1'))
    CREATE NONCLUSTERED INDEX IX_Account_Master1_PreviousId
    ON dbo.Account_Master1 (CompanyID, AccountID1);          -- previous account id -> account
GO

-- ---------------------------------------------------------------- Account_Transaction
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_Transaction_Company_Account' AND object_id = OBJECT_ID('dbo.Account_Transaction'))
    CREATE NONCLUSTERED INDEX IX_Account_Transaction_Company_Account
    ON dbo.Account_Transaction (CompanyId, AccountIDNew)
    INCLUDE (TransDate, Debit, Credit, VoucherId, VoucherDetailId, ContraAccountId, ChequeNo, InvoiceNo, TransTag);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_Transaction_Date' AND object_id = OBJECT_ID('dbo.Account_Transaction'))
    CREATE NONCLUSTERED INDEX IX_Account_Transaction_Date
    ON dbo.Account_Transaction (TransDate) INCLUDE (CompanyId, AccountIDNew, Debit, Credit);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_Transaction_Voucher' AND object_id = OBJECT_ID('dbo.Account_Transaction'))
    CREATE NONCLUSTERED INDEX IX_Account_Transaction_Voucher
    ON dbo.Account_Transaction (VoucherId, VoucherDetailId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_Transaction_FiscalYear' AND object_id = OBJECT_ID('dbo.Account_Transaction'))
    CREATE NONCLUSTERED INDEX IX_Account_Transaction_FiscalYear
    ON dbo.Account_Transaction (CompanyId, FiscalYearId) INCLUDE (AccountIDNew, Debit, Credit);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_Transaction_PreviousId' AND object_id = OBJECT_ID('dbo.Account_Transaction'))
    CREATE NONCLUSTERED INDEX IX_Account_Transaction_PreviousId
    ON dbo.Account_Transaction (CompanyId, AccountID);        -- previous account id -> transactions
GO

-- ---------------------------------------------------------------- Account_VoucherEMaster
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_VoucherEMaster_Account' AND object_id = OBJECT_ID('dbo.Account_VoucherEMaster'))
    CREATE NONCLUSTERED INDEX IX_Account_VoucherEMaster_Account
    ON dbo.Account_VoucherEMaster (AccountId, CompanyId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_VoucherEMaster_Date' AND object_id = OBJECT_ID('dbo.Account_VoucherEMaster'))
    CREATE NONCLUSTERED INDEX IX_Account_VoucherEMaster_Date
    ON dbo.Account_VoucherEMaster (CompanyId, VoucherDate) INCLUDE (VoucherType, IsPost, AccountIDNew);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_VoucherEMaster_FiscalYear' AND object_id = OBJECT_ID('dbo.Account_VoucherEMaster'))
    CREATE NONCLUSTERED INDEX IX_Account_VoucherEMaster_FiscalYear
    ON dbo.Account_VoucherEMaster (CompanyId, FiscalYearId) INCLUDE (VoucherType, VoucherDate);
GO

-- ---------------------------------------------------------------- Account_VoucherEDetail
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_VoucherEDetail' AND object_id = OBJECT_ID('dbo.Account_VoucherEDetail'))
    CREATE NONCLUSTERED INDEX IX_Account_VoucherEDetail
    ON dbo.Account_VoucherEDetail (VoucherId, AccountIDNew, CompanyId);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Account_VoucherEDetail_Account' AND object_id = OBJECT_ID('dbo.Account_VoucherEDetail'))
    CREATE NONCLUSTERED INDEX IX_Account_VoucherEDetail_Account
    ON dbo.Account_VoucherEDetail (CompanyId, AccountIDNew) INCLUDE (VoucherId, Debit, Credit);
GO

-- ---------------------------------------------------------------- FiscalYear / FiscalYearOB (unique, as in the old database)
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_FiscalYear' AND object_id = OBJECT_ID('dbo.FiscalYear'))
    CREATE UNIQUE NONCLUSTERED INDEX IX_FiscalYear ON dbo.FiscalYear (CompanyID, YearName);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_FiscalYearOB' AND object_id = OBJECT_ID('dbo.FiscalYearOB'))
    CREATE UNIQUE NONCLUSTERED INDEX IX_FiscalYearOB ON dbo.FiscalYearOB (CompanyID, AccountID, FiscalYearId);
GO

-- ---------------------------------------------------------------- statistics
UPDATE STATISTICS dbo.Account_Master1;
UPDATE STATISTICS dbo.Account_Transaction;
UPDATE STATISTICS dbo.Account_VoucherEMaster;
UPDATE STATISTICS dbo.Account_VoucherEDetail;
UPDATE STATISTICS dbo.FiscalYear;
UPDATE STATISTICS dbo.FiscalYearOB;
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Migration_Log WHERE Step = '07_indexes')
    INSERT INTO dbo.Migration_Log (Step, Note) VALUES ('07_indexes', 'indexes created');
GO
PRINT 'Step 07 done: indexes are in place.';
GO

SELECT t.name AS TableName, i.name AS IndexName, i.type_desc, i.is_unique
FROM sys.indexes i JOIN sys.tables t ON t.object_id = i.object_id
WHERE t.name IN ('Account_Master1','Account_Transaction','Account_VoucherEMaster','Account_VoucherEDetail','FiscalYear','FiscalYearOB')
  AND i.name IS NOT NULL
ORDER BY t.name, i.name;
GO
