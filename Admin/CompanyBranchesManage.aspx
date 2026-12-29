<%@ Page Title="Add/Edit Branch" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="CompanyBranchesManage.aspx.cs" Inherits="CompanyBranchesManage" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">

    <style>
        .form-card {
            max-width: 560px;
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

        <div class="d-flex justify-content-between align-items-center mb-3" style="max-width: 560px; margin: 0 auto;">
            <h5 class="mb-0">
                <asp:Literal ID="litPageTitle" runat="server" Text="Add Branch" />
            </h5>
            <asp:LinkButton ID="btnBack" runat="server" CssClass="btn btn-outline-secondary btn-sm" OnClick="btnBack_Click" CausesValidation="false">
            <i class="fa-solid fa-arrow-left me-1"></i> Back to List
            </asp:LinkButton>
        </div>

        <div class="card form-card">
            <asp:UpdatePanel ID="upForm" runat="server">
                <ContentTemplate>
                    <asp:HiddenField ID="hdnBranchId" runat="server" />

                    <div class="row g-3">
                        <div class="col-md-12">
                            <label class="form-label">Branch Name <span class="text-danger">*</span></label>
                            <asp:TextBox ID="txtName" runat="server" CssClass="form-control" MaxLength="100" />
                            <asp:RequiredFieldValidator runat="server" ControlToValidate="txtName"
                                CssClass="text-danger small" Display="Dynamic" ValidationGroup="BranchForm"
                                ErrorMessage="Branch name is required." />


                        </div>
                        <div class="col-md-12">

                            <label class="form-label">Address <span class="required-mark">*</span></label>

                            <asp:TextBox ID="txtAddress" runat="server" CssClass="form-control" TextMode="MultiLine" Height="60px"></asp:TextBox>
                            <asp:RequiredFieldValidator runat="server" ControlToValidate="txtAddress"
                                CssClass="text-danger small" Display="Dynamic" ValidationGroup="BranchForm"
                                ErrorMessage="Branch Adress is required." />
                        </div>




                        <div class="col-md-6">

                            <label class="form-label">Email</label>
                            <asp:TextBox ID="txtEmail" runat="server" CssClass="form-control" />

                        </div>

                        <div class="col-md-6">
                            <label class="form-label">Country</label>
                            <asp:DropDownList ID="ddlCountry" runat="server" CssClass="form-select chzn-select" AutoPostBack="true" OnSelectedIndexChanged="ddlCountry_SelectedIndexChanged" />
                        </div>

                        <div class="col-md-6">

                            <label class="form-label">City</label>
                            <asp:DropDownList ID="ddlCity" runat="server" CssClass="form-select chzn-select" />

                        </div>

                        <div class="col-md-6">
                            <label class="form-label">Currency Code</label>
                            <asp:DropDownList ID="ddlCurrencyCode" runat="server" CssClass="form-select chzn-select" />
                        </div>

                        <div class="col-md-6">

                            <label class="form-label">Post Code</label>
                            <asp:TextBox ID="txtPostCode" runat="server" CssClass="form-control" />

                        </div>

                        <div class="col-md-6">
                            <label class="form-label">Phone</label>
                            <asp:TextBox ID="txtPhone" runat="server" CssClass="form-control" />
                        </div>
                    </div>

                    <div class="d-flex justify-content-end gap-2 mt-3">
                        <asp:LinkButton ID="btnCancel" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnBack_Click" CausesValidation="false">
                        Cancel
                        </asp:LinkButton>
                        <asp:LinkButton ID="btnSave" runat="server" CssClass="btn btn-primary" OnClick="btnSave_Click"
                            ValidationGroup="BranchForm" OnClientClick="this.disabled=true; toastr.info('Saving branch...');">
                        <i class="fa-solid fa-floppy-disk me-1"></i> Save Branch
                        </asp:LinkButton>
                    </div>
                </ContentTemplate>
            </asp:UpdatePanel>
        </div>
    </div>
</asp:Content>
