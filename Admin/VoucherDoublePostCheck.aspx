<%@ Page Title="Double Posted Vouchers" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="VoucherDoublePostCheck.aspx.cs" Inherits="Admin_VoucherDoublePostCheck" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/2.1.4/toastr.min.css" />
    <script src="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/2.1.4/toastr.min.js"></script>

    <style>
        .dp-filters label { font-size: 12px; font-weight: 600; color: #52667d; margin-bottom: 2px; }
        .dp-sub { font-weight: 700; font-size: 13px; color: #344054; margin: 16px 0 6px 2px; }
        .dp-grid { font-size: 13px; }
        .dp-grid td.num, .dp-grid th.num { text-align: right; white-space: nowrap; }
        .dp-grid tr.remove td { background: #fde2e1; }
        .dp-confirm { margin-top: 12px; padding: 12px; border: 2px solid #b02a37; border-radius: 8px; }
        .badge-closed { background: #fde2e1; color: #b02a37; }
        .badge-open { background: #d1f5e0; color: #0f7b45; }
    </style>
    <script type="text/javascript">
        function dpToggleAll(cb) {
            document.querySelectorAll('.dp-pick input[type=checkbox]').forEach(function (x) { x.checked = cb.checked; });
        }
    </script>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="container-fluid py-3">

    <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
        <div>
            <h4 class="mb-0">Double Posted Vouchers</h4>
            <small class="text-muted">Payment, receipt and journal vouchers posted to the ledger more than once</small>
        </div>
        <a href="VouchersList.aspx" class="btn btn-outline-secondary btn-sm"><i class="fa-solid fa-list me-1"></i> Vouchers List</a>
    </div>

    <div class="card mb-3">
        <div class="card-body">
            <div class="row g-2 align-items-end dp-filters">
                <div class="col-6 col-md-2">
                    <label>Voucher Date From</label>
                    <asp:TextBox ID="txtFrom" runat="server" CssClass="form-control" TextMode="Date" />
                </div>
                <div class="col-6 col-md-2">
                    <label>Voucher Date To</label>
                    <asp:TextBox ID="txtTo" runat="server" CssClass="form-control" TextMode="Date" />
                </div>
                <div class="col-6 col-md-2">
                    <label>Voucher Type</label>
                    <asp:DropDownList ID="ddlType" runat="server" CssClass="form-select chzn-select" data-chosen-width="100%">
                        <asp:ListItem Text="All (PV, RV, JV)" Value="" />
                        <asp:ListItem Text="PV - Payment" Value="PV" />
                        <asp:ListItem Text="RV - Receipt" Value="RV" />
                        <asp:ListItem Text="JV - Journal" Value="JV" />
                    </asp:DropDownList>
                </div>
                <div class="col-6 col-md-2">
                    <asp:LinkButton ID="btnProceed" runat="server" CssClass="btn btn-primary w-100" OnClick="btnProceed_Click"><i class="fa-solid fa-bars me-1"></i> Proceed</asp:LinkButton>
                </div>
            </div>
            <small class="text-muted d-block mt-2">
                Lists vouchers whose ledger has the same line more than once (Post / Save &amp; Lock clicked twice). Leave "From" empty to check every year.
                Tick vouchers, preview, confirm, and the page keeps each ledger line once (the repeated copies are removed and saved in a backup table).
            </small>
        </div>
    </div>

    <asp:Panel ID="pnlResult" runat="server" Visible="false" CssClass="card mb-3">
        <div class="card-body">
            <div class="dp-sub mt-0">Double posted vouchers</div>
            <div class="table-responsive">
                <asp:GridView ID="gvList" runat="server" CssClass="table table-sm table-bordered dp-grid align-middle" AutoGenerateColumns="false"
                    DataKeyNames="VoucherId,FiscalYearStatus" GridLines="None" EmptyDataText="No double posted vouchers in this period.">
                    <Columns>
                        <asp:TemplateField>
                            <HeaderTemplate><input type="checkbox" onclick="dpToggleAll(this)" title="Tick all" /></HeaderTemplate>
                            <ItemTemplate><asp:CheckBox ID="chkPick" runat="server" CssClass="dp-pick" /></ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Voucher">
                            <ItemTemplate><a href='<%# "VoucherEntry.aspx?id=" + Eval("VoucherId") %>' target="_blank"><%# Eval("VoucherId") %></a></ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="VoucherType" HeaderText="Type" />
                        <asp:BoundField DataField="VoucherDate" HeaderText="Date" DataFormatString="{0:dd-MMM-yyyy}" />
                        <asp:BoundField DataField="Narration" HeaderText="Narration" />
                        <asp:TemplateField HeaderText="Fiscal Year">
                            <ItemTemplate><%# Eval("FiscalYear") %> <span class='badge <%# Eval("FiscalYearStatus").ToString() == "Open" ? "badge-open" : "badge-closed" %>'><%# Eval("FiscalYearStatus") %></span></ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="VoucherAmount" HeaderText="Voucher Amount" DataFormatString="{0:N2}" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" />
                        <asp:BoundField DataField="LedgerLines" HeaderText="Ledger Lines" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" />
                        <asp:BoundField DataField="RepeatedLines" HeaderText="Repeated Lines" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" />
                        <asp:BoundField DataField="RepeatedDebit" HeaderText="Counted Twice" DataFormatString="{0:N2}" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" />
                        <asp:BoundField DataField="FirstPostedOn" HeaderText="First Posted" DataFormatString="{0:dd-MMM-yyyy HH:mm:ss}" />
                        <asp:BoundField DataField="LastPostedOn" HeaderText="Last Posted" DataFormatString="{0:dd-MMM-yyyy HH:mm:ss}" />
                    </Columns>
                </asp:GridView>
            </div>
            <asp:LinkButton ID="btnPreview" runat="server" CssClass="btn btn-outline-primary btn-sm" OnClick="btnPreview_Click"><i class="fa-solid fa-magnifying-glass me-1"></i> Preview ticked vouchers</asp:LinkButton>

            <asp:Panel ID="pnlPreview" runat="server" Visible="false">
                <div class="dp-sub">Preview - ledger lines of the ticked vouchers (red = repeated copy that will be removed)</div>
                <div class="table-responsive">
                    <asp:GridView ID="gvPreview" runat="server" CssClass="table table-sm table-bordered dp-grid" AutoGenerateColumns="false" GridLines="None"
                        OnRowDataBound="gvPreview_RowDataBound">
                        <Columns>
                            <asp:BoundField DataField="VoucherId" HeaderText="Voucher" />
                            <asp:BoundField DataField="VoucherType" HeaderText="Type" />
                            <asp:BoundField DataField="LedgerId" HeaderText="Ledger Id" />
                            <asp:BoundField DataField="VoucherLine" HeaderText="Voucher Line" />
                            <asp:BoundField DataField="AccountId" HeaderText="Account" />
                            <asp:BoundField DataField="AccountName" HeaderText="Account Name" />
                            <asp:BoundField DataField="Debit" HeaderText="Debit" DataFormatString="{0:N2}" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" />
                            <asp:BoundField DataField="Credit" HeaderText="Credit" DataFormatString="{0:N2}" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" />
                            <asp:BoundField DataField="PostedOn" HeaderText="Posted On" DataFormatString="{0:dd-MMM-yyyy HH:mm:ss}" />
                            <asp:BoundField DataField="PostedBy" HeaderText="Posted By" />
                            <asp:BoundField DataField="WhatHappens" HeaderText="What happens" />
                        </Columns>
                    </asp:GridView>
                </div>
                <asp:Literal ID="litClosedNote" runat="server" />
                <div class="dp-confirm">
                    <asp:HiddenField ID="hfPreviewIds" runat="server" />
                    <asp:CheckBox ID="chkConfirm" runat="server" Text=" I reviewed the preview above: remove the repeated ledger lines so each line is posted once." />
                    <div class="mt-2">
                        <asp:LinkButton ID="btnFix" runat="server" CssClass="btn btn-danger btn-sm" OnClick="btnFix_Click"><i class="fa-solid fa-wrench me-1"></i> Fix ticked vouchers</asp:LinkButton>
                    </div>
                </div>
            </asp:Panel>

            <asp:Panel ID="pnlFixResult" runat="server" Visible="false">
                <div class="dp-sub">Result</div>
                <asp:GridView ID="gvFix" runat="server" CssClass="table table-sm table-bordered dp-grid" AutoGenerateColumns="false" GridLines="None">
                    <Columns>
                        <asp:BoundField DataField="VoucherId" HeaderText="Voucher" />
                        <asp:BoundField DataField="Result" HeaderText="Result" />
                        <asp:BoundField DataField="Message" HeaderText="Message" />
                        <asp:BoundField DataField="LinesRemoved" HeaderText="Lines Removed" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" />
                        <asp:BoundField DataField="AmountRemoved" HeaderText="Amount Removed" DataFormatString="{0:N2}" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" />
                    </Columns>
                </asp:GridView>
            </asp:Panel>

            <asp:Panel ID="pnlNoLedger" runat="server" Visible="false">
                <div class="dp-sub">For information - vouchers marked posted that have no ledger lines</div>
                <div class="table-responsive">
                    <asp:GridView ID="gvNoLedger" runat="server" CssClass="table table-sm table-bordered dp-grid" AutoGenerateColumns="false" GridLines="None">
                        <Columns>
                            <asp:TemplateField HeaderText="Voucher">
                                <ItemTemplate><a href='<%# "VoucherEntry.aspx?id=" + Eval("VoucherId") %>' target="_blank"><%# Eval("VoucherId") %></a></ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="VoucherType" HeaderText="Type" />
                            <asp:BoundField DataField="VoucherDate" HeaderText="Date" DataFormatString="{0:dd-MMM-yyyy}" />
                            <asp:BoundField DataField="Narration" HeaderText="Narration" />
                            <asp:BoundField DataField="VoucherAmount" HeaderText="Voucher Amount" DataFormatString="{0:N2}" ItemStyle-CssClass="num" HeaderStyle-CssClass="num" />
                        </Columns>
                    </asp:GridView>
                </div>
                <small class="text-muted">These are not changed here: they are missing from the ledger (not counted at all), not counted twice.</small>
            </asp:Panel>
        </div>
    </asp:Panel>
</div>
</asp:Content>
