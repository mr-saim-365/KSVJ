# SQL to run on the server (KSVJClone) - checklist

## Easiest: ONE file
Run **`KSVJ_server_update_ALL.sql`** in SSMS on the website database (select it in the toolbar first, back up first).
It contains, in order, and is safe to run again:

| Part | Source file | What it does |
|---|---|---|
| 1 | `server_changes.sql` | newsletter description widened + `sp_tb_NewsLetter_ins`; `EmergencyContactNo` on `tb_member_mst` / `tb_member_mst_temp`; menu "Member ID Card" |
| 2 | `fix_member_account_roles.sql` | member login accounts with missing role 55 -> role 15 |
| 3 | `event_attendance.sql` | `tb_event`, `tb_event_attendance`; menu "Events & Attendance" |
| 4 | `passkey_login.sql` | `tb_user_passkey` (fingerprint login) |
| 5 | `monthly_fee_auto.sql` (steps 1-3) | monthly fee procedures, Member type only, automatic charge procedure |

The last result set lists the new objects: every row must say `ok`.

## Not in that file (run later, on purpose)
- `monthly_fee_auto.sql` step 0 (fee slab for 2026 onward: set the real amount first) and step 4 (SQL Agent job).
- `password_hashing_prepare.sql` (only when `PasswordHashing=1` is switched on in Web.config).
- The accounts transfer (account ids are copied AS THEY ARE, nothing is renumbered): see "ACCOUNTS TRANSFER - FINAL" below.

## Application files: how to put them on the server
Copy the local folders over the server folders (overwrite), but:
- **Do not delete** these server folders - they hold data uploaded on the server: `Admin\Documents` (member photos, documents, newsletter files), `Uploads`, `TransactionScreenshots`, `App_Data`, `Logo`. Deleting them loses members' files.
- **Do not overwrite `Web.config`** blindly: the server one holds the live connection string, mail settings, `QRBaseUrl`, `PasswordHashing`, keys. Compare the two (WinMerge) and bring over only the new parts.
- **Do not upload**: `SQL\`, `CHANGELOG.md`, `SECURITY_REVIEW.md`, `notes.txt`, `obj\`, `packages\`, `*.csproj`, `*.csproj.user`, `*.slnx`, `.gitignore`, `Web.Debug.config` (not needed, and the notes are internal).
- Keep the server `bin\` unless a new DLL was added.
- After copying: open the site, sign in, open Member List, ID Card, Events, Fingerprint Login.

## ACCOUNTS TRANSFER - FINAL (account ids copied as they are: 1, 2, 4, 7, 10 digits like the old KSVJ)
Back up KSVJClone first. On a server where the earlier version (longer ids) was already run, in this order:
1. `migration\10_member_fee_account_ids.sql` - puts the account id of the member fee receipts back to the old id (must run BEFORE the rollback).
2. `migration\12_undo_procedure_ids.sql` - preview, then set `@Confirm = 'YES'` and run again: the procedures that got longer ids typed in them get their original text back.
3. `migration\99_rollback.sql` with `@Confirm = 'YES'` - deletes the accounting rows of company 1 only (chart, transactions, vouchers, opening balances, fiscal years, id map); anything entered after the earlier migration is lost.
4. `migration\KSVJ_accounts_migration_ALL.sql` (steps 01-08). The last result must say ALL CHECKS PASSED (28 / 0). Step 01 puts the TotLevel / Level columns back to the original lengths.
5. `migration\09_next_account_id.sql` (original GetNextAccountID) and `migration\13_report_procedures_fiscal_year.sql` (ledger / trial balance by fiscal year, original lengths).
6. `fiscal_year_ob_screen.sql`, `chart_of_account.sql`, `reports_ksvj.sql`, `working_fiscal_year.sql` (safe to run again), then `migration\08_verify.sql` once more.
First time on a database that never ran the migration: skip 1-3 (and 12 / 99), run 4 to 6 (step 11 member fee refresh first, as before).