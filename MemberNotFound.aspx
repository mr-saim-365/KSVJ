<%@ Page Language="C#" AutoEventWireup="true" CodeFile="MemberNotFound.aspx.cs" Inherits="MemberNotFound" %>

<!DOCTYPE html>
<html lang="en">
<head runat="server">
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>KSVJ - Member Not Found</title>

    <link rel="stylesheet" href="~/lib/bootstrap/bootstrap.min.css" runat="server" />
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.5.0/css/all.min.css" />
    <link href="https://fonts.googleapis.com/css2?family=Inter:wght@400;500;600;700&family=Playfair+Display:wght@600;700&display=swap" rel="stylesheet" />

    <style>
        :root {
            --brand-navy: #0d1f3c;
            --brand-deep: #162847;
            --brand-gold: #c9a84c;
        }

        body {
            margin: 0;
            min-height: 100vh;
            display: flex;
            align-items: center;
            justify-content: center;
            padding: 16px;
            font-family: 'Inter', sans-serif;
            background: linear-gradient(135deg, var(--brand-navy), var(--brand-deep));
        }

        .nf-card {
            width: 100%;
            max-width: 460px;
            padding: 32px 26px;
            text-align: center;
            background: #fff;
            border-radius: 18px;
            box-shadow: 0 25px 70px rgba(0, 0, 0, .35);
        }

        .nf-logo {
            width: 84px;
            height: 84px;
            border-radius: 50%;
            object-fit: cover;
            border: 3px solid var(--brand-gold);
        }

        .nf-icon {
            margin: 18px 0 6px;
            font-size: 44px;
            color: #dc3545;
        }

        .nf-card h1 {
            margin: 0 0 8px;
            font-family: 'Playfair Display', serif;
            font-size: 24px;
            color: var(--brand-navy);
        }

        .nf-card p {
            margin: 0 0 6px;
            color: #52667d;
            line-height: 1.6;
        }

        .nf-actions {
            margin-top: 22px;
            display: flex;
            flex-direction: column;
            gap: 10px;
        }

        .nf-help {
            margin-top: 20px;
            padding-top: 14px;
            border-top: 1px solid #e8edf2;
            font-size: 13px;
            color: #7b8794;
        }

        .nf-help a {
            color: var(--brand-navy);
            font-weight: 700;
            text-decoration: none;
        }
    </style>
</head>
<body>
    <form id="form1" runat="server">
        <div class="nf-card">

            <img src="Images/Jamaat-Logo.jpeg" alt="KSVJ" class="nf-logo" />

            <div class="nf-icon">
                <i class="fa-solid fa-circle-exclamation"></i>
            </div>

            <h1>Sorry, your data was not found</h1>

            <p>
                The CNIC from this QR code is not in our member database.
            </p>
            <p>
                Please check that the QR code is correct, or contact the office to
                have your details added.
            </p>

            <div class="nf-actions">
                <a class="btn btn-primary" href="Login">
                    <i class="fa-solid fa-right-to-bracket me-1"></i>Go to Sign In
                </a>
                <a class="btn btn-outline-secondary" href="RegisterMember">
                    <i class="fa-solid fa-user-plus me-1"></i>Register as a new member
                </a>
            </div>

            <div class="nf-help">
                Need help? <a href="tel:02134931434"><i class="fa-solid fa-phone fa-xs me-1"></i>021-34931434</a>
            </div>

        </div>
    </form>
</body>
</html>
