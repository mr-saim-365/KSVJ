<%@ Page Title="Add/Edit Department" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="CompanyDepartmentsManage.aspx.cs" Inherits="CompanyDepartmentsManage" %>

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
                <asp:Literal ID="litPageTitle" runat="server" Text="Add Department" />
            </h5>
            <asp:LinkButton ID="btnBack" runat="server" CssClass="btn btn-outline-secondary btn-sm" OnClick="btnBack_Click" CausesValidation="false">
            <i class="fa-solid fa-arrow-left me-1"></i> Back to List
            </asp:LinkButton>
        </div>

        <div class="card form-card">
            <asp:UpdatePanel ID="upForm" runat="server">
                <ContentTemplate>
                    <asp:HiddenField ID="hdnDepartmentId" runat="server" />

                    <div class="row g-3">

                        <div class="col-md-6">

                            <label class="form-label">Branch <span class="required-mark">*</span></label>

                            <asp:DropDownList ID="ddlBranch" runat="server" CssClass="form-select chzn-select" />
                            <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlBranch"
                                CssClass="text-danger small" Display="Dynamic" ValidationGroup="DeptForm"
                                InitialValue="0" ErrorMessage="Branch is required." />
                        </div>

                        <div class="col-md-6">
                            <label class="form-label">Department Name <span class="text-danger">*</span></label>
                            <asp:TextBox ID="txtName" runat="server" CssClass="form-control" MaxLength="100" />
                            <asp:RequiredFieldValidator runat="server" ControlToValidate="txtName"
                                CssClass="text-danger small" Display="Dynamic" ValidationGroup="DeptForm"
                                ErrorMessage="Department name is required." />


                        </div>


                        <div class="col-md-4">
                            <label class="form-label">Code</label>
                            <asp:TextBox ID="txtCode" runat="server" CssClass="form-control" MaxLength="10" />
                        </div>



                        <div class="col-md-6">

                            <label class="form-label">Approval Steps <span class="text-danger">*</span></label>
                            <asp:TextBox ID="txtApprovalSteps" runat="server" CssClass="form-control" Text="1" />
                            <small class="text-muted d-block">How many approvers a document from this department needs.</small>
                            <asp:RequiredFieldValidator runat="server" ControlToValidate="txtApprovalSteps"
                                CssClass="text-danger small" Display="Dynamic" ValidationGroup="DeptForm"
                                ErrorMessage="Approval steps is required." />
                            <asp:RangeValidator runat="server" ControlToValidate="txtApprovalSteps"
                                CssClass="text-danger small" Display="Dynamic" ValidationGroup="DeptForm"
                                Type="Integer" MinimumValue="1" MaximumValue="2147483647"
                                ErrorMessage="Approval steps must be a number of 1 or more." />
                        </div>


                        <div class="col-md-6 d-flex align-items-end">
                            <div class="form-check">
                                <asp:CheckBox ID="chkIsActive" runat="server" CssClass="form-check-input" Checked="true" />
                                <label class="form-check-label">Active</label>
                            </div>
                        </div>
                    </div>

                    <div class="d-flex justify-content-end gap-2 mt-3">
                        <asp:LinkButton ID="btnCancel" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnBack_Click" CausesValidation="false">
                        Cancel
                        </asp:LinkButton>
                        <asp:LinkButton ID="btnSave" runat="server" CssClass="btn btn-primary" OnClick="btnSave_Click"
                            ValidationGroup="DeptForm" OnClientClick="this.disabled=true; toastr.info('Saving department...');">
                        <i class="fa-solid fa-floppy-disk me-1"></i> Save Department
                        </asp:LinkButton>
                    </div>
                </ContentTemplate>
            </asp:UpdatePanel>
        </div>
    </div>
</asp:Content>
