<%@ Page Title="Election Voter Setup" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="ElectionVoterSetup.aspx.cs" Inherits="Admin_ElectionVoterSetup" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .vs-page { background: #fff; border: 1px solid #d9dee5; border-radius: 8px; padding: 14px; }
        .vs-table { width: 100%; min-width: 820px; border-collapse: collapse; }     /* scrolls sideways inside its box on a phone */
        .vs-table th { background: #0d1f3c; color: #fff; font-size: 12px; text-align: left; padding: 8px 10px; }
        .vs-table td { padding: 8px 10px; border-bottom: 1px solid #edf0f5; vertical-align: middle; }
        .vs-table tr.open td { background: #f3faf6; }
        .vs-n { text-align: right; white-space: nowrap; }
        .vs-badge { font-size: 11px; font-weight: 700; padding: 1px 8px; border-radius: 10px; background: #e3ecfb; color: #1c4fa0; }
        .vs-badge.g { background: #d9f2e3; color: #14683a; }
        .vs-sw { display: flex; align-items: center; gap: 8px; }
        .vs-sw input { width: 18px; height: 18px; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid">
        <div class="vs-page">

            <div class="d-flex justify-content-between align-items-center flex-wrap gap-2 mb-2">
                <h5 class="mb-0"><i class="fa-solid fa-user-check me-1"></i> Election Voter Setup <small class="text-muted" style="font-size: 12px;">who may vote, for each election year</small></h5>
                <asp:HyperLink ID="hlVoting" runat="server" NavigateUrl="~/Admin/ElectionVoting.aspx" CssClass="btn btn-outline-secondary btn-sm"><i class="fa-solid fa-check-to-slot me-1"></i> Election Voting</asp:HyperLink>
            </div>

            <div class="alert alert-info py-2">
                An active <b>Member</b> may always vote. <b>DOJ</b> (daughters of the jamat) and <b>Overseas</b> members may vote in an election year only when you tick them here
                (the default is not allowed). The change works at once on the Election Voting screen. It is better to set this <b>before</b> the voting starts: members of a type
                that is switched off after some of them voted keep their vote, but cannot vote any more.
            </div>

            <asp:Literal ID="litMsg" runat="server" />

            <div style="overflow-x: auto;">
            <asp:Repeater ID="rptYears" runat="server" OnItemCommand="rptYears_ItemCommand">
                <HeaderTemplate>
                    <table class="vs-table">
                        <thead>
                            <tr>
                                <th>Election Year</th>
                                <th>Election Date</th>
                                <th>Status</th>
                                <th class="vs-n">Members</th>
                                <th>DOJ may vote</th>
                                <th>Overseas may vote</th>
                                <th class="vs-n">Voted</th>
                                <th>Last changed</th>
                                <th></th>
                            </tr>
                        </thead>
                        <tbody>
                </HeaderTemplate>
                <ItemTemplate>
                    <tr class="<%# Convert.ToInt32(Eval("IsOpen")) == 1 ? "open" : "" %>">
                        <td><b><%# Server.HtmlEncode(Convert.ToString(Eval("ElectionYear"))) %></b></td>
                        <td><%# Eval("ElectionDate") == DBNull.Value ? "" : Convert.ToDateTime(Eval("ElectionDate")).ToString("dd-MMM-yyyy") %></td>
                        <td><%# Convert.ToInt32(Eval("IsOpen")) == 1 ? "<span class=\"vs-badge g\">Open</span>" : "<span class=\"vs-badge\">Closed</span>" %></td>
                        <td class="vs-n"><%# Eval("Members") %></td>
                        <td>
                            <div class="vs-sw">
                                <asp:CheckBox ID="chkDoj" runat="server" Checked='<%# Convert.ToInt32(Eval("AllowDOJ")) == 1 %>' />
                                <span class="text-muted">(<%# Eval("DOJ") %> active)</span>
                            </div>
                        </td>
                        <td>
                            <div class="vs-sw">
                                <asp:CheckBox ID="chkOverseas" runat="server" Checked='<%# Convert.ToInt32(Eval("AllowOverseas")) == 1 %>' />
                                <span class="text-muted">(<%# Eval("Overseas") %> active)</span>
                            </div>
                        </td>
                        <td class="vs-n"><%# Eval("Voters") %></td>
                        <td class="text-muted" style="font-size: 12px;"><%# Eval("LastUpdateDate") == DBNull.Value ? "" : Server.HtmlEncode(Convert.ToString(Eval("LastUpdateUser"))) + " " + Convert.ToDateTime(Eval("LastUpdateDate")).ToString("dd-MMM-yy HH:mm") %></td>
                        <td>
                            <asp:LinkButton ID="btnSave" runat="server" CommandName="save" CommandArgument='<%# Eval("ElectionYearID") %>' CssClass="btn btn-primary btn-sm"><i class="fa-solid fa-floppy-disk me-1"></i> Save</asp:LinkButton>
                        </td>
                    </tr>
                </ItemTemplate>
                <FooterTemplate>
                        </tbody>
                    </table>
                </FooterTemplate>
            </asp:Repeater>
            </div>

        </div>
    </div>
</asp:Content>
