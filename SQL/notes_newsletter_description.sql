-- Newsletter description: allow long text (was nvarchar(500)).
-- Run on the database BEFORE deploying the 4000-character textbox.

-- 1) Find the table and column
SELECT TABLE_NAME, COLUMN_NAME, DATA_TYPE, CHARACTER_MAXIMUM_LENGTH
FROM INFORMATION_SCHEMA.COLUMNS
WHERE COLUMN_NAME = 'Description' AND TABLE_NAME LIKE '%NewsLetter%';

-- 2) Widen the column (replace tb_NewsLetter with the table name from step 1;
--    keep NULL / NOT NULL the same as it is today)
ALTER TABLE dbo.tb_NewsLetter ALTER COLUMN [Description] nvarchar(max) NULL;

-- 3) Check the stored procedures: the @Description parameter must be widened too,
--    otherwise the text is silently cut to the old size.
EXEC sp_helptext 'sp_tb_NewsLetter_ins';
EXEC sp_helptext 'sp_tb_NewsLetter_sel';
-- In sp_tb_NewsLetter_ins change   @Description nvarchar(500)   to   @Description nvarchar(max)
-- (ALTER PROCEDURE ... with the rest of the body unchanged). Check sp_tb_NewsLetter_sel
-- does not CAST/LEFT the column to 500 characters.


-- The ALTER PROCEDURE fix is in its own file: sp_tb_NewsLetter_ins_alter.sql
-- (ALTER PROCEDURE must be the first statement in a batch, so do not paste it
-- under the queries above without a GO line in between.)
