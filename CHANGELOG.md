# KSVJ change log

Each entry lists what changed, which files to upload, and any database or config steps.
Newest first.

## 2027-01-02 - Cheque printing

**What:** a posted payment voucher paid from a bank account (1307*) has a new button **Print Cheque**. Number, date and amount come from the voucher; the user gives the payee, the A/C Payee crossing and the printer. Lines with the same cheque number are one cheque. Every print is kept in the history; the same cheque can be printed again only with a reason.
New page `Admin/ChequeLayout.aspx` (Accounts -> Cheque Layout, Admin): one layout per bank account in mm from the top-left corner, details are dragged on a scan of the cheque, printers with a small X / Y correction, test print on plain paper. Staff can print only after the layout is marked as tested.

**Upload:** `Admin\ChequeLayout.aspx(.cs)`, `Admin\ChequePrint.aspx(.cs)`, `Admin\ChequeFile.ashx`, `Admin\VoucherEntry.aspx(.cs)`, `App_Code\DAL\ChequePdf.cs`, `App_Code\DAL\clsChequePrint.cs`, `js\cheque-layout.js`, `Masters\Site.master`
**SQL:** run `SQL\cheque_print.sql` on KSVJClone (tables, procedures, menu entry; safe to repeat). Back up first.

## 2027-01-01 - Dashboard: loan insights

**What:** new section on the Dashboard: total outstanding, running loans, recovered this month, loans not paying; outstanding by category, paid out and recovered in the last 12 months, and the loans to follow up (nothing recovered for 3 months, counted from the last recovery, the last amount paid out or a later recovery start).
- Only for roles that have the Loan Register. Borrower names for the Admin only; other roles see the serial number.

**Upload:** `Admin/Dashboard.aspx` + `.cs`. **SQL:** none (uses the Loan Register procedures).

## 2026-12-31 - Loan payments and recoveries make their voucher

**What:** from the start date (`tb_loan_posting_setting`, 01-Jan-2027) an entry on Loan Payment / Recovery is saved together with its posted voucher: paid = PV (Dr loan account, Cr cash / bank), received = RV, adjustment without cash = JV. New boxes on the form: Made by, account. Entries dated before the start date make no voucher.
- From that day staff must NOT make loan vouchers on Voucher Entry. That page shows a warning when a voucher uses the account of a loan.
- An entry with a voucher is changed / deleted by the Admin only; the voucher follows. Its voucher cannot be unposted on Voucher Entry.
- Fixed: a date picked from the calendar on this page was saved empty (the box is dd-MM-yyyy, the code read yyyy-MM-dd). Editing a payment no longer counts its own amount twice in the approved-amount check.

**Upload:** `Admin/MemberLoanPaymentManage.aspx` + `.cs`, `Admin/VoucherEntry.aspx.cs`, `App_Code/DAL/clsmemberLoans.cs`, `clsRecycleBin.cs`, `clsVoucherEntry.cs`. **SQL (first):** `SQL/loan_receivable_account.sql`, then `SQL/loan_voucher_posting.sql`.

## 2026-12-31 - Loan: receivable account opened automatically

**What:** saving a loan (Loan Register, Member loan approval, Education loan approval) opens the borrower's account in the Chart of Account and links the loan to it: Staff under 1308001, H.E. under 1308002, Member and Wasahat under 1308003. The same borrower and category uses the same account again. Loan Register shows the account of each loan; Edit has the box "Receivable account".
- Loans from before this change are not touched: choose their existing account on Loan Register -> Edit.
- No voucher or ledger line is written: loan payments and recoveries still do not post to the accounts.

**Upload:** `Admin/LoanRegister.aspx` + `.cs`, `Admin/MemberLoanApprovalManage.aspx.cs`, `Admin/MemberLoanApprovalEducationManage.aspx.cs`, `Admin/MemberLoanPaymentManage.aspx.cs`, `App_Code/DAL/clsLoanAccount.cs`. **SQL (first):** `SQL/loan_receivable_account.sql`.

## 2026-12-31 - Dues Reminders (email, version 1)

**What:** new page Setup -> Member -> Dues Reminders: active members with unpaid monthly fee (family, months, text filter), email preview, send to the chosen members (20 per click), list of sent reminders with the amount paid since.
- Test mode is the default (`DuesReminder_Live` = false or missing): mails go only to the address typed on the page.
- Skipped: no valid email, reminded in the last 15 days, online payment waiting for approval, inactive / deceased / DOJ / Overseas members. Dues and last reminder are checked again in the database right before each email.
- Every mail is in Email History (tags "Dues Reminder" / "Dues Reminder Test").

**Upload:** `Admin/DuesReminders.aspx` + `.cs`, `App_Code/DAL/clsMemberReminder.cs`, `Masters/Site.master`. **Web.config:** key `DuesReminder_Live`. **SQL:** `SQL/dues_reminder.sql`.

## 2026-10-06 - Accounts migration redone: only two digits added (old 5th level = 12 digits)

**What:** the id rule is now exactly "two digits added in all": a 0 after the 2nd digit (level 3) and a 0 before the level-4 group. Levels 1-4 are unchanged (`1101` -> `11001`, `1101001` -> `110010001`); the old 5th level keeps its own digits (`1308001001` -> `130080001001`, 12 digits; before it was 13). The ids stay prefixed by their parent, no account is renumbered or moved.
- Changed: `01_prepare` (computed columns TotLevel / Level1..6: 1, 2, 5, 9, 12, 15 digits; it also redefines columns made by the earlier version), `03_chart_of_accounts`, `00_preview_before_migration`, `08_verify`, `09_next_account_id` (children of a 9-digit account get parent + 3 digits), `13_report_procedures_fiscal_year` (group totals on 12 digits), `KSVJ_accounts_migration_ALL.sql`, README, checklist.
- Local test: rollback, then steps 01-08 from the old KSVJ database: **28 PASS / 0 FAIL** (6 fiscal years, 330 accounts, 29,052 transactions, 11,023 vouchers, 15,256 voucher lines, 1,609 opening balance rows; totals and every account / every year compared with the old database). Then 09, 10, 13 run. All 330 ids follow the rule; all 29,052 transactions point to the same account as before.
- Not changed (found): 4 accounts under 21007 (210070001..4) whose parent 21007 is not in the old chart either.

**Upload:** none. **SQL (server):** see "REDO of the accounts transfer" in `SQL/00_SERVER_SQL_CHECKLIST.md`: 99_rollback (YES), KSVJ_accounts_migration_ALL, 09, 10, 13, fiscal_year_ob_screen, 08_verify. Back up first.

## 2026-10-06 - Chart of Account page (view / search / print / Excel)

**What:** new page `Admin/ChartOfAccount.aspx` (Accounts -> Chart of Account), view only. All accounts of the new chart, indented by level, colour per level, head accounts in bold; columns: Account Id (new), Old Id, Title, Type (GA head / TA transaction), Nature, Status, opening debit / credit of the working fiscal year (transaction accounts). Filters: search (id, old id, title), Show (all / head / transaction), Status. Print, Excel (clsExcelExport) and a button to Opening Balances. No add / edit / delete yet.
New class `App_Code/clsChartOfAccount.cs` -> procedure `dbo.Account_Master1_Coa_List`.

