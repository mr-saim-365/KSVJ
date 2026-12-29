<%@ Page Title="Education Loan Approval" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberLoanApprovalEducationManage.aspx.cs" Inherits="MemberLoanApprovalEducationManage" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.css" />
    <script src="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.js"></script>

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

        .required-mark {
            color: #d33;
        }

        .member-context .form-label {
            font-size: 0.8rem;
            color: #6c757d;
            margin-bottom: 0;
        }

        .member-context .value {
            font-weight: 600;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="container-fluid py-3">

    <div class="d-flex justify-content-between align-items-center mb-3">
        <div>
            <h4 class="mb-0">Education Loan Approvals</h4>
            <small class="text-muted">Payment and recovery tracking is managed on a separate page</small>
        </div>
        <asp:LinkButton ID="btnBack" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnBack_Click" CausesValidation="false">
            <i class="fa-solid fa-arrow-left me-1"></i> Back to Member
        </asp:LinkButton>
    </div>

    <div class="card form-section member-context">
        <div class="row g-3">
            <div class="col-md-4">
                <div class="form-label">Membership #</div>
                <div class="value"><asp:Literal ID="litMembershipNo" runat="server" /></div>
            </div>
            <div class="col-md-4">
                <div class="form-label">Name</div>
                <div class="value"><asp:Literal ID="litMemberName" runat="server" /></div>
            </div>
            <div class="col-md-4">
                <div class="form-label">Family</div>
                <div class="value"><asp:Literal ID="litFamilyName" runat="server" /></div>
            </div>
        </div>
    </div>

    <asp:UpdatePanel ID="upContent" runat="server">
        <ContentTemplate>

            <div class="d-flex justify-content-between align-items-center mb-2">
                <h6 class="mb-0">Education Loan Approvals</h6>
                <asp:LinkButton ID="btnAddNew" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnAddNew_Click" CausesValidation="false">
                    <i class="fa-solid fa-plus me-1"></i> Add New
                </asp:LinkButton>
            </div>

            <div class="table-responsive mb-3">
                <asp:GridView ID="gvLoanDetail" runat="server"
                    CssClass="table table-hover align-middle"
                    AutoGenerateColumns="false"
                    DataKeyNames="LoanApprovalID"
                    OnRowCommand="gvLoanDetail_RowCommand"
                    OnRowDataBound="gvLoanDetail_RowDataBound"
                    EmptyDataText="No education loan approvals found."
                    GridLines="None">
                    <Columns>
                        <asp:BoundField DataField="EducationTitle" HeaderText="Education Title" />
                        <asp:BoundField DataField="ApprovedBy" HeaderText="Approved By" />
                        <asp:BoundField DataField="ApprovedOn" HeaderText="Approved On" DataFormatString="{0:dd-MMM-yyyy}" />
                        <asp:BoundField DataField="ChildName" HeaderText="Child" />
                        <asp:BoundField DataField="RequestAmount" HeaderText="Requested" ItemStyle-HorizontalAlign="Right" DataFormatString="{0:n2}" />
                        <asp:BoundField DataField="ApprovedAmount" HeaderText="Approved" ItemStyle-HorizontalAlign="Right" DataFormatString="{0:n2}" />
                        <asp:BoundField DataField="InstalmentPlan" HeaderText="Plan" />
                        <asp:BoundField DataField="InstalmentAmt" HeaderText="Instalment" ItemStyle-HorizontalAlign="Right" DataFormatString="{0:n2}" />
                        <asp:BoundField DataField="AmtPaid" HeaderText="Paid" ItemStyle-HorizontalAlign="Right" DataFormatString="{0:n2}" />
                        <asp:BoundField DataField="AmtReceived" HeaderText="Received" ItemStyle-HorizontalAlign="Right" DataFormatString="{0:n2}" />
                        <asp:BoundField DataField="AmtBalance" HeaderText="Balance" ItemStyle-HorizontalAlign="Right" DataFormatString="{0:n2}" />

                        <asp:TemplateField HeaderText="Actions">
                            <ItemTemplate>
                                <div class="btn-group btn-group-sm">
                                    <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline-primary"
                                        CommandName="EditLoan" CommandArgument='<%# Eval("LoanApprovalID") %>' ToolTip="Edit">
                                        <i class="fa-solid fa-pen"></i>
                                    </asp:LinkButton>
                                    <asp:LinkButton ID="btnPayment" runat="server" CssClass="btn btn-outline-info" ToolTip="Payment/Recovery"
                                        CommandName="OpenPayment" CommandArgument='<%# Eval("LoanApprovalID") %>'>
                                        <i class="fa-solid fa-money-bill-transfer"></i>
                                    </asp:LinkButton>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>

            <asp:Panel ID="pnlLoanForm" runat="server" Visible="false" CssClass="card form-section">
                <h6><asp:Literal ID="litFormTitle" runat="server" Text="Add Education Loan Approval" /></h6>
                <asp:HiddenField ID="hdnLoanId" runat="server" />

                <div class="row g-3">
                    <div class="col-md-6">
                        <label class="form-label">Education Title <span class="required-mark">*</span></label>
                        <asp:TextBox ID="txtEducationTitle" runat="server" CssClass="form-control" placeholder="e.g. BS Computer Science" />
                    </div>
                    <div class="col-md-6">
                        <label class="form-label">Education Center / Institute Name</label>
                        <asp:TextBox ID="txtEducationCenterName" runat="server" CssClass="form-control" />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Education Duration</label>
                        <asp:TextBox ID="txtEducationDuration" runat="server" CssClass="form-control" placeholder="e.g. 4 Years" />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Loan For <span class="required-mark">*</span></label>
                        <asp:DropDownList ID="ddlLoanFor" runat="server" CssClass="form-select chzn-select" />
                    </div>

                    <div class="col-md-4">
                        <label class="form-label">Request Date</label>
                        <asp:TextBox ID="txtRequestDate" runat="server" CssClass="form-control calendar" />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Approved On</label>
                        <asp:TextBox ID="txtApprovalDate" runat="server" CssClass="form-control calendar" />
                    </div>

                    <div class="col-md-6">
                        <label class="form-label">Loan Approved By <span class="required-mark">*</span></label>
                        <asp:DropDownList ID="ddlLoanApprovedBy" runat="server" CssClass="form-select chzn-select" />
                    </div>
                    <div class="col-md-6">
                        <label class="form-label">Child (if applicable)</label>
                        <asp:DropDownList ID="ddlChild" runat="server" CssClass="form-select chzn-select" />
                    </div>

                    <div class="col-md-6">
                        <label class="form-label">1st Guarantor</label>
                        <asp:DropDownList ID="ddlFirstGuarantor" runat="server" CssClass="form-select chzn-select" />
                    </div>
                    <div class="col-md-6">
                        <label class="form-label">2nd Guarantor</label>
                        <asp:DropDownList ID="ddlSecondGuarantor" runat="server" CssClass="form-select chzn-select" />
                    </div>

                    <div class="col-md-6">
                        <label class="form-label">Request Amount <span class="required-mark">*</span></label>
                        <asp:TextBox ID="txtRequestAmount" runat="server" CssClass="form-control" />
                    </div>
                    <div class="col-md-6">
                        <label class="form-label">Approved Amount <span class="required-mark">*</span></label>
                        <asp:TextBox ID="txtLoanAmount" runat="server" CssClass="form-control" />
                    </div>

                    <div class="col-md-4">
                        <label class="form-label">Recovery Start Date <span class="required-mark">*</span></label>
                        <asp:TextBox ID="txtSDate" runat="server" CssClass="form-control calendar"  />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Instalment Plan <span class="required-mark">*</span></label>
                        <asp:DropDownList ID="ddlInstalmentPlan" runat="server" CssClass="form-select chzn-select">
                            <asp:ListItem Text="Select" Value="" Selected="True" />
                            <asp:ListItem Text="Monthly" Value="0" />
                            <asp:ListItem Text="Every Three Months" Value="1" />
                            <asp:ListItem Text="Half Yearly" Value="2" />
                            <asp:ListItem Text="Yearly" Value="3" />
                        </asp:DropDownList>
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Instalment Amount <span class="required-mark">*</span></label>
                        <asp:TextBox ID="txtInstalmentAmt" runat="server" CssClass="form-control" />
                    </div>
                </div>

                <div class="d-flex justify-content-end gap-2 mt-3">
                    <asp:LinkButton ID="btnFormCancel" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnFormCancel_Click" CausesValidation="false">
                        Cancel
                    </asp:LinkButton>
                    <asp:LinkButton ID="btnSave" runat="server" CssClass="btn btn-primary" OnClick="btnSave_Click" CausesValidation="false">
                        <i class="fa-solid fa-lock me-1"></i> Save &amp; Lock
                    </asp:LinkButton>
                </div>
            </asp:Panel>

        </ContentTemplate>
    </asp:UpdatePanel>
</div>
</asp:Content>
