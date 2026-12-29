<%@ Page Title="Outside Borrower Loan" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="OutsideLoan.aspx.cs" Inherits="Admin_OutsideLoan" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.css" />
    <script src="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.js"></script>
    <style>
        .ol-card { background: #fff; border: 1px solid #e3e8ef; border-radius: 12px; padding: 18px 20px; margin-bottom: 14px; box-shadow: 0 4px 14px rgba(13,31,60,.06); }
        .ol-head { font-size: 12px; font-weight: 700; letter-spacing: .08em; text-transform: uppercase; color: #0d1f3c; border-bottom: 2px solid #0d1f3c; padding-bottom: 6px; margin: 4px 0 12px; }
        .ol-card label { font-size: 12px; font-weight: 600; color: #52667d; margin-bottom: 2px; }
        .req { color: #d33; }
        .ol-grid td.num { text-align: right; white-space: nowrap; }
        .ol-grid small { display: block; color: #6c757d; font-size: 11px; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="container-fluid py-3">
    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h4 class="mb-0">Outside Borrower Loan</h4>
            <small class="text-muted">A loan to a person who is not a member or a daughter of the Jamat</small>
        </div>
        <div class="d-flex gap-2">
            <a href="LoanRegister.aspx" class="btn btn-outline-secondary btn-sm"><i class="fa-solid fa-list me-1"></i> Loan Register</a>
            <asp:LinkButton ID="btnNew" runat="server" CssClass="btn btn-success btn-sm" OnClick="btnNew_Click" CausesValidation="false"><i class="fa-solid fa-plus me-1"></i> New Borrower Loan</asp:LinkButton>
        </div>
    </div>

    <asp:Panel ID="pnlForm" runat="server" Visible="false" CssClass="ol-card" DefaultButton="btnSave">
        <h5 class="mb-3"><asp:Literal ID="litTitle" runat="server" /></h5>
        <asp:HiddenField ID="hdnId" runat="server" />

        <div class="ol-head">Borrower</div>
        <div class="row g-3 mb-3">
            <div class="col-md-4"><label>Full name <span class="req">*</span></label><asp:TextBox ID="txtName" runat="server" CssClass="form-control" MaxLength="200" /></div>
            <div class="col-md-4"><label>Father's / husband name</label><asp:TextBox ID="txtFather" runat="server" CssClass="form-control" MaxLength="200" /></div>
            <div class="col-md-4"><label>CNIC <span class="req">*</span></label><asp:TextBox ID="txtCnic" runat="server" CssClass="form-control" MaxLength="15" placeholder="42101-1234567-1" /></div>
            <div class="col-md-4"><label>Mobile <span class="req">*</span></label><asp:TextBox ID="txtContact" runat="server" CssClass="form-control" MaxLength="200" /></div>
            <div class="col-md-4"><label>Email (loan entries are emailed here)</label><asp:TextBox ID="txtEmail" runat="server" CssClass="form-control" MaxLength="150" /></div>
            <div class="col-md-4"><label>Address</label><asp:TextBox ID="txtAddress" runat="server" CssClass="form-control" MaxLength="300" /></div>
        </div>

        <div class="ol-head">Loan</div>
        <div class="row g-3 mb-3">
            <div class="col-md-3"><label>Category <span class="req">*</span></label><asp:DropDownList ID="ddlCategory" runat="server" CssClass="form-select" /></div>
            <div class="col-md-3"><label>Loan for <span class="req">*</span></label><asp:DropDownList ID="ddlLoanFor" runat="server" CssClass="form-select" /></div>
            <div class="col-md-3"><label>Approved on</label><asp:TextBox ID="txtApprovedOn" runat="server" CssClass="form-control" TextMode="Date" /></div>
            <div class="col-md-3"><label>Approved amount <span class="req">*</span></label><asp:TextBox ID="txtAmount" runat="server" CssClass="form-control" /></div>
            <div class="col-md-3"><label>Recovery starts</label><asp:TextBox ID="txtRecovery" runat="server" CssClass="form-control" TextMode="Date" /></div>
            <div class="col-md-3"><label>Instalment plan</label>
                <asp:DropDownList ID="ddlPlan" runat="server" CssClass="form-select">
                    <asp:ListItem Text="Select" Value="" />
                    <asp:ListItem Text="Monthly" Value="0" />
                    <asp:ListItem Text="Every Three Months" Value="1" />
                    <asp:ListItem Text="Half Yearly" Value="2" />
                    <asp:ListItem Text="Yearly" Value="3" />
                </asp:DropDownList></div>
            <div class="col-md-3"><label>Instalment amount</label><asp:TextBox ID="txtInstalment" runat="server" CssClass="form-control" /></div>
            <div class="col-md-3"><label>Remarks</label><asp:TextBox ID="txtRemarks" runat="server" CssClass="form-control" MaxLength="500" /></div>
        </div>

        <div class="ol-head">Guarantors and security</div>
        <div class="row g-3">
            <div class="col-md-5"><label>1st guarantor <span class="req">*</span></label><asp:TextBox ID="txtG1Name" runat="server" CssClass="form-control" MaxLength="200" /></div>
            <div class="col-md-4"><label>Contact # <span class="req">*</span></label><asp:TextBox ID="txtG1Contact" runat="server" CssClass="form-control" MaxLength="200" /></div>
            <div class="col-md-3"><label>Guarantee amount</label><asp:TextBox ID="txtG1Amount" runat="server" CssClass="form-control" /></div>
            <div class="col-md-5"><label>2nd guarantor</label><asp:TextBox ID="txtG2Name" runat="server" CssClass="form-control" MaxLength="200" /></div>
            <div class="col-md-4"><label>Contact #</label><asp:TextBox ID="txtG2Contact" runat="server" CssClass="form-control" MaxLength="200" /></div>
            <div class="col-md-3"><label>Guarantee amount</label><asp:TextBox ID="txtG2Amount" runat="server" CssClass="form-control" /></div>
            <div class="col-md-3"><label>Bond paper</label><asp:DropDownList ID="ddlBond" runat="server" CssClass="form-select"><asp:ListItem Value="" Text="" /><asp:ListItem>Yes</asp:ListItem><asp:ListItem>No</asp:ListItem></asp:DropDownList></div>
            <div class="col-md-3"><label>Advance cheques</label><asp:DropDownList ID="ddlCheques" runat="server" CssClass="form-select"><asp:ListItem Value="" Text="" /><asp:ListItem>Yes</asp:ListItem><asp:ListItem>No</asp:ListItem></asp:DropDownList></div>
        </div>

        <div class="d-flex justify-content-end gap-2 mt-3">
            <asp:LinkButton ID="btnCancel" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnCancel_Click" CausesValidation="false">Cancel</asp:LinkButton>
            <asp:LinkButton ID="btnSave" runat="server" CssClass="btn btn-primary" OnClick="btnSave_Click" CausesValidation="false"><i class="fa-solid fa-floppy-disk me-1"></i> Save</asp:LinkButton>
        </div>
    </asp:Panel>

    <asp:Panel ID="pnlList" runat="server" CssClass="ol-card">
        <div class="table-responsive">
            <asp:GridView ID="gvLoans" runat="server" CssClass="table table-hover align-middle ol-grid" AutoGenerateColumns="false"
                OnRowCommand="gvLoans_RowCommand" GridLines="None" EmptyDataText="No outside borrower loans yet.">
                <Columns>
                    <asp:BoundField DataField="LoanSerialNo" HeaderText="S #" />
                    <asp:TemplateField HeaderText="Borrower">
                        <ItemTemplate><%# HttpUtility.HtmlEncode(Eval("Borrower")) %><small><%# HttpUtility.HtmlEncode(Eval("Contact")) %></small></ItemTemplate>
                    </asp:TemplateField>
                    <asp:BoundField DataField="LoanCategory" HeaderText="Category" />
                    <asp:BoundField DataField="LoanForName" HeaderText="Loan For" />
                    <asp:BoundField DataField="ApprovedAmount" HeaderText="Approved" DataFormatString="{0:N0}" ItemStyle-CssClass="num" />
                    <asp:BoundField DataField="Paid" HeaderText="Paid" DataFormatString="{0:N0}" ItemStyle-CssClass="num" />
                    <asp:BoundField DataField="Received" HeaderText="Received" DataFormatString="{0:N0}" ItemStyle-CssClass="num" />
                    <asp:BoundField DataField="Balance" HeaderText="Balance" DataFormatString="{0:N0}" ItemStyle-CssClass="num" />
                    <asp:BoundField DataField="LoanStatus" HeaderText="Status" />
                    <asp:TemplateField HeaderText="Actions">
                        <ItemTemplate>
                            <div class="btn-group btn-group-sm">
                                <asp:LinkButton runat="server" CssClass="btn btn-outline-primary" ToolTip="Edit" CommandName="EditLoan" CommandArgument='<%# Eval("LoanApprovalID") %>'><i class="fa-solid fa-pen"></i></asp:LinkButton>
                                <button type="button" class="btn btn-outline-secondary" title="Documents (CNIC, bond paper, forms)" data-loandoc data-lid='<%# Eval("LoanApprovalID") %>'
                                    data-title='<%# HttpUtility.HtmlAttributeEncode("S # " + Eval("LoanSerialNo") + " - " + Eval("Borrower")) %>'><i class="fa-solid fa-paperclip"></i></button>
                                <a class="btn btn-outline-info" title="Payment / Recovery" href='<%# "MemberLoanPaymentManage.aspx?lid=" + Eval("LoanApprovalID") + "&from=reg" %>'><i class="fa-solid fa-money-bill-transfer"></i></a>
                                <a class="btn btn-outline-secondary" title="Loan detail report" href='<%# "LoanReports.aspx?r=detail&lid=" + Eval("LoanApprovalID") %>'><i class="fa-solid fa-file-lines"></i></a>
                            </div>
                        </ItemTemplate>
                    </asp:TemplateField>
                </Columns>
            </asp:GridView>
        </div>
    </asp:Panel>
</div>
<script src="<%= ResolveUrl("~/js/loan-docs.js") %>"></script>
</asp:Content>