**Upload:** `Admin\ChartOfAccount.aspx`, `Admin\ChartOfAccount.aspx.cs`, `App_Code\clsChartOfAccount.cs`, `Masters\Site.master`
**SQL:** run `SQL\chart_of_account.sql` on KSVJClone (procedure + menu entry; safe to repeat).

## 2026-10-06 - Fiscal Year OBs: transaction accounts only

`FiscalYearOB_sel` already lists only accounts with IsHeadAccount = 'N' (transaction accounts), and never creates rows for head accounts. Added to `FiscalYearOB_Ins_Accounts`: empty (0/0) opening-balance rows left for head accounts in an open year are removed.
**SQL:** re-run `SQL\fiscal_year_ob_screen.sql` on the server (safe to repeat). **Upload:** none.

## 2026-10-06 - Fiscal Year OBs: numbers only, totals must match, wider boxes

**What:** `Admin/FiscalYearOBs.aspx`
- Company box removed; Fiscal Year / Status / dates widened.
- Debit and Credit boxes are wider and accept digits and one decimal point only (typing letters is blocked; checked again on the server).
- A Total row (debit, credit) sits at the bottom of the grid and updates while typing. A message shows whether the totals match. **Update is enabled only when total debit = total credit**; the server refuses the save otherwise.
- Note: years whose saved opening balances are already out of balance (2020-21, 2021-22, 2025-26) cannot be saved until the amounts are corrected so the totals match.

**Upload:** `Admin\FiscalYearOBs.aspx`, `Admin\FiscalYearOBs.aspx.cs`
**SQL:** none.

## 2026-10-06 - Fiscal Year screen: correct edit data, no delete, opening balances only for the working year

**What:** `Admin/FiscalYear.aspx`
- **Edit showed the wrong year** (always the first year, 2020-2021): `clsFiscalYear.Load()` did not pass the clicked `FiscalYearId` to `FiscalYear_sel`. It does now.
- **Delete removed** from this page (button and handler). Fiscal years are not deleted.
- **Opening balances:** the button appears only on the row of the working fiscal year (Update Opening Balances when that year is Active, Show Opening Balance when closed). To see another year's opening balances, change the year in Setup -> Working Fiscal Year. The button opens `FiscalYearOBs.aspx` for the working year.

**Upload:** `Admin\FiscalYear.aspx`, `Admin\FiscalYear.aspx.cs`, `App_Code\clsFiscalYear.cs`
**SQL:** none.

## 2026-10-04 — Fiscal Year OBs: follows the working year, closed years are read-only

