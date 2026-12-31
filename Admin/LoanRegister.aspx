<%@ Page Title="Loan Register" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="LoanRegister.aspx.cs" Inherits="Admin_LoanRegister" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/2.1.4/toastr.min.css" />
    <script src="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/2.1.4/toastr.min.js"></script>

    <style>
        .form-section { border-radius: 0.75rem; border: 1px solid #eef0f2; padding: 1.25rem; margin-bottom: 1rem; }
        .form-section h6 { font-weight: 700; margin-bottom: 1rem; color: #344054; }
        .form-section .sub { font-size: 12px; font-weight: 700; color: #52667d; text-transform: uppercase; margin: 6px 0 2px; }
        .required-mark { color: #d33; }
        .lr-filters { background: #f6f8fb; border: 1px solid #e3e8ef; border-radius: 8px; padding: 10px 12px; margin-bottom: 12px; }
        .lr-filters label { font-size: 12px; font-weight: 600; color: #52667d; margin-bottom: 2px; }
        .lr-totals { display: flex; flex-wrap: wrap; gap: 8px; margin-bottom: 10px; }
        .lr-totals .t { background: #fff; border: 1px solid #e3e8ef; border-radius: 8px; padding: 6px 12px; }
        .lr-totals .t small { display: block; font-size: 11px; color: #6c757d; }
        .lr-totals .t b { font-size: 15px; }
        .lr-grid td.num { text-align: right; white-space: nowrap; }
        .lr-grid .who small { display: block; color: #6c757d; font-size: 11px; }
        .badge {font-size:11px!important}
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="container-fluid py-3">

    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h4 class="mb-0">Loan Register</h4>
            <small class="text-muted">Every loan (members, students, staff): issue, recovery, guarantors</small>
        </div>
        <div class="d-flex gap-2">
            <asp:HyperLink ID="hlBackToDashboard" runat="server" NavigateUrl="~/Admin/Dashboard.aspx" CssClass="btn btn-outline-secondary btn-sm" ToolTip="Back to Dashboard">
                <i class="fa-solid fa-arrow-left"></i> Dashboard
            </asp:HyperLink>
            <a href="LoanReports.aspx" class="btn btn-outline-secondary btn-sm"><i class="fa-solid fa-chart-column me-1"></i> Loan Reports</a>
        </div>
    </div>

    <asp:UpdatePanel ID="upContent" runat="server">
        <ContentTemplate>

            <asp:Panel ID="pnlList" runat="server">
                <div class="lr-filters">
                    <div class="row g-2 align-items-end">
                        <div class="col-6 col-md-2">
                            <label>Category</label>
                            <asp:DropDownList ID="ddlFilterCategory" runat="server" CssClass="chzn-select" data-chosen-width="100%" AutoPostBack="true" OnSelectedIndexChanged="Filter_Changed" />
                        </div>
                        <div class="col-6 col-md-2">
                            <label>Status</label>
                            <asp:DropDownList ID="ddlFilterStatus" runat="server" CssClass="chzn-select" data-chosen-width="100%" AutoPostBack="true" OnSelectedIndexChanged="Filter_Changed">
                                <asp:ListItem Text="All" Value="" />
                                <asp:ListItem Text="Running" Value="Running" />
                                <asp:ListItem Text="Cleared" Value="Cleared" />
                                <asp:ListItem Text="Not paid" Value="Not paid" />
                            </asp:DropDownList>
                        </div>
                        <div class="col-12 col-md-3">
                            <label>Search (name, membership #, guarantor)</label>
                            <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control" autocomplete="off" />
                        </div>
                        <div class="col-12 col-md-5 d-flex gap-2">
                            <asp:LinkButton ID="btnSearch" runat="server" CssClass="btn btn-primary btn-sm" OnClick="Filter_Changed">
                                <i class="fa-solid fa-magnifying-glass me-1"></i> Show</asp:LinkButton>
                            <asp:LinkButton ID="btnAddNew" runat="server" CssClass="btn btn-success btn-sm" OnClick="btnAddNew_Click" CausesValidation="false">
                                <i class="fa-solid fa-plus me-1"></i> New Loan</asp:LinkButton>
                        </div>
                    </div>
                </div>

                <div class="lr-totals">
                    <div class="t"><small>Loans</small><b><asp:Literal ID="litCount" runat="server" /></b></div>
                    <div class="t"><small>Loan paid</small><b><asp:Literal ID="litPaid" runat="server" /></b></div>
                    <div class="t"><small>Received</small><b><asp:Literal ID="litReceived" runat="server" /></b></div>
                    <div class="t"><small>Balance</small><b><asp:Literal ID="litBalance" runat="server" /></b></div>
                </div>

                <div class="table-responsive">
                    <asp:GridView ID="gvLoans" runat="server"
                        CssClass="table table-hover table-bordered align-middle lr-grid mc-cards"
                        AutoGenerateColumns="false"
                        DataKeyNames="LoanApprovalID"
                        OnRowCommand="gvLoans_RowCommand"
                        OnRowDataBound="gvLoans_RowDataBound"
                        EmptyDataText="No loans found."
                        GridLines="None">
                        <Columns>
                            <asp:BoundField DataField="LoanSerialNo" HeaderText="S #" />
                            <asp:TemplateField HeaderText="Borrower">
                                <ItemTemplate>
                                    <div class="who"><%# HttpUtility.HtmlEncode(Eval("Borrower")) %>
                                        <small><%# HttpUtility.HtmlEncode(Who(Container.DataItem)) %></small></div>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="LoanCategory" HeaderText="Category" />
                            <asp:BoundField DataField="LoanForName" HeaderText="Loan For" />
                            <asp:TemplateField HeaderText="Account">
                                <ItemTemplate><%# AccountCell(Eval("LoanApprovalID")) %></ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="Paid" HeaderText="Paid" DataFormatString="{0:N0}" ItemStyle-CssClass="num" />
                            <asp:BoundField DataField="Received" HeaderText="Received" DataFormatString="{0:N0}" ItemStyle-CssClass="num" />
                            <asp:BoundField DataField="Balance" HeaderText="Balance" DataFormatString="{0:N0}" ItemStyle-CssClass="num" />
                            <asp:BoundField DataField="LastReceived" HeaderText="Last Rcvd" DataFormatString="{0:MMM-yyyy}" />
                            <asp:TemplateField HeaderText="Status">
                                <ItemTemplate>
                                    <span class='badge <%# StatusCss(Eval("LoanStatus")) %>'><%# Eval("LoanStatus") %></span>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:TemplateField HeaderText="Actions">
                                <ItemTemplate>
                                    <div class="btn-group btn-group-sm">
                                        <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline-primary" ToolTip="Edit"
                                            CommandName="EditLoan" CommandArgument='<%# Eval("LoanApprovalID") %>'><i class="fa-solid fa-pen"></i></asp:LinkButton>
                                        <button type="button" class="btn btn-outline-secondary" title="Documents" data-loandoc data-lid='<%# Eval("LoanApprovalID") %>'
                                            data-title='<%# HttpUtility.HtmlAttributeEncode("S # " + Eval("LoanSerialNo") + " - " + Eval("Borrower")) %>'><i class="fa-solid fa-paperclip"></i></button>
                                        <a class="btn btn-outline-info" title="Payment / Recovery"
                                            href='<%# "MemberLoanPaymentManage.aspx?lid=" + Eval("LoanApprovalID") + "&id=" + Eval("MemberID") + "&from=reg" %>'><i class="fa-solid fa-money-bill-transfer"></i></a>
                                        <a class="btn btn-outline-secondary" title="Loan detail report"
                                            href='<%# "LoanReports.aspx?r=detail&lid=" + Eval("LoanApprovalID") %>'><i class="fa-solid fa-file-lines"></i></a>
                                        <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger" ToolTip="Delete (only a loan without payments)"
                                            CommandName="DeleteLoan" CommandArgument='<%# Eval("LoanApprovalID") %>'
                                            OnClientClick="return confirm('Delete this loan? It moves to the Recycle Bin, where a super user can restore it.');"><i class="fa-solid fa-trash"></i></asp:LinkButton>
                                    </div>
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>
            </asp:Panel>

            <asp:Panel ID="pnlForm" runat="server" Visible="false" CssClass="card form-section">
                <h6><asp:Literal ID="litFormTitle" runat="server" Text="New Loan" /></h6>
                <asp:HiddenField ID="hdnLoanId" runat="server" />

                <div class="sub">Borrower</div>
                <div class="row g-3">
                    <div class="col-md-4">
                        <label class="form-label">Borrower is <span class="required-mark">*</span></label>
                        <asp:RadioButtonList ID="rblType" runat="server" RepeatDirection="Horizontal" CssClass="d-block" RepeatLayout="Flow"
                            AutoPostBack="true" OnSelectedIndexChanged="rblType_SelectedIndexChanged">
                            <asp:ListItem Text="&nbsp;Member&nbsp;&nbsp;" Value="Member" Selected="True" />
                            <asp:ListItem Text="&nbsp;Staff&nbsp;&nbsp;" Value="Staff" />
                            <asp:ListItem Text="&nbsp;Other" Value="Other" />
                        </asp:RadioButtonList>
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Category <span class="required-mark">*</span></label>
                        <asp:DropDownList ID="ddlCategory" runat="server" CssClass="form-select chzn-select" />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Serial No (empty = next)</label>
                        <asp:TextBox ID="txtSerial" runat="server" CssClass="form-control num-int" />
                    </div>

                    <asp:PlaceHolder ID="phMember" runat="server">
                        <div class="col-md-6">
                            <label class="form-label">Member <span class="required-mark">*</span></label>
                            <asp:DropDownList ID="ddlMember" runat="server" CssClass="form-select chzn-select" AutoPostBack="true" OnSelectedIndexChanged="ddlMember_SelectedIndexChanged" />
                        </div>
                        <div class="col-md-6">
                            <label class="form-label">Child (student, if the loan is for a child)</label>
                            <asp:DropDownList ID="ddlChild" runat="server" CssClass="form-select chzn-select" />
                        </div>
                    </asp:PlaceHolder>

                    <asp:PlaceHolder ID="phStaff" runat="server" Visible="false">
                        <div class="col-md-6">
                            <label class="form-label">Staff (Employee list; leave empty and type the name if not listed)</label>
                            <asp:DropDownList ID="ddlStaff" runat="server" CssClass="form-select chzn-select" />
                        </div>
                    </asp:PlaceHolder>

                    <div class="col-md-4">
                        <label class="form-label">Borrower / student name <asp:Literal ID="litNameHint" runat="server" Text="(optional for a member)" /></label>
                        <asp:TextBox ID="txtBorrowerName" runat="server" CssClass="form-control " MaxLength="200" />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Father's / husband name</label>
                        <asp:TextBox ID="txtBorrowerFather" runat="server" CssClass="form-control " MaxLength="200" />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Contact #</label>
                        <asp:TextBox ID="txtBorrowerContact" runat="server" CssClass="form-control" MaxLength="200" />
                    </div>
                </div>

                <div class="sub mt-3">Loan</div>
                <div class="row g-3">
                    <div class="col-md-4">
                        <label class="form-label">Loan For <span class="required-mark">*</span></label>
                        <asp:DropDownList ID="ddlLoanFor" runat="server" CssClass="form-select chzn-select" />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Request Date</label>
                        <asp:TextBox ID="txtRequestDate" runat="server" CssClass="form-control calendar"  />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Approved On</label>
                        <asp:TextBox ID="txtApprovedOn" runat="server" CssClass="form-control calendar" />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Request Amount</label>
                        <asp:TextBox ID="txtRequestAmount" runat="server" CssClass="form-control num-input" />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Approved Amount <span class="required-mark">*</span></label>
                        <asp:TextBox ID="txtApprovedAmount" runat="server" CssClass="form-control num-input" />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Previous loan (settled earlier)</label>
                        <asp:TextBox ID="txtPrevious" runat="server" CssClass="form-control num-input" />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Recovery Start</label>
                        <asp:TextBox ID="txtRecoveryStart" runat="server" CssClass="form-control calendar"  />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Instalment Plan</label>
                        <asp:DropDownList ID="ddlInstalmentPlan" runat="server" CssClass="form-select chzn-select">
                            <asp:ListItem Text="Select" Value="" />
                            <asp:ListItem Text="Monthly" Value="0" />
                            <asp:ListItem Text="Every Three Months" Value="1" />
                            <asp:ListItem Text="Half Yearly" Value="2" />
                            <asp:ListItem Text="Yearly" Value="3" />
                        </asp:DropDownList>
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Instalment Amount</label>
                        <asp:TextBox ID="txtInstalmentAmt" runat="server" CssClass="form-control num-int" />
                    </div>
                </div>

                <div class="sub mt-3">Accounts</div>
                <div class="row g-3">
                    <div class="col-md-6">
                        <label class="form-label">Receivable account (Chart of Account)</label>
                        <asp:DropDownList ID="ddlAccount" runat="server" CssClass="form-select chzn-select" />
                        <small class="text-muted"><asp:Literal ID="litAccountHint" runat="server" /></small>
                    </div>
                </div>

                <div class="sub mt-3">Guarantors</div>
                <div class="row g-3">
                    <div class="col-md-5">
                        <label class="form-label">1st Guarantor</label>
                        <asp:TextBox ID="txtG1Name" runat="server" CssClass="form-control" MaxLength="200" />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Contact #</label>
                        <asp:TextBox ID="txtG1Contact" runat="server" CssClass="form-control" MaxLength="200" />
                    </div>
                    <div class="col-md-3">
                        <label class="form-label">Guarantee amount</label>
                        <asp:TextBox ID="txtG1Amount" runat="server" CssClass="form-control num-input" />
                    </div>
                    <div class="col-md-5">
                        <label class="form-label">2nd Guarantor</label>
                        <asp:TextBox ID="txtG2Name" runat="server" CssClass="form-control" MaxLength="200" />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Contact #</label>
                        <asp:TextBox ID="txtG2Contact" runat="server" CssClass="form-control" MaxLength="200" />
                    </div>
                    <div class="col-md-3">
                        <label class="form-label">Guarantee amount</label>
                        <asp:TextBox ID="txtG2Amount" runat="server" CssClass="form-control num-input" />
                    </div>
                </div>

                <div class="sub mt-3">Status</div>
                <div class="row g-3">
                    <div class="col-md-4">
                        <label class="form-label">Current status (Studying, Completed &amp; Working ...)</label>
                        <asp:TextBox ID="txtCurrentStatus" runat="server" CssClass="form-control" MaxLength="100" />
                    </div>
                    <div class="col-md-2">
                        <label class="form-label">Bond Paper</label>
                        <asp:DropDownList ID="ddlBond" runat="server" CssClass="form-select chzn-select">
                            <asp:ListItem Text="" Value="" />
                            <asp:ListItem Text="Yes" Value="Yes" />
                            <asp:ListItem Text="No" Value="No" />
                        </asp:DropDownList>
                    </div>
                    <div class="col-md-2">
                        <label class="form-label">Adv. Cheques</label>
                        <asp:DropDownList ID="ddlAdvChq" runat="server" CssClass="form-select chzn-select">
                            <asp:ListItem Text="" Value="" />
                            <asp:ListItem Text="Yes" Value="Yes" />
                            <asp:ListItem Text="No" Value="No" />
                        </asp:DropDownList>
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Remarks</label>
                        <asp:TextBox ID="txtRemarks" runat="server" CssClass="form-control" MaxLength="500" />
                    </div>
                </div>

                <div class="d-flex justify-content-end gap-2 mt-3">
                    <asp:LinkButton ID="btnFormCancel" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnFormCancel_Click" CausesValidation="false">
                        Cancel</asp:LinkButton>
                    <asp:LinkButton ID="btnSave" runat="server" CssClass="btn btn-primary" OnClick="btnSave_Click" CausesValidation="false">
                        <i class="fa-solid fa-floppy-disk me-1"></i> Save</asp:LinkButton>
                </div>
            </asp:Panel>

        </ContentTemplate>
    </asp:UpdatePanel>
</div>
<script src="<%= ResolveUrl("~/js/loan-docs.js") %>"></script>
</asp:Content>
