<%@ Page Title="Chart of Account" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="ChartOfAccount.aspx.cs" Inherits="Admin_ChartOfAccount" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .coa-page { background: #fff; border: 1px solid #d9dee5; border-radius: 8px; padding: 14px; }
        .coa-filters { background: #f6f8fb; border: 1px solid #e3e8ef; border-radius: 8px; padding: 10px 12px; margin-bottom: 12px; }
        .coa-filters label { font-size: 12px; font-weight: 600; color: #52667d; margin-bottom: 2px; }
        .coa-table { width: 100%; border-collapse: collapse; font-size: 13.5px; }
        .coa-table th { background: #2c3e50; color: #fff; padding: 9px 10px; text-align: left; position: sticky; top: 0; z-index: 1; }
        .coa-table td { padding: 5px 10px; border-bottom: 2px solid #eef0f2; vertical-align: middle; font-weight: 600; }
        .coa-table tr:hover td { background: #f3f7fc; }
        .coa-table .act { white-space: nowrap; text-align: center; width: 190px; }
        .coa-table .act a, .coa-table .act .lb { display: inline-block; width: 28px; text-align: center; color: #555; text-decoration: none; font-size: 15px; margin: 0 2px; background: none; border: 0; cursor: pointer; }
        .coa-table .act a:hover { color: #0d6efd; }
        .coa-table .act .lb:hover { color: #dc3545; }
        .coa-table .act .del { color: #555; }
        .coa-table .act .off { color: #c8ccd0; cursor: not-allowed; }
        .lv1 { color: #e00000; } .lv2 { color: #0033dd; } .lv3 { color: #1a7f1a; } .lv4 { color: #a52a2a; } .lv5 { color: #1b1b1b; }
        .coa-txn { color: #1b1b1b; }
        .coa-inactive { color: #9aa0a6 !important; text-decoration: line-through; }
        .coa-tag { font-size: 11px; padding: 1px 7px; border-radius: 10px; background: #eef0f2; color: #52667d; font-weight: 600; }
        .coa-area { overflow: auto; max-height: 74vh; }

        @media print {
            @page { size: A4 portrait; margin: 10mm; }
            body * { visibility: hidden !important; }
            #coaPrintArea, #coaPrintArea * { visibility: visible !important; }
            #coaPrintArea { position: absolute; left: 0; top: 0; width: 100%; }
            .coa-area { max-height: none; overflow: visible; }
            .coa-table .act, .coa-table th.act { display: none !important; }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid">
        <div class="coa-page">

            <h5 class="mb-3">Chart of Account</h5>

            <div class="coa-filters">
                <div class="row g-2 align-items-end">
                    <div class="col-12 col-md-4">
                        <label>Search (account id or title)</label>
                        <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control" placeholder="e.g. plot, 11001, 1101001" />
                    </div>
                    <div class="col-6 col-md-2">
                        <label>Show</label>
                        <asp:DropDownList ID="ddlKind" runat="server" CssClass="chzn-select" data-chosen-width="100%">
                            <asp:ListItem Value="" Text="All accounts" />
                            <asp:ListItem Value="H" Text="Group accounts" />
                            <asp:ListItem Value="T" Text="Transaction accounts" />
                        </asp:DropDownList>
                    </div>
                    <div class="col-6 col-md-2">
                        <label>Status</label>
                        <asp:DropDownList ID="ddlActive" runat="server" CssClass="chzn-select" data-chosen-width="100%">
                            <asp:ListItem Value="" Text="All" />
                            <asp:ListItem Value="Y" Text="Active" />
                            <asp:ListItem Value="N" Text="Inactive" />
                        </asp:DropDownList>
                    </div>
                    <div class="col-12 col-md-4 d-flex flex-wrap gap-2">
                        <asp:LinkButton ID="btnShow" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnShow_Click">
                            <i class="fa-solid fa-magnifying-glass me-1"></i> Show</asp:LinkButton>
                        <button type="button" class="btn btn-outline-secondary btn-sm" onclick="window.print();">
                            <i class="fa-solid fa-print me-1"></i> Print</button>
                        <asp:LinkButton ID="btnExcel" runat="server" CssClass="btn btn-success btn-sm" OnClick="btnExcel_Click">
                            <i class="fa-solid fa-file-excel me-1"></i> Excel</asp:LinkButton>
                        <asp:HyperLink ID="lnkOB" runat="server" NavigateUrl="~/Admin/FiscalYearOBs.aspx?bk=coa" CssClass="btn btn-outline-primary btn-sm">
                            <i class="fa-solid fa-scale-balanced me-1"></i> Opening Balances</asp:HyperLink>
                    </div>
                </div>
            </div>

            <asp:Literal ID="litMsg" runat="server" />

            <div id="coaPrintArea">
                <div class="small text-muted mb-1"><asp:Literal ID="litCount" runat="server" /></div>
                <div class="coa-area">
                    <asp:Repeater ID="rptChart" runat="server" OnItemCommand="rptChart_ItemCommand">
                        <HeaderTemplate>
                            <table class="coa-table">
                                <thead>
                                    <tr><th>Account Id</th><th>Account Title</th><th>Type</th><th class="act">Actions</th></tr>
                                </thead>
                                <tbody>
                        </HeaderTemplate>
                        <ItemTemplate>
                                    <tr>
                                        <td class="<%# LevelClass(Container.DataItem) %>" style="padding-left:<%# Indent(Container.DataItem) %>px"><%# Eval("AccountID") %></td>
                                        <td class="<%# LevelClass(Container.DataItem) %> <%# Convert.ToString(Eval("IsActive")) == "N" ? "coa-inactive" : "" %>"><%# Server.HtmlEncode(Convert.ToString(Eval("AccountTitle"))) %></td>
                                        <td><span class="coa-tag"><%# Eval("AccountType") %></span></td>
                                        <td class="act">
                                            <a href="ChartOfAccountManage.aspx?id=<%# Eval("AccountID") %>" title="Edit"><i class="fa-solid fa-pen"></i></a>
                                            <%# AddIcon(Container.DataItem) %>
                                            <a href="<%# ReportUrl(Container.DataItem, true) %>" title="Print" target="_blank"><i class="fa-solid fa-print"></i></a>
                                            <a href="<%# ReportUrl(Container.DataItem, false) %>" title="<%# Convert.ToString(Eval("AccountKind")) == "Head" ? "Account summary of this group" : "Ledger" %>" class="ledger"><i class="fa-solid fa-book"></i></a>
                                            <asp:LinkButton ID="lbDelete" runat="server" CssClass="lb del" CommandName="del" CommandArgument='<%# Eval("AccountID") %>' ToolTip="Delete"
                                                OnClientClick="return ShowConfirm(this,'Delete account?','This removes the account. It is only possible when nothing is booked on it and no account is under it.','warning','Delete','#d33');">
                                                <i class="fa-solid fa-trash"></i></asp:LinkButton>
                                        </td>
                                    </tr>
                        </ItemTemplate>
                        <FooterTemplate>
                                </tbody>
                            </table>
                        </FooterTemplate>
                    </asp:Repeater>
                    <asp:Literal ID="litEmpty" runat="server" />
                </div>
            </div>

        </div>
    </div>
</asp:Content>
