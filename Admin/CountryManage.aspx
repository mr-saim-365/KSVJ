<%@ Page Title="Add/Edit Country" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="CountryManage.aspx.cs" Inherits="CountryManage" %>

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

    <div class="d-flex justify-content-between align-items-center mb-3" style="max-width:560px;margin:0 auto;">
        <h5 class="mb-0">
            <asp:Literal ID="litPageTitle" runat="server" Text="Add Country" />
        </h5>
        <asp:LinkButton ID="btnBack" runat="server" CssClass="btn btn-outline-secondary btn-sm" OnClick="btnBack_Click" CausesValidation="false">
            <i class="fa-solid fa-arrow-left me-1"></i> Back to List
        </asp:LinkButton>
    </div>

    <div class="card form-card">
        <asp:UpdatePanel ID="upForm" runat="server">
            <ContentTemplate>
                <asp:HiddenField ID="hdnCountryId" runat="server" />

                <div class="mb-3">
                    <label class="form-label">Country Name <span class="text-danger">*</span></label>
                    <asp:TextBox ID="txtCountryName" runat="server" CssClass="form-control" />
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtCountryName"
                        CssClass="text-danger small" Display="Dynamic" ValidationGroup="CountryForm"
                        ErrorMessage="Country name is required." />
                </div>

                <div class="mb-3">
                    <label class="form-label">Country Code <span class="text-danger">*</span></label>
                    <asp:TextBox ID="txtCountryCode" runat="server" CssClass="form-control" MaxLength="10" />
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtCountryCode"
                        CssClass="text-danger small" Display="Dynamic" ValidationGroup="CountryForm"
                        ErrorMessage="Country code is required." />
                </div>

                <div class="mb-3">
                    <label class="form-label">Currency</label>
                    <asp:DropDownList ID="ddlCurrency" runat="server" CssClass="form-select" />
                </div>

                <div class="d-flex justify-content-end gap-2 mt-3">
                    <asp:LinkButton ID="btnCancel" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnBack_Click" CausesValidation="false">
                        Cancel
                    </asp:LinkButton>
                    <asp:LinkButton ID="btnSave" runat="server" CssClass="btn btn-primary" OnClick="btnSave_Click"
                        ValidationGroup="CountryForm" OnClientClick="this.disabled=true; toastr.info('Saving country...');">
                        <i class="fa-solid fa-floppy-disk me-1"></i> Save Country
                    </asp:LinkButton>
                </div>
            </ContentTemplate>
        </asp:UpdatePanel>
    </div>
</div>
</asp:Content>
