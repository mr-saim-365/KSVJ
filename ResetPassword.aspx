<%@ Page Title="KSVJ"
    Language="C#"
    AutoEventWireup="true"
    CodeFile="ResetPassword.aspx.cs"
    Inherits="ResetPassword" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">

    <meta charset="utf-8" />
    <meta name="viewport"
        content="width=device-width, initial-scale=1" />

    <title>KSVJ - Reset Password</title>

    <!-- Bootstrap -->
    <link href="~/lib/bootstrap/bootstrap.min.css" rel="stylesheet" runat="server" />

    <!-- Font Awesome -->
    <link href="https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.5.2/css/all.min.css"
        rel="stylesheet" />

    <!-- Google Font -->
    <link href="https://fonts.googleapis.com/css2?family=Inter:wght@400;500;600;700&display=swap"
        rel="stylesheet" />

    <!-- Toastr -->
    <link href="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.css"
        rel="stylesheet" />

    <style>

        * {
            box-sizing: border-box;
        }

        body {
            margin: 0;
            min-height: 100vh;
            font-family: 'Inter', sans-serif;
            background:
                radial-gradient(
                    circle at top left,
                    rgba(60, 141, 188, 0.12),
                    transparent 35%
                ),
                linear-gradient(
                    135deg,
                    #f7f9fc 0%,
                    #eef2f7 100%
                );

            display: flex;
            align-items: center;
            justify-content: center;

            padding: 25px;
        }

        .reset-wrapper {
            width: 100%;
            max-width: 470px;
        }

        .reset-card {
            background: #ffffff;
            border-radius: 20px;

            padding: 40px 38px;

            box-shadow:
                0 20px 60px rgba(13, 31, 60, 0.10),
                0 4px 15px rgba(13, 31, 60, 0.05);

            border: 1px solid rgba(13, 31, 60, 0.06);
        }

        .logo-wrapper {
            text-align: center;
            margin-bottom: 15px;
        }

        .logo-wrapper img {
            width: 72px;
            height: 72px;
            object-fit: contain;
        }

        .reset-title {
            text-align: center;
            font-size: 26px;
            font-weight: 700;
            color: #0d1f3c;
            margin-bottom: 8px;
        }

        .reset-description {
            text-align: center;
            color: #6b7280;
            font-size: 14px;
            line-height: 1.6;
            margin-bottom: 15px;
        }

        .form-label {
            font-size: 13px;
            font-weight: 600;
            color: #374151;
            margin-bottom: 7px;
        }

        .password-wrapper {
            position: relative;
        }

        .password-wrapper .form-control {
            padding-right: 45px;
        }

        .form-control {
            border-radius: 8px;
            border: 1.5px solid #e5e9f0;
            font-size: 14px;
            padding: .7rem 1rem .7rem .5rem;
            transition: all 0.2s ease;
        }

        .form-control:focus {
            border-color: #3c8dbc;
                box-shadow: 0 0 0 0.2rem rgba(60,141,188,.2) !important;
                        background: #fff;
        }

        .password-toggle {
            position: absolute;
            right: 14px;
            top: 50%;
            transform: translateY(-50%);

            border: none;
            background: transparent;

            color: #8b95a5;

            cursor: pointer;
            padding: 5px;
        }

        .password-toggle:hover {
            color: #3c8dbc;
        }

        .reset-btn {
            width: 100%;
            min-height: 49px;

            border: none;
            border-radius: 10px;

            background: #3c8dbc;
            color: #ffffff;

            font-size: 14px;
            font-weight: 600;

            transition: all 0.2s ease;
        }

        .reset-btn:hover {
            background: #337ca8;
            transform: translateY(-1px);
            box-shadow:
                0 7px 18px rgba(60, 141, 188, 0.25);
        }

        .reset-btn:active {
            transform: translateY(0);
        }

        .back-login {
            display: block;
            text-align: center;

            margin-top: 20px;

            color: #3c8dbc;
            text-decoration: none;

            font-size: 13px;
            font-weight: 600;
        }

        .back-login:hover {
            color: #286090;
        }

        .password-rules {
            margin-top: 8px;
            font-size: 12px;
            color: #8a94a6;
        }

        .invalid-link {
            text-align: center;
            padding: 10px 5px;
        }

        .invalid-icon {
            width: 65px;
            height: 65px;

            margin: 0 auto 20px;

            border-radius: 50%;

            display: flex;
            align-items: center;
            justify-content: center;

            background: #fff1f2;
            color: #dc3545;

            font-size: 27px;
        }

        .invalid-title {
            font-size: 22px;
            font-weight: 700;
            color: #0d1f3c;
            margin-bottom: 10px;
        }

        .invalid-description {
            color: #6b7280;
            font-size: 14px;
            line-height: 1.6;
            margin-bottom: 25px;
        }

        @media (max-width: 576px) {

            body {
                padding: 15px;
            }

            .reset-card {
                padding: 30px 22px;
                border-radius: 16px;
            }

            .reset-title {
                font-size: 23px;
            }
        }

    </style>

