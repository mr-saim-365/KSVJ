<%@ Page Title="Who's Online" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="OnlineUsers.aspx.cs" Inherits="OnlineUsersPage" %>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <style type="text/css">
        .ol-sub { display: block; font-size: 12px; color: #6c757d; }
        .ol-dot { display: inline-block; width: 9px; height: 9px; border-radius: 50%; margin-right: 6px; }
        .ol-dot.on { background: #198754; }
        .ol-dot.idle { background: #e0a100; }
        .ol-dot.away { background: #adb5bd; }
        tr.ol-deleted td { color: #94a3b8; text-decoration: line-through; }
        tr.ol-deleted td.act { text-decoration: none; }
    </style>

    <div class="container-fluid py-3">
        <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
            <div>
                <h4 class="mb-0">Who's Online</h4>
                <small class="text-muted">Users signed in right now, and the history of every sign-in</small>
            </div>
            <div class="d-flex align-items-center gap-3">
                <label class="small mb-0"><input type="checkbox" id="olAuto" /> Refresh every 30 s</label>
                <asp:LinkButton ID="btnRefresh" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnRefresh_Click">
                    <i class="fa-solid fa-rotate"></i> Refresh
                </asp:LinkButton>
            </div>
        </div>

        <ul class="nav nav-tabs mb-3">
            <li class="nav-item"><asp:LinkButton ID="tabNow" runat="server" CssClass="nav-link active" OnClick="tabNow_Click">Online now</asp:LinkButton></li>
            <li class="nav-item"><asp:LinkButton ID="tabHistory" runat="server" CssClass="nav-link" OnClick="tabHistory_Click">Sign-in history</asp:LinkButton></li>
        </ul>

        <asp:Panel ID="pnlNow" runat="server" CssClass="card">
            <div class="card-body">
                <div class="mb-2 fw-semibold"><asp:Literal ID="litSummary" runat="server" /></div>
                <div class="table-responsive">
                    <table class="table table-hover align-middle mb-0">
                        <thead>
                            <tr><th>User</th><th>Role / Branch</th><th>Signed In</th><th>Last Activity</th><th>Idle</th><th>Current Page</th><th>Computer / IP</th><th class="text-end">Pages</th><th></th></tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptOnline" runat="server" OnItemCommand="rptOnline_ItemCommand">
                                <ItemTemplate>
                                    <tr>
                                        <td><span class='ol-dot <%# DotCss((int)Eval("IdleMinutes")) %>'></span><b><%#: NameOf(Eval("FullName"), Eval("UserName")) %></b>
                                            <%# (string)Eval("SessionKey") == Session.SessionID ? "<span class=\"badge bg-secondary ms-1\">You</span>" : "" %>
                                            <span class="ol-sub ps-3"><%#: Eval("UserName") %></span></td>
                                        <td><%#: Eval("RoleName") %><span class="ol-sub"><%#: Eval("BranchName") %></span></td>
                                        <td><%#: Eval("SignedInAt", "{0:dd-MMM HH:mm}") %></td>
                                        <td><%#: Eval("LastSeenAt", "{0:HH:mm:ss}") %></td>
                                        <td><%# (int)Eval("IdleMinutes") < 1 ? "Active now" : Eval("IdleMinutes") + " min" %></td>
                                        <td><%#: Eval("Page") %></td>
                                        <td><%#: Eval("Computer") %><span class="ol-sub"><%#: Eval("IpAddress") %> &middot; <%#: Eval("Browser") %></span></td>
                                        <td class="text-end"><%# Eval("Pages") %></td>
                                        <td class="text-end">
                                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" CommandName="Kick"
                                                CommandArgument='<%# Eval("SessionKey") %>' Visible='<%# (string)Eval("SessionKey") != Session.SessionID %>'
                                                OnClientClick="return ShowConfirm(this,'Sign this user out?','Unsaved work on their screen is lost.','warning','Sign out','#d33');">
                                                <i class="fa-solid fa-right-from-bracket"></i> Sign out
                                            </asp:LinkButton>
                                        </td>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>
                </div>
                <small class="text-muted d-block mt-2">
                    <span class="ol-dot on"></span>active (under 5 min) &nbsp; <span class="ol-dot idle"></span>idle &nbsp; <span class="ol-dot away"></span>idle over 30 min
                </small>
            </div>
        </asp:Panel>

        <asp:Panel ID="pnlHistory" runat="server" CssClass="card" Visible="false" DefaultButton="btnShow">
            <div class="card-body">
                <div class="row g-2 align-items-end mb-3">
                    <div class="col-6 col-md-2"><label class="form-label small mb-1">From</label><asp:TextBox ID="txtFrom" runat="server" TextMode="Date" CssClass="form-control form-control-sm" /></div>
                    <div class="col-6 col-md-2"><label class="form-label small mb-1">To</label><asp:TextBox ID="txtTo" runat="server" TextMode="Date" CssClass="form-control form-control-sm" /></div>
                    <div class="col-12 col-md-3"><label class="form-label small mb-1">Search</label><asp:TextBox ID="txtSearch" runat="server" CssClass="form-control form-control-sm" placeholder="User, IP or computer" /></div>
                    <div class="col-auto"><label class="small mb-1"><asp:CheckBox ID="chkDeleted" runat="server" /> Show deleted</label></div>
                    <div class="col-auto"><asp:Button ID="btnShow" runat="server" Text="Show" CssClass="btn btn-sm btn-primary" OnClick="btnShow_Click" /></div>
                </div>
                <div class="mb-2 fw-semibold"><asp:Literal ID="litHistory" runat="server" /></div>
                <div class="table-responsive">
                    <table class="table table-hover align-middle mb-0">
                        <thead>
                            <tr><th>User</th><th>Role / Branch</th><th>Signed In</th><th>Signed Out</th><th>Duration</th><th>Ended By</th><th class="text-end">Pages</th><th>Computer / IP</th><th></th></tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptHistory" runat="server" OnItemCommand="rptHistory_ItemCommand">
                                <ItemTemplate>
                                    <tr class='<%# (bool)Eval("IsDeleted") ? "ol-deleted" : "" %>'>
                                        <td><b><%#: NameOf(Eval("FullName"), Eval("UserName")) %></b><span class="ol-sub"><%#: Eval("UserName") %></span></td>
                                        <td><%#: Eval("RoleName") %><span class="ol-sub"><%#: Eval("BranchName") %></span></td>
                                        <td><%#: Eval("SignedInAt", "{0:dd-MMM-yyyy HH:mm}") %></td>
                                        <td><%# Eval("SignedOutAt") == DBNull.Value ? "<span class=\"badge bg-success\">Still signed in</span>" : Eval("SignedOutAt", "{0:dd-MMM-yyyy HH:mm}") %></td>
                                        <td><%# Duration(Eval("SignedInAt"), Eval("SignedOutAt")) %></td>
                                        <td><%#: Eval("EndReason") %></td>
                                        <td class="text-end"><%# Eval("Pages") %></td>
                                        <td><%#: Eval("Computer") %><span class="ol-sub"><%#: Eval("IpAddress") %> &middot; <%#: Eval("Browser") %></span></td>
                                        <td class="text-end act">
                                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" CommandName="del" CommandArgument='<%# Eval("SignInId") %>' Visible='<%# !(bool)Eval("IsDeleted") %>'
                                                OnClientClick="return ShowConfirm(this,'Delete this record?','It is only hidden. Tick Show deleted to restore it.','warning','Delete','#d33');"><i class="fa-solid fa-trash"></i></asp:LinkButton>
                                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-secondary" CommandName="restore" CommandArgument='<%# Eval("SignInId") %>' Visible='<%# (bool)Eval("IsDeleted") %>'><i class="fa-solid fa-rotate-left"></i> Restore</asp:LinkButton>
                                        </td>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>
                </div>
            </div>
        </asp:Panel>
    </div>

    <script type="text/javascript">
        (function () {
            var box = document.getElementById('olAuto');
            box.checked = localStorage.getItem('olAuto') === '1';
            box.addEventListener('change', function () { localStorage.setItem('olAuto', box.checked ? '1' : '0'); });
            if (window.olTimer) return;
            window.olTimer = setInterval(function () {
                var on = document.getElementById('olAuto'), btn = document.getElementById('<%= btnRefresh.ClientID %>');
                if (on && on.checked && btn) btn.click();
            }, 30000);
        })();
    </script>
</asp:Content>