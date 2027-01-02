<%@ Page Title="Print Cheque" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="ChequePrint.aspx.cs" Inherits="Admin_ChequePrint" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .cp-box { background: #fff; border-radius: .75rem; border: 1px solid #eef0f2; padding: 16px; margin-bottom: 1rem; box-shadow: 0 4px 6px -1px rgba(0,0,0,.08); }
        .cp-box label.cp-l { font-size: 12px; font-weight: 600; color: #52667d; margin-bottom: 2px; display: block; }
        .cp-v { font-weight: 600; font-size: 15px; }
        .cp-box th { white-space: nowrap; font-size: .8rem; color: #6c757d; }
        .cp-box td { font-size: 13px; }
        #cpFrame { width: 100%; height: 480px; border: 1px solid #e3e8ef; border-radius: 8px; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-2">
        <div class="d-flex justify-content-between align-items-start flex-wrap gap-2 mb-3">
            <div>
                <h4 class="mb-0">Print Cheque</h4>
                <small class="text-muted"><asp:Literal ID="litVoucher" runat="server" /></small>
            </div>
            <a id="lnkBack" runat="server" class="btn btn-outline-secondary btn-sm"><i class="fa-solid fa-arrow-left me-1"></i> Back to voucher</a>
        </div>

        <asp:Literal ID="litMsg" runat="server" EnableViewState="false" />

        <asp:Panel ID="pnlPdf" runat="server" Visible="false" CssClass="cp-box">
            <div class="alert alert-info py-2">
                <b>The cheque is ready.</b> Put cheque <b><asp:Literal ID="litReadyNo" runat="server" /></b> in the printer, press print below,
                and choose <b>Actual size</b> or <b>Scale 100%</b>. Never use "Fit to page".
            </div>
            <iframe id="cpFrame" title="Cheque PDF" src="ChequeFile.ashx?t=<%= HttpUtility.UrlEncode(PdfToken) %>"></iframe>
            <a class="btn btn-outline-primary btn-sm mt-2" target="_blank" href="ChequeFile.ashx?t=<%= HttpUtility.UrlEncode(PdfToken) %>"><i class="fa-solid fa-up-right-from-square me-1"></i> Open in a new tab</a>
        </asp:Panel>

        <asp:Panel ID="pnlForm" runat="server" CssClass="cp-box">
            <div class="row g-3">
                <div class="col-12 col-md-3">
                    <label class="cp-l">Cheque number</label>
                    <asp:DropDownList ID="ddlCheque" runat="server" CssClass="form-select" AutoPostBack="true" OnSelectedIndexChanged="ddlCheque_Changed" />
                </div>
                <div class="col-6 col-md-2">
                    <label class="cp-l">Cheque date</label>
                    <div class="cp-v"><asp:Literal ID="litDate" runat="server" /></div>
                    <small class="text-muted"><asp:Literal ID="litDateNote" runat="server" /></small>
                </div>
                <div class="col-6 col-md-2">
                    <label class="cp-l">Amount</label>
                    <div class="cp-v">Rs. <asp:Literal ID="litAmount" runat="server" /></div>
                    <small class="text-muted"><asp:Literal ID="litLines" runat="server" /></small>
                </div>
                <div class="col-12 col-md-5">
                    <label class="cp-l">Amount in words</label>
                    <div class="cp-v"><asp:Literal ID="litWords" runat="server" /></div>
                </div>
                <div class="col-12 col-md-5">
                    <label class="cp-l">Payee name (as it must be on the cheque) <span class="text-danger">*</span></label>
                    <asp:TextBox ID="txtPayee" runat="server" ClientIDMode="Static" CssClass="form-control TextBox" MaxLength="120" list="cpPayees" />
                    <datalist id="cpPayees"><asp:Literal ID="litPayees" runat="server" /></datalist>
                </div>
                <div class="col-12 col-md-4">
                    <label class="cp-l">Printer</label>
                    <asp:DropDownList ID="ddlPrinter" runat="server" CssClass="form-select" />
                </div>
                <div class="col-12 col-md-3 d-flex align-items-end">
                    <asp:CheckBox ID="chkCrossed" runat="server" Checked="true" Text="&nbsp;A/C Payee Only" />
                </div>
                <asp:Panel ID="pnlReason" runat="server" Visible="false" CssClass="col-12">
                    <div class="alert alert-warning mb-0">
                        <b>This cheque number was already printed.</b> Print it again only if the first print was spoiled or did not come out.
                        <label class="cp-l mt-2">Reason for printing again <span class="text-danger">*</span></label>
                        <asp:TextBox ID="txtReason" runat="server" ClientIDMode="Static" CssClass="form-control TextBox" MaxLength="300" />
                    </div>
                </asp:Panel>
                <div class="col-12">
                    <asp:LinkButton ID="btnPrint" runat="server" CssClass="btn btn-primary" OnClick="btnPrint_Click" OnClientClick="return cpGo(this);">
                        <i class="fa-solid fa-money-check me-1"></i> Create cheque</asp:LinkButton>
                </div>
            </div>
        </asp:Panel>

        <asp:Panel ID="pnlHistory" runat="server" Visible="false" CssClass="cp-box">
            <h6>Print history</h6>
            <div class="table-responsive">
                <asp:GridView ID="gvHistory" runat="server" AutoGenerateColumns="false" CssClass="table table-sm mb-0" GridLines="None">
                    <Columns>
                        <asp:BoundField DataField="PrintedOn" HeaderText="Printed on" DataFormatString="{0:dd-MM-yyyy HH:mm}" />
                        <asp:BoundField DataField="ChequeNo" HeaderText="Cheque #" />
                        <asp:BoundField DataField="VoucherId" HeaderText="Voucher" />
                        <asp:BoundField DataField="Payee" HeaderText="Payee" />
                        <asp:BoundField DataField="Amount" HeaderText="Amount" DataFormatString="{0:N2}" />
                        <asp:BoundField DataField="PrintedBy" HeaderText="By" />
                        <asp:BoundField DataField="Reason" HeaderText="Reason (printed again)" />
                    </Columns>
                </asp:GridView>
            </div>
        </asp:Panel>
    </div>

    <script>
        function cpGo(btn) {
            var payee = document.getElementById('txtPayee'), reason = document.getElementById('txtReason');
            if (!payee.value.trim()) { toastr.error('Enter the payee name.'); payee.focus(); return false; }
            if (reason && reason.value.trim().length < 5) { toastr.error('Write why it is printed again.'); reason.focus(); return false; }
            return ShowConfirm(btn, 'Create this cheque?', 'Payee: ' + payee.value.trim() + '. It is written in the print history.', 'question', 'Create', '#3085d6');
        }
    </script>
</asp:Content>
