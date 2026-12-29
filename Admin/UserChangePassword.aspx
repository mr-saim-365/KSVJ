<%@ Page Title="Change Password" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="UserChangePassword.aspx.cs" Inherits="UserChangePassword" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">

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
            <h5 class="mb-1">Change Password</h5>
            <p class="text-muted small mb-3">Update the password for your own account.</p>

            <asp:UpdatePanel ID="upChangePwd" runat="server">
                <ContentTemplate>

                    <div class="mb-3">
                        <label class="form-label">Current Password <span class="text-danger">*</span></label>
                        <asp:TextBox ID="txtCurrentPassword" runat="server" CssClass="form-control" TextMode="Password" autocomplete="current-password" />
                        <asp:RequiredFieldValidator runat="server" ControlToValidate="txtCurrentPassword"
                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="PwdForm"
                            ErrorMessage="Current password is required." />
                    </div>

                    <div class="mb-3">
                        <label class="form-label">New Password <span class="text-danger">*</span></label>
                        <asp:TextBox ID="txtNewPassword" runat="server" CssClass="form-control" TextMode="Password"
                            autocomplete="new-password" onkeyup="updatePwdStrength(this.value)" />
                        <div class="pwd-strength">
                            <div class="pwd-strength-bar" id="pwdStrengthBar"></div>
                        </div>
                        <asp:RequiredFieldValidator runat="server" ControlToValidate="txtNewPassword"
                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="PwdForm"
                            ErrorMessage="New password is required." />
                        <asp:RegularExpressionValidator runat="server" ControlToValidate="txtNewPassword"
                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="PwdForm"
                            ValidationExpression="^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^\da-zA-Z]).{8,}$"
                            ErrorMessage="Min 8 characters, with upper, lower, number, and special character." />
                    </div>

                    <div class="mb-3">
                        <label class="form-label">Confirm New Password <span class="text-danger">*</span></label>
                        <asp:TextBox ID="txtConfirmPassword" runat="server" CssClass="form-control" TextMode="Password" autocomplete="new-password" />
                        <asp:CompareValidator runat="server" ControlToCompare="txtNewPassword" ControlToValidate="txtConfirmPassword"
                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="PwdForm"
                            ErrorMessage="Passwords do not match." />
                    </div>

                    <div class="d-flex justify-content-end gap-2">
                        <asp:LinkButton ID="btnBack" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnBack_Click" CausesValidation="false">
                    Back
                </asp:LinkButton>
                        <asp:LinkButton ID="btnSave" runat="server" CssClass="btn btn-primary" OnClick="btnSave_Click"
                            ValidationGroup="PwdForm" OnClientClick="this.disabled=true; toastr.info('Updating password...');">
                        <i class="fa-solid fa-key me-1"></i> Update Password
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
</script>
</asp:Content>
