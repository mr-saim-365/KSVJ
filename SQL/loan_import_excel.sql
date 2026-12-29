/* ==========================================================================
   Loan import from Loan.xlsx (sheets Loan Issued, Loan Rcvd, Guarantors) - run ONCE, after SQL/loan_register.sql
   Run on the website database (KSVJClone). Safe to run again: when the backup tables below already exist the
   import has been done and nothing is changed.

   What it does (one transaction, everything or nothing):
     1  backs up the current loans:  tb_member_loan_det_bak_20261028, tb_member_loan_payment_bak_20261028
     2  removes ALL current loans and their payments / recoveries (Excel is the source of truth - decided 2026-10-28)
     3  adds the 42 loans of Loan.xlsx (serial 1-42; the test row 44 "555" is skipped) with borrower, category,
        guarantors, status, bond paper, advance cheques and the "Previous" amount (older loan settled before July 2021)
     4  adds every monthly amount: Loan Issued -> payment to the borrower (Credit), Loan Rcvd -> recovery (Debit),
        dated the 1st of the month; the "Opening Balance" column of Loan Issued is dated 30-Jun-2021
   Borrowers are linked to members by MEMBERSHIP NO (same on every database) and, for a student, the child name.
   Not linked (kept by name only): the 4 staff, Hamza Usman, Yameen Asif, Samina Noman, Amin Noor Muhammad.
   Totals after the import: paid 12,247,209  received 9,597,541  balance 2,649,668 (= Loan.xlsx balance; paid and
   received are 350,000 above the sheet because Salman's 350,000 loan of June 2024 was netted out in the sheet).
   ========================================================================== */

