# KSVJ application review — 2026-10-04

Scope: new registration, update information, admin portal (with the approval flow).
Method: reading the code. Nothing was run or attacked, so every item says what the code does,
not what was proven live. No code was changed for this review.

## Critical

1. **Approval, rejection and most admin pages have no role check.**
   - `Masters/Site.master.cs` (`Page_Init`) only checks that you are logged in. `BuildMenu` only hides menu links.
   - `Admin/ApproveRegistration.aspx.cs`: `Page_Load`, `btnApprove_Click` and `btnDownloadPdf_Click` check nothing about the user's role. Any logged-in user, including a member, who opens `ApproveRegistration?memberId=NNN` can approve it or download that applicant's full PDF (CNIC, address, family).
   - `Admin/MemberListNew.aspx.cs`: the pending-registration list and `RejectRegistration` (permanent delete, no role check, no company filter on the delete) are open to every logged-in user.
   - About 36 admin page files (City, Company, Fiscal Year, Election, Loan pages and others) have no role or ownership check in their code.
   - Fix: one central gate in `Site.master` (member role: allowed-page list; staff: role-access table), plus an explicit role check inside Approve / Reject.

2. **Member update page trusts a hidden field for "which member".**
   - `Admin/MemberUpdateInformation.aspx.cs`: `ActiveMemberId => hdnMemberId.Value` (line 20) is used for every save (personal info, photo, emergency contact, education, wife, children).
   - A hidden field is posted by the browser and can be edited. A member could change it and write a pending update onto another member.
   - Fix: use `Session["MemberId"]` for members, never the posted value.

3. **Passwords are "encrypted" with XOR 13.** `App_Code/cls_Database.cs` `Encrypt` (and the copy in `modGeneral.cs`). It is reversible by anyone who can read `User_mst`: every password is readable. Fix: salted hash (PBKDF2 / bcrypt), migrated on each user's next successful login.

