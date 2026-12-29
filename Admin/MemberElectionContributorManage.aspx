<%@ Page Title="Add/Edit Contributor" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberElectionContributorManage.aspx.cs" Inherits="MemberElectionContributorManage" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.css" />
    <script src="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.js"></script>

    <style>
        .form-card {
            max-width: 720px;
            margin: 0 auto;
            border-radius: 0.75rem;
            border: 1px solid #eef0f2;
            padding: 1.5rem;
        }

        .required-mark {
            color: #d33;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="container-fluid py-4">

    <div class="d-flex justify-content-between align-items-center mb-3" style="max-width:720px;margin:0 auto;">
        <h5 class="mb-0">
            <asp:Literal ID="litPageTitle" runat="server" Text="Add Contributor" />
        </h5>
        <asp:LinkButton ID="btnBack" runat="server" CssClass="btn btn-outline-secondary btn-sm" OnClick="btnBack_Click" CausesValidation="false">
            <i class="fa-solid fa-arrow-left me-1"></i> Back to List
        </asp:LinkButton>
    </div>

    <div class="card form-card">
        <asp:UpdatePanel ID="upForm" runat="server">
            <ContentTemplate>
                <asp:HiddenField ID="hdnContributorId" runat="server" />

                <div class="row g-3">
                    <div class="col-md-4">
                        <label class="form-label">Filing Date <span class="required-mark">*</span></label>
                        <asp:TextBox ID="txtFilingDate" runat="server" CssClass="form-control calendar" />
                        <asp:RequiredFieldValidator runat="server" ControlToValidate="txtFilingDate"
                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="ContributorForm"
                            ErrorMessage="Filing date is required." />
                    </div>
                    <div class="col-md-8">
                        <label class="form-label">Election Year <span class="required-mark">*</span></label>
                        <asp:DropDownList ID="ddlElectionYear" runat="server" CssClass="form-select chzn-select"
                            AutoPostBack="true" OnSelectedIndexChanged="ddlElectionYear_SelectedIndexChanged" />
                        <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlElectionYear"
                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="ContributorForm"
                            InitialValue="0" ErrorMessage="Election Year is required." />
                    </div>

                    <div class="col-md-6">
                        <label class="form-label">Nominee For <span class="required-mark">*</span></label>
                        <asp:DropDownList ID="ddlNomineeFor" runat="server" CssClass="form-select chzn-select" />
                        <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlNomineeFor"
                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="ContributorForm"
                            InitialValue="0" ErrorMessage="Nominee For is required." />
                    </div>
                    <div class="col-md-6">
                        <label class="form-label">Member Name <span class="required-mark">*</span></label>
                        <asp:DropDownList ID="ddlMemberName" runat="server" CssClass="form-select chzn-select" />
                        <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlMemberName"
                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="ContributorForm"
                            InitialValue="0" ErrorMessage="Member Name is required." />
                    </div>

                    <div class="col-md-6">
                        <label class="form-label">Proposed By <span class="required-mark">*</span></label>
                        <asp:DropDownList ID="ddlPurposeBy" runat="server" CssClass="form-select chzn-select" />
                        <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlPurposeBy"
                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="ContributorForm"
                            InitialValue="0" ErrorMessage="Proposed By is required." />
                    </div>
                    <div class="col-md-6">
                        <label class="form-label">Second By <span class="required-mark">*</span></label>
                        <asp:DropDownList ID="ddlSecondBy" runat="server" CssClass="form-select chzn-select" />
                        <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlSecondBy"
                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="ContributorForm"
                            InitialValue="0" ErrorMessage="Second By is required." />
                    </div>

                    <div class="col-md-4">
                        <label class="form-label">Status</label>
                        <asp:DropDownList ID="ddlStatus" runat="server" CssClass="form-select js-status">
                            <asp:ListItem Text="Contesting" Value="0" Selected="True" />
                            <asp:ListItem Text="Unopposed" Value="1" />
                            <asp:ListItem Text="Withdrawn" Value="W" />
                        </asp:DropDownList>
                    </div>
                    <div class="col-md-4 js-withdraw">
                        <label class="form-label">Withdraw Date <span class="required-mark">*</span></label>
                        <asp:TextBox ID="txtWithDrawDate" runat="server" CssClass="form-control calendar" />
                    </div>
                    <div class="col-md-4 js-withdraw">
                        <label class="form-label">Withdraw Reason</label>
                        <asp:TextBox ID="txtWithdrawReason" runat="server" CssClass="form-control" />
                    </div>
                </div>

                <div class="d-flex justify-content-end gap-2 mt-3">
                    <asp:LinkButton ID="btnCancel" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnBack_Click" CausesValidation="false">
                        Cancel
                    </asp:LinkButton>
                    <asp:LinkButton ID="btnSave" runat="server" CssClass="btn btn-primary" OnClick="btnSave_Click"
                        ValidationGroup="ContributorForm" OnClientClick="this.disabled=true; toastr.info('Saving contributor...');">
                        <i class="fa-solid fa-floppy-disk me-1"></i> Save Contributor
                    </asp:LinkButton>
                </div>
            </ContentTemplate>
            <Triggers>
                <asp:PostBackTrigger ControlID="btnSave" />
                <asp:PostBackTrigger ControlID="btnCancel" />
            </Triggers>
        </asp:UpdatePanel>
    </div>
</div>

<script>
    // the withdraw date and reason are asked only for a withdrawn contributor
    Sys.Application.add_load(function () {
        var status = document.querySelector('.js-status');
        if (!status) return;
        function show() {
            Array.prototype.forEach.call(document.querySelectorAll('.js-withdraw'), function (box) {
                box.style.display = status.value === 'W' ? '' : 'none';
            });
        }
        status.onchange = show;
        show();
    });
</script>
</asp:Content>
