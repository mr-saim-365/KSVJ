<%@ Page Title="Add/Edit City" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="CityManage.aspx.cs" Inherits="CityManage" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">

    <style>
        .form-card {
            max-width: 520px;
            margin: 0 auto;
            border-radius: 0.75rem;
            border: 1px solid #eef0f2;
            padding: 1.5rem;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="container-fluid py-4">

    <div class="d-flex justify-content-between align-items-center mb-3" style="max-width:520px;margin:0 auto;">
        <h5 class="mb-0">
            <asp:Literal ID="litPageTitle" runat="server" Text="Add City" />
        </h5>
        <asp:LinkButton ID="btnBack" runat="server" CssClass="btn btn-outline-secondary btn-sm" OnClick="btnBack_Click" CausesValidation="false">
            <i class="fa-solid fa-arrow-left me-1"></i> Back to List
        </asp:LinkButton>
    </div>

    <div class="card form-card">
        <asp:UpdatePanel ID="upForm" runat="server">
            <ContentTemplate>
                <asp:HiddenField ID="hdnCityId" runat="server" />

                <div class="mb-3">
                    <label class="form-label">Country <span class="text-danger">*</span></label>
                    <asp:DropDownList ID="ddlCountry" runat="server" CssClass="form-select" />
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlCountry"
                        CssClass="text-danger small" Display="Dynamic" ValidationGroup="CityForm"
                        InitialValue="0" ErrorMessage="Country is required." />
                </div>

                <div class="mb-3">
                    <label class="form-label">City Name <span class="text-danger">*</span></label>
                    <asp:TextBox ID="txtCityName" runat="server" CssClass="form-control" />
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtCityName"
                        CssClass="text-danger small" Display="Dynamic" ValidationGroup="CityForm"
                        ErrorMessage="City name is required." />
                </div>

                <div class="mb-3">
                    <label class="form-label">City Code <span class="text-danger">*</span></label>
                    <asp:TextBox ID="txtCityCode" runat="server" CssClass="form-control" MaxLength="3" />
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtCityCode"
                        CssClass="text-danger small" Display="Dynamic" ValidationGroup="CityForm"
                        ErrorMessage="City code is required." />
                </div>

                <div class="d-flex justify-content-end gap-2 mt-3">
                    <asp:LinkButton ID="btnCancel" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnBack_Click" CausesValidation="false">
                        Cancel
                    </asp:LinkButton>
                    <asp:LinkButton ID="btnSave" runat="server" CssClass="btn btn-primary" OnClick="btnSave_Click"
                        ValidationGroup="CityForm" OnClientClick="this.disabled=true; toastr.info('Saving city...');">
                        <i class="fa-solid fa-floppy-disk me-1"></i> Save City
                    </asp:LinkButton>
                </div>
            </ContentTemplate>
        </asp:UpdatePanel>
    </div>
</div>
</asp:Content>
