/* ==========================================================================
   Password hashing - run these checks BEFORE switching it on
   (Web.config  <add key="PasswordHashing" value="1" />).

   A new password hash is about 85 characters long. Everything that stores or passes
   a password must be able to hold at least 100 characters, otherwise the hash would be
   cut short and that user could not log in again.
   ========================================================================== */

-- 1) Column size (must be -1 = max, or 100 or more)
SELECT COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'User_mst' AND COLUMN_NAME = 'UserPassword';

-- 2) Procedure parameters (max_length is in bytes: nvarchar counts double; need 100+ characters)
SELECT OBJECT_NAME(p.object_id) AS ProcedureName, p.name AS Parameter,
       TYPE_NAME(p.user_type_id) AS DataType, p.max_length
FROM sys.parameters p
WHERE OBJECT_NAME(p.object_id) IN ('User_mst_ins', 'User_mst_ChangePassword', 'User_mst_ResetPassword', 'User_mst_CheckLogin')
  AND p.name LIKE '%Password%';
-- If any of them is too small, tell me the output; do not switch hashing on yet.

-- 3) Widen the column if step 1 says it is too small (adjust the type to what step 1 showed).
--    Skip this when step 1 already shows -1 or 100 and more.
-- ALTER TABLE dbo.User_mst ALTER COLUMN UserPassword varchar(255) NULL;
