<%@ Page Title="Add/Edit Company" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="CompanyManage.aspx.cs" Inherits="CompanyManage" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">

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

        .logo-preview {
            width: 110px;
            height: 110px;
            object-fit: contain;
            background: #fff;
            border: 1px solid #ddd;
            border-radius: 0.5rem;
            padding: 4px;
        }

        .required-mark {
            color: #d33;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="container-fluid py-3">

    <div class="d-flex justify-content-between align-items-center mb-3">
        <div>
            <h4 class="mb-0">
                <asp:Literal ID="litPageTitle" runat="server" Text="Add Company" />
            </h4>
            <small class="text-muted">Company profile, contact details, and branding</small>
        </div>
        <asp:LinkButton ID="btnBack" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnBack_Click" CausesValidation="false">
            <i class="fa-solid fa-arrow-left me-1"></i> Back to List
        </asp:LinkButton>
    </div>

    <asp:UpdatePanel ID="upForm" runat="server">
        <ContentTemplate>
            <asp:HiddenField ID="hdnCompanyId" runat="server" />

            <div class="row">
                <div class="col-lg-8">

                    <div class="card form-section">
                        <h6>Company Details</h6>
                        <div class="row g-3">
                            <div class="col-md-8">
                                <label class="form-label">Company Name <span class="required-mark">*</span></label>
                                <asp:TextBox ID="txtCompanyName" runat="server" CssClass="form-control" />
                                <asp:RequiredFieldValidator runat="server" ControlToValidate="txtCompanyName"
                                    CssClass="text-danger small" Display="Dynamic" ValidationGroup="CompanyForm"
                                    ErrorMessage="Company name is required." />
                            </div>
                            <div class="col-md-4">
                                <label class="form-label">Company Code <span class="required-mark">*</span></label>
                                <asp:TextBox ID="txtCompanyCode" runat="server" CssClass="form-control" />
                                <asp:RequiredFieldValidator runat="server" ControlToValidate="txtCompanyCode"
                                    CssClass="text-danger small" Display="Dynamic" ValidationGroup="CompanyForm"
                                    ErrorMessage="Company code is required." />
                            </div>

                            <div class="col-12">
                                <label class="form-label">Address</label>
                                <asp:TextBox ID="txtAddress" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" />
                            </div>

                            <div class="col-md-4">
                                <label class="form-label">City</label>
                                <asp:TextBox ID="txtCity" runat="server" CssClass="form-control" />
                            </div>
                            <div class="col-md-4">
                                <label class="form-label">Post Code</label>
                                <asp:TextBox ID="txtPostCode" runat="server" CssClass="form-control" />
                            </div>
                            <div class="col-md-4">
                                <label class="form-label">Country <span class="required-mark">*</span></label>
                                <asp:DropDownList ID="ddlCountry" runat="server" CssClass="form-select chzn-select" />
                                <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlCountry"
                                    CssClass="text-danger small" Display="Dynamic" ValidationGroup="CompanyForm"
                                    InitialValue="0" ErrorMessage="Country is required." />
                            </div>

                            <div class="col-md-4">
                                <label class="form-label">Local Currency <span class="required-mark">*</span></label>
                                <asp:DropDownList ID="ddlCurrency" runat="server" CssClass="form-select chzn-select" />
                                <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlCurrency"
                                    CssClass="text-danger small" Display="Dynamic" ValidationGroup="CompanyForm"
                                    InitialValue="0" ErrorMessage="Local currency is required." />
                            </div>
                        </div>
                    </div>

                    <div class="card form-section">
                        <h6>Contact</h6>
                        <div class="row g-3">
                            <div class="col-md-4">
                                <label class="form-label">Email</label>
                                <asp:TextBox ID="txtEmail" runat="server" CssClass="form-control" TextMode="Email" />
                            </div>
                            <div class="col-md-4">
                                <label class="form-label">Phone</label>
                                <asp:TextBox ID="txtPhone" runat="server" CssClass="form-control" />
                            </div>
                            <div class="col-md-4">
                                <label class="form-label">Mobile</label>
                                <asp:TextBox ID="txtMobile" runat="server" CssClass="form-control" />
                            </div>
                            <div class="col-md-4">
                                <label class="form-label">Fax</label>
                                <asp:TextBox ID="txtFax" runat="server" CssClass="form-control" />
                            </div>
                        </div>
                    </div>

                    <div class="card form-section">
                        <h6>Tax Registration</h6>
                        <div class="row g-3">
                            <div class="col-md-6">
                                <label class="form-label">NTN</label>
                                <asp:TextBox ID="txtNTN" runat="server" CssClass="form-control" />
                            </div>
                            <div class="col-md-6">
                                <label class="form-label">Sales Tax #</label>
                                <asp:TextBox ID="txtSTRN" runat="server" CssClass="form-control" />
                            </div>
                        </div>
                    </div>

                </div>

                <div class="col-lg-4">
                    <div class="card form-section text-center">
                        <h6 class="text-start">Company Logo</h6>
                        <asp:Image ID="imgLogo" runat="server" CssClass="logo-preview mb-2" Visible="false" />
                        <asp:FileUpload ID="fuLogo" runat="server" CssClass="form-control form-control-sm" />
                        <small class="text-muted d-block mt-1">JPG, PNG or GIF, max 2MB</small>

                        <asp:Panel ID="pnlRemoveLogo" runat="server" CssClass="mt-2" Visible="false">
                            <div class="form-check">
                                <asp:CheckBox ID="chkRemoveLogo" runat="server" CssClass="form-check-input" />
                                <label class="form-check-label">Remove current logo</label>
                            </div>
                        </asp:Panel>
                    </div>
                </div>
            </div>

            <div class="d-flex justify-content-end gap-2 mt-2 mb-4">
                <asp:LinkButton ID="btnCancel" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnBack_Click" CausesValidation="false">
                    Cancel
                </asp:LinkButton>
                <asp:LinkButton ID="btnSave" runat="server" CssClass="btn btn-primary" OnClick="btnSave_Click"
                    ValidationGroup="CompanyForm" OnClientClick="this.disabled=true; toastr.info('Saving company...');">
                    <i class="fa-solid fa-floppy-disk me-1"></i> Save Company
                </asp:LinkButton>
            </div>

        </ContentTemplate>
        <Triggers>
            <asp:PostBackTrigger ControlID="btnSave" />
        </Triggers>
    </asp:UpdatePanel>
</div>
</asp:Content>
