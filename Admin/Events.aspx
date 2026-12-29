<%@ Page Title="Events and Attendance" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="Events.aspx.cs" Inherits="Admin_Events" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .ev-page { background: #fff; border: 1px solid #d9dee5; border-radius: 8px; padding: 14px; }
        .ev-form { background: #f6f8fb; border: 1px solid #e3e8ef; border-radius: 8px; padding: 12px; margin-bottom: 16px; }
        .ev-card { border: 1px solid #e3e8ef; border-radius: 10px; padding: 12px 14px; margin-bottom: 10px; background: #fff; }
        .ev-card.closed { background: #f7f7f8; }
        .ev-title { font-weight: 700; font-size: 16px; }
        .ev-meta { color: #6b7785; font-size: 13px; }
        .ev-count { font-size: 22px; font-weight: 800; color: #0d6e3f; line-height: 1; }
        .ev-count small { display: block; font-size: 11px; font-weight: 600; color: #6b7785; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid">
        <div class="ev-page">

            <h5 class="mb-3">Events &amp; Attendance</h5>

            <div class="ev-form">
                <div class="row g-2">
                    <div class="col-12 col-md-4">
                        <label class="form-label small mb-1">Event title</label>
                        <asp:TextBox ID="txtTitle" runat="server" CssClass="form-control" MaxLength="150" />
                    </div>
                    <div class="col-6 col-md-2">
                        <label class="form-label small mb-1">Type</label>
                        <asp:DropDownList ID="ddlType" runat="server" CssClass="form-select">
                            <asp:ListItem>General Meeting</asp:ListItem>
                            <asp:ListItem>Annual General Meeting</asp:ListItem>
                            <asp:ListItem>Eid Gathering</asp:ListItem>
                            <asp:ListItem>Other</asp:ListItem>
                        </asp:DropDownList>
                    </div>
                    <div class="col-6 col-md-2">
                        <label class="form-label small mb-1">Date</label>
                        <asp:TextBox ID="txtDate" runat="server" CssClass="form-control" TextMode="Date" />
                    </div>
                    <div class="col-12 col-md-3">
                        <label class="form-label small mb-1">Venue</label>
                        <asp:TextBox ID="txtVenue" runat="server" CssClass="form-control" MaxLength="150" />
                    </div>
                    <div class="col-12 col-md-1 d-flex align-items-end">
                        <asp:Button ID="btnAdd" runat="server" Text="Add" CssClass="btn btn-success w-100" OnClick="btnAdd_Click" />
                    </div>
                </div>
            </div>

            <asp:Repeater ID="rptEvents" runat="server" OnItemCommand="rptEvents_ItemCommand">
                <ItemTemplate>
                    <div class='ev-card <%# Convert.ToBoolean(Eval("IsClosed")) ? "closed" : "" %>'>
                        <div class="d-flex flex-wrap align-items-center gap-3">
                            <div class="flex-grow-1">
                                <div class="ev-title"><%# Server.HtmlEncode(Convert.ToString(Eval("EventTitle"))) %>
                                    <%# Convert.ToBoolean(Eval("IsClosed")) ? "<span class='badge bg-secondary ms-1'>Closed</span>" : "<span class='badge bg-success ms-1'>Open</span>" %>
                                </div>
                                <div class="ev-meta">
                                    <%# Convert.ToDateTime(Eval("EventDate")).ToString("dd MMM yyyy") %>
                                    &middot; <%# Server.HtmlEncode(Convert.ToString(Eval("EventType"))) %>
                                    <%# string.IsNullOrWhiteSpace(Convert.ToString(Eval("Venue"))) ? "" : "&middot; " + Server.HtmlEncode(Convert.ToString(Eval("Venue"))) %>
                                </div>
                            </div>
                            <div class="ev-count"><%# Eval("Present") %><small>present</small></div>
                            <div class="d-flex flex-wrap gap-2">
                                <a class="btn btn-primary btn-sm" href='EventAttendance.aspx?id=<%# Eval("EventId") %>'>
                                    <i class="fa-solid fa-clipboard-user me-1"></i> Attendance</a>
                                <asp:LinkButton runat="server" CssClass="btn btn-outline-secondary btn-sm" CausesValidation="false"
                                    CommandName="toggle" CommandArgument='<%# Eval("EventId") + "|" + Eval("IsClosed") %>'>
                                    <%# Convert.ToBoolean(Eval("IsClosed")) ? "Reopen" : "Close" %></asp:LinkButton>
                                <asp:LinkButton runat="server" CssClass="btn btn-outline-danger btn-sm" CausesValidation="false"
                                    CommandName="remove" CommandArgument='<%# Eval("EventId") %>'
                                    OnClientClick="return confirm('Remove this event from the list? Its attendance is kept in the database.');">
                                    <i class="fa-solid fa-trash"></i></asp:LinkButton>
                            </div>
                        </div>
                    </div>
                </ItemTemplate>
            </asp:Repeater>

            <asp:Panel ID="pnlNone" runat="server" Visible="false" CssClass="text-muted py-3">
                No events yet. Add the first one above.
            </asp:Panel>

        </div>
    </div>
</asp:Content>