IF DB_NAME() NOT LIKE '%clone%'
BEGIN
    RAISERROR('Wrong database selected: run this script on the KSVJClone website database, not on the old KSVJ database. Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF COL_LENGTH('dbo.tb_member_loan_det', 'LoanSerialNo') IS NULL
BEGIN
    RAISERROR('Run SQL/loan_register.sql first (new loan columns are missing). Nothing was changed.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID('dbo.tb_member_loan_det_bak_20261028', 'U') IS NOT NULL
BEGIN
    PRINT 'Loan.xlsx import was already done (backup table tb_member_loan_det_bak_20261028 exists). Nothing was changed.';
    SET NOEXEC ON;
END
GO

SET XACT_ABORT ON;
BEGIN TRAN;

SELECT * INTO dbo.tb_member_loan_det_bak_20261028 FROM dbo.tb_member_loan_det;
SELECT * INTO dbo.tb_member_loan_payment_bak_20261028 FROM dbo.tb_member_loan_payment;

CREATE TABLE #b (Serial int PRIMARY KEY, Name varchar(200), Father varchar(200), Contact varchar(200), Category varchar(20),
                 MemberShipNo varchar(50), ChildName varchar(200), PrevAmt numeric(18,2),
                 G1 varchar(200), G1Contact varchar(200), G1Amt numeric(18,2), G2 varchar(200), G2Contact varchar(200), G2Amt numeric(18,2),
                 Status varchar(100), Bond varchar(10), AdvChq varchar(10), MemberID int NULL, ChildID int NULL);
INSERT INTO #b (Serial, Name, Father, Contact, Category, MemberShipNo, ChildName, PrevAmt, G1, G1Contact, G1Amt, G2, G2Contact, G2Amt, Status, Bond, AdvChq)
VALUES
    (1, 'Khair Muhammad (G. Y)', NULL, NULL, 'Staff', NULL, NULL, 10000, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),
    (2, 'Salman Yaseen', NULL, '0333-2208948', 'Staff', NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),
    (3, 'M. Iqbal Halai', NULL, '0300-2841464', 'Staff', NULL, NULL, 40000, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),
    (4, 'Sarfraz Tahir', NULL, '0300-2782544', 'Staff', NULL, NULL, 25000, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL, NULL),
    (5, 'Touseef Abdullah', 'Abdullah', '0334-3677023', 'H.E.', '0006-000659', NULL, 137000, 'M. Yousuf Ayub Bin Ayub', '0300-2390886', NULL, 'Abid Ahmed (karim sanitry)', '0333-2104708', NULL, 'Completed & Working', 'No', NULL),
    (6, 'Asad Haroon', 'M. Haroon', '0341-0201407', 'H.E.', '0092-000529', NULL, 426200, 'Shaukat Ali Suleman', '0333-2200990', NULL, 'Arif Ghaffar (Ghat Wala)', '0321-9212215', NULL, 'Completed & Working', 'Yes', NULL),
    (7, 'Atiqa Ayub', 'Fahim Vohra', '0331-2533283', 'H.E.', '0046-000031', 'ATIQA', NULL, 'Muhammad Arif (Bhurya)', '0332-2000878', NULL, 'Dr. Abdullah Rehman', '0300-9210564', NULL, 'Completed & Working', 'Yes', NULL),
    (8, 'Nighat Shahid', 'M. Shahid', '0323-2555476', 'H.E.', '0061-000046', 'NIGHAT', 437893, 'Abdul Rasheed (China Lace)', '0302-2774174 / 0335-2513387', NULL, 'M. Rufi Ashraf (Moosa)', '0300-3361970', NULL, 'Completed & Working', 'Yes', NULL),
    (9, 'Sadia Ibrahim', 'M. Ibrahim', '0321-2015053', 'H.E.', '0051-000654', 'SADIA', 59500, 'Saleem Rangooni (U.S.A)', '+1(773)988-4222', NULL, 'Muhammad Iqbal Ayub', '0332-8255859', NULL, 'Dropped & Working', 'No', NULL),
    (10, 'Hammad Ilyas', 'M. Ilyas', '0321-3622058', 'H.E.', '0002-000747', NULL, NULL, 'M. Iqbal Abdul Aziz', '0331-3591846', NULL, 'Imran Tahir Omerson', '0321-8299344, 0321-8299344', NULL, 'Dropped & Working', 'No', NULL),
    (11, 'Hamza Usman', NULL, '0331-0275811', 'H.E.', NULL, NULL, 25700, 'Rizwan Rehman', '0321-2660650, 0321-2660650', NULL, 'Abdul Aziz Ibrahim', NULL, NULL, 'Dropped & Working', 'No', NULL),
    (12, 'Iqra Hanif', 'M. Hanif', '0343-3650089', 'H.E.', '0051-000247', 'IQRA', NULL, 'Muhammad Arif (Bhurya)', '0332-2000878', NULL, 'Zikar Abdul Karim (A.K.T)', '0334-3164718', NULL, 'Completed & Working', 'No', NULL),
    (13, 'Faiz-ur-Rehman Usman', 'M. Usman', '0336-0896126', 'H.E.', '0057-000650', NULL, 338500, 'Rizwan Rehman', '0321-2660650, 0321-2660650', NULL, 'Riaz-ur-Rehman', '0300-3348843, 0300-3348843', NULL, 'Completed & Working', 'No', NULL),
    (14, 'Tasneem Rafiq', 'M. Rafiq', '0323-2271130', 'H.E.', '0152-000793', NULL, 28000, 'Dr. Abdullah Rehman', '0300-9210564', NULL, 'Razzak A. Ghani (Lahori)', '0333-2257979', NULL, 'Completed & Working', 'No', NULL),
    (15, 'Bushra Hanif', 'M. Hanif', '0317-6000388', 'H.E.', '0051-000247', 'BUSHRA', NULL, 'Muhammad Arif (Bhurya)', '0332-2000878', NULL, 'Zikar Abdul Karim (A.K.T)', '0334-3164718', NULL, 'Completed & Working', 'No', NULL),
    (16, 'Hamza Ilyas', 'M. Ilyas', '0312-6707306', 'H.E.', '0039-000800', NULL, NULL, 'Hafiz Muhammad Qasim', '0334-8056031', NULL, 'Dr. Abdullah Rehman', '0300-9210564', NULL, 'Completed & Working', 'No', NULL),
    (17, 'Anas Saleem', 'M. Saleem', '0331-2838033', 'H.E.', '0063-000822', NULL, NULL, 'Muhammad Rafiq Muhammad', '0334-3802307', NULL, 'Arif Ghaffar (Ghat Wala)', '0321-9212215', NULL, 'Completed & Working', 'No', NULL),
    (18, 'Khizar Ibrahim', 'M. Ebrahim', '0324-2194800', 'H.E.', '0119-000856', NULL, NULL, 'Imran Siddique', '0330-2083061', NULL, 'A. Haseeb M. Yousuf', '0331-2332896', NULL, 'Completed & Working', 'No', NULL),
    (19, 'Hassan M. Ali', 'Muhammad Ali', '0300-9210092', 'H.E.', '0112-001096', NULL, NULL, 'M. Yousuf Abdul Aziz', '0300-9669455 / 0300-9281036', NULL, 'Dr. Abdullah Rehman', '0300-9210564', NULL, 'Completed & Working', 'Yes', NULL),
    (20, 'Yameen Asif', 'M. Asif', '0311-1040367', 'H.E.', NULL, NULL, NULL, 'M. Qasim Abdul Karim', '+2583328238457', NULL, 'Nadeem Noor (Thalla)', '+258846173118', NULL, 'Completed & Working', 'Yes', NULL),
    (21, 'Jawwad Saleem', 'M. Saleem', '0323-2019317, 0312-1254800', 'H.E.', '0092-000830', NULL, 79500, 'Arif Ghaffar (Ghat Wala)', '0321-9212215', NULL, 'Muhammad Afzal', '0300-9220059', NULL, 'Complete', NULL, NULL),
    (22, 'Arfeen Gul', 'Abdul Wahab', '0334-3022321', 'H.E.', '0051-000204', 'AFREEN', NULL, 'Abdullah M. Siddique', NULL, NULL, 'Dr. Abdullah Rehman', '0300-9210564', NULL, 'Completed & Working', NULL, NULL),
    (23, 'Emaan Sharif', 'Sharif', '0314-2776452', 'H.E.', '0018-000249', 'EMMAN', 350000, 'Abdul Rasheed (China Lace)', '0302-2774174 / 0335-2513387', NULL, 'Dr. Abdullah Rehman', '0300-9210564', NULL, 'Studying', NULL, NULL),
    (24, 'Samina Noman', NULL, NULL, 'Wasahat', NULL, NULL, 110000, NULL, NULL, NULL, NULL, NULL, NULL, 'Complete', NULL, NULL),
    (25, 'Abdul Wahid Pippri', NULL, '0300-7068385', 'Member', '0108-000791', NULL, 200000, 'M. Saleem Ghumti', NULL, NULL, 'M. Arif Ghumti', NULL, NULL, NULL, NULL, 'Yes'),
    (26, 'M. ALI PATEL', NULL, '0322-2863372, 0330-2388540', 'Member', '0050-000651', NULL, NULL, 'M. Arif Bhuriya', '0332-2000878', NULL, 'Dr. Abdullah Rehman', '0300-9210564', NULL, NULL, NULL, NULL),
    (27, 'Siddiq Babla', NULL, '0316-2534508 / 0315-2197366', 'Member', '0109-000270', NULL, 35000, 'M. Sohail Nazeer', '0322-2138455', NULL, 'M. Rafiq Babla', '0345-2416659', NULL, 'Complete', NULL, NULL),
    (28, 'Hunain Shafi', NULL, '0316-0029889', 'Member', '0072-000476', NULL, 10000, 'Arif Ghaffar (Ghat Wala)', '0321-9212215', NULL, 'Dr. Abdullah Rehman', '0300-9210564', NULL, 'Complete', NULL, NULL),
    (29, 'Saleem Mamsa', NULL, '0312-8573001', 'Member', '0061-000208', NULL, 25000, 'Arif Ghaffar (Ghat Wala)', '0321-9212215', NULL, 'M. Siddiq Younus', NULL, NULL, 'Complete', NULL, NULL),
    (30, 'Irfan Ebrahim', NULL, '0321-3097677, 0322-8284288', 'Member', '0002-000219', NULL, 417500, 'M. Ali Junagarh Wala J', '0300-2351433', NULL, 'M. Javed Basini', '0300-8221162', NULL, 'Complete', NULL, NULL),
    (31, 'Khalid Saeed Burmi', NULL, '0300-2444806', 'Member', '0158-000041', NULL, 120000, 'Salim A. Shakoor Rangoni', '+1(773)988-4222', NULL, 'Dr. Abdullah Rehman', '0300-9210564', NULL, 'Complete', NULL, NULL),
    (32, 'Adil Ibrahim', NULL, '0321-2574104', 'Member', '0120-000353', NULL, 60000, 'Arif A. Ghaffar', '0321-9212215', NULL, 'Dr. Abdullah Rehman', '0300-9210564', NULL, 'Complete', NULL, NULL),
    (33, 'Usman Burmi', NULL, '0336-7767116 / 0326-2265505', 'Member', '0158-001106', NULL, NULL, 'Muhammad Sharif', '0333-2149719', NULL, 'Muhammad Ayub', '0313-2244871', NULL, NULL, NULL, 'Yes'),
    (34, 'Mrs. Anum Raza', 'Raza Aden Wala', '0323-2619751', 'H.E.', '0170-000572', NULL, NULL, 'Muhammad Naveed Yousuf', '0300-2300855', NULL, 'Muhammad Abid', '0322-3142349', NULL, 'Completed & Working', NULL, NULL),
    (35, 'Mr. Fahad Abdul Ghaffar', 'A. Ghaffar', '0349-2522958', 'H.E.', '0044-001059', NULL, NULL, 'Omair Omerson', '0333-2171999', NULL, 'Arif Ghaffar (Ghat Wala)', '0321-9212215', NULL, 'Studying', NULL, NULL),
    (36, 'Mr. Amin Noor Muhammad', 'Noor Muhammad', NULL, 'Member', NULL, NULL, 12000, NULL, NULL, NULL, NULL, NULL, NULL, 'Complete', NULL, NULL),
    (37, 'Maryam A. Razzak', 'Abdul Razzak', '0331-8468364 / 0335-7584565', 'H.E.', '0144-000674', NULL, NULL, 'M. Ebrahim Ali Muhammad', '0300-2599913', NULL, 'Arif (A.K.T)', '+971-506451870', NULL, 'Studying', NULL, 'Yes'),
    (38, 'Mr. Hassan Omer', NULL, '0306-2134273, 0332-3709597', 'H.E.', '0006-000821', NULL, NULL, NULL, NULL, NULL, 'Farooq Ayub', NULL, NULL, 'Studying', NULL, 'Yes'),
    (39, 'Talha Anwar (Farah)', 'Anwar Hussain', '0345-2507741 / 0330-2944866 (Farah)', 'Member', '0085-000517', NULL, NULL, 'Muhammad Swaleh', '0333-3581238', NULL, 'Faisal Anwar PTWA', '0345-2060342', NULL, NULL, NULL, 'Yes'),
    (40, 'Ayesha', 'Muhammad Asif', '0335-1351543', 'H.E.', '0098-000789', 'AYESHA TAIYAB', NULL, 'Dr. Abdullah Rehman', '0300-9210564', NULL, 'Arif Ghaffar (Ghat Wala)', '0321-9212215', 400000, 'Studying', NULL, NULL),
    (41, 'Saqib Ilyas', 'Muhammad Ilyas', '0343-2660637', 'H.E.', '0002-001221', NULL, NULL, 'Ibrahim Gandhi', '0300-9214334', NULL, 'Muhammad Ali A. Aziz', '0345-2743454', NULL, 'Studying', NULL, NULL),
    (42, 'Abdul Kareem', 'Muhammad Ilyas', '0310-3006747', 'H.E.', '0051-001158', NULL, NULL, 'Shahid A. Ghaffar', '0345-2889906', 400000, 'Abdullah Dhaka Wala', '0336-9224741', 400000, 'Studying', NULL, NULL);

CREATE TABLE #t (Serial int, Kind char(1), MonthIdx int, Amount numeric(18,2));     -- MonthIdx 0 = July 2021, -1 = opening balance
INSERT INTO #t (Serial, Kind, MonthIdx, Amount)
VALUES
    (1,'I',35,9000),(1,'I',39,9000),(1,'I',41,9000),(1,'I',44,9000),(1,'I',48,9000),(1,'I',51,15000),(1,'I',54,15000),(1,'I',57,15000),(1,'I',60,15000),(1,'I',63,15000),(2,'I',35,350000),(2,'I',63,160000),
    (3,'I',35,170000),(3,'I',47,100000),(7,'I',-1,269600),(10,'I',-1,354100),(12,'I',-1,536475),(12,'I',0,29800),(12,'I',4,73500),(12,'I',9,66600),(15,'I',-1,229325),(15,'I',0,31100),(15,'I',4,76750),(15,'I',9,86450),
    (15,'I',14,45650),(15,'I',19,79000),(15,'I',22,79000),(15,'I',25,32000),(15,'I',28,68200),(15,'I',33,52150),(16,'I',-1,182146),(16,'I',0,123861),(16,'I',11,135647),(16,'I',24,172612),(17,'I',-1,209925),(17,'I',4,71900),
    (17,'I',19,94000),(17,'I',22,79000),(17,'I',28,84250),(17,'I',33,67900),(18,'I',-1,117550),(18,'I',2,76750),(18,'I',7,76750),(18,'I',14,45650),(18,'I',18,79000),(18,'I',24,98700),(18,'I',25,42000),(18,'I',28,84250),
    (19,'I',-1,185500),(19,'I',3,140000),(19,'I',7,140000),(19,'I',14,140000),(19,'I',19,143000),(19,'I',26,143000),(19,'I',31,140000),(19,'I',37,140000),(19,'I',43,145750),(19,'I',49,145750),(20,'I',1,193000),(22,'I',14,138050),
    (22,'I',19,108050),(22,'I',26,112300),(23,'I',32,150000),(23,'I',52,84215),(23,'I',59,184523),(25,'I',42,500000),(26,'I',25,70000),(28,'I',5,120000),(33,'I',22,500000),(34,'I',22,180000),(34,'I',23,30000),(34,'I',25,50000),
    (35,'I',26,71555),(35,'I',28,92360),(35,'I',35,85330),(35,'I',40,110400),(35,'I',44,116700),(35,'I',50,40500),(35,'I',52,96700),(35,'I',56,86325),(37,'I',36,87800),(37,'I',38,84000),(37,'I',43,84000),(37,'I',48,84000),
    (37,'I',54,84000),(38,'I',37,39980),(38,'I',39,103200),(38,'I',43,122700),(38,'I',48,42300),(38,'I',51,93630),(39,'I',40,1500000),(40,'I',46,174000),(41,'I',53,46000),(41,'I',56,98000),(41,'I',60,48000),(42,'I',55,100000),
    (42,'I',58,21000),(1,'R',36,3000),(1,'R',37,3000),(1,'R',38,3000),(1,'R',39,3000),(1,'R',40,3000),(1,'R',41,3000),(1,'R',42,3000),(1,'R',43,3000),(1,'R',44,3000),(1,'R',45,3000),(1,'R',46,3000),
    (1,'R',47,3000),(1,'R',48,3000),(1,'R',49,3000),(1,'R',50,3000),(1,'R',51,5000),(1,'R',52,5000),(1,'R',53,5000),(1,'R',54,5000),(1,'R',55,5000),(1,'R',56,5000),(1,'R',57,5000),(1,'R',58,5000),
    (1,'R',59,5000),(1,'R',60,5000),(1,'R',61,5000),(1,'R',62,5000),(1,'R',63,5000),(2,'R',36,15000),(2,'R',37,15000),(2,'R',38,15000),(2,'R',39,15000),(2,'R',40,15000),(2,'R',41,15000),(2,'R',42,15000),
    (2,'R',43,15000),(2,'R',44,15000),(2,'R',45,15000),(2,'R',46,15000),(2,'R',47,15000),(2,'R',48,15000),(2,'R',49,10000),(2,'R',50,10000),(2,'R',51,15000),(2,'R',52,15000),(2,'R',53,15000),(2,'R',54,15000),
    (2,'R',55,15000),(2,'R',56,15000),(2,'R',57,15000),(2,'R',58,15000),(2,'R',59,15000),(3,'R',36,10000),(3,'R',37,10000),(3,'R',38,10000),(3,'R',39,10000),(3,'R',40,10000),(3,'R',41,10000),(3,'R',42,10000),
    (3,'R',43,10000),(3,'R',44,10000),(3,'R',45,10000),(3,'R',46,10000),(3,'R',47,10000),(3,'R',48,10000),(3,'R',49,10000),(3,'R',50,10000),(3,'R',51,10000),(3,'R',52,10000),(3,'R',56,5000),(3,'R',57,5000),
    (3,'R',58,5000),(3,'R',59,5000),(3,'R',60,5000),(3,'R',61,5000),(3,'R',62,5000),(3,'R',63,5000),(7,'R',5,5000),(7,'R',6,5000),(7,'R',7,5000),(7,'R',8,5000),(7,'R',9,5000),(7,'R',10,10000),
    (7,'R',11,10000),(7,'R',12,10000),(7,'R',13,10000),(7,'R',14,10000),(7,'R',15,10000),(7,'R',16,10000),(7,'R',17,10000),(7,'R',18,10000),(7,'R',20,10000),(7,'R',21,10000),(7,'R',22,10000),(7,'R',23,5000),
    (7,'R',24,5000),(7,'R',25,10000),(7,'R',26,10000),(7,'R',27,10000),(7,'R',28,5000),(7,'R',29,10000),(7,'R',30,10000),(7,'R',31,10000),(7,'R',32,10000),(7,'R',33,5000),(7,'R',34,10000),(7,'R',35,4600),
    (7,'R',36,10000),(7,'R',37,10000),(10,'R',5,10000),(10,'R',6,10000),(10,'R',7,15000),(10,'R',8,10000),(10,'R',9,5000),(10,'R',10,15000),(10,'R',11,10000),(10,'R',12,10000),(10,'R',14,10000),(10,'R',16,20000),
    (10,'R',18,20000),(10,'R',19,9100),(10,'R',20,10000),(10,'R',21,10000),(10,'R',22,10000),(10,'R',24,20000),(10,'R',26,20000),(10,'R',28,20000),(10,'R',30,20000),(10,'R',32,20000),(10,'R',33,20000),(10,'R',36,30000),
    (10,'R',39,30000),(12,'R',3,5000),(12,'R',4,5000),(12,'R',6,5000),(12,'R',7,10000),(12,'R',8,10000),(12,'R',9,10000),(12,'R',10,10000),(12,'R',17,10000),(12,'R',18,10000),(12,'R',19,10000),(12,'R',20,10000),
    (12,'R',21,10000),(12,'R',22,10000),(12,'R',23,10000),(12,'R',26,15000),(12,'R',27,5000),(12,'R',28,5000),(12,'R',29,5000),(12,'R',31,20000),(12,'R',32,10000),(12,'R',33,10000),(12,'R',34,10000),(12,'R',35,10000),
    (12,'R',36,10000),(12,'R',37,10000),(12,'R',38,10000),(12,'R',39,10000),(12,'R',40,10000),(12,'R',41,10000),(12,'R',42,10000),(12,'R',43,10000),(12,'R',44,10000),(12,'R',45,10000),(12,'R',46,10000),(12,'R',47,20000),
    (12,'R',49,10000),(12,'R',50,10000),(12,'R',51,10000),(12,'R',52,10000),(12,'R',53,10000),(12,'R',54,10000),(12,'R',55,10000),(12,'R',56,10000),(12,'R',57,10000),(12,'R',58,10000),(12,'R',59,10000),(12,'R',60,10000),
    (12,'R',61,10000),(12,'R',62,10000),(12,'R',63,10000),(15,'R',27,5000),(15,'R',28,5000),(15,'R',29,5000),(15,'R',30,5000),(15,'R',31,5000),(15,'R',32,5000),(15,'R',33,5000),(15,'R',34,8000),(15,'R',35,8000),
    (15,'R',36,8000),(15,'R',37,10000),(15,'R',38,10000),(15,'R',39,10000),(15,'R',40,10000),(15,'R',41,10000),(15,'R',42,10000),(15,'R',43,10000),(15,'R',44,10000),(15,'R',45,10000),(15,'R',46,10000),(15,'R',47,10000),
    (15,'R',48,10000),(15,'R',49,10000),(15,'R',50,10000),(15,'R',51,10000),(15,'R',52,10000),(15,'R',53,10000),(15,'R',54,15000),(15,'R',55,15000),(15,'R',56,15000),(15,'R',57,15000),(15,'R',58,15000),(15,'R',59,25000),
    (15,'R',60,25000),(15,'R',61,25000),(15,'R',62,25000),(15,'R',63,25000),(16,'R',10,25000),(16,'R',12,10000),(16,'R',13,10000),(16,'R',14,5000),(16,'R',15,10000),(16,'R',16,10000),(16,'R',17,10000),(16,'R',18,10000),
    (16,'R',19,10000),(16,'R',20,10000),(16,'R',21,10000),(16,'R',22,10000),(16,'R',23,11654),(16,'R',24,12612),(16,'R',25,10000),(16,'R',26,10000),(16,'R',27,10000),(16,'R',28,10000),(16,'R',29,10000),(16,'R',30,10000),
    (16,'R',31,10000),(16,'R',32,10000),(16,'R',33,10000),(16,'R',34,10000),(16,'R',35,10000),(16,'R',36,10000),(16,'R',37,10000),(16,'R',38,10000),(16,'R',39,10000),(16,'R',40,10000),(16,'R',41,10000),(16,'R',42,10000),
    (16,'R',43,10000),(16,'R',44,10000),(16,'R',45,10000),(16,'R',46,10000),(16,'R',47,10000),(16,'R',48,10000),(16,'R',49,10000),(16,'R',50,10000),(16,'R',51,10000),(16,'R',52,10000),(16,'R',53,10000),(16,'R',54,10000),
    (16,'R',55,10000),(16,'R',56,10000),(16,'R',57,10000),(16,'R',58,10000),(16,'R',59,10000),(16,'R',60,10000),(16,'R',61,10000),(16,'R',62,10000),(16,'R',63,30000),(17,'R',27,20000),(17,'R',28,10000),(17,'R',29,15000),
    (17,'R',30,15000),(17,'R',31,20000),(17,'R',32,20075),(17,'R',33,25000),(17,'R',34,25000),(17,'R',35,25000),(17,'R',36,25000),(17,'R',37,25000),(17,'R',38,25000),(17,'R',39,25000),(17,'R',40,25000),(17,'R',41,25000),
    (17,'R',42,25000),(17,'R',43,25000),(17,'R',44,25000),(17,'R',45,25000),(17,'R',46,25000),(17,'R',47,25000),(17,'R',48,20000),(17,'R',49,25000),(17,'R',50,25000),(17,'R',51,25000),(17,'R',52,25000),(17,'R',53,11900),
    (18,'R',8,76000),(18,'R',10,50000),(18,'R',18,20000),(18,'R',24,55000),(18,'R',29,35000),(18,'R',34,30000),(18,'R',35,10000),(18,'R',36,10000),(18,'R',40,20000),(18,'R',41,20000),(18,'R',42,15000),(18,'R',43,25000),
    (18,'R',44,20000),(18,'R',45,20000),(18,'R',46,20000),(18,'R',47,20000),(18,'R',48,20000),(18,'R',49,20000),(18,'R',50,20000),(18,'R',51,30000),(18,'R',52,30000),(18,'R',53,30000),(18,'R',54,24650),(19,'R',0,92750),
    (19,'R',7,70000),(19,'R',14,70000),(19,'R',37,10000),(19,'R',38,10000),(19,'R',39,10000),(19,'R',40,10000),(19,'R',41,10000),(19,'R',42,10000),(19,'R',43,10000),(19,'R',44,10000),(19,'R',45,10000),(19,'R',46,10000),
    (19,'R',47,10000),(19,'R',48,10000),(19,'R',49,10000),(19,'R',50,10000),(19,'R',51,10000),(19,'R',52,10000),(19,'R',53,10000),(19,'R',54,10000),(19,'R',55,10000),(19,'R',56,25000),(19,'R',57,25000),(19,'R',58,20000),
    (19,'R',59,20000),(19,'R',60,20000),(19,'R',61,20000),(19,'R',62,20000),(19,'R',63,20000),(20,'R',30,10000),(20,'R',31,10000),(20,'R',32,10000),(20,'R',34,20000),(20,'R',35,10000),(20,'R',36,10000),(20,'R',37,10000),
    (20,'R',38,10000),(20,'R',39,10000),(20,'R',47,13500),(20,'R',48,13500),(20,'R',49,13500),(20,'R',50,13500),(20,'R',51,13500),(20,'R',52,13500),(20,'R',53,12000),(22,'R',15,15000),(22,'R',16,15000),(22,'R',17,15000),
    (22,'R',18,15000),(22,'R',19,15000),(22,'R',20,15000),(22,'R',21,15000),(22,'R',22,15000),(22,'R',23,15000),(22,'R',24,15000),(22,'R',25,15000),(22,'R',26,15000),(22,'R',27,15000),(22,'R',28,15000),(22,'R',29,15000),
    (22,'R',30,15000),(22,'R',31,15000),(22,'R',32,15000),(22,'R',33,15000),(22,'R',34,15000),(22,'R',35,15000),(22,'R',36,15000),(22,'R',37,15000),(22,'R',38,13400),(23,'R',33,10000),(23,'R',34,10000),(23,'R',35,10000),
    (23,'R',36,10000),(23,'R',37,10000),(23,'R',38,10000),(23,'R',39,10000),(23,'R',40,10000),(23,'R',41,10000),(23,'R',42,10000),(23,'R',43,10000),(23,'R',44,10000),(23,'R',45,10000),(23,'R',46,10000),(23,'R',47,10000),
    (23,'R',53,8000),(23,'R',54,8000),(23,'R',55,8000),(23,'R',56,8000),(23,'R',57,8000),(23,'R',58,8000),(23,'R',59,8000),(23,'R',60,12000),(23,'R',61,12000),(23,'R',62,12000),(23,'R',63,12000),(25,'R',43,15800),
    (25,'R',44,15800),(25,'R',45,200000),(25,'R',46,15800),(25,'R',47,15800),(25,'R',48,15800),(25,'R',49,15800),(25,'R',50,15800),(25,'R',51,15800),(25,'R',52,15800),(25,'R',53,15800),(25,'R',54,15800),(25,'R',55,15800),
    (25,'R',56,15800),(25,'R',57,15800),(25,'R',58,15800),(25,'R',59,15800),(25,'R',60,15800),(25,'R',61,15800),(25,'R',62,15600),(26,'R',26,4000),(26,'R',27,4000),(26,'R',28,4000),(26,'R',29,4000),(26,'R',30,8000),
    (26,'R',32,8000),(26,'R',34,8000),(26,'R',36,4000),(26,'R',37,4000),(26,'R',38,4000),(26,'R',39,4000),(26,'R',40,4000),(26,'R',41,4000),(26,'R',42,4000),(26,'R',43,2000),(28,'R',6,6000),(28,'R',8,6000),
    (28,'R',9,6000),(28,'R',11,6000),(28,'R',13,6000),(28,'R',16,6000),(28,'R',18,18000),(28,'R',21,6000),(28,'R',24,6000),(28,'R',26,12000),(28,'R',28,12000),(28,'R',30,6000),(28,'R',31,6000),(28,'R',33,6000),
    (28,'R',35,6000),(28,'R',36,6000),(33,'R',24,25000),(33,'R',25,25000),(33,'R',26,25000),(33,'R',27,25000),(33,'R',28,25000),(33,'R',29,25000),(33,'R',30,25000),(33,'R',31,25000),(33,'R',32,25000),(33,'R',33,25000),
    (33,'R',34,25000),(33,'R',35,25000),(33,'R',36,25000),(33,'R',37,25000),(33,'R',38,20000),(33,'R',39,30000),(33,'R',40,25000),(33,'R',41,25000),(33,'R',42,25000),(33,'R',43,25000),(34,'R',23,10000),(34,'R',24,10000),
    (34,'R',25,10000),(34,'R',26,10000),(34,'R',27,10000),(34,'R',28,10000),(34,'R',29,10000),(34,'R',30,10000),(34,'R',31,10000),(34,'R',32,10000),(34,'R',33,10000),(34,'R',34,10000),(34,'R',35,10000),(34,'R',36,10000),
    (34,'R',37,10000),(34,'R',38,10000),(34,'R',39,10000),(34,'R',40,10000),(34,'R',41,10000),(34,'R',42,10000),(34,'R',43,10000),(34,'R',44,10000),(34,'R',45,10000),(34,'R',46,10000),(34,'R',47,10000),(34,'R',48,10000),
    (35,'R',27,10000),(35,'R',28,10000),(35,'R',29,10000),(35,'R',30,10000),(35,'R',31,10000),(35,'R',32,10000),(35,'R',33,10000),(35,'R',34,10000),(35,'R',35,10000),(35,'R',36,10000),(35,'R',37,10000),(35,'R',38,10000),
    (35,'R',39,10000),(35,'R',40,10000),(35,'R',41,10000),(35,'R',42,10000),(35,'R',43,10000),(35,'R',44,10000),(35,'R',45,10000),(35,'R',46,10000),(35,'R',47,10000),(35,'R',48,10000),(35,'R',49,10000),(35,'R',50,10000),
    (35,'R',51,10000),(35,'R',52,10000),(35,'R',53,10000),(35,'R',54,10000),(35,'R',56,20000),(35,'R',57,10000),(35,'R',58,10000),(35,'R',59,10000),(35,'R',60,10000),(35,'R',61,10000),(35,'R',62,10000),(35,'R',63,10000),
    (37,'R',37,5000),(37,'R',38,5000),(37,'R',39,5000),(37,'R',40,5000),(37,'R',41,5000),(37,'R',42,5000),(37,'R',43,5000),(37,'R',44,10000),(37,'R',45,10000),(37,'R',46,10000),(37,'R',47,10000),(37,'R',48,10000),
    (37,'R',49,10000),(37,'R',50,10000),(37,'R',51,10000),(37,'R',52,10000),(37,'R',53,10000),(37,'R',54,10000),(37,'R',55,10000),(37,'R',56,30000),(37,'R',58,20000),(37,'R',61,100800),(38,'R',38,10000),(38,'R',39,10000),
    (38,'R',40,10000),(38,'R',41,10000),(38,'R',42,10000),(38,'R',43,10000),(38,'R',44,10000),(38,'R',45,10000),(38,'R',46,10000),(38,'R',47,10000),(38,'R',48,10000),(38,'R',49,10000),(38,'R',50,10000),(38,'R',51,10000),
    (38,'R',52,10000),(38,'R',53,10000),(38,'R',54,10000),(38,'R',55,10000),(38,'R',56,10000),(38,'R',57,10000),(38,'R',58,10000),(38,'R',59,10000),(38,'R',60,10000),(38,'R',61,10000),(38,'R',62,10000),(38,'R',63,10000),
    (39,'R',41,75000),(39,'R',42,75000),(39,'R',43,75000),(39,'R',44,75000),(39,'R',45,75000),(39,'R',46,150000),(39,'R',47,150000),(39,'R',48,75000),(39,'R',50,75000),(39,'R',51,75000),(39,'R',52,150000),(39,'R',54,75000),
    (39,'R',55,75000),(39,'R',56,75000),(39,'R',57,75000),(39,'R',58,75000),(39,'R',59,75000),(40,'R',47,7000),(40,'R',48,7000),(40,'R',49,160000),(41,'R',53,10000),(41,'R',54,10000),(41,'R',55,10000),(41,'R',56,10000),
    (41,'R',57,10000),(41,'R',58,10000),(41,'R',59,10000),(41,'R',60,10000),(41,'R',61,10000),(41,'R',62,10000),(41,'R',63,10000),(42,'R',58,10000),(42,'R',59,10000);

UPDATE b SET MemberID = m.memberId FROM #b b JOIN dbo.tb_member_mst m ON m.MemberShipNo = b.MemberShipNo;
UPDATE b SET ChildID = c.memberChildId FROM #b b JOIN dbo.tb_member_child_det c ON c.memberId = b.MemberID AND c.ChildName = b.ChildName;

DECLARE @company int = ISNULL((SELECT MIN(CompanyID) FROM dbo.tb_member_mst WHERE CompanyID IS NOT NULL), 1);

DELETE FROM dbo.tb_member_loan_payment;
DELETE FROM dbo.tb_member_loan_det;

INSERT INTO dbo.tb_member_loan_det
    (CompanyID, TransDate, MemberID, memberChildID, LoanCategory, LoanSerialNo, BorrowerName, BorrowerFatherName, BorrowerContact,
     ApprovedOn, LoanFor, RequestAmount, ApprovedAmount, CurrentStatus,
     Guarantor1Name, Guarantor1Contact, Guarantor1Amount, Guarantor2Name, Guarantor2Contact, Guarantor2Amount,
     BondPaper, AdvanceCheques, PreviousLoanAmount, Remarks, Locked)
SELECT @company, f.FirstDate, b.MemberID, ISNULL(b.ChildID, 0), b.Category, b.Serial, b.Name, b.Father, b.Contact,
       f.FirstDate,
       -- what the loan is for: Higher Education for H.E.; otherwise the nature of the member's latest other loan, else MISC
       CASE WHEN b.Category = 'H.E.' THEN '16'
            ELSE ISNULL((SELECT TOP 1 o.LoanFor FROM dbo.tb_member_loan_det_bak_20261028 o
                         WHERE o.MemberID = b.MemberID AND o.LoanFor NOT IN ('16', '37', '42') ORDER BY o.LoanApprovalID DESC), '20') END,
       ISNULL(f.Issued, 0), ISNULL(f.Issued, 0), b.Status,
       b.G1, b.G1Contact, b.G1Amt, b.G2, b.G2Contact, b.G2Amt,
       b.Bond, b.AdvChq, b.PrevAmt, NULL, 1
FROM #b b
LEFT JOIN (SELECT Serial, Issued = SUM(CASE WHEN Kind = 'I' THEN Amount END),
                  FirstDate = MIN(CASE WHEN MonthIdx < 0 THEN CONVERT(datetime, '2021-06-30', 120) ELSE DATEADD(MONTH, MonthIdx, CONVERT(datetime, '2021-07-01', 120)) END)
           FROM #t GROUP BY Serial) f ON f.Serial = b.Serial;

INSERT INTO dbo.tb_member_loan_payment (MemberID, LoanApprovalID, TransDate, Post, Debit, Credit, ChequeDate, Remarks)
SELECT d.MemberID, d.LoanApprovalID,
       CASE WHEN t.MonthIdx < 0 THEN CONVERT(datetime, '2021-06-30', 120) ELSE DATEADD(MONTH, t.MonthIdx, CONVERT(datetime, '2021-07-01', 120)) END,
       1,
       CASE WHEN t.Kind = 'R' THEN t.Amount ELSE 0 END,
       CASE WHEN t.Kind = 'I' THEN t.Amount ELSE 0 END,
       NULL,
       CASE WHEN t.MonthIdx < 0 THEN 'Loan.xlsx opening balance (Jul-2021)' WHEN t.Kind = 'I' THEN 'Loan.xlsx loan issued' ELSE 'Loan.xlsx installment received' END
FROM #t t
JOIN dbo.tb_member_loan_det d ON d.LoanSerialNo = t.Serial
ORDER BY t.Serial, t.MonthIdx, t.Kind;

COMMIT;

-- check: totals (expected paid 12,247,209  received 9,597,541  balance 2,649,668) and borrowers not linked to a member
SELECT Loans = COUNT(DISTINCT d.LoanApprovalID), Paid = SUM(ISNULL(p.Credit, 0)), Received = SUM(ISNULL(p.Debit, 0)),
       Balance = SUM(ISNULL(p.Credit, 0) - ISNULL(p.Debit, 0))
FROM dbo.tb_member_loan_det d LEFT JOIN dbo.tb_member_loan_payment p ON p.LoanApprovalID = d.LoanApprovalID;

SELECT Serial, Name, Category, MemberShipNo, ChildName,
       Linked = CASE WHEN MemberShipNo IS NULL THEN 'not a member (name only)'
                     WHEN MemberID IS NULL THEN 'MEMBERSHIP NO NOT FOUND - link it on the Loan Register page'
                     WHEN ChildName IS NOT NULL AND ChildID IS NULL THEN 'CHILD NOT FOUND - member linked only'
                     ELSE 'ok' END
FROM #b
WHERE MemberID IS NULL OR (ChildName IS NOT NULL AND ChildID IS NULL)
ORDER BY Serial;

DROP TABLE #b;
DROP TABLE #t;
GO

SET NOEXEC OFF;
GO