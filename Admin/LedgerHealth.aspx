<%@ Page Title="Ledger Health Check" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="LedgerHealth.aspx.cs" Inherits="LedgerHealthPage" %>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-3">
        <div class="mb-3">
            <h4 class="mb-0">Ledger Health Check</h4>
            <small class="text-muted">Compares the vouchers with the ledger. Nothing is changed.</small>
        </div>

        <div class="card mb-3">
            <div class="card-body">
                <div class="d-flex flex-wrap align-items-end gap-2">
                    <div>
                        <label class="form-label">From (blank = all)</label>
                        <asp:TextBox ID="txtFrom" runat="server" CssClass="form-control" TextMode="Date" />
                    </div>
                    <div>
                        <label class="form-label">To</label>
                        <asp:TextBox ID="txtTo" runat="server" CssClass="form-control" TextMode="Date" />
                    </div>
                    <asp:Button ID="btnRun" runat="server" CssClass="btn btn-primary" Text="Run check" OnClick="btnRun_Click" />
                </div>
            </div>
        </div>

        <asp:HiddenField ID="hfCode" runat="server" />

        <div class="card mb-3">
            <div class="card-body">
                <div class="table-responsive">
                    <table class="table table-hover align-middle mb-0">
                        <thead>
                            <tr><th>Result</th><th>Check</th><th class="text-end">Found</th><th></th></tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptChecks" runat="server" OnItemCommand="rptChecks_ItemCommand">
                                <ItemTemplate>
                                    <tr>
                                        <td><%# Badge(Eval("Issues"), Eval("Severity")) %></td>
                                        <td><%#: Eval("CheckTitle") %></td>
                                        <td class="text-end"><%#: Eval("Issues", "{0:N0}") %></td>
                                        <td class="text-end">
                                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-primary" CommandName="Show"
                                                CommandArgument='<%# Eval("Code") %>' Visible='<%# (int)Eval("Issues") > 0 %>'>Show</asp:LinkButton>
                                        </td>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>
                </div>
            </div>
        </div>

        <asp:Panel ID="pnlDetail" runat="server" CssClass="card" Visible="false">
            <div class="card-body">
                <h6><asp:Literal ID="litDetail" runat="server" /></h6>
                <div class="table-responsive">
                    <table class="table table-hover align-middle mb-0">
                        <thead>
                            <tr><th>Voucher #</th><th>Type</th><th>Date</th><th>Account</th><th class="text-end">Amount</th><th>Narration / note</th></tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptDetail" runat="server">
                                <ItemTemplate>
                                    <tr>
                                        <td><%#: Eval("VoucherId") %></td>
                                        <td><%#: Eval("VoucherType") %></td>
                                        <td><%#: Eval("TransDate", "{0:dd-MMM-yyyy}") %></td>
                                        <td><%#: Eval("AccountID") %> <%#: Eval("AccountTitle") %></td>
                                        <td class="text-end"><%#: Eval("Amount", "{0:N2}") %></td>
                                        <td><%#: Eval("Note") %></td>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>
                </div>
            </div>
        </asp:Panel>
    </div>
</asp:Content>
