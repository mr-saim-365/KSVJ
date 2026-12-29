<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="UserResetPassword.aspx.cs" Inherits="UserResetPassword" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.css" />
    <script src="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.js"></script>

    <style>
        .pwd-card {
            max-width: 480px;
            margin: 0 auto;
            border-radius: 0.75rem;
            border: 1px solid #eef0f2;
            padding: 1.5rem;
        }

        .pwd-strength {
            height: 5px;
            border-radius: 4px;
            background: #eef0f2;
            overflow: hidden;
            margin-top: 6px;
        }

        .pwd-strength-bar {
            height: 100%;
            width: 0%;
            transition: width .2s ease, background-color .2s ease;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="container-fluid py-4">
    <div class="pwd-card card">
        <h5 class="mb-1">Reset Password</h5>
        <p class="text-muted small mb-3">
            Resetting password for <strong><asp:Literal ID="litUserName" runat="server" /></strong>
        </p>

        <asp:UpdatePanel ID="upResetPwd" runat="server">
            <ContentTemplate>

                <asp:HiddenField ID="hdnUserId" runat="server" />

                <div class="mb-3">
                    <div class="form-check">
                        <asp:RadioButton ID="rbGenerate" runat="server" GroupName="pwdMode" CssClass="form-check-input"
                            Checked="true" AutoPostBack="true" OnCheckedChanged="rbMode_CheckedChanged" />
                        <label class="form-check-label">Generate random password</label>
                    </div>
                    <div class="form-check">
                        <asp:RadioButton ID="rbCustom" runat="server" GroupName="pwdMode" CssClass="form-check-input"
                            AutoPostBack="true" OnCheckedChanged="rbMode_CheckedChanged" />
                        <label class="form-check-label">Set a custom password</label>
                    </div>
                </div>

                <asp:Panel ID="pnlCustomPassword" runat="server" Visible="false">
                    <div class="mb-3">
                        <label class="form-label">New Password <span class="text-danger">*</span></label>
                        <asp:TextBox ID="txtNewPassword" runat="server" CssClass="form-control" TextMode="Password"
                            autocomplete="new-password" onkeyup="updatePwdStrength(this.value)" />
                        <div class="pwd-strength"><div class="pwd-strength-bar" id="pwdStrengthBar"></div></div>
                        <asp:RequiredFieldValidator ID="rfvNewPassword" runat="server" ControlToValidate="txtNewPassword"
                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="ResetPwdForm"
                            ErrorMessage="New password is required." />
                        <asp:RegularExpressionValidator ID="revNewPassword" runat="server" ControlToValidate="txtNewPassword"
                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="ResetPwdForm"
                            ValidationExpression="^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^\da-zA-Z]).{8,}$"
                            ErrorMessage="Min 8 characters, with upper, lower, number, and special character." />
                    </div>

                    <div class="mb-3">
                        <label class="form-label">Confirm Password <span class="text-danger">*</span></label>
                        <asp:TextBox ID="txtConfirmPassword" runat="server" CssClass="form-control" TextMode="Password" autocomplete="new-password" />
                        <asp:CompareValidator ID="cvConfirmPassword" runat="server" ControlToCompare="txtNewPassword"
                            ControlToValidate="txtConfirmPassword" CssClass="text-danger small" Display="Dynamic"
                            ValidationGroup="ResetPwdForm" ErrorMessage="Passwords do not match." />
                    </div>
                </asp:Panel>

                <asp:Panel ID="pnlGeneratedPassword" runat="server" Visible="false">
                    <div class="alert alert-info d-flex justify-content-between align-items-center">
                        <span>New password: <strong id="generatedPwdText"><asp:Literal ID="litGeneratedPassword" runat="server" /></strong></span>
                        <button type="button" class="btn btn-sm btn-outline-secondary" onclick="copyGeneratedPassword()">
                            <i class="fa-solid fa-copy"></i> Copy
                        </button>
                    </div>
                    <small class="text-muted">Share this password with the user through a secure channel. It will not be shown again.</small>
                </asp:Panel>

                <div class="d-flex justify-content-end gap-2 mt-3">
                    <asp:LinkButton ID="btnBack" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnBack_Click" CausesValidation="false">
                        Back
                    </asp:LinkButton>
                    <asp:LinkButton ID="btnResetPassword" runat="server" CssClass="btn btn-primary" OnClick="btnResetPassword_Click"
                        ValidationGroup="ResetPwdForm" OnClientClick="toastr.info('Resetting password...');">
                        <i class="fa-solid fa-key me-1"></i> Reset Password
                    </asp:LinkButton>
                </div>

            </ContentTemplate>
        </asp:UpdatePanel>
    </div>
</div>

<script>
    function updatePwdStrength(val) {
        var bar = document.getElementById('pwdStrengthBar');
        if (!bar) return;
        var score = 0;
        if (val.length >= 8) score++;
        if (/[A-Z]/.test(val)) score++;
        if (/[0-9]/.test(val)) score++;
        if (/[^A-Za-z0-9]/.test(val)) score++;

        var pct = (score / 4) * 100;
        var color = score <= 1 ? '#d33' : score === 2 ? '#e08e0b' : score === 3 ? '#f1c40f' : '#0f9d58';
        bar.style.width = pct + '%';
        bar.style.backgroundColor = color;
    }

    function copyGeneratedPassword() {
        var text = document.getElementById('generatedPwdText').innerText;
        navigator.clipboard.writeText(text).then(function () {
            toastr.success('Password copied to clipboard.');
        });
    }
</script>
</asp:Content>
