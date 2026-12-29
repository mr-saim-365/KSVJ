<%@ Page Language="C#" AutoEventWireup="true" CodeFile="Login.aspx.cs" Inherits="Login" %>

<!DOCTYPE html>
<html lang="en">
<head runat="server">
    <meta charset="UTF-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <meta http-equiv="X-UA-Compatible" content="ie=edge" />
    <title>KSVJ - Login</title>

    <%-- Bootstrap 5.3 --%>
    <link rel="stylesheet" href="~/lib/bootstrap/bootstrap.min.css" runat="server" />
    <%-- Font Awesome 6 --%>
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.5.0/css/all.min.css" />
    <%-- Google Fonts --%>
    <link rel="preconnect" href="https://fonts.googleapis.com" />
    <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin="anonymous" />
    <link href="https://fonts.googleapis.com/css2?family=Inter:wght@300;400;500;600;700&family=Playfair+Display:wght@600;700&display=swap" rel="stylesheet" />

    <link href="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.css" rel="stylesheet" />

    <script src="https://cdnjs.cloudflare.com/ajax/libs/jquery/3.7.1/jquery.min.js"></script>
    <script src="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.js"></script>

    <script src="<%= ResolveUrl("~/js/input-formatters.js") %>"></script>

    <style>
        :root {
            --brand-navy: #0d1f3c;
            --brand-deep: #162847;
            --brand-red: #c0282d;
            --brand-red-dk: #96141a;
            --brand-gold: #c9a84c;
            --surface: #f7f8fc;
            --card-bg: #ffffff;
            --text-main: #1a1f2e;
            --text-muted: #6b7280;
            --border: #e5e9f0;
            --input-focus: #c0282d20;
            --radius: 12px;
            --shadow: 0 20px 60px rgba(13,31,60,.14);
            --brand-blue: #3c8dbc;
            --brand-blue-dk: #2f6f96;
        }

        *, *::before, *::after {
            box-sizing: border-box;
        }

        html, body {
            height: 100%;
            margin: 0;
            font-family: 'Inter', sans-serif;
            background: var(--surface);
            color: var(--text-main);
        }

        .login-shell {
            min-height: 100vh;
            display: grid;
            grid-template-columns: 1fr 1fr;
        }

        .panel-brand {
            position: relative;
            background: var(--brand-navy);
            display: flex;
            flex-direction: column;
            justify-content: center;
            align-items: center;
            padding: 3rem 2.5rem;
            overflow: hidden;
        }

            /* Geometric textile-inspired background pattern */
            .panel-brand::before {
                content: '';
                position: absolute;
                inset: 0;
                background-image: repeating-linear-gradient( 45deg, rgba(201,168,76,.06) 0px, rgba(201,168,76,.06) 1px, transparent 1px, transparent 40px ), repeating-linear-gradient( -45deg, rgba(201,168,76,.06) 0px, rgba(201,168,76,.06) 1px, transparent 1px, transparent 40px );
                pointer-events: none;
            }

            /* Glowing red accent circle */
            .panel-brand::after {
                content: '';
                position: absolute;
                bottom: -80px;
                right: -80px;
                width: 320px;
                height: 320px;
                border-radius: 50%;
                background: radial-gradient(circle, rgba(192,40,45,.35) 0%, transparent 70%);
                pointer-events: none;
            }

        .brand-logo {
            position: relative;
            z-index: 1;
            width: 110px;
            height: 110px;
            border-radius: 50%;
            border: 3px solid var(--brand-gold);
            object-fit: cover;
            box-shadow: 0 0 0 8px rgba(201,168,76,.15);
            margin-bottom: 2rem;
        }

        .brand-title {
            position: relative;
            z-index: 1;
            font-family: 'Playfair Display', serif;
            font-size: 1.9rem;
            font-weight: 700;
            color: #fff;
            text-align: center;
            line-height: 1.25;
        }

        .brand-sub {
            position: relative;
            z-index: 1;
            font-size: .875rem;
            font-weight: 400;
            color: rgba(255,255,255,.55);
            text-align: center;
            letter-spacing: .02em;
            max-width: 280px;
        }

        .brand-divider {
            position: relative;
            z-index: 1;
            width: 48px;
            height: 3px;
            background: var(--brand-gold);
            border-radius: 2px;
            margin: 12px auto;
        }

        .brand-contact {
            position: relative;
            z-index: 1;
            margin-top: 10px;
            padding: 1rem 1.5rem;
            border: 1px solid rgba(255,255,255,.12);
            border-radius: var(--radius);
            background: rgba(255,255,255,.05);
            text-align: center;
        }

            .brand-contact small {
                display: block;
                color: rgba(255,255,255,.45);
                font-size: .7rem;
                text-transform: uppercase;
                letter-spacing: .1em;
                margin-bottom: .35rem;
            }

            .brand-contact a {
                color: var(--brand-gold);
                font-weight: 600;
                font-size: .95rem;
                text-decoration: none;
            }

        .panel-form {
            display: flex;
            flex-direction: column;
            justify-content: center;
            align-items: center;
            padding: 3rem 2rem;
            background: var(--surface);
        }

        .form-card {
            width: 100%;
            max-width: 420px;
            background: var(--card-bg);
            border-radius: 20px;
            box-shadow: var(--shadow);
            padding: 16px 24px;
        }

        .form-card-eyebrow {
            font-size: .75rem;
            font-weight: 600;
            text-transform: uppercase;
            letter-spacing: .1em;
            color: var(--brand-blue);
            margin-bottom: .5rem;
        }

        .form-card-heading {
            font-size: 1.65rem;
            font-weight: 700;
            color: var(--brand-navy);
            margin-bottom: .35rem;
        }

        .form-card-sub {
            font-size: .85rem;
            color: var(--text-muted);
        }

        /* ---- Role toggle (Member / Admin) ---- */
        .role-toggle {
            display: flex;
            border: 1.5px solid var(--border);
            border-radius: 8px;
            overflow: hidden;
            margin-bottom:12px;
      /*      margin: 1.25rem 0 1.5rem;*/
        }

            .role-toggle input {
                display: none;
            }

            .role-toggle label {
                flex: 1;
                text-align: center;
                padding: .6rem 0;
                font-weight: 600;
                font-size: .82rem;
                color: var(--text-muted);
                cursor: pointer;
                margin: 0;
                transition: .15s;
            }

            .role-toggle input:checked + label {
                background: var(--brand-blue);
                color: #fff;
            }

        /* ---- Input groups ---- */
        .field-wrap {
            position: relative;
            margin-bottom: 12px;
        }

            .field-wrap label {
                display: block;
                font-size: .78rem;
                font-weight: 600;
                color: var(--text-main);
                margin-bottom: .45rem;
                letter-spacing: .01em;
            }

        .field-inner {
            display: flex;
            align-items: center;
            border: 1.5px solid var(--border);
            border-radius: 8px;
            background: #fafbfd;
            transition: border-color .2s, box-shadow .2s;
        }

            .field-inner:focus-within {
                border-color: #3c8dbc !important;
                box-shadow: 0 0 0 0.2rem rgba(60,141,188,.2) !important;
                background: #fff;
            }

        .field-icon {
            width: 42px;
            display: flex;
            align-items: center;
            justify-content: center;
            color: #b0bac5;
            font-size: .85rem;
            flex-shrink: 0;
            transition: color .2s;
        }

        .field-inner:focus-within .field-icon {
            color: #3c8dbc;
        }

        /* ASP TextBox renders as <input> â€” target it */
        .field-inner input[type="text"],
        .field-inner input[type="password"] {
            flex: 1;
            border: none;
            outline: none;
            background: transparent;
            width: 100%;
            padding: .7rem 1rem .7rem .5rem;
            font-size: .9rem;
            font-family: 'Inter', sans-serif;
            color: var(--text-main);
        }

        .field-inner input::placeholder {
            color: #b8c2cc;
            font-size: .88rem;
        }

        .btn-eye {
            width: 40px;
            height: 100%;
            display: flex;
            align-items: center;
            justify-content: center;
            background: transparent;
            border: none;
            color: #b0bac5;
            cursor: pointer;
            padding: 0;
            font-size: .85rem;
            transition: color .2s;
            flex-shrink: 0;
        }

            .btn-eye:hover {
                color: var(--brand-red);
            }

        .field-options {
            display: flex;
            justify-content: space-between;
            align-items: center;
        }

            .field-options a {
                font-weight: bold;
            }


        .forgot-link {
            font-size: .78rem;
            color: var(--brand-navy);
            text-decoration: none;
            font-weight: 500;
        }

            .forgot-link:hover {
                color: var(--brand-red);
            }

        .btn-login {
            width: 100%;
            padding: .8rem;
            font-size: .95rem;
            font-weight: 600;
            font-family: 'Inter', sans-serif;
            border: none;
            border-radius: 8px;
            background: linear-gradient(135deg, var(--brand-blue) 0%, var(--brand-blue-dk) 100%);
            color: #fff;
            cursor: pointer;
            letter-spacing: .02em;
            transition: transform .15s, box-shadow .15s, opacity .15s;
            box-shadow: 0 4px 14px rgba(192,40,45,.35);
            margin-top: .5rem;
        }

            .btn-login:hover {
                transform: translateY(-1px);
                box-shadow: 0 6px 20px rgba(192,40,45,.45);
                color: #fff;
            }

            .btn-login:active {
                transform: translateY(0);
            }

        .msg-wrap {
            margin-bottom: .75rem;
        }

            .msg-wrap .alert {
                font-size: .83rem;
                padding: .6rem .9rem;
                border-radius: 8px;
                margin: 0;
            }

        .form-footer-note {
            text-align: center;
            font-size: .78rem;
            color: var(--text-muted);
            margin-top: 12px;
        }

            .form-footer-note a {
                color: var(--brand-blue);
                font-weight: 500;
                text-decoration: none;
            }


        .choice-card {
            display: flex;
            align-items: center;
            gap: .85rem;
            padding: .9rem 1.1rem;
            border: 1.5px solid var(--border);
            border-radius: 10px;
            text-decoration: none;
            color: inherit;
            transition: box-shadow .15s;
        }

            .choice-card:hover {
                box-shadow: 0 2px 10px rgba(0,0,0,.08);
            }

            .choice-card i {
                font-size: 1.1rem;
                width: 24px;
                text-align: center;
            }

        @media (max-width: 767px) {

            .btn-login {
                margin-top: 0px;
            }

            .login-shell {
                grid-template-columns: 1fr;
            }

            .panel-brand {
                padding: 12px 20px;
                min-height: 0px;
            }

            .role-toggle {
                margin: 12px 0px;
            }

            .brand-title {
                font-size: 1.4rem;
            }

            .brand-logo {
                width: 75px;
                height: 75px;
                margin-bottom: 1.2rem;
            }

            .brand-contact {
                display: none;
            }

            .brand-divider {
                display: none;
            }

            .brand-sub {
                margin: 12px 0px;
            }

            .panel-form {
                padding: 12px 20px;
            }

            .form-card {
                padding: 16px 12px;
            }

            .form-card-sub {
                margin-bottom: 0px;
                font-size: 12px;
                font-weight: 500;
            }

            .field-wrap {
                margin-bottom: 12px;
            }

            .brandImgDiv {
                display: flex;
                gap: 16px;
                align-items: center;
                justify-content: space-between;
                width: 100%;
            }

            .form-footer-note {
                margin-top: 12px;
                padding-top: 0px;
            }
        }

        @media (prefers-reduced-motion: reduce) {
            .btn-login {
                transition: none;
            }
        }
    </style>
</head>
<body>
    <div class="login-shell">

        <div class="panel-brand">
            <div class="brandImgDiv">
                <img src="Images/Jamaat-Logo.jpeg" alt="KSVJ Logo" class="brand-logo" />

                <div class="brand-title">
                    KSVJ
           
           
                </div>
            </div>

            <div class="brand-divider"></div>
            <p class="brand-sub">
                Kathiawar Sunni Vohra Jamat &ndash; secure sign-in for members and administrators.
           
           
            </p>

            <div class="brand-contact">
                <small>Need help?</small>
                <a href="tel:02134931434"><i class="fa-solid fa-phone fa-xs me-1"></i>021-34931434</a>
            </div>
        </div>

        <div class="panel-form">
            <div class="form-card">

                <form id="frmLogin" runat="server">

                    <asp:Panel ID="pnlLoginForm" runat="server">


                        <p class="form-card-eyebrow">Welcome</p>
                        <h1 class="form-card-heading">Sign In</h1>
                        <p class="form-card-sub">Choose your account type and enter your credentials.</p>

                        <div class="role-toggle">
                            <asp:RadioButton ID="rdoAdmin" runat="server" GroupName="role" Checked="true"
                                AutoPostBack="true" OnCheckedChanged="rdoRole_CheckedChanged" />
                            <label for="<%= rdoAdmin.ClientID %>">Admin</label>

                            <asp:RadioButton ID="rdoMember" runat="server" GroupName="role"
                                AutoPostBack="true" OnCheckedChanged="rdoRole_CheckedChanged" />
                            <label for="<%= rdoMember.ClientID %>">Member</label>


                        </div>

                        <asp:Panel ID="pnlCnic" runat="server" Visible="false">
                            <div class="field-wrap">
                                <label for="<%= txtCnic.ClientID %>">CNIC #</label>
                                <div class="field-inner">
                                    <span class="field-icon"><i class="fa-solid fa-id-card"></i></span>
                                    <asp:TextBox ID="txtCnic" runat="server"
                                        placeholder="XXXXX-XXXXXXX-X" MaxLength="15" onkeypress="return OnlyDigits(event)" onkeyup="FormatCNIC(this)"></asp:TextBox>
                                </div>
                            </div>
                        </asp:Panel>

                        <asp:Panel ID="pnlUserName" runat="server">
                            <div class="field-wrap">
                                <label for="<%= txtUserName.ClientID %>">Username</label>
                                <div class="field-inner">
                                    <span class="field-icon"><i class="fa-solid fa-user"></i></span>
                                    <asp:TextBox ID="txtUserName" runat="server"
                                        placeholder="Enter your username"></asp:TextBox>
                                </div>
                            </div>
                        </asp:Panel>

                        <div class="field-wrap">
                            <label for="<%= txtPassword.ClientID %>">Password</label>
                            <div class="field-inner">
                                <span class="field-icon"><i class="fa-solid fa-lock"></i></span>
                                <asp:TextBox ID="txtPassword" runat="server" TextMode="Password"
                                    placeholder="........." autocomplete="off"></asp:TextBox>
                                <button type="button" class="btn-eye" id="btnEye"
                                    onclick="TogglePw();" aria-label="Toggle password visibility">
                                    <i class="fa-solid fa-eye" id="eyeIcon"></i>
                                </button>
                            </div>
                        </div>

                        <div class="field-options">

                            <div class="col-md-6">
                                <asp:Button ID="btnLogin" runat="server" Text="Sign In" CssClass="btn-login"
                                    OnClick="btnLogin_Click" />
                            </div>

                            <div class="col-md-4">
                                <a href="javascript:void(0);"
                                    class="forgot-link"
                                    onclick="showForgotPassword();">Forgot password?
                                </a>
                            </div>





                        </div>


                        <%-- Fingerprint / face / screen-lock sign-in (passkey). Shown only when the browser supports it. --%>
                        <button type="button" id="btnPasskey" class="btn-login" style="display: none; margin-top: 10px; background: #fff; color: #0d1f3c; border: 1.5px solid #0d1f3c;">
                            <i class="fa-solid fa-fingerprint" style="margin-right: 6px;"></i>Sign in with fingerprint
                        </button>


                        <div class="form-footer-note" id="register" runat="server" visible="false">
                            New member?
                       
                        <a href="#" data-bs-toggle="modal" data-bs-target="#registerChoiceModal">Register here</a>

                        </div>


                    </asp:Panel>

                    <asp:Panel ID="pnlForgotPassword"
                        runat="server"
                        Style="display: none;">

                        <div class="text-center mb-4">

                            <div style="width: 60px; height: 60px; border-radius: 50%; background: rgba(60,141,188,.10); color: #3c8dbc; display: flex; align-items: center; justify-content: center; margin: 0 auto 15px; font-size: 24px;">

                                <i class="fa-solid fa-key"></i>

                            </div>

                            <h1 class="form-card-heading">Forgot Password?
                            </h1>

                            <p class="form-card-sub">
                                Enter your
            <%= rdoMember.Checked ? "CNIC" : "username" %>
            and we will send a password reset link to your registered email address.
                            </p>

                        </div>

                        <asp:Panel ID="pnlForgotUsername"
                            runat="server">

                            <div class="field-wrap">

                                <label for="<%= txtForgotUsername.ClientID %>">
                                    Username
                                </label>

                                <div class="field-inner">

                                    <span class="field-icon">
                                        <i class="fa-solid fa-user"></i>
                                    </span>

                                    <asp:TextBox ID="txtForgotUsername"
                                        runat="server"
                                        placeholder="Enter your username">
                                    </asp:TextBox>

                                </div>

                            </div>

                        </asp:Panel>


                        <asp:Panel ID="pnlForgotCnic"
                            runat="server"
                            Style="display: none;">

                            <div class="field-wrap">

                                <label for="<%= txtForgotCnic.ClientID %>">
                                    CNIC #
                                </label>

                                <div class="field-inner">

                                    <span class="field-icon">
                                        <i class="fa-solid fa-id-card"></i>
                                    </span>

                                    <asp:TextBox ID="txtForgotCnic"
                                        runat="server"
                                        placeholder="XXXXX-XXXXXXX-X"
                                        MaxLength="15"
                                        onkeypress="return OnlyDigits(event)"
                                        onkeyup="FormatCNIC(this)">
                                    </asp:TextBox>

                                </div>

                            </div>

                        </asp:Panel>


                        <asp:Button ID="btnSendResetLink"
                            runat="server"
                            Text="Email Reset Link"
                            CssClass="btn-login"
                            OnClick="btnSendResetLink_Click" />


                        <div class="form-footer-note">
                            Remember your password?

        <a href="javascript:void(0);"
            onclick="showLogin();">Sign in
        </a>

                        </div>

                    </asp:Panel>


                    <asp:Panel ID="pnlCreateAccount" runat="server" Style="display: none;">

                        <div style="display: flex; align-items: center; justify-content: center; margin-bottom: 10px; flex-direction: column">
                            <h1 class="form-card-heading">Create Account</h1>

                            <p class="form-card-sub">
                                Fill in the information below to create your account.
                            </p>
                        </div>


                        <div class="row">

                            <div class="col-md-6">
                                <div class="field-wrap">
                                    <label>First Name</label>

                                    <div class="field-inner">
                                        <span class="field-icon">
                                            <i class="fa-solid fa-user"></i>
                                        </span>

                                        <asp:TextBox ID="txtFirstName"
                                            runat="server"
                                            placeholder="John">
                                        </asp:TextBox>
                                    </div>

                                    <asp:RequiredFieldValidator
                                        runat="server"
                                        ControlToValidate="txtFirstName"
                                        CssClass="text-danger small"
                                        Display="Dynamic"
                                        ValidationGroup="CreateAccForm"
                                        ErrorMessage="First Name is required." />

                                </div>
                            </div>

                            <div class="col-md-6">
                                <div class="field-wrap">
                                    <label>Last Name</label>

                                    <div class="field-inner">
                                        <span class="field-icon">
                                            <i class="fa-solid fa-user"></i>
                                        </span>

                                        <asp:TextBox ID="txtLastName"
                                            runat="server"
                                            placeholder="Doe">
                                        </asp:TextBox>
                                    </div>

                                    <asp:RequiredFieldValidator
                                        runat="server"
                                        ControlToValidate="txtLastName"
                                        CssClass="text-danger small"
                                        Display="Dynamic"
                                        ValidationGroup="CreateAccForm"
                                        ErrorMessage="Last Name is required." />

                                </div>
                            </div>

                        </div>


                        <div class="row">

                            <div class="col-md-6">
                                <div class="field-wrap">
                                    <label>Username</label>

                                    <div class="field-inner">
                                        <span class="field-icon">
                                            <i class="fa-solid fa-user"></i>
                                        </span>

                                        <asp:TextBox ID="txtRegisterUsername"
                                            runat="server"
                                            placeholder="John">
                                        </asp:TextBox>
                                    </div>

                                    <asp:RequiredFieldValidator
                                        runat="server"
                                        ControlToValidate="txtRegisterUsername"
                                        CssClass="text-danger small"
                                        Display="Dynamic"
                                        ValidationGroup="CreateAccForm"
                                        ErrorMessage="Username is required." />

                                </div>
                            </div>

                            <div class="col-md-6">
                                <div class="field-wrap">
                                    <label>CNIC #</label>

                                    <div class="field-inner">
                                        <span class="field-icon">
                                            <i class="fa-solid fa-id-card"></i>
                                        </span>

                                        <asp:TextBox ID="txtRegisterCnic"
                                            runat="server"
                                            placeholder="XXXXX-XXXXXXX-X"
                                            onkeypress="return OnlyDigits(event)" onkeyup="FormatCNIC(this)"
                                            MaxLength="15">
                                        </asp:TextBox>
                                    </div>

                                    <asp:RequiredFieldValidator
                                        runat="server"
                                        ControlToValidate="txtRegisterCnic"
                                        CssClass="text-danger small"
                                        Display="Dynamic"
                                        ValidationGroup="CreateAccForm"
                                        ErrorMessage="CNIC is required." />

                                </div>
                            </div>

                        </div>


                        <div class="row">

                            <div class="col-md-6">
                                <div class="field-wrap">
                                    <label>Email Address</label>

                                    <div class="field-inner">
                                        <span class="field-icon">
                                            <i class="fa-solid fa-envelope"></i>
                                        </span>

                                        <asp:TextBox ID="txtRegisterEmail"
                                            runat="server"
                                            placeholder="you@example.com">
                                        </asp:TextBox>
                                    </div>

                                    <asp:RequiredFieldValidator
                                        runat="server"
                                        ControlToValidate="txtRegisterEmail"
                                        CssClass="text-danger small"
                                        Display="Dynamic"
                                        ValidationGroup="CreateAccForm"
                                        ErrorMessage="Email Address is required." />

                                </div>
                            </div>

                            <div class="col-md-6">
                                <div class="field-wrap">
                                    <label>Password</label>

                                    <div class="field-inner">
                                        <span class="field-icon">
                                            <i class="fa-solid fa-lock"></i>
                                        </span>

                                        <asp:TextBox ID="txtRegisterPassword"
                                            runat="server"
                                            TextMode="Password"
                                            placeholder="••••••••" autocomplete="off">
                                        </asp:TextBox>
                                        <button type="button"
                                            class="btn-eye"
                                            id="btnEye1"
                                            onclick="ToggleRegisterPassword();"
                                            aria-label="Toggle password visibility">

                                            <i class="fa-solid fa-eye" id="eyeIcon1"></i>
                                        </button>
                                    </div>

                                    <asp:RequiredFieldValidator
                                        runat="server"
                                        ControlToValidate="txtRegisterPassword"
                                        CssClass="text-danger small"
                                        Display="Dynamic"
                                        ValidationGroup="CreateAccForm"
                                        ErrorMessage="Password is required." />

                                </div>
                            </div>

                        </div>

                        <div class="field-wrap">
                            <label>Confirm Password</label>

                            <div class="field-inner">
                                <span class="field-icon">
                                    <i class="fa-solid fa-lock"></i>
                                </span>

                                <asp:TextBox ID="txtConfirmPassword"
                                    runat="server"
                                    TextMode="Password"
                                    placeholder="••••••••"
                                    autocomplete="off">
                                </asp:TextBox>

                                <button type="button"
                                    class="btn-eye"
                                    id="btnEye2"
                                    onclick="ToggleConfirmPassword();"
                                    aria-label="Toggle confirm password visibility">

                                    <i class="fa-solid fa-eye" id="eyeIcon2"></i>
                                </button>
                            </div>

                        </div>

                        <asp:Button ID="btnCreateAccount"
                            runat="server"
                            Text="Create Account"
                            CssClass="btn-login"
                            ValidationGroup="CreateAccForm"
                            OnClick="btnCreateAccount_Click" />





                        <div class="form-footer-note">
                            Already have an account?
        <a href="javascript:void(0);" onclick="showLogin();">Sign in
        </a>
                        </div>

                    </asp:Panel>

                    <div class="form-footer-note" style="margin-top: 12px !important; padding-top: 0px !important; font-size: 12px">
                        Powered By <a href="https://www.pen-technologies.com/" target="_blank" rel="noopener noreferrer">Pen-Technology</a>
                    </div>


                    <div class="modal fade" id="registerChoiceModal" tabindex="-1" aria-hidden="true">
                        <div class="modal-dialog modal-dialog-centered">
                            <div class="modal-content" style="border-radius: 16px; border: none;">
                                <div class="modal-body p-4">
                                    <div class="text-center mb-3">
                                        <h5 class="mb-1">Are you already a member?</h5>
                                        <p class="text-muted small mb-0">Choose the option that best describes your situation</p>
                                    </div>

                                    <div class="d-grid gap-3 mb-3">
                                        <a href="RegisterMember.aspx" class="choice-card" style="border-color: #3c8dbc; text-decoration: none; color: inherit;">
                                            <i class="fa-solid fa-user-plus text-primary"></i>
                                            <div class="w-100">
                                                <div class="fw-semibold">I'm not a member</div>
                                                <div class="text-muted fw-semibold text-end" style="font-size: 16px" dir="rtl">میں ایک ممبر نہیں ہوں۔</div>
                                            </div>
                                        </a>
                                        <a href="javascript:void(0);"
                                            class="choice-card"
                                            style="border-color: #28a745; text-decoration: none; color: inherit;"
                                            onclick="showCreateAccount();">
                                            <i class="fa-solid fa-user-check text-success"></i>
                                            <div class="w-100">
                                                <div class="fw-semibold">I'm already a member</div>
                                                <div class="text-muted fw-semibold text-end" style="font-size: 16px" dir="rtl">میں ایک موجودہ ممبر ہوں۔</div>
                                            </div>
                                        </a>
                                    </div>

                                    <div class="text-center">
                                        <button type="button" class="btn btn-link text-muted text-decoration-none" data-bs-dismiss="modal">Cancel</button>
                                    </div>
                                </div>
                            </div>
                        </div>
                    </div>

                </form>
            </div>
        </div>

    </div>

    <div class="modal fade" id="pkModal" tabindex="-1" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered">
            <div class="modal-content">
                <div class="modal-header">
                    <h5 class="modal-title"><i class="fa-solid fa-fingerprint me-2"></i>Fingerprint login</h5>
                    <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Close"></button>
                </div>
                <div class="modal-body">
                    <p class="mb-2"><b>No fingerprint is registered on this device yet.</b></p>
                    <p class="mb-0">Please sign in with your password first, then open <b>Fingerprint Login</b> on the dashboard and tap <b>Add this device</b>. After that, one touch signs you in on this device.</p>
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-link me-auto p-0" id="pkTry">I already registered, try anyway</button>
                    <button type="button" class="btn btn-primary" data-bs-dismiss="modal">OK</button>
                </div>
            </div>
        </div>
    </div>
    <script src="<%= ResolveUrl("~/lib/bootstrap/bootstrap.bundle.min.js") %>"></script>

    <script src="<%= ResolveUrl("~/js/passkey.js") %>?v=2"></script>
    <script>
        // Fingerprint sign-in button (only when this browser / device supports passkeys)
        (function () {
            var b = document.getElementById('btnPasskey');
            if (!b || !window.KsvjPasskey || !KsvjPasskey.supported()) return;

            window.PASSKEY_URL = '<%= ResolveUrl("~/Passkey.ashx") %>';
            b.style.display = '';

            function start() {
                b.disabled = true;
                KsvjPasskey.login().catch(function (e) {
                    b.disabled = false;
                    if (window.toastr) toastr.error(KsvjPasskey.friendly(e));
                });
            }

            b.onclick = function () {
                // A device that never used fingerprint login gets a clear popup instead of the device prompt.
                if (KsvjPasskey.known()) { start(); return; }
                new bootstrap.Modal(document.getElementById('pkModal')).show();
            };

            // "I already registered": for a browser that has forgotten this device
            document.getElementById('pkTry').onclick = function () {
                bootstrap.Modal.getInstance(document.getElementById('pkModal')).hide();
                start();
            };
        })();
    </script>

    <script>

        function showForgotPassword() {

            var loginForm =
                document.getElementById('<%= pnlLoginForm.ClientID %>');

            var forgotForm =
                document.getElementById('<%= pnlForgotPassword.ClientID %>');


            var createForm =
                document.getElementById('<%= pnlCreateAccount.ClientID %>');

            var card =
                document.querySelector(".form-card");

            if (loginForm)
                loginForm.style.display = 'none';

            if (forgotForm)
                forgotForm.style.display = 'block';

            if (createForm)
                createForm.style.display = 'none';

            if (card)
                card.style.maxWidth = "420px";

            updateForgotFields();
        }


        function updateForgotFields() {

            var isMember =
                document.getElementById('<%= rdoMember.ClientID %>').checked;

            var usernamePanel =
                document.getElementById('<%= pnlForgotUsername.ClientID %>');

            var cnicPanel =
                document.getElementById('<%= pnlForgotCnic.ClientID %>');

            if (isMember) {

                usernamePanel.style.display = 'none';
                cnicPanel.style.display = 'block';

            }
            else {

                usernamePanel.style.display = 'block';
                cnicPanel.style.display = 'none';

            }
        }

        // Re-sync the Username/CNIC sub-panel on every page load (not just
        // when "Forgot password?" is clicked) - the Forgot Password button
        // causes a full postback, and rdoAdmin/rdoMember's checked state
        // survives that via ViewState, but the visible sub-panel does not
        // unless this runs again against the freshly rendered radio state.
        updateForgotFields();


        function ToggleNewPassword() {

            var ico =
                document.getElementById('eyeIconNewPassword');

            if (pw.type === 'password') {

                pw.type = 'text';

                ico.classList.replace(
                    'fa-eye',
                    'fa-eye-slash'
                );

            }
            else {

                pw.type = 'password';

                ico.classList.replace(
                    'fa-eye-slash',
                    'fa-eye'
                );

            }
        }


        function ToggleConfirmNewPassword() {

            var ico =
                document.getElementById('eyeIconConfirmNewPassword');

            if (pw.type === 'password') {

                pw.type = 'text';

                ico.classList.replace(
                    'fa-eye',
                    'fa-eye-slash'
                );

            }
            else {

                pw.type = 'password';

                ico.classList.replace(
                    'fa-eye-slash',
                    'fa-eye'
                );

            }
        }

        function TogglePw() {
            var pw = document.getElementById('<%= txtPassword.ClientID %>');
            var ico = document.getElementById('eyeIcon');

            if (pw.type === 'password') {
                pw.type = 'text';
                ico.classList.replace('fa-eye', 'fa-eye-slash');
            } else {
                pw.type = 'password';
                ico.classList.replace('fa-eye-slash', 'fa-eye');
            }
        }

        function ToggleRegisterPassword() {
            var pw = document.getElementById('<%= txtRegisterPassword.ClientID %>');
            var ico = document.getElementById('eyeIcon1');

            if (pw.type === 'password') {
                pw.type = 'text';
                ico.classList.replace('fa-eye', 'fa-eye-slash');
            } else {
                pw.type = 'password';
                ico.classList.replace('fa-eye-slash', 'fa-eye');
            }
        }

        function ToggleConfirmPassword() {
            var pw = document.getElementById('<%= txtConfirmPassword.ClientID %>');
            var ico = document.getElementById('eyeIcon2');

            if (pw.type === 'password') {
                pw.type = 'text';
                ico.classList.replace('fa-eye', 'fa-eye-slash');
            } else {
                pw.type = 'password';
                ico.classList.replace('fa-eye-slash', 'fa-eye');
            }
        }


        function showCreateAccount() {

            var modalElement =
                document.getElementById('registerChoiceModal');

            var modal =
                bootstrap.Modal.getInstance(modalElement);

            if (modal) {
                modal.hide();
            }

            var loginForm =
                document.getElementById('<%= pnlLoginForm.ClientID %>');

            var forgotForm =
                document.getElementById('<%= pnlForgotPassword.ClientID %>');

            var createForm =
                document.getElementById('<%= pnlCreateAccount.ClientID %>');

            var card =
                document.querySelector(".form-card");

            if (loginForm)
                loginForm.style.display = 'none';

            if (forgotForm)
                forgotForm.style.display = 'none';


            if (createForm) {

                if (card) {
                    card.style.maxWidth = "500px";
                }

                createForm.style.display = 'block';
            }
        }


        function showLogin() {

            var loginForm =
                document.getElementById('<%= pnlLoginForm.ClientID %>');

            var createForm =
                document.getElementById('<%= pnlCreateAccount.ClientID %>');

            var forgotForm =
                document.getElementById('<%= pnlForgotPassword.ClientID %>');


            var card =
                document.querySelector(".form-card");

            if (loginForm)
                loginForm.style.display = 'block';

            if (createForm)
                createForm.style.display = 'none';

            if (forgotForm)
                forgotForm.style.display = 'none';


            if (card)
                card.style.maxWidth = "420px";
        }
    </script>

</body>
</html>
