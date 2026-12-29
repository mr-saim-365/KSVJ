/* ==========================================================================
   Passkey (fingerprint / face / screen lock) login
   Only the PUBLIC key of the member's device is stored - never a fingerprint.
   Run once on each database (local and server). Safe to run again.
   ========================================================================== */

IF OBJECT_ID('dbo.tb_user_passkey') IS NULL
CREATE TABLE dbo.tb_user_passkey
(
    PasskeyId    int IDENTITY(1,1) NOT NULL CONSTRAINT PK_tb_user_passkey PRIMARY KEY,
    UserId       int            NOT NULL,                 -- User_mst.UserId
    CredentialId varchar(700)   NOT NULL,                 -- id of the passkey (base64url)
    PublicKey    varbinary(max) NOT NULL,                 -- COSE public key of the device
    Alg          int            NOT NULL,                 -- -7 = ES256, -257 = RS256
    SignCount    bigint         NOT NULL CONSTRAINT DF_tb_user_passkey_SignCount DEFAULT (0),
    DeviceName   nvarchar(100)  NULL,
    CreatedOn    datetime       NOT NULL CONSTRAINT DF_tb_user_passkey_CreatedOn DEFAULT (GETDATE()),
    LastUsedOn   datetime       NULL,
    Del          bit            NOT NULL CONSTRAINT DF_tb_user_passkey_Del DEFAULT (0)
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'UX_tb_user_passkey_Credential' AND object_id = OBJECT_ID('dbo.tb_user_passkey'))
    CREATE UNIQUE INDEX UX_tb_user_passkey_Credential ON dbo.tb_user_passkey (CredentialId);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_tb_user_passkey_User' AND object_id = OBJECT_ID('dbo.tb_user_passkey'))
    CREATE INDEX IX_tb_user_passkey_User ON dbo.tb_user_passkey (UserId, Del);
GO

-- check
SELECT COUNT(*) AS PasskeysSaved FROM dbo.tb_user_passkey;
GO