**What:** `Admin/FiscalYearOBs.aspx` now works on the **working fiscal year** of the login (Setup -> Working Fiscal Year; default = the Active year). The fiscal year box on the page is only a display (it cannot be changed there, `?id=` is ignored with a notice) and the grid shows the opening balances of that year only.
- **Closed year = a fiscal year that is not marked Active.** Its balances are shown, the text boxes are read-only, the Update button is hidden and a "closed" message is shown; the Status box says Open / Closed. If no year of the company is marked Active, the newest year counts as open.
- Enforced in the database as well, not only on the page: new function `dbo.fnFiscalYearIsOpen`; `FiscalYearOB_upd` refuses to change a closed year ("This fiscal year is closed..."); `FiscalYearOB_Ins_Accounts` creates no rows for a closed year (viewing 2019-2020 no longer adds rows); `FiscalYearOB_zero_upd` leaves closed years alone.
- Tested on the restored copy (changes rolled back): open = 2025-2026 only (2024-25, 2023-24, 2022-23, 2021-22, 2020-21, 2019-20 closed); update of a 2024-25 row refused and unchanged; update of a 2025-26 row accepted; viewing closed year 2019-2020 created 0 rows; zero_upd left 2024-25 untouched. `FiscalYearSession.IsOpen` (C#) gives the same answers.
- Note: the screenshot from the server shows Status "False" for 2025-2026. If 2025-2026 is marked Inactive on the server, the page treats it as closed as soon as another year is Active: set the current year Active on the Fiscal Year screen.

**Upload:** `Admin/FiscalYearOBs.aspx`, `Admin/FiscalYearOBs.aspx.cs`, `App_Code/FiscalYearSession.cs`.
**SQL:** `SQL/fiscal_year_ob_screen.sql` again (now also creates the function and changes `FiscalYearOB_upd`); run on KSVJClone.
## 2026-10-04 — Working fiscal year: login starts on the active year, changeable in Setup

**What:** the old application asked for the year at login. Now every login (password or fingerprint) works in the fiscal year marked **Active** (Fiscal Year screen) and the user can switch for that login in **Setup -> Working Fiscal Year** (`Admin/WorkingFiscalYear.aspx`: pick a year -> "Use this year", or "Back to the active year"). The choice lasts until sign-out; the next login starts on the active year again.
- `App_Code/FiscalYearSession.cs` (new): puts the year into the session (`ActiveFYID`, `FYName`, `FYDateFrom`, `FYDateTo`, `FYActive`): the chosen one, else the Active one (the latest if several), else the newest; a wrong id falls back to the active year. Called by `Login.aspx.cs` and `Passkey.SignIn`; `Masters/Site.master.cs` also gives a session that has no year yet (login made before this change) the active year, so nobody has to sign in again.
- Top bar of `Masters/Site.master` (staff): a badge with the working year (green = the active year, amber = another year); click opens the Setup page. New menu entry "Working Fiscal Year" at the top of Setup.
- The reports (Accounts Ledger, Account Summary) and Fiscal Year OBs already open on the session's year; they now get the right one. Before, `ActiveFYID` was empty at login (the user-row value was never read), so those pages guessed.
- Tested with a session object against the restored database: login -> 2025-2026 (Active); switch to 2024-2025 -> 2024-07-01..2025-06-30, not active; bad id -> back to 2025-2026; blank old session -> 2025-2026; a session that already has a year keeps it.

**Upload:** `App_Code/FiscalYearSession.cs`, `Admin/WorkingFiscalYear.aspx`, `Admin/WorkingFiscalYear.aspx.cs`, `Login.aspx.cs`, `App_Code/Passkey.cs`, `Masters/Site.master`, `Masters/Site.master.cs`.
**SQL:** `SQL/working_fiscal_year.sql` (menu entry for the staff roles; run on KSVJClone; it refuses to run on the old KSVJ database).
## 2026-10-04 — Every Excel file goes through clsExcelExport

**What:** `App_Code/clsExcelExport.cs` (the class of the AH Denim HR project, same methods: `StreamGridView`, `StreamDataTable`, `BuildFromGridView`, `BuildFromDataTable`) is now the only place in KSVJClone that writes Excel files (real .xlsx, no extra library). New for the KSVJ reports: `StreamReport(Context, report, fileName)` / `BuildFromReport(report)` (title lines, group headers, sub-totals, grand total, number and date formats, frozen header row, landscape / fit to page).
- Members Dues Detail, Accounts Ledger and Account Summary call `clsExcelExport.StreamReport`. The Excel writer that was inside `ReportKit` is removed (ReportKit now does the on-screen / print HTML and the PDF only).
- Event attendance "Download this list" was a CSV file; it is now a real Excel file through `clsExcelExport.StreamDataTable` (title lines, membership no, name, father, CNIC, time, how; columns sized to the content).
- Checked: no other code writes Excel files (the content-type lines in `NewsLetter.aspx.cs` / `MemberDocUpload.ashx` only name uploaded files for download). The new files open in Excel (3 reports + the attendance list).

**Upload:** `App_Code/clsExcelExport.cs`, `App_Code/ReportKit.cs`, `App_Code/EventAttendance.cs`, `Admin/EventAttendance.aspx.cs`, `Admin/MemberDuesDetail.aspx.cs`, `Admin/AccountsLedger.aspx.cs`, `Admin/AccountSummary.aspx.cs`. **SQL:** none.
## 2026-10-04 — Reports: searchable dropdowns, family (cast) multi-select; SQL compatible with older databases

**Dropdowns:** every dropdown of the three reports (Members Dues Detail, Accounts Ledger, Account Summary) is now the searchable one used on the member screens (`chzn-select`, Chosen, already in `Masters/Site.master`): click, type to search, pick.
**Family Name (cast) on Members Dues Detail** is a searchable multi-select: pick one or several families (none = all). The procedure is called once per family and the members are listed once (tested: family 7 = 9 members, family 8 = 5, both together = 14; a family picked twice is not repeated; all = 1,091).
`KsvjReportBuilders` (App_Code) now takes lists, so the ledger can also show several accounts (one section per account with a closing balance and a total, grand total) and the summary several groups (accounts listed once); the pages use one account / one group for now.
**SQL:** `TRY_CONVERT` is no longer used in `fiscal_year_ob_screen.sql`, `reports_ksvj.sql` and `migration/13_report_procedures_fiscal_year.sql` (databases with compatibility level 100, such as the old KSVJ database, do not know it: the server message "TRY_CONVERT is not a recognized built-in function name" came from running `fiscal_year_ob_screen.sql` on such a database; nothing was changed there). Those two scripts now stop with a clear message when the selected database is not KSVJClone (they ALTER procedures that also exist in the old KSVJ database), and `KSVJ_server_update_ALL.sql` does the same.

**Fix (compilation error CS1012 "Too many characters in character literal" on Account Summary):** the page code held a real non-breaking space character, which the website compiler read as two characters; it is now the plain escape `\u00A0`. Every new page and class of this work was checked: no other file has a non-ASCII character.
**Upload:** `Admin/MemberDuesDetail.aspx` + `.cs`, `Admin/AccountsLedger.aspx` + `.cs`, `Admin/AccountSummary.aspx` + `.cs`, `App_Code/KsvjReportBuilders.cs`, `App_Code/ReportKit.cs`.
**SQL:** run again on KSVJClone: `SQL/fiscal_year_ob_screen.sql`, `SQL/reports_ksvj.sql` (and `SQL/migration/13_report_procedures_fiscal_year.sql` only if it was not applied yet).
## 2026-10-04 — Fiscal Year OBs screen: error "GSTAccount was not found" and per-year opening balances

**Error:** `HttpException: A field or property with the name 'GSTAccount' was not found on the selected data source` when opening `Admin/FiscalYearOBs.aspx`. The grid had a "GST Acc" column that `FiscalYearOB_sel` never returned (the column is commented out in the procedure). KSVJ has no GST accounts: the column is removed from the page.
**Also fixed (the screen was written for ONE set of opening balances; the migrated data has one set per fiscal year):**
- The page took the active fiscal year from `Session["ActiveFiscalYearId"]`, a key that is never set (the login stores `ActiveFYID`), so it opened on the first year of the list. It now selects `?id=`, else the session's active year, else the year marked active; the dates come from the selected year.
- `FiscalYearOB_sel` lists only the selected fiscal year (new `@FiscalYearId`; before it listed all 1,609 rows of all years in one grid) and creates the missing rows of THAT year only. `FiscalYearOB_Ins_Accounts` has a new optional `@FiscalYearId` (without it: as before). `FiscalYearOB_zero_upd` has a new optional `@FiscalYearId` and stays inside the company (before it zeroed every row of every company and year; no screen calls it yet). Blank / 0 = no year chosen.
- `clsFiscalYear.LoadAllRecordsFiscalYearOb` and `UpdateOpeningBalancesZero` pass the fiscal year.
- Tested on the restored copy: FY 2025-26 = 268 rows, debit 167,557,184.31, credit 167,557,184.00; FY 2024-25 = 268 rows, 136,667,532.00 both sides; FY 2020-21 = 268 rows, 68,223,112.55 / 72,921,999.84 (the same totals as the migration); viewing a year created no rows.

**Upload:** `Admin/FiscalYearOBs.aspx`, `Admin/FiscalYearOBs.aspx.cs`, `App_Code/clsFiscalYear.cs`.
**SQL:** `SQL/fiscal_year_ob_screen.sql` (server, after step 13).
## 2026-10-04 — Reports: Members Dues Detail, Accounts Ledger, Account Summary (print, PDF, Excel)

**What:** the three reports of the old KSVJ application, built in KSVJClone in the same style (page code-behind -> `cls` class -> stored procedure), with **Get Report** (on screen), **Print**, **PDF** and **Excel** (real .xlsx, opens in Excel, no extra library). Staff only (a member login is sent to the dashboard). New menu group **Reports** in `Masters/Site.master`.
- **Members Dues Detail** (`Admin/MemberDuesDetail.aspx`): filters member type (Member / DOJ / Overseas), active / inactive, family, blood group, dues (all / = 0 / > 0 / < 0); grouped by family with a total per family and a grand total. Data: `clsmembers.LoadMembers` (new, ported from the old VB class) -> `sp_tb_member_mst_sel` / `_rpt` / `_rpt1` / `_rpt2`.
- **Accounts Ledger** (`Admin/AccountsLedger.aspx`): fiscal year, voucher type, account, hold, date from / to; date, voucher type, voucher id, cheque / invoice no, narration, debit, credit, balance (Dr / Cr), totals and closing balance. Data: `clsReports.rptAccountLedger` -> `AccountLedger` (fiscal-year aware, step 13).
- **Account Summary** (`Admin/AccountSummary.aspx`): fiscal year, optional account group, dates; opening, debit, credit, balance per account grouped by its group (e.g. `1-Assets-11001-Land`) with group totals and a grand total. Data: `clsReports.rptAccountSummary` -> new `rptAccountSummary` (same name and parameters as the old procedure; reads the fiscal-year opening balance, writes nothing). Opening balance is the exact amount (the old report rounded it to whole rupees).
- Shared: `App_Code/ReportKit.cs` (one report model for screen / print / PDF / Excel), `App_Code/KsvjReportBuilders.cs` (data -> report), `App_Code/clsReports.cs`.
- Tested on the restored copy of the server database with the real code: dues > 0 = 341 members; ledger of Cash in Hand General Fund 01-07-2025..04-10-2026 = opening 19,272 + 1,122 entries, closing 32,234 Dr; account summary = 116 accounts, every account's opening / debit / credit equals opening balance + movement taken straight from the tables, grand total 0.31 (known opening imbalance of the old data); the three Excel files were opened in Excel and read back; the PDFs are created (SelectPdf, like the ID card).

**Upload:** `Admin/MemberDuesDetail.aspx` + `.cs`, `Admin/AccountsLedger.aspx` + `.cs`, `Admin/AccountSummary.aspx` + `.cs`, `App_Code/ReportKit.cs`, `App_Code/KsvjReportBuilders.cs`, `App_Code/clsReports.cs`, `App_Code/clsmembers.cs`, `Masters/Site.master`.
**SQL:** `SQL/reports_ksvj.sql` (after `SQL/migration/13_report_procedures_fiscal_year.sql`).
## 2026-10-04 — Reports checked on the restored copy; step 13 (ledger and trial balance per fiscal year)

**Data comparison (old KSVJ vs restored KSVJClone):** 0 differences in 29,052 transactions, 11,023 voucher headers, 15,256 voucher lines and 70,681 member fee rows (accounts compared through the id map); `08_verify` again 28 PASS / 0 FAIL; `TotLevel` identical on all 330 accounts; step 12 prefixes select exactly the same accounts as before (36 = 36, 0 different).
**Reports (run on the local copy of the server database):**
- `AccountLedger` returned one "Opening Balance" row PER FISCAL YEAR (6 per account) and added every earlier transaction: cash in hand 130060001 for 2025-07-01..2026-10-31 closed at 287,065 instead of 32,234 (FY2025-26 opening 19,272 + movement 12,962). `Account_TrailBalance_Detail_Temp_Insert` (feeds the financial statements) had the same fault, a fixed `2025-07-01` test, ten/seven/four-digit group roll-up (`LEFT(AccountID, 10/7/4)`) and no closing balance for accounts starting with 6 (expenses). Cause: these procedures were written for one opening balance set; the migrated data has one per fiscal year, as the old KSVJ database.
- **Step 13 (`13_report_procedures_fiscal_year.sql`):** both procedures use the opening balance of the fiscal year that holds the start date plus only that year's earlier transactions; closing = sign of (opening + movement); group roll-up uses 13 / 9 / 5 / 2 / 1; old text saved in `Migration_ProcBackup`. Tested: 7 ledger cases (account / period / fiscal year) and the trial balance of FY 2020-21, 2021-22, 2023-24, 2024-25, 2025-26 agree with opening balance + movement taken straight from the tables (accounts 139 / 146 / 131 / 122 / 116, none repeated, none missing); closing Dr - Cr equals the known opening imbalances (-4,698,887.29, -11,553,812.00, 0, 0, +0.31).
- Applied to the LOCAL restored copy only; not yet on the server.
**Not changed / still open:** `AccountLedgerAll`, `MIS_BankAndCashPosition`, `Account_Master1_Sel_Balance_Zero`, `Master_SP_CrossCheck` read `FiscalYearOB` the same way (not tested, not patched). The financial statement procedures (`Account_FinancialStatements_Generate`) map accounts of another chart by id prefix: for KSVJ 91 of 116 accounts are "not on any BS/PL line" (coverage check; Dr 237,123,988.52 / Cr 238,220,046.21 unmapped). That is a mapping decision for the KSVJ statements, not a migration error.

**Upload:** none. **SQL:** `SQL/migration/13_report_procedures_fiscal_year.sql` (server, after step 12).
## 2026-10-04 — Migration done on the server; step 12 (procedures with old account ids)

**Server result:** `08_verify` showed ALL CHECKS PASSED (28 PASS, 0 FAIL): 330 accounts, 1,609 opening balance rows, 11,023 vouchers / 15,256 lines, 29,052 transactions, totals and yearly trial balances identical to the old database. Steps 09 and 10 ran (member fee rows: 999 / 109 / 32 / 10 translated from 1306001 / 1307001 / 1306002 / 1307002). `KSVJ_accounts_migration_ALL.sql` does not need to run again (every step says already ran).
**Found afterwards:** 17 stored procedures (financial statements `Account_FinancialStatements_Generate`, `Account_FS_CoverageCheck`, `Account_FS_HealthCheck(_Detail)`, `Account_FS_LineDetail`, voucher drop-downs, `sp_tb_Member_Create*Voucher`, `MIS_BankAndCashPosition` ...) contain old account ids as text (e.g. `LIKE '1101001%'`). They would stop finding the accounts after the migration.
**Step 12 (`12_update_procedures_for_new_ids.sql`):** replaces only quoted ids that exist in `Account_IdMap` and change (`'1101001'` -> `'110010001'`, `'1101001%'` -> `'110010001%'`). Preview by default (list of procedures, ids, counts); with `@Confirm = 'YES'` it saves the old text in `Migration_ProcBackup` and ALTERs each procedure; anything it cannot change safely is only listed. Simulated on the local copy: 17 procedures found, header handling works for all 17 (nothing executed).
**Still to test (not changed):** procedures that use the id LENGTH or levels: `Account_BalanceSheet`, `Account_ComperativeExpenseResult_Sp`, `Account_Master1_GridView`, `Account_master1_Path` (they should work through the computed `TotLevel` / `Level` columns that step 01 redefined, but open the trial balance, ledger, balance sheet and financial statements in the accounting application and compare with the old figures).

**Upload:** none. **SQL:** `SQL/migration/12_update_procedures_for_new_ids.sql` (server, after preview).
## 2026-10-04 — Migration fix: opening balance placeholder rows (step 04)

**Server message:** `Opening balance rows refer to a fiscal year that was not copied. Stopped.` (step 04; nothing was written).
**Cause:** the old `FiscalYearOB` also holds rows of fiscal year ids 0 (206 rows) and 20 (133 rows). Those ids are not fiscal years of company 12, and every one of those rows has debit 0 and credit 0 (checked): placeholders.
**Fix:** `04_opening_balances.sql` skips rows of fiscal years that were not copied, but stops (and lists them) if any such row carries an amount. Row counts and totals are checked on the copied years only; the result message says how many placeholder rows were skipped. `08_verify.sql` compares opening balance rows / debit / credit on the same basis. `KSVJ_accounts_migration_ALL.sql` regenerated (parse checked).
**Second server run:** `Row count mismatch: 1948 of 1609 opening balance rows. Rolled back.` My first edit had not limited the INSERT to the copied years (it copied all 1,948 rows while checking against 1,609), so the step rolled back and wrote nothing. `04_opening_balances.sql` is rewritten: the rows of the copied fiscal years go into a temporary table (1,609 rows, debit 635,071,513.86, credit 651,324,212.84 on the local copy), the insert and every check use only that table, the 339 placeholder rows are reported as skipped. Parse checked; the regenerated `KSVJ_accounts_migration_ALL.sql` too.
**Server state after the last run:** steps 01, 02, 03 (330 accounts) and 05 (11,023 vouchers, 15,256 lines) are done; step 04 stopped. Run the new `KSVJ_accounts_migration_ALL.sql` again: steps already done say "already ran", step 04 now runs, then 06, 07, 08.

**Upload:** none. **SQL:** `SQL/migration/KSVJ_accounts_migration_ALL.sql`.
## 2026-10-04 — Migration fix after the first server run (computed level columns)

**Problem (server):** `Msg 4928 Cannot alter column 'Level3' because it is 'COMPUTED'`. `Account_Master1.TotLevel` and `Level1..Level6` are computed from the LENGTH of `AccountID` (1, 2, 4, 7, 10, 14 digits), so they cannot be widened or inserted, and they would be wrong for the new id lengths (5, 9, 13).
**What ran on the server:** step 01 (helper tables; the column change failed), step 02 (7 fiscal years copied), step 07 (indexes). Steps 03 to 06 refused to start, so no account data was written.
**Fix:**
- `01_prepare.sql`: redefines the computed columns for the new lengths (`TotLevel`: 1, 2, 5, 9, 13 digits = levels 1 to 5; `Level1..Level5` = the first 1, 2, 5, 9, 13 characters). It first drops the two step-07 indexes that carry `TotLevel` and creates them again; it stops if `Account_Master1` already holds ids of other lengths. Tested on a scratch table in tempdb (levels correct, indexes recreated).
- `03_chart_of_accounts.sql`: no longer inserts `TotLevel` / `Level1..6`; checks that step 01 redefined them.
- Every INSERT column list in steps 02 to 06 was checked against the real tables: no computed column is inserted, identity columns have `IDENTITY_INSERT`.
- `KSVJ_accounts_migration_ALL.sql` regenerated (parse checked), README updated.
**Re-run on the server:** run the new `KSVJ_accounts_migration_ALL.sql` again. Step 01 is safe to repeat, step 02 says it already ran (its fiscal years are correct), then steps 03 to 08 run. For a completely clean start run `99_rollback.sql` (`@Confirm = 'YES'`) first.

**Upload:** none. **SQL:** `SQL/migration/KSVJ_accounts_migration_ALL.sql`.
## 2026-10-04 — Member fee refresh (step 11) and empty-table check

**What:** `SQL/migration/11_member_fee_refresh.sql` empties `tb_member_monthly_fee` of KSVJClone and fills it again from the old `KSVJ.dbo.tb_member_monthly_fee` with the SAME `memberFeeID` numbers, so rows changed or added in the old database since the first copy come across.
- Preview by default (`@Confirm = 'NO'`): shows rows, highest id, totals, rows only in old, rows only in new, changed rows. Stops if KSVJClone has a fee row the old database lacks. With `'YES'`: makes backup table `tb_member_monthly_fee_bak_YYYYMMDD`, TRUNCATE, identity insert, checks count / debit / credit / highest id against the old table in one transaction.
- Local result: old 70,681 rows, KSVJClone 65,257; 5,424 only in old (2026-01 to 2026-09), 0 only in KSVJClone, 215 same id with changed data, 65,042 identical. No foreign keys, triggers or other tables use `memberFeeID`, so TRUNCATE is allowed.
- Run order: step 11 first, step 10 (account ids of fee receipts) after step 03.
- Accounting target tables checked (local): `Account_Master1`, `Account_Transaction`, `Account_VoucherEMaster`, `Account_VoucherEDetail`, `Account_VoucherType`, `FiscalYear`, `FiscalYearOB` are all empty (0 rows), so the migration inserts into empty tables.
- 38 fee rows in the old database belong to 8 members that are not in KSVJClone `tb_member_mst` (they are copied as they are).

**Upload:** none. **SQL:** `SQL/migration/11_member_fee_refresh.sql` (run on the server).
## 2026-10-04 — Accounts migration: new id rule "one digit added per level"

**What changed (decided with the user):** instead of 14-digit ledger ids, every account gets one more digit at each level from level 3; the numbers stay and the hierarchy is exactly as before.
`1 -> 1`, `11 -> 11`, `1101 -> 11001`, `1103 -> 11003`, `1101001 -> 110010001`, `1308001 -> 130080001`, `1308001010 -> 1300800010010`.
Rule: a `0` in front of the last 2 digits (level 3) / last 3 digits (level 4) / last 3 digits (level 5). Applied to the account id, its parent and Level1..Level5. Groups and ledgers alike; no ledger is moved or renumbered any more (`6274` -> `62074`, its child `6274001` -> `620740001`).
- `01_prepare.sql`: also widens `Account_Master1.Level3..Level5` to varchar(14) (they were 4 / 7 / 10 wide).
- `03_chart_of_accounts.sql`: rewritten for the rule (stops on an id that is not 1/2/4/7/10 digits, duplicates, or longer than 14).
- `08_verify.sql`: the "14 digits" check is now "every id = previous id with the rule applied".
- `09_next_account_id.sql`: `GetNextAccountID` uses the new lengths (2, 5, 9, 13). Needed after the migration.
- `00_preview_before_migration.sql`, `KSVJ_accounts_migration_ALL.sql`, `00_README.md`, `KSVJ_COA_and_Yearly_Balances.xlsx` regenerated. Preview run on the current data: 330 accounts, 307 ids change, none duplicated, longest new id 13 characters, all columns that hold account ids are wide enough.
- Not run on any database (only parse checks and read-only previews). The old KSVJ database is live: the preview now shows 1,948 opening balance rows, 11,023 vouchers, 15,256 voucher lines (were 1,838 / 11,022 / 15,255).

**Upload:** none. **SQL:** `SQL/migration/*` (run order in `00_README.md`).

## 2026-10-04 — One SQL file for the server + deployment notes

**What:** `SQL/KSVJ_server_update_ALL.sql` joins every database change except the accounts transfer (newsletter, emergency contact, ID card menu, member roles, events/attendance, fingerprint login, monthly fee procedures). Safe to run again; it stops if the master database is selected; the last result set shows each new object as ok / MISSING. The fee slab (step 0), the SQL Agent job (step 4) and password hashing are left out on purpose.
`SQL/00_SERVER_SQL_CHECKLIST.md` now also says which server folders must not be deleted or overwritten (`Admin\Documents`, `Uploads`, `TransactionScreenshots`, `App_Data`, `Logo`, `Web.config`) and which local files must not be uploaded.

- Fix after the first server run: the menu role rows failed with "LastUpdateBy cannot be NULL" (the server detail table has more columns). The menu inserts now copy every column of the Member List role rows, so any extra column is filled. The file is saved without a byte-order mark (it caused "Incorrect syntax near" at line 1). Run the file again: the master rows already added are skipped, the missing role rows are added.
**Upload:** none. **SQL:** `SQL/KSVJ_server_update_ALL.sql` (parse-checked; not run on any database).

## 2026-10-04 — Member List: compact action menu

**What:** the "three dots" menu on each member card (Member Manage, Fee Receipt, Documents, Delete) is now compact: one short line per item, smaller icons and padding, no description text and no arrow.

**Upload:** `Admin/MemberList.aspx`. **SQL:** none.

## 2026-10-04 — Fingerprint login (passkeys)

**What:** members and staff can sign in with the fingerprint / face / screen lock of their own phone or laptop, no CNIC or password typed.
- The website stores only the **public key** of the device (`tb_user_passkey`); no fingerprint ever reaches the server. The server checks a signature over a one-time challenge (ES256 and RS256, tested), the site address, and that the device did the fingerprint / PIN check; a copied key (counter going backwards) is refused.
- Login page: new "Sign in with fingerprint" button (shown only if the browser supports it). The device offers the account saved for this site, the member touches the sensor, and they land on the dashboard with the same session as a password login (same role / active checks).
- Setup once per device: sign in normally, open the dashboard tile **Fingerprint Login** (`Admin/Passkeys.aspx`), tap **Add this device**. The same page lists and removes devices. CNIC + password keep working.
- Works only on https (ksvj.org) or localhost; on other addresses the button reports it.
- Not for the thumb machine: that is phase 2 of attendance.
- Guidance when a device is not registered: a popup appears when the button is clicked on a device that never registered (OK, or "I already registered, try anyway"); the device prompt is not opened for such a device, and a clear message when the browser reports cancel / no passkey (browsers do not say whether a passkey exists).

**Upload:** `Passkey.ashx`, `js/passkey.js`, `Login.aspx`, `Admin/Passkeys.aspx`, `Admin/Passkeys.aspx.cs`, `Admin/Dashboard.aspx`, `Admin/Dashboard.aspx.cs`, `App_Code/Passkey.cs`, `App_Code/cls_Users.cs`, `Masters/Site.master.cs`, `Web.config` (open location for `Passkey.ashx` only).
**SQL:** `SQL/passkey_login.sql`.
- Office / staff (not a member login) also see **all registered devices** on the same page (membership no, name, device, last used) and can remove one when a member loses a phone. Members see only their own.
**Also:** `SQL/00_SERVER_SQL_CHECKLIST.md` lists every SQL file for the server, in order.

## 2026-10-04 — Events and member attendance (phase 1)

**What:** events and attendance, marked by member QR (USB scanner or phone camera), CNIC, membership no, name search, or manually. A thumb scanner will be added later as another way to mark present (same tables, same reports).
- **Events** page (`Admin/Events.aspx`): add an event (title, type, date, venue), open its attendance, close / reopen, remove. Shows the present count.
- **Attendance** page (`Admin/EventAttendance.aspx?id=`): scan box (cursor stays there for the next card), result message (marked / already present / not found), several name matches to pick from, Present and Absent lists with counts, "mark present" from the absent list, "remove" from the present list, download either list as CSV (opens in Excel), camera button for phones.
- Absent = active members (active, not deceased, not "daughter of jamat") with no attendance row. Today 906 members. A member is present once per event (unique key). A closed event cannot be changed.
- Staff only: a member login is sent to the dashboard (and the member page gate does not list these pages).
- Menu: "Events & Attendance" link in `Masters/Site.master` (needs the SQL below).
- `SQL/server_changes.sql` step 4 (ID Card menu) now also works on databases without the `IsMoreOptions` column (the local KSVJClone has none).

**Upload:** `Admin/Events.aspx`, `Admin/Events.aspx.cs`, `Admin/EventAttendance.aspx`, `Admin/EventAttendance.aspx.cs`, `App_Code/EventAttendance.cs`, `Masters/Site.master`.
**SQL:** run `SQL/event_attendance.sql` (tables + menu entry) on local and server.
**Phase 2 (not built):** thumb enrolment per member and thumb marking. The WA26 reader (Windows Hello type, stores only 10 fingerprints, no developer kit) is not suitable and is not used; a scanner with a developer kit is needed (SecuGen, ZKTeco, DigitalPersona, Mantra). Until then attendance uses the member QR.

## 2026-10-04 — Admin dashboard: Member ID Card tile

**What:** `Admin/Dashboard.aspx` now has a **Member ID Card** tile in the admin/staff cards (it opens `MemberIdCard.aspx`, same as the member dashboard tile).
The left-menu link "Member ID Card" comes from the role menu SQL in `SQL/server_changes.sql` (section "role menu insert"); until it is run on a database, that database's menu does not show the link (the local KSVJClone does not have the row yet).

**Upload:** `Admin/Dashboard.aspx`. **SQL:** run the MemberIdCard.aspx menu insert in `SQL/server_changes.sql` (local and server).

## 2026-10-04 — ID card: cast, address, full organisation name

**What:** `App_Code/MemberIdCardHelper.cs` only.
- Header now reads "Kathiawar Sunni Vohra Jamat (KSVJ)" (the small second line is gone).
- Front: new **Cast** row (the member's family name, e.g. JUNAGARH WALA) under S/D/W of.
- Back: member's **postal address** (max 2 lines) above the signature lines.
- Spacing tightened a little so the extra row fits.
- Later: back shows the address centred in a bigger font (7 pt) with the office phone below it; both signature lines are commented out in the code for later use.
- Later: "Address:" and "Office:" labels on the back; larger, bolder fonts on the front (name 9.5 pt, rows 6.1 pt, dotted row lines) and larger text on the back.

**Upload:** `App_Code/MemberIdCardHelper.cs`. **SQL:** none.

## 2026-10-04 — Accounts migration: preview SQL + member fee account ids

**What:**
- `SQL/migration/00_preview_before_migration.sql` is **read only** (selects and temp tables only, writes nothing). It shows: summary counts, the full previous id -> new id map with usage, accounts needing a decision, every table/column that holds an account id, the member fee accounts, and per-fiscal-year figures. It can be run before or after the migration.
- `SQL/migration/10_member_fee_account_ids.sql` (new, run after step 03): `tb_member_monthly_fee.AccountID` (6 cash/bank ids, 1,133 rows) holds previous ids; this translates them to the new 14-digit ids and keeps the old value in new column `PreviousAccountID`.
- Preview run on the current data: 330 accounts (62 groups kept, 268 ledgers renumbered, 1 moved up), no duplicate/short ids, all 228 used ids found in the chart, no id outside the chart. Other tables (education payment, User_mst.AccountAccess, customers, suppliers, bank profile) are empty.

**Upload:** none (SQL only). **SQL to run:** 00 any time; 10 after the migration.

## 2026-10-04 — Member ID card (new page)

**What:** `Admin/MemberIdCard.aspx` shows a member's ID card, front and back (CR80 size, 85.6 x 54 mm, like the AH Denim sample):
- Front: logo + KSVJ header, photo, name, S/D/W of, CNIC, cell, blood group, member since, membership no, QR code (the member login QR).
- Back: instructions in English and Urdu, member / authorized signature lines, office phone.
- **Print** button (real size, colour) and **Download PDF** (A4, front and back side by side at real size) for colour print, cut and lamination.
- Admin / staff: one dropdown with every member, pick one to preview, print or download. Member login: the dropdown holds only their own name and is locked; the server ignores any other id, so a member can never open someone else's card. `?id=<MemberID>` opens a member directly for staff.
- Menu: "ID Card" link under Member. It is a role-controlled menu item: `SQL/server_changes.sql` step 4 adds it to `User_RoleAccessMaster` / `User_RoleAccessDetail`, copied from the Member List entry (same roles, same access). Without that SQL the link is hidden.

**Files:** `Admin/MemberIdCard.aspx` (new), `Admin/MemberIdCard.aspx.cs` (new), `App_Code/MemberIdCardHelper.cs` (new, saved as UTF-8 with BOM for the Urdu text), `Masters/Site.master`
**To check:** PDF size when printed (card must measure 85.6 mm wide); Urdu wording; Urdu font in the PDF (uses Google font Noto Nastaliq Urdu, falls back to Tahoma if the server has no internet).

## 2026-10-04 — ID card: centred details + emergency contact number (all member forms)

- Front of the card: photo and details are now centred between the header and the footer.
- New optional "Emergency Contact #" field (not mandatory) on every member form, printed on the card as "Emergency":
  - Member Manage (admin add / edit)
  - New registration `RegisterMember.aspx` (both submit paths)
  - Member update request `Admin/MemberUpdateInformation.aspx`
  - Admin approval `Admin/ApproveRegistration.aspx` (shown read-only)
- Stored in `tb_member_mst.EmergencyContactNo` (live member) and `tb_member_mst_temp.EmergencyContactNo` (pending registration / update request). The code reads and writes these columns directly, so no member stored procedure changed.
- On approval the number is copied from the pending row to the member by CNIC (`MemberEmergencyContact.SetMasterByCnic`); a blank number never overwrites an existing one.

**Database (run first):** `SQL/server_changes.sql` (adds both columns; also the newsletter changes)
**Files:** `App_Code/clsmembers.cs`, `App_Code/MemberIdCardHelper.cs`, `App_Code/MemberEmergencyContact.cs` (new), `Admin/MemberManage.aspx(.cs)`, `RegisterMember.aspx(.cs)`, `Admin/MemberUpdateInformation.aspx(.cs)`, `Admin/ApproveRegistration.aspx(.cs)`
**Not covered:** the printed update summary (`MemberUpdateInformationPrint`) and the approval e-mail do not list the new field.

## 2026-10-04 — Accounts migration KSVJ -> KSVJClone (scripts written, NOT yet run)

- Old shared ERP database `KSVJ` (company 12 = KSVJ) copied into `KSVJClone` (company 1): fiscal years, chart of accounts, opening balances, vouchers, transactions, with indexes and checks.
- New 14-digit ids: group accounts keep their ids; every ledger account gets `parent group id + running number` zero filled to 14 digits. Previous and new ids are kept in `Account_IdMap` and in the legacy columns of every table (see `SQL/migration/00_README.md`).
- Row ids kept (VoucherId, VoucherDetailId, AccountTransactionId, FiscalYearId). Currency 161 -> 1 (PKR).
- Checked read-only against both databases and syntax-checked; the id logic was tested in temporary tables. A full dry run on a restored copy of KSVJClone is still to be done.

- Step 02 now also adds the missing earlier fiscal year 2019-2020 (two transactions of voucher 109363 are dated 2020-01-03); step 08 now also compares every fiscal year (movement and opening balances) per account.- Excel for review: `SQL/migration/KSVJ_COA_and_Yearly_Balances.xlsx` (COA with previous / new id and title, yearly opening balances, yearly trial balance, checks). Found in the old data: opening balances out of balance in 2020-21, 2021-22 and 2025-26 (0.31).
**Files:** `SQL/migration/` (`00_README.md`, `01`..`09`, `99_rollback.sql`, `KSVJ_accounts_migration_ALL.sql`). Database only, no application files.
**Noticed, not touched:** `tb_member_monthly_fee` has 70,681 rows in KSVJ and 65,257 in KSVJClone.

## 2026-10-04 — Monthly fee: Member type only + automatic run on the 1st (database only, NOT yet run)

- Found: monthly charge procedure `sp_tb_member_fee_gen` already charged only `DughterOfJamat='0'`; the two arrears procedures (`..._of_new`, `..._of_new_member`) had no type check; no job existed; no fee slab covers 2026 (last slab ends 2025-12-31).
- `SQL/monthly_fee_auto.sql`: Member-only rule in all three procedures, company filter and "no second charge per member and month" in the monthly one, new `sp_tb_member_fee_gen_auto` (stops with a clear error when the month or its slab is missing), SQL Agent job "KSVJ - Monthly member fee" daily 01:00 (idempotent, catches up).
- Needs from the owner: the monthly amount from 2026 (step 0 slab insert is commented out), Month_Detail check, decision on missed months of 2026.

**No application files changed.**

## 2026-10-04 — Public home page: review fixes

- Zip download cached on disk; picture thumbnails (`NewsThumb.ashx`) instead of full-size pictures; 12 newsletters per page; newsletter list cached 60 s; folder scanned once per request.
- Removed unused DataTables (it needed jQuery that was not loaded) and the duplicate Bootstrap CSS; cards open from the keyboard; script moved inside `<body>`; meta description, favicon, Login link.
- Name corrected to "Kathiawar Sunni Vohra Jamat".
- `Web.config`: security headers; `NewsThumb.ashx` open to everyone.

**Files:** `Default.aspx`, `Default.aspx.cs`, `App_Code/NewsletterFiles.cs`, `NewsThumb.ashx` (new), `Admin/NewsLetter.aspx.cs`, `Web.config` (two additions: `NewsThumb.ashx` location, `customHeaders`)
**Server:** `App_Data` must be writable by the web app (thumbnail and zip caches).

## 2026-10-04 — Security round 3: password hashing (off by default)

- New `App_Code/PasswordHasher.cs`: salted PBKDF2-SHA256 (`$KSVJ1$...`). Login understands both the old XOR format and the new hash.
- `App_Code/cls_Users.cs`: login now checks the typed password in code (then hands the verified stored value to the unchanged `User_mst_CheckLogin`); Add / Change password / Reset password store through `PasswordHasher.ForStorage`; Change password checks the current password in code; the stored password is no longer loaded into the object; the SQL text with the password is no longer written to Debug output.
- `Web.config`: `PasswordHashing` = 0 (off). With 0 nothing new is written: passwords are stored exactly as before. With 1, new / changed / reset passwords are stored as hashes and an old password is upgraded at its owner's next successful login. Switching back to 0 does not lock anybody out.
- No stored procedure changed.

**Before switching on:** run `SQL/password_hashing_prepare.sql` (column and procedure parameters must hold 100+ characters).
**Files:** `App_Code/PasswordHasher.cs` (new), `App_Code/cls_Users.cs`, `Web.config` (add the `PasswordHashing` key)

## 2026-10-04 — Security round 2: uploads, reset link, release config

- Upload handlers (`Admin/FamilyPhotoUpload.ashx`, `Admin/MemberDocUpload.ashx`): ids must be plain numbers (the id was used in a folder path), and a member login can only use their own photo, wife / children and documents (`App_Code/UploadGuard.cs`, `clsMemberDocument.IsOwnedBy`).
- Password reset e-mail: the link is built from `QRBaseUrl`, not from the request's Host header (`Login.aspx.cs`). When testing locally the link therefore points to ksvj.org.
- `Web.Release.config`: `customErrors` RemoteOnly on a Release publish.
- `SECURITY_REVIEW.md`: status table and the manual server steps (machine key, secrets).

**Files:** `App_Code/UploadGuard.cs` (new), `App_Code/clsMemberDocument.cs`, `Admin/FamilyPhotoUpload.ashx`, `Admin/MemberDocUpload.ashx`, `Login.aspx.cs`, `Web.Release.config`

## 2026-10-04 — Security: page gate for the member role + approval checks

Follows SECURITY_REVIEW.md items 1 and 2.

- `Masters/Site.master.cs`: a member (RoleId 15) can open only Dashboard, Member List, Member Manage, Member Update Information, NewsLetter, Financial Statistics, Member Fee Receipt, Member ID Card and Change Password. Member Manage and Member Fee Receipt only for the member's own id (`?id=` must match the login). On postback, a changed hidden `hdnMemberId` is refused. Anything else goes back to the Dashboard with "You do not have access to that page." Staff roles are not changed.
- `Admin/MemberUpdateInformation.aspx.cs`: the member being updated comes from the login session, not from the hidden field.
- `Admin/ApproveRegistration.aspx.cs` (Approve, PDF) and `Admin/MemberListNew.aspx.cs` (Preview / Reject): refuse the member role explicitly.

**Files:** `Masters/Site.master.cs`, `Admin/MemberUpdateInformation.aspx.cs`, `Admin/ApproveRegistration.aspx.cs`, `Admin/MemberListNew.aspx.cs`
**Not done yet (SECURITY_REVIEW.md):** staff roles other than admin can still open admin pages by address; upload handlers; password hashing; Web.config hardening; CAPTCHA / lockout.

## 2026-10-04 — Rule: Member = Male, Daughter of Jamat = Female (always)

- New registration (`RegisterMember.aspx.cs`, both submit paths): gender is set from the member type, never taken from the dropdown.
- Approval (`Admin/ApproveRegistration.aspx(.cs)`): the Gender box shows what the rule gives; on Approve the pending row is corrected first and the success message says so (found: pending registration 1153 was Member + Female).
- Member Manage and Member Update Information already blocked a mismatch with a message; unchanged.

**Files:** `App_Code/MemberGenderRule.cs` (new), `RegisterMember.aspx.cs`, `Admin/ApproveRegistration.aspx.cs`
**Not done:** members already saved in `tb_member_mst` with a mismatch are not changed (see the check query given in chat).

## 2026-10-04 — Member login: fix + ID card on the dashboard

- Fix (database): 93 member login accounts had RoleId 55, which does not exist in `User_RoleType`, so the login procedure found no row and every member login failed with "Invalid CNIC or password". Set to the member role 15: `SQL/fix_member_account_roles.sql`. Account UserId 3 (`KSVJ`, role 25) is also without a role; left for a decision.
- Member dashboard: new "Member ID Card" card (opens `Admin/MemberIdCard.aspx`). It works without any role-menu entry.

**Files:** `Admin/Dashboard.aspx`, `Admin/Dashboard.aspx.cs`
**Database:** `SQL/fix_member_account_roles.sql` (run on every database that has these accounts)

## 2026-10-04 — Member QR code opens the public login page

**Why:** the QR on a member card pointed to `http://192.168.20.147:52341/Login.aspx?cnic=...`
(an internal address), so it only worked inside the office network.

**What changed**
- QR now opens `https://ksvj.org/Login?cnic=XXXXX-XXXXXXX-X` (address comes from the new `QRBaseUrl` setting).
- Login page, on a QR visit: checks the CNIC against `tb_member_mst`.
  - Found + login account exists: Member tab selected, CNIC filled, password blank, message "Member found. Please enter your password".
  - Found, no login account yet: CNIC filled with a message to use "Register here".
  - Not found (or CNIC format wrong): redirected to the new "Sorry, your data was not found" page.
  - Database error: login page opens normally with the CNIC filled (never claims "not found" on an error).
- New page `MemberNotFound.aspx` (public).

**Files:** `App_Code/QRHelper.cs`, `Login.aspx.cs`, `MemberNotFound.aspx` (new), `MemberNotFound.aspx.cs` (new), `Web.config`, `Admin/MemberList.aspx.cs`, `Admin/MemberListNew.aspx.cs`, `Admin/MemberListTemp.aspx.cs`
(the three MemberList pages only add `v=2` to the QR image link: `MemberQrCode.ashx` is cached by browsers for 7 days, so the old QR would keep showing. Change the number to force a refresh again.)
**Web.config:** add `QRBaseUrl` to `<appSettings>`; add the two `<location>` blocks for `MemberNotFound` / `MemberNotFound.aspx` (allow all users).
**Note:** QR codes already printed or saved as images still contain the old internal address. They must be generated again.

## 2026-10-03 / 04 — Newsletter: multiple files, cards, popup, paging

- One newsletter can hold many files (images / PDF / Excel / Word), stored in `Admin/Documents/News/{id}/`.
- Admin and public pages show cards with thumbnails; popup has previous/next arrows, counter, "Download all (zip)".
- Description limit raised from 500 to 4000 characters.
- Admin list: paging (10 per page), newest first, ID badge (admin only).
- Fix: `/` redirected to the login page (`Global.asax.cs`); `.webp` images not served (`Web.config`).

**Files:** `Admin/NewsLetter.aspx(.cs)`, `Default.aspx(.cs)`, `App_Code/NewsletterFiles.cs` (new),
`js/newsletter-modal.js` (new), `Global.asax.cs`, `Web.config`
**Database:** run `SQL/sp_tb_NewsLetter_ins_alter.sql` (`@Description` widened to `nvarchar(max)`).
**Web.config:** `maxRequestLength="28672"`; `System.IO.Compression` assembly; `<location path="Admin/Documents/News">` (allow all); `.webp` mime type.

## 2026-10-03 — Early fixes

- `Public.master` and `Public.master.cs` moved from `Site/` to `Masters/` (pages looked for them there).
- `App_Code/clsPrintGeneralStrings.cs`: removed unused field `lastEmailSentDate` (warning CS0414).
- Deleted stale `bin/Select.HtmlToPdf.dll.refresh` (not uploaded).
