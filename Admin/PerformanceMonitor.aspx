<%@ Page Title="Performance Monitor" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="PerformanceMonitor.aspx.cs" Inherits="PerformanceMonitorPage" %>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-3">
        <div class="d-flex justify-content-between align-items-center mb-3">
            <div>
                <h4 class="mb-0">Performance Monitor</h4>
                <small class="text-muted"><asp:Literal ID="litSummary" runat="server" /></small>
            </div>
            <div>
                <asp:LinkButton ID="btnRefresh" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnRefresh_Click"><i class="fa-solid fa-rotate"></i> Refresh</asp:LinkButton>
                <asp:LinkButton ID="btnReset" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnReset_Click">Reset</asp:LinkButton>
            </div>
        </div>

        <div class="card mb-3">
            <div class="card-body">
                <h6>Pages, slowest average first (server time)</h6>
                <div class="table-responsive">
                    <table class="table table-hover align-middle mb-0">
                        <thead>
                            <tr><th>Page</th><th>Requests</th><th>Average ms</th><th>Longest ms</th><th>Over 2 s</th><th>Last</th></tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptPages" runat="server">
                                <ItemTemplate>
                                    <tr>
                                        <td><%#: Eval("Page") %></td>
                                        <td><%#: Eval("Hits", "{0:N0}") %></td>
                                        <td><%#: Eval("AverageMs", "{0:N0}") %></td>
                                        <td><%#: Eval("MaxMs", "{0:N0}") %></td>
                                        <td><%#: Eval("Slow") %></td>
                                        <td><%#: Eval("LastAt", "{0:HH:mm:ss}") %></td>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>
                </div>
            </div>
        </div>

        <div class="card">
            <div class="card-body">
                <h6>Slowest database queries</h6>
                <asp:Label ID="lblSql" runat="server" CssClass="text-muted" />
                <div class="table-responsive">
                    <table class="table table-hover align-middle mb-0">
                        <thead>
                            <tr><th>Query</th><th>Runs</th><th>Average ms</th><th>Longest ms</th></tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptSql" runat="server">
                                <ItemTemplate>
                                    <tr>
                                        <td><code><%#: Eval("Query") %></code></td>
                                        <td><%#: Eval("Runs", "{0:N0}") %></td>
                                        <td><%#: Eval("AvgMs", "{0:N0}") %></td>
                                        <td><%#: Eval("MaxMs", "{0:N0}") %></td>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>
                </div>
            </div>
        </div>
    </div>
</asp:Content>