4. **Secrets and server settings in `Web.config`.**
   - A fixed `machineKey` with a repeating pattern. If this file is shared, login cookies can be forged.
   - SMTP mailbox password and payment API keys in plain text.
   - `compilation debug="true"` and `customErrors mode="Off"` (the file's own comment says these are development settings): error pages show code and stack traces.
   - Fix: a unique machineKey per server, secrets outside the file (or protected config sections), `debug="false"`, `customErrors="RemoteOnly"`, and change the SMTP password and API keys if this file has been shared or committed.

## High

5. **Upload handlers** (`Admin/FamilyPhotoUpload.ashx`, `Admin/MemberDocUpload.ashx`) take the target id from the request and check only that a session company exists, not that the id belongs to the logged-in member. Needs a closer look; likely the same problem as item 2.
6. **Public registration has no CAPTCHA or rate limit.** Bots can fill the pending list and trigger e-mails. The "this CNIC is already registered" message (and my QR "not found" page) also tell anyone whether a CNIC is in the database.
7. **Login has no lockout or throttling**, and the reset page accepts 6-character passwords with no other rule.
8. **Password reset link uses the request's own host** (`Login.aspx.cs`, `Request.Url.GetLeftPart(Authority)`). A forged Host header can put another site's address into the reset e-mail. Fix: build the link from a fixed setting (like `QRBaseUrl`).
9. **Approval works by CNIC** (`sp_tb_member_mst_temp_approve @CNICNo`), not by the record being viewed. If a CNIC has both a registration row and an update-request row, the wrong one can be approved. Check on the database.

## Medium

10. Uploads are checked by file extension only (photos and documents), not by content. Executable types are not allowed, which is the important part.
11. Cookies: no `requireSSL` setting; sessions are InProc (lost on every app-pool recycle).
12. Approve and Reject are not written to the activity log (member edits are).
13. `CheckLoginPW` writes the SQL, including the stored password value, to `Debug.WriteLine` (debug builds only).

## Found and fixed during this work
- 93 member logins had a role that does not exist (could never log in): `SQL/fix_member_account_roles.sql`.
- Member type vs gender mismatch accepted on registration (now forced by `MemberGenderRule`).
- `/` redirected anonymous visitors to the login page; QR pointed at an internal address.

## Already good
- Anonymous users are denied everywhere except the listed public pages (`Web.config` `deny users="?"`).
- SQL values go through `gFixQuotes` (quote doubling) or real parameters; I found no direct string concatenation of request values into SQL.
- Password reset: random token, stored as a hash, 30-minute expiry, older tokens invalidated.
- Member List only gives a member their own row; newsletter upload and delete are admin-only; the ID card page always uses the logged-in member.
- Uploads cannot be `.aspx` or other server-side types.

## Suggested order
1. Items 1 and 2 (authorization): one afternoon, biggest risk removed.
2. Item 4 before the next deployment (`debug`, `customErrors`, machineKey, rotate secrets).
3. Item 3 (password hashing) with a migration plan.
4. Items 5 to 9 after that.

## Status after the first two fix rounds (2026-10-04)

| # | Item | Status |
|---|---|---|
| 1 | Role check on approval / admin pages | Member role: done (page gate in `Site.master.cs` + explicit checks). Other staff roles: not done. |
| 2 | Hidden field decides the member | Done for Member Update Information (session) and checked centrally for Member Manage. |
| 3 | Passwords XOR 13 | Code done, switched OFF by default: `PasswordHashing=0` in Web.config. Turn on (=1) after `SQL/password_hashing_prepare.sql` checks pass; passwords then upgrade to salted hashes at each user's next login. |
| 4 | Web.config | `Web.Release.config` now sets `customErrors` to RemoteOnly and removes `debug`. Still manual on the server: new machineKey, new SMTP password / API keys (see below). |
| 5 | Upload handlers | Done: ids must be numbers (path traversal closed); a member can only use their own photo, wife / children and documents. |
| 6 | CAPTCHA / rate limit on registration | Not done. |
| 7 | Login lockout, password rules | Not done. |
| 8 | Reset link built from request host | Done: uses `QRBaseUrl`. |
| 9 | Approve by CNIC | Not done (needs a database check first). |

### Server steps for item 4 (cannot be done from the code)
1. IIS Manager, the site, **Machine Key**, **Generate Keys**, Apply. This gives the server its own key. All users are logged out once.
2. On the server's `Web.config`: `<compilation debug="false">` (or remove `debug`), `<customErrors mode="RemoteOnly" />`.
3. Change the SMTP mailbox password and the payment API keys if the current `Web.config` was ever copied, e-mailed or committed anywhere, then update the server copy only.
4. If the site runs on HTTPS only, add `<httpCookies requireSSL="true" />` inside `<system.web>`.

## Public home page (`Default.aspx`, `Default.aspx.cs`) — reviewed 2026-10-04

Read-only review, nothing changed yet.

**Good**
- Titles and descriptions are HTML-encoded (`GetNewsletterTitle/Description`), and modal data is JavaScript-encoded and then HTML-encoded for the attribute. No page input except `?dl=` (must be a number) and `?cnic=` is on Login, not here.
- No secrets in the page; downloads only come from the newsletter folders.

**Findings**
1. **`?dl=` zip is built in memory on every request, anonymous, no cache.** Repeated requests cost CPU and up to 25 MB RAM each. Fix: cache the finished zip on disk (rebuild only when a file changes) and cap requests.
2. **Thumbnails are the original pictures.** Each card loads up to 4 full-size images (up to 5 MB each) just to show 64 px tiles; heavy on mobile data. Fix: small cached thumbnails from a handler.
3. **All newsletters on one page, nothing cached.** Every visit runs the database query and, for each newsletter, scans its folder four times. Fix: 12 per page with Previous / Next, remember each newsletter's file list once per request, cache the list for about a minute (cleared when admin uploads or deletes).
4. **Broken and heavy includes.** DataTables scripts are loaded but jQuery is not, so they throw an error on every load, and DataTables is not used. Bootstrap CSS is included twice. Fix: remove the DataTables files and the duplicate.
5. **Cards open only with a mouse click** (div with onclick): no keyboard or screen-reader access. Fix: `role="button"`, `tabindex="0"`, Enter / Space.
6. **No security headers** for the whole site (clickjacking `X-Frame-Options`, `X-Content-Type-Options`, `Referrer-Policy`). Fix in `Web.config` `customHeaders`.
7. **Small HTML issues:** the shared script is placed after `</body>`; Login link points to `Login.aspx` (redirected once); no meta description or favicon.
8. **Third-party scripts without integrity hashes** (Bootstrap, DataTables from CDNs).
9. **Name differs:** footer says "Karachi Sunni Vohra Jamaat (KSVJ)", the rest of the site says "Kathiawar Sunni Vohra Jamat". Needs your decision.
10. **Company id is hard-coded to "1"** in `LoadNewsLetters`.

### Home page fixes applied (2026-10-04) — items 1 to 7 and the name
1. `?dl=` zip: cached on disk in `App_Data/NewsZips`, rebuilt only when a file changes (`NewsletterFiles.GetCachedZip`).
2. Thumbnails: `NewsThumb.ashx` (200 px JPEG, cached in `App_Data/NewsThumbs`); webp / tif keep the original.
3. 12 newsletters per page (`?p=2`), list cached 60 s (cleared on admin upload / delete), folder scanned once per request.
4. DataTables files and the duplicate Bootstrap CSS removed.
5. Cards open with Enter / Space (`role="button"`, `tabindex="0"`).
6. Security headers in `Web.config` (`X-Content-Type-Options`, `X-Frame-Options: SAMEORIGIN`, `Referrer-Policy`, `X-Powered-By` removed).
7. Script moved inside `<body>`, Login link without `.aspx`, meta description and favicon added.
Name corrected to "Kathiawar Sunni Vohra Jamat" (two places). Still open: 8 (CDN integrity hashes), 10 (company id "1" hard-coded).
