# KSVJ accounts migration: old `KSVJ` -> new `KSVJClone`

Moves the accounts of the Kathiawar Sunni Vohra Jamat from the old shared ERP database (company **12**) into the
new application database (company **1**), with the account ids copied AS THEY ARE (no id is changed) and a permanent
"previous id <-> new id" cross reference.

Written against the real table definitions of both databases (read-only inspection on 2026-10-04).
**Not yet run.** Run it first on a restored copy of KSVJClone (see "Before you start").

## What is copied

| Step | Script | Copies | Rows expected today |
|---|---|---|---|
| 01 | `01_prepare.sql` | creates `Migration_Log`, `Account_IdMap`, `FiscalYear_IdMap`, column `FiscalYearOB.PreviousAccountID` | - |
| 02 | `02_fiscal_year.sql` | fiscal years (ids kept: 21, 31, 36, 37, 38, 39) and the missing 2019-2020 year (two vouchers are dated 2020-01-03) | 6 + 1 added |
| 03 | `03_chart_of_accounts.sql` | chart of accounts with the new ids | 330 (62 groups, 268 ledgers) |
| 04 | `04_opening_balances.sql` | opening balances per fiscal year | 1,838 |
| 05 | `05_vouchers.sql` | voucher types, voucher headers, voucher lines | 11 / 11,022 / 15,255 |
| 06 | `06_transactions.sql` | account transactions (the ledger) | 29,052 |
| 07 | `07_indexes.sql` | indexes on the accounting tables | - |
| 08 | `08_verify.sql` | read-only checks (totals, every account, every fiscal year trial balance and opening balance), every line must say PASS | - |
| 09 | `09_next_account_id.sql` | (after the migration) the original `GetNextAccountID` of the old database (lengths 2, 4, 7, 10) | - |
| 10 | `10_member_fee_account_ids.sql` | UNDO of an earlier version: puts `tb_member_monthly_fee.AccountID` back to the old id (run BEFORE `99_rollback.sql`; not needed on a first run) | 1,150 rows |
| 11 | `11_member_fee_refresh.sql` | run BEFORE step 01: empties `tb_member_monthly_fee` and copies it again from the old database with the same ids (preview first, backup table made, totals checked) | 70,681 rows |
| 12 | `12_undo_procedure_ids.sql` | UNDO of an earlier version: gives the procedures that had longer ids typed in them their original text back (run BEFORE `99_rollback.sql`; preview first; not needed on a first run) | 17 procedures |
| 13 | `13_report_procedures_fiscal_year.sql` | AFTER the migration: `AccountLedger` and `Account_TrailBalance_Detail_Temp_Insert` use the opening balance of each fiscal year (before: one opening row per year, wrong balances), original id lengths; old text saved in `Migration_ProcBackup` | 2 procedures |
| 00 | `00_preview_before_migration.sql` | READ ONLY preview of the id map and every reference to accounts | - |
| 99 | `99_rollback.sql` | deletes the migrated rows of company 1 (guarded) | - |

`KSVJ_accounts_migration_ALL.sql` is steps 01 to 08 in one file, in order.

Everything is copied with `INSERT ... SELECT` straight from `[KSVJ]` to `[KSVJClone]`, so **both databases must be on the
same SQL Server**. If the server uses other database names, replace `[KSVJ]` and `[KSVJClone]` in the files.

## Before you start

0. Run **`11_member_fee_refresh.sql`** first (preview, then set `@Confirm = 'YES'`). Run `10_member_fee_account_ids.sql` after step 03.

1. Back up `KSVJClone` (and keep the old `KSVJ`; it is only read).
2. Best: restore that backup under another name (for example `KSVJClone_test`), replace `[KSVJClone]` in the scripts by
   that name, run everything there and check `08_verify.sql`. Then run on the real database.
3. Run in SSMS with a login that can read `KSVJ` and write `KSVJClone`.
4. Nobody should be posting accounts in KSVJClone while it runs (it takes about a minute).

## How to run

Run the files in order (or `KSVJ_accounts_migration_ALL.sql` once). Each step:
- checks that the previous step finished (`Migration_Log`) and refuses to run twice;
- refuses to run if its target table already holds company 1 rows (nothing is ever replaced);
- runs in one transaction with row counts checked at the end: any problem rolls that step back.

Then run `07_indexes.sql` (already in the ALL file) and `08_verify.sql`. Optionally `09_next_account_id.sql`.

## The new account id

