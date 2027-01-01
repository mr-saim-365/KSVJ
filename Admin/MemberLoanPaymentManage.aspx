<%@ Page Title="Loan Payment/Recovery" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberLoanPaymentManage.aspx.cs" Inherits="MemberLoanPaymentManage" %>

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
            <h4 class="mb-0">Loan Payment / Recovery</h4>
            <small class="text-muted">Record loan disbursements (Payment) and repayments (Receipt)</small>
        </div>
        <asp:LinkButton ID="btnBack" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnBack_Click" CausesValidation="false">
            <i class="fa-solid fa-arrow-left me-1"></i> Back
        </asp:LinkButton>
    </div>

    <div class="card form-section member-context">
        <div class="row g-3">
            <div class="col-md-3">
                <div class="form-label">Membership #</div>
                <div class="value"><asp:Literal ID="litMembershipNo" runat="server" /></div>
            </div>
            <div class="col-md-3">
                <div class="form-label">Name</div>
                <div class="value"><asp:Literal ID="litMemberName" runat="server" /></div>
            </div>
            <div class="col-md-3">
                <div class="form-label">Loan For</div>
                <div class="value"><asp:Literal ID="litLoanFor" runat="server" /></div>
            </div>
            <div class="col-md-3">
                <div class="form-label">Approved Amount</div>
                <div class="value"><asp:Literal ID="litApprovedAmount" runat="server" /></div>
            </div>
            <div class="col-md-3">
                <div class="form-label">Instalment Plan</div>
                <div class="value"><asp:Literal ID="litInstalmentPlan" runat="server" /></div>
            </div>
            <div class="col-md-3">
                <div class="form-label">Instalment Amount</div>
                <div class="value"><asp:Literal ID="litInstalmentAmt" runat="server" /></div>
            </div>
            <div class="col-md-3">
                <div class="form-label">Total Paid</div>
                <div class="value"><asp:Literal ID="litTotalPaid" runat="server" /></div>
            </div>
            <div class="col-md-3">
                <div class="form-label">Total Received</div>
                <div class="value"><asp:Literal ID="litTotalReceived" runat="server" /></div>
            </div>
        </div>
    </div>

    <asp:UpdatePanel ID="upContent" runat="server">
        <ContentTemplate>

            <asp:Literal ID="litPosting" runat="server" />

            <div class="d-flex justify-content-between align-items-center mb-2">
                <h6 class="mb-0">Payment / Recovery History</h6>
                <div class="d-flex gap-2">
                    <button type="button" class="btn btn-outline-secondary btn-sm" data-loandoc data-lid="<%: Request.QueryString["lid"] %>" data-title="Loan documents"><i class="fa-solid fa-paperclip me-1"></i> Loan Documents</button>
                    <asp:LinkButton ID="btnAddPayment" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnAddPayment_Click" CausesValidation="false">
                        <i class="fa-solid fa-plus me-1"></i> Record Payment
                    </asp:LinkButton>
                    <asp:LinkButton ID="btnAddReceipt" runat="server" CssClass="btn btn-outline-primary btn-sm" OnClick="btnAddReceipt_Click" CausesValidation="false">
                        <i class="fa-solid fa-plus me-1"></i> Record Receipt
                    </asp:LinkButton>
                </div>
            </div>

            <div class="table-responsive mb-3">
                <asp:GridView ID="gvPaymentDetail" runat="server"
                    CssClass="table table-hover table-bordered align-middle"
                    AutoGenerateColumns="false"
                    DataKeyNames="LoanPaymentID"
                    OnRowCommand="gvPaymentDetail_RowCommand"
                    OnRowDataBound="gvPaymentDetail_RowDataBound"
                    EmptyDataText="No payment/recovery records found."
                    GridLines="None">
                    <Columns>
                        <asp:BoundField DataField="TransDate" HeaderText="Date" DataFormatString="{0:dd-MMM-yyyy}" />
                        <asp:BoundField DataField="ChequeNo" HeaderText="Cheque No" />
                        <asp:BoundField DataField="ChequeDate" HeaderText="Cheque Date" DataFormatString="{0:dd-MMM-yyyy}" />
                        <asp:BoundField DataField="Debit" HeaderText="Received" ItemStyle-HorizontalAlign="Right" DataFormatString="{0:n2}" />
                        <asp:BoundField DataField="Credit" HeaderText="Paid" ItemStyle-HorizontalAlign="Right" DataFormatString="{0:n2}" />
                        <asp:BoundField DataField="RunningTotal" HeaderText="Balance" ItemStyle-HorizontalAlign="Right" DataFormatString="{0:n2}" />
                        <asp:TemplateField HeaderText="Voucher"><ItemTemplate><%# VoucherCell(Eval("LoanPaymentID")) %></ItemTemplate></asp:TemplateField>

                        <asp:TemplateField HeaderText="Actions">
                            <ItemTemplate>
                                <div class="btn-group btn-group-sm">
                                    <button type="button" class="btn btn-outline-secondary" title="Documents of this line" data-loandoc data-lid='<%# HttpUtility.HtmlAttributeEncode(Request.QueryString["lid"]) %>'
                                        data-pid='<%# Eval("LoanPaymentID") %>' data-title='<%# Eval("TransDate", "{0:dd-MMM-yyyy}") %>'><i class="fa-solid fa-paperclip"></i></button>
                                    <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline-primary"
                                        CommandName="EditPayment" CommandArgument='<%# Eval("LoanPaymentID") %>' ToolTip="Edit">
                                        <i class="fa-solid fa-pen"></i>
                                    </asp:LinkButton>
                                    <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger"
                                        CommandName="DeletePayment" CommandArgument='<%# Eval("LoanPaymentID") %>'
                                        OnClientClick="return ShowConfirm(this,'Delete Record?','The entry moves to the Recycle Bin. Its voucher is removed from the accounts.','warning','Delete','#d33');" ToolTip="Delete">
                                        <i class="fa-solid fa-trash"></i>
                                    </asp:LinkButton>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>

            <asp:Panel ID="pnlPaymentForm" runat="server" Visible="false" CssClass="card form-section">
                <h6><asp:Literal ID="litFormTitle" runat="server" Text="Record Payment" /></h6>
                <asp:HiddenField ID="hdnPaymentId" runat="server" />
                <asp:HiddenField ID="hdnIsReceipt" runat="server" Value="false" />

                <div class="row g-3">
                    <div class="col-md-4">
                        <label class="form-label">Date <span class="required-mark">*</span></label>
                        <asp:TextBox ID="txtPaymentDate" runat="server" CssClass="form-control calendar" />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Cheque No</label>
                        <asp:TextBox ID="txtChequeNo" runat="server" CssClass="form-control" />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Cheque Date</label>
                        <asp:TextBox ID="txtChequeDate" runat="server" CssClass="form-control calendar"  />
                    </div>

                    <div class="col-md-4">
                        <label class="form-label">Made by <span class="required-mark">*</span></label>
                        <asp:DropDownList ID="ddlKind" runat="server" CssClass="form-select chzn-select" AutoPostBack="true" OnSelectedIndexChanged="ddlKind_SelectedIndexChanged">
                            <asp:ListItem Text="Cash / Bank" Value="0" Selected="True" />
                            <asp:ListItem Text="Adjustment (no cash)" Value="1" />
                        </asp:DropDownList>
                    </div>
                    <div class="col-md-8">
                        <label class="form-label"><asp:Literal ID="litContraLabel" runat="server" /> <span class="required-mark">*</span></label>
                        <asp:DropDownList ID="ddlContra" runat="server" CssClass="form-select chzn-select" />
                    </div>

                    <div class="col-md-6">
                        <label class="form-label">Paying (loan disbursement) <span class="required-mark">*</span></label>
                        <asp:TextBox ID="txtCredit" runat="server" CssClass="form-control" />
                    </div>
                    <div class="col-md-6">
                        <label class="form-label">Receiving (repayment) <span class="required-mark">*</span></label>
                        <asp:TextBox ID="txtDebit" runat="server" CssClass="form-control" />
                    </div>

                    <div class="col-12">
                        <label class="form-label">Note (if any)</label>
                        <asp:TextBox ID="txtNarration" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" />
                    </div>
                </div>

                <div class="form-check mt-3">
                    <asp:CheckBox ID="chkEmail" runat="server" Checked="true" />
                    <label class="form-check-label" for="<%= chkEmail.ClientID %>">Email the borrower
                        <small class="text-muted"><asp:Literal ID="litEmailTo" runat="server" /></small></label>
                </div>

                <div class="d-flex justify-content-end gap-2 mt-3">
                    <asp:LinkButton ID="btnFormCancel" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnFormCancel_Click" CausesValidation="false">
                        Cancel
                    </asp:LinkButton>
                    <asp:LinkButton ID="btnSave" runat="server" CssClass="btn btn-primary" OnClick="btnSave_Click" CausesValidation="false" OnClientClick="if (this.dataset.busy) return false; this.dataset.busy = '1'; this.classList.add('disabled');">
                        <i class="fa-solid fa-lock me-1"></i> Save &amp; Lock
                    </asp:LinkButton>
                </div>
            </asp:Panel>

        </ContentTemplate>
    </asp:UpdatePanel>
</div>
<script src="<%= ResolveUrl("~/js/loan-docs.js") %>"></script>
</asp:Content>
