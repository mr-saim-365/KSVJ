<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="UserManage.aspx.cs" Inherits="UserManage" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <%--    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.css" />
    <script src="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.js"></script>
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>--%>

    <style>
        .form-section {
            border-radius: 0.75rem;
            border: 1px solid #eef0f2;
            padding: 1.25rem;
            margin-bottom: 1rem;
        }

            .form-section h6 {
                font-weight: 700;
                margin-bottom: 1rem;
                color: #344054;
            }

        .avatar-preview {
            width: 90px;
            height: 90px;
            border-radius: 50%;
            object-fit: cover;
            border: 1px solid #dee2e6;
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

        .required-mark {
            color: #d33;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

    <asp:UpdateProgress ID="upProgress" runat="server" AssociatedUpdatePanelID="upForm">
        <ProgressTemplate>
            <div style="position: fixed; inset: 0; background: rgba(255,255,255,0.5); display: flex; align-items: center; justify-content: center; z-index: 2000;">
                <div class="spinner-border text-primary" role="status"></div>
            </div>
        </ProgressTemplate>
    </asp:UpdateProgress>

    <div class="container-fluid py-3">

        <div class="d-flex justify-content-between align-items-center mb-3">
            <div>
                <h4 class="mb-0">
                    <asp:Literal ID="litPageTitle" runat="server" Text="Add User" />
                </h4>
                <small class="text-muted">User account details and access</small>
            </div>
            <div>
                <asp:LinkButton ID="btnBack" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnBack_Click">
                <i class="fa-solid fa-arrow-left me-1"></i> Back to List
                </asp:LinkButton>
            </div>
        </div>

        <asp:UpdatePanel ID="upForm" runat="server">
            <ContentTemplate>
                <asp:HiddenField ID="hdnUserId" runat="server" />

                <div class="row">
                    <div class="col-lg-8">

                        <!-- Account -->
                        <div class="card form-section">
                            <h6>Account</h6>
                            <div class="row g-3">
                                <div class="col-md-6">
                                    <label class="form-label">Username <span class="required-mark">*</span></label>
                                    <asp:TextBox ID="txtUserName" runat="server" CssClass="form-control" />
                                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtUserName"
                                        CssClass="text-danger small" Display="Dynamic" ValidationGroup="UserForm"
                                        ErrorMessage="Username is required." />
                                </div>
                                <div class="col-md-6">
                                    <label class="form-label">Email <span class="required-mark">*</span></label>
                                    <asp:TextBox ID="txtEmail" runat="server" CssClass="form-control" TextMode="Email" />
                                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtEmail"
                                        CssClass="text-danger small" Display="Dynamic" ValidationGroup="UserForm"
                                        ErrorMessage="Email is required." />
                                    <asp:RegularExpressionValidator runat="server" ControlToValidate="txtEmail"
                                        CssClass="text-danger small" Display="Dynamic" ValidationGroup="UserForm"
                                        ValidationExpression="^[^@\s]+@[^@\s]+\.[^@\s]+$"
                                        ErrorMessage="Enter a valid email." />
                                </div>

                                <div class="col-md-6">
                                    <label class="form-label">Mailbox password (email)</label>
                                    <asp:TextBox ID="txtMailPassword" runat="server" CssClass="form-control" TextMode="Password" MaxLength="200" autocomplete="new-password" />
                                    <small class="text-muted"><asp:Literal ID="litMailState" runat="server" Text="Optional. Lets this user send mail from the address above." /></small>
                                </div>

                                <asp:Panel ID="pnlPassword" runat="server" CssClass="col-md-6">
                                    <label class="form-label">Password <span class="required-mark">*</span></label>
                                    <asp:TextBox ID="txtPassword" runat="server" CssClass="form-control" TextMode="Password"
                                        autocomplete="new-password" onkeyup="updatePwdStrength(this.value)" />
                                    <div class="pwd-strength">
                                        <div class="pwd-strength-bar" id="pwdStrengthBar"></div>
                                    </div>
                                    <asp:RequiredFieldValidator ID="rfvPassword" runat="server" ControlToValidate="txtPassword"
                                        CssClass="text-danger small" Display="Dynamic" ValidationGroup="UserForm"
                                        ErrorMessage="Password is required." />
                                </asp:Panel>
                                <asp:Panel ID="pnlConfirmPassword" runat="server" CssClass="col-md-6">
                                    <label class="form-label">Confirm Password <span class="required-mark">*</span></label>
                                    <asp:TextBox ID="txtConfirmPassword" runat="server" CssClass="form-control" TextMode="Password"
                                        autocomplete="new-password" />
                                    <asp:CompareValidator ID="cvPassword" runat="server" ControlToCompare="txtPassword"
                                        ControlToValidate="txtConfirmPassword" CssClass="text-danger small" Display="Dynamic"
                                        ValidationGroup="UserForm" ErrorMessage="Passwords do not match." />
                                </asp:Panel>
                            </div>
                        </div>

                        <!-- Personal -->
                        <div class="card form-section">
                            <h6>Personal Information</h6>
                            <div class="row g-3">
                                <div class="col-md-6">
                                    <label class="form-label">Full Name <span class="required-mark">*</span></label>
                                    <asp:TextBox ID="txtFullName" runat="server" CssClass="form-control" />
                                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtFullName"
                                        CssClass="text-danger small" Display="Dynamic" ValidationGroup="UserForm"
                                        ErrorMessage="Full name is required." />
                                </div>
                                <div class="col-md-3">
                                    <label class="form-label">Gender</label>
                                    <asp:DropDownList ID="ddlGender" runat="server" CssClass="form-select chzn-select">
                                        <asp:ListItem Text="Select" Value="" />
                                        <asp:ListItem Text="Male" Value="1" />
                                        <asp:ListItem Text="Female" Value="2" />
                                        <asp:ListItem Text="Other" Value="3" />
                                    </asp:DropDownList>
                                </div>
                                <div class="col-md-3">
                                    <label class="form-label">Phone</label>
                                    <asp:TextBox ID="txtPhone" runat="server" CssClass="form-control" />
                                </div>

                                <div class="col-md-4">
                                    <label class="form-label">Country</label>
                                    <asp:DropDownList ID="ddlCountry" runat="server" CssClass="form-select chzn-select"
                                        AutoPostBack="true" OnSelectedIndexChanged="ddlCountry_SelectedIndexChanged" />
                                </div>
                                <div class="col-md-4">
                                    <label class="form-label">City</label>
                                    <asp:DropDownList ID="ddlCity" runat="server" CssClass="form-select chzn-select" />
                                </div>
                                <div class="col-md-4">
                                    <label class="form-label">Postal Code</label>
                                    <asp:TextBox ID="txtPostCode" runat="server" CssClass="form-control" />
                                </div>

                                <div class="col-12">
                                    <label class="form-label">Address</label>
                                    <asp:TextBox ID="txtAddress" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" />
                                </div>
                            </div>
                        </div>

                        <!-- Organization -->
                        <div class="card form-section">
                            <h6>Organization</h6>
                            <div class="row g-3">
                                <div class="col-md-6">
                                    <label class="form-label">Branch <span class="required-mark">*</span></label>
                                    <asp:DropDownList ID="ddlBranch" runat="server" CssClass="form-select chzn-select" />
                                    <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlBranch"
                                        CssClass="text-danger small" Display="Dynamic" ValidationGroup="UserForm"
                                        InitialValue="0" ErrorMessage="Branch is required." />
                                </div>
                                <div class="col-md-6">
                                    <label class="form-label">Role <span class="required-mark">*</span></label>
                                    <asp:DropDownList ID="ddlRole" runat="server" CssClass="form-select chzn-select" />
                                    <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlRole"
                                        CssClass="text-danger small" Display="Dynamic" ValidationGroup="UserForm"
                                        InitialValue="0" ErrorMessage="Role is required." />
                                </div>
                                <div class="col-md-6">
                                    <label class="form-label">Employee Code</label>
                         <%--           <asp:DropDownList ID="ddlEmpCode" runat="server" CssClass="form-select chzn-select" />
                                    <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlEmpCode"
                                        CssClass="text-danger small" Display="Dynamic" ValidationGroup="UserForm"
                                        InitialValue="0" ErrorMessage="Emp Code is required." />--%>
                                    <asp:TextBox ID="txtEmployeeId" runat="server" CssClass="form-control" />
                                </div>
                                <div class="col-md-6 d-flex align-items-end gap-4">
                                    <div class="form-check">
                                        <asp:CheckBox ID="chkIsSuperAdmin" runat="server" CssClass="form-check-input" />
                                        <label class="form-check-label">Super Admin</label>
                                    </div>
                                    <div class="form-check">
                                        <asp:CheckBox ID="chkIsPrincipal" runat="server" CssClass="form-check-input" />
                                        <label class="form-check-label">Is Principal</label>
                                    </div>
                                </div>
                            </div>
                        </div>

                    </div>

                    <div class="col-lg-4">

                        <!-- Photo -->
                        <div class="card form-section text-center">
                            <h6 class="text-start">Profile Photo</h6>
                            <asp:Image ID="imgAvatarPreview" runat="server" CssClass="avatar-preview mb-2" />
                            <asp:FileUpload ID="fuProfilePhoto" runat="server" CssClass="form-control form-control-sm" />
                            <small class="text-muted d-block mt-1">JPG or PNG, under 2MB</small>
                        </div>

                        <!-- Status -->
                        <div class="card form-section">
                            <h6>Status</h6>
                            <asp:DropDownList ID="ddlStatus" runat="server" CssClass="form-select chzn-select">
                                <asp:ListItem Text="Active" Value="1" />
                                <asp:ListItem Text="Inactive" Value="0" />
                            </asp:DropDownList>
                        </div>

                    </div>
                </div>

                <div class="d-flex justify-content-end gap-2 mt-2 mb-4">
                    <asp:LinkButton ID="btnCancel" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnBack_Click" CausesValidation="false">
                    Cancel
                    </asp:LinkButton>
                    <asp:LinkButton ID="btnSave" runat="server" CssClass="btn btn-primary" OnClick="btnSave_Click"
                        ValidationGroup="UserForm" OnClientClick="this.disabled=true; disableFormSubmitVisual();">
                    <i class="fa-solid fa-floppy-disk me-1"></i> Save User
                    </asp:LinkButton>
                </div>

            </ContentTemplate>

            <Triggers>
                <asp:PostBackTrigger ControlID="btnSave" />
            </Triggers>
        </asp:UpdatePanel>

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

        function disableFormSubmitVisual() {
            toastr.info('Saving user...');
        }
    </script>

</asp:Content>