The ids are copied as they are: every account keeps its id and its parent, the hierarchy is exactly the old one (1, 2, 4, 7, 10 digits).
(same parent / child links, same levels, same group / ledger flags).

| Level | Old length | Length now (unchanged) | Example |
|---|---|---|---|
| 1 | 1 | 1 | `1` -> `1` |
| 2 | 2 | 2 | `11` -> `11` |
| 3 | 4 | 4 | `1101` -> `1101`, `1103` -> `1103` |
| 4 | 7 | 7 | `1101001` -> `1101001`, `1308001` -> `1308001` |
| 5 | 10 | 10 | `1308001010` -> `1308001010` |

Rule: none - the id is copied unchanged (account id, parent and Level1..Level6).
Groups and ledgers are treated the same. Currency 161 (old code for Pakistan) becomes currency 1 (PKR).
`TotLevel` and `Level1..Level6` of `Account_Master1` are COMPUTED columns that work out the level from the length of the id (1, 2, 4, 7, 10 digits). Step 01 keeps them at these lengths (and puts them back on a server where an earlier version had changed them); step 03 does not insert them.

### Where the previous id is kept (to cross match at any stage)

| Table | previous id | new id |
|---|---|---|
| `Account_IdMap` (every account) | `OldAccountID` | `NewAccountID` |
| `Account_Master1` | `AccountID1` (and `IsChildOf1` = previous parent) | `AccountID` |
| `FiscalYearOB` | `PreviousAccountID` (new column) | `AccountID` |
| `Account_VoucherEMaster` | `AccountId` | `AccountIDNew` |
| `Account_VoucherEDetail` | `xAccountId` | `AccountIDNew` |
| `Account_Transaction` | `AccountID` | `AccountIDNew` |

`AccountIDNew` is the column the application uses for postings (as in the old database).
Row ids are kept too: `VoucherId`, `VoucherDetailId`, `AccountTransactionId`, `FiscalYearId`, `FiscalYearOB.ID`.
Company 12 becomes company 1 everywhere. `FiscalYearId` of vouchers and transactions (new column) is worked out from the voucher date.

## Decisions made on odd data (also shown by `08_verify.sql`)

* **`6274 AUDIT FEE EXPENCE`** is a ledger that has a child (`6274001 Rafiq & Co.`) and has postings. It is copied as it is
  (`62074` and `620740001`), the same structure as in the old data.
* **`2107001..2107004`** are groups whose parent `2107` does not exist in the old data either. Copied as they are
  (`210070001..210070004`, parent `21007`, which does not exist either).
* No old amount has more than 2 decimals (the new table keeps 2): step 06 stops if that ever changes.
* Columns that hold account ids but are empty today (contra accounts, sales tax / withholding accounts) are translated when
  present or the step stops, so an unmapped account id can never slip through.
* The old database is live: its row counts can grow between preview and run (opening balance rows, vouchers). The scripts
  count again when they run and check every total.
## Rollback

`99_rollback.sql` (set `@Confirm = 'YES'`) deletes all company 1 accounting rows in KSVJClone and the cross reference.
It would also delete anything entered after the migration: use it only right after a bad run, or restore the backup.

## After the migration

* `08_verify.sql` must show `ALL CHECKS PASSED`.
* Open the application: chart of accounts, a trial balance, a ledger of one account, one old voucher.
* Run `09_next_account_id.sql` so the application proposes the next account id with the new lengths, then `10_member_fee_account_ids.sql` (member fee receipts).

## Excel for review: `KSVJ_COA_and_Yearly_Balances.xlsx`

Built from the old database (read only): `COA` (previous id, new id, previous title, new title; New Id and New Title are
yellow and can be edited, a Check column reports duplicates / ids that do not follow the rule), `Opening Balances` (every
fiscal year), `Trial Balance` (yearly: opening + year = closing), `OB vs Prior Close` and `Checks`.
Edits made in the Excel are **not** applied to any database yet.

## Known data points in the old database (they are copied as they are)

* Opening balances do not balance in 2020-2021 (Dr - Cr = -4,698,887.29), 2021-2022 (-11,553,812.00) and 2025-2026 (0.31).
  The movement of every year balances.
* Balance sheet accounts whose opening balance differs from the previous year closing: see `OB vs Prior Close`.
* `Account_Master1.OpDebitBalance / OpCreditBalance` (92,047,487.55 / 72,396,339.84) are copied as they are; the yearly
  figures used by the reports are in `FiscalYearOB`.
