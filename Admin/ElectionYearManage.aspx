<%@ Page Title="Add/Edit ElectionYear" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="ElectionYearManage.aspx.cs" Inherits="ElectionYearManage" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">

    <style>
        .form-card {
            max-width: 560px;
            margin: 0 auto;
            border-radius: 0.75rem;
            border: 1px solid #eef0f2;
            padding: 1.5rem;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-4">

        <div class="d-flex justify-content-between align-items-center mb-3" style="max-width: 560px; margin: 0 auto;">
            <h5 class="mb-0">
                <asp:Literal ID="litPageTitle" runat="server" Text="Add Election Year" />
            </h5>
            <asp:LinkButton ID="btnBack" runat="server" CssClass="btn btn-outline-secondary btn-sm" OnClick="btnBack_Click" CausesValidation="false">
            <i class="fa-solid fa-arrow-left me-1"></i> Back to List
        </asp:LinkButton>
        </div>

        <div class="card form-card">
            <asp:UpdatePanel ID="upForm" runat="server">
                <ContentTemplate>
                    <asp:HiddenField ID="hdnElectionYearId" runat="server" />

                    <div class="mb-3">
                        <label class="form-label">Election Year <span class="text-danger">*</span></label>
                        <asp:TextBox ID="txtElectionYear" runat="server" CssClass="form-control" />
                        <asp:RequiredFieldValidator runat="server" ControlToValidate="txtElectionYear"
                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="ElectionForm"
                            ErrorMessage="Election Year is required." />
                    </div>

                    <div class="mb-3">
                        <label class="form-label">Election Date <span class="text-danger">*</span></label>
                        <asp:TextBox ID="txtElectionDate" runat="server" CssClass="form-control calendar" />
                        <asp:RequiredFieldValidator runat="server" ControlToValidate="txtElectionDate"
                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="ElectionForm"
                            ErrorMessage="Election Date is required." />
                    </div>

                    <div class="mb-3">
                        <label class="form-label">Start Date <span class="text-danger">*</span></label>
                        <asp:TextBox ID="txtStartDate" runat="server" CssClass="form-control calendar" />
                        <asp:RequiredFieldValidator runat="server" ControlToValidate="txtStartDate"
                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="ElectionForm"
                            ErrorMessage="Start Date is required." />
                    </div>

                    <div class="mb-3">
                        <label class="form-label">End Date <span class="text-muted small">(leave empty while the year is running)</span></label>
                        <asp:TextBox ID="txtEndDate" runat="server" CssClass="form-control calendar" />
                    </div>

                    <div class="mb-3">
                        <label class="form-label">Status</label>
                        <asp:DropDownList ID="ddlStatus" runat="server" CssClass="form-select chzn-select">
                            <asp:ListItem Text="Open" Value="0" Selected="True" />
                            <asp:ListItem Text="Closed" Value="1" />
                        </asp:DropDownList>
                        <div class="form-text">Once a year is saved as Closed, it cannot be opened or changed again.</div>
                    </div>

                    <div class="d-flex justify-content-end gap-2 mt-3">
                        <asp:LinkButton ID="btnCancel" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnBack_Click" CausesValidation="false">
                        Cancel
                    </asp:LinkButton>
                        <asp:LinkButton ID="btnSave" runat="server" CssClass="btn btn-primary" OnClick="btnSave_Click"
                            ValidationGroup="ElectionForm" OnClientClick="this.disabled=true; toastr.info('Saving Year...');">
                        <i class="fa-solid fa-floppy-disk me-1"></i> Save Election Year
                    </asp:LinkButton>
                    </div>
                </ContentTemplate>
            </asp:UpdatePanel>
        </div>
    </div>
</asp:Content>