</head>

<body>

<form id="form1" runat="server" autocomplete="off">

    <div class="reset-wrapper">

        <div class="reset-card">

            <!-- ================================================= -->
            <!-- VALID RESET LINK -->
            <!-- ================================================= -->

            <asp:Panel
                ID="pnlResetForm"
                runat="server">

                <div class="logo-wrapper">

                    <img
                        src="Images/Jamaat-Logo.jpeg"
                        alt="KSVJ Logo" />

                </div>

                <div class="reset-title">
                    Reset Password
                </div>

                <div class="reset-description">
                    Create a new password for your KSVJ account.
                    Make sure your new password is at least
                    6 characters long.
                </div>


                <!-- New Password -->

                <div class="mb-3">

                    <label
                        for="<%= txtNewPassword.ClientID %>"
                        class="form-label">

                        New Password

                    </label>

                    <div class="password-wrapper">

                        <asp:TextBox
                            ID="txtNewPassword"
                            runat="server"
                            CssClass="form-control TextBox"
                            TextMode="Password"
                            autocomplete="new-password"
                            placeholder="Enter your new password">
                        </asp:TextBox>

                        <button
                            type="button"
                            class="password-toggle"
                            onclick="togglePassword('<%= txtNewPassword.ClientID %>', this)">

                            <i class="fa-solid fa-eye"></i>

                        </button>

                    </div>

                    <div class="password-rules">
                        Password must contain at least 6 characters.
                    </div>

                </div>


                <!-- Confirm Password -->

                <div class="mb-4">

                    <label
                        for="<%= txtConfirmPassword.ClientID %>"
                        class="form-label">

                        Confirm Password

                    </label>

                    <div class="password-wrapper">

                        <asp:TextBox
                            ID="txtConfirmPassword"
                            runat="server"
                            CssClass="form-control"
                            TextMode="Password"
                            autocomplete="new-password"
                            placeholder="Confirm your new password">
                        </asp:TextBox>

                        <button
                            type="button"
                            class="password-toggle"
                            onclick="togglePassword('<%= txtConfirmPassword.ClientID %>', this)">

                            <i class="fa-solid fa-eye"></i>

                        </button>

                    </div>

                </div>


                <!-- Reset Button -->

                <asp:Button
                    ID="btnResetPassword"
                    runat="server"
                    Text="Reset Password"
                    CssClass="reset-btn"
                    OnClick="btnResetPassword_Click" />


                <a
                    href="Login.aspx"
                    class="back-login">

                    <i class="fa-solid fa-arrow-left me-1"></i>
                    Back to Login

                </a>

            </asp:Panel>


            <!-- ================================================= -->
            <!-- INVALID / EXPIRED LINK -->
            <!-- ================================================= -->

            <asp:Panel
                ID="pnlInvalidLink"
                runat="server"
                Visible="false">

                <div class="invalid-link">

                    <div class="invalid-icon">

                        <i class="fa-solid fa-link-slash"></i>

                    </div>

                    <div class="invalid-title">
                        Link Expired
                    </div>

                    <div class="invalid-description">

                        This password reset link is invalid,
                        has already been used, or has expired.

                        <br /><br />

                        Please request a new password reset link.

                    </div>

                    <a
                        href="Login.aspx"
                        class="reset-btn d-flex align-items-center justify-content-center text-decoration-none">

                        <i class="fa-solid fa-arrow-left me-2"></i>
                        Back to Login

                    </a>

                </div>

            </asp:Panel>

        </div>

    </div>


    <!-- ========================================================= -->
    <!-- HIDDEN TOKEN -->
    <!-- ========================================================= -->

    <asp:HiddenField
        ID="hdnResetToken"
        runat="server" />


</form>


<script src="https://cdnjs.cloudflare.com/ajax/libs/jquery/3.7.1/jquery.min.js"></script>

<script src="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.js"></script>

<script>

    function togglePassword(inputId, button) {

        const input = document.getElementById(inputId);

        if (!input)
            return;

        const icon = button.querySelector("i");

        if (input.type === "password") {

            input.type = "text";

            icon.classList.remove("fa-eye");
            icon.classList.add("fa-eye-slash");

        }
        else {

            input.type = "password";

            icon.classList.remove("fa-eye-slash");
            icon.classList.add("fa-eye");

        }
    }

</script>

<script src="js/no-autocomplete.js"></script>
</body>
</html>