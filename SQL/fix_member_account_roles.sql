/* Member login accounts created with RoleId 55, a role that does not exist in
   User_RoleType for company 1 (only 1, 2 and 15 exist). The login procedure
   User_mst_CheckLogin joins User_RoleType, so these accounts always got
   "Invalid CNIC or password", even with the right password.

   Fix: give them the member role (15). Found 2026-10-04: 93 accounts (UserId 167 to 259)
   plus UserId 159 (Azmeer, fixed separately).
   Take a backup first. Run on every database that has these accounts (local and server). */

-- 1) preview
SELECT COUNT(*) AS AccountsToFix
FROM dbo.User_mst
WHERE RoleId = 55 AND CompanyId = 1 AND CNICNo IS NOT NULL;

-- 2) fix
BEGIN TRAN;

UPDATE dbo.User_mst
SET RoleId = 15
WHERE RoleId = 55 AND CompanyId = 1 AND CNICNo IS NOT NULL;

SELECT @@ROWCOUNT AS Updated;   -- should equal AccountsToFix

-- number right?  COMMIT TRAN;   otherwise  ROLLBACK TRAN;
COMMIT TRAN;

-- 3) any account still without a matching role?
SELECT u.UserId, u.UserName, u.CNICNo, u.RoleId, u.CompanyId
FROM dbo.User_mst u
LEFT JOIN dbo.User_RoleType ut ON ut.RoleId = u.RoleId AND ut.CompanyID = u.CompanyId
WHERE ut.RoleId IS NULL;
-- expected: only UserId 3 (KSVJ, role 25) is left. Decide separately what role 25 should be.
