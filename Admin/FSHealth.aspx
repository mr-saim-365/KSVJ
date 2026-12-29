<%@ Page Title="Financial Statement Health" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="FSHealth.aspx.cs" Inherits="FSHealthPage" %>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-3">
        <div class="mb-3">
            <h4 class="mb-0">Financial Statement Health</h4>
            <small class="text-muted">Checks the trial balance of a period (the same figures as Account Summary).</small>
        </div>

        <div class="card mb-3">
            <div class="card-body">
                <div class="d-flex flex-wrap align-items-end gap-2">
                    <div>
                        <label class="form-label">From</label>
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

        <div class="row g-3 mb-3">
            <div class="col-6 col-lg"><div class="card"><div class="card-body"><small class="text-muted">Assets</small><h5 class="mb-0"><asp:Literal ID="litAssets" runat="server" /></h5></div></div></div>
            <div class="col-6 col-lg"><div class="card"><div class="card-body"><small class="text-muted">Liabilities and capital</small><h5 class="mb-0"><asp:Literal ID="litLiabilities" runat="server" /></h5></div></div></div>
            <div class="col-6 col-lg"><div class="card"><div class="card-body"><small class="text-muted">Funds and income</small><h5 class="mb-0"><asp:Literal ID="litFunds" runat="server" /></h5></div></div></div>
            <div class="col-6 col-lg"><div class="card"><div class="card-body"><small class="text-muted">Expenses</small><h5 class="mb-0"><asp:Literal ID="litExpenses" runat="server" /></h5></div></div></div>
            <div class="col-6 col-lg"><div class="card"><div class="card-body"><small class="text-muted">Surplus of the period</small><h5 class="mb-0"><asp:Literal ID="litSurplus" runat="server" /></h5></div></div></div>
        </div>

        <asp:HiddenField ID="hfCode" runat="server" />

        <div class="card mb-3">
            <div class="card-body">
                <div class="table-responsive">
                    <table class="table table-hover align-middle mb-0">
                        <thead>
                            <tr><th>Result</th><th>Check</th><th class="text-end">Difference / accounts</th><th></th></tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptChecks" runat="server" OnItemCommand="rptChecks_ItemCommand">
                                <ItemTemplate>
                                    <tr>
                                        <td><%# Badge(Eval("Issues"), Eval("Severity")) %></td>
                                        <td><%#: Eval("CheckTitle") %></td>
                                        <td class="text-end"><%#: Eval("Difference") is DBNull ? Eval("Issues", "{0:N0}") : Eval("Difference", "{0:N2}") %></td>
                                        <td class="text-end">
                                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-primary" CommandName="Show"
                                                CommandArgument='<%# Eval("Code") %>' Visible='<%# Eval("Difference") is DBNull && (int)Eval("Issues") > 0 %>'>Show</asp:LinkButton>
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
                            <tr><th>Account</th><th>Title</th><th class="text-end">Balance</th></tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptDetail" runat="server">
                                <ItemTemplate>
                                    <tr>
                                        <td><a target="_blank" href='<%# ResolveUrl("~/Admin/AccountsLedger.aspx?acc=" + Server.UrlEncode(Convert.ToString(Eval("AccountID")))) %>'><%#: Eval("AccountID") %></a></td>
                                        <td><%#: Eval("AccountTitle") %></td>
                                        <td class="text-end"><%#: Eval("Amount", "{0:N2}") %></td>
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
