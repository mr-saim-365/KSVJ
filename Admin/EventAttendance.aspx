<%@ Page Title="Event Attendance" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="EventAttendance.aspx.cs" Inherits="Admin_EventAttendance" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .at-page { background: #fff; border: 1px solid #d9dee5; border-radius: 8px; padding: 14px; }
        .at-stats { display: flex; flex-wrap: wrap; gap: 10px; margin: 10px 0 14px; }
        .at-stat { flex: 1 1 110px; border: 1px solid #e3e8ef; border-radius: 10px; padding: 8px 12px; text-align: center; }
        .at-stat b { display: block; font-size: 26px; line-height: 1.1; }
        .at-stat span { font-size: 12px; color: #6b7785; }
        .at-present b { color: #0d6e3f; }
        .at-absent b { color: #b3261e; }
        .at-scan { background: #f6f8fb; border: 1px solid #e3e8ef; border-radius: 10px; padding: 12px; margin-bottom: 12px; }
        .at-scan .form-control { font-size: 18px; }
        .at-msg { border-radius: 8px; padding: 10px 12px; margin-top: 10px; font-weight: 600; }
        .at-msg.ok { background: #e6f6ec; color: #0d6e3f; }
        .at-msg.warn { background: #fff4db; color: #8a5a00; }
        .at-msg.err { background: #fde8e7; color: #b3261e; }
        #camBox { max-width: 360px; margin-top: 10px; }
        .at-tabs .btn { border-radius: 20px; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid">
        <div class="at-page">

            <div class="d-flex flex-wrap align-items-center justify-content-between gap-2">
                <div>
                    <a href="Events.aspx" class="small text-decoration-none"><i class="fa-solid fa-arrow-left me-1"></i>All events</a>
                    <h5 class="mb-0 mt-1"><asp:Literal ID="litTitle" runat="server" /></h5>
                    <div class="text-muted small"><asp:Literal ID="litMeta" runat="server" /></div>
                </div>
            </div>

            <%-- Camera (phone / laptop): outside the update panel so it keeps running --%>
            <div class="mt-2">
                <button type="button" id="btnCam" class="btn btn-outline-primary btn-sm" style="display:none">
                    <i class="fa-solid fa-camera me-1"></i> Scan with camera
                </button>
                <div id="camBox" style="display:none"></div>
            </div>

            <asp:UpdatePanel ID="up" runat="server" UpdateMode="Conditional">
                <ContentTemplate>

                    <div class="at-stats">
                        <div class="at-stat at-present"><b><asp:Literal ID="litPresent" runat="server" /></b><span>Present</span></div>
                        <div class="at-stat at-absent"><b><asp:Literal ID="litAbsent" runat="server" /></b><span>Absent</span></div>
                        <div class="at-stat"><b><asp:Literal ID="litTotal" runat="server" /></b><span>Active members</span></div>
                    </div>

                    <asp:Panel ID="pnlScan" runat="server" DefaultButton="btnScan" CssClass="at-scan">
                        <label class="form-label small mb-1">Scan the member QR (USB scanner / camera), or type CNIC, membership no or name</label>
                        <div class="input-group">
                            <asp:TextBox ID="txtScan" runat="server" CssClass="form-control" autocomplete="off" placeholder="Scan or type here, then Enter" />
                            <asp:Button ID="btnScan" runat="server" Text="Mark present" CssClass="btn btn-success" OnClick="btnScan_Click" />
                        </div>
                        <asp:Literal ID="litMsg" runat="server" />

                        <asp:Repeater ID="rptMatches" runat="server" OnItemCommand="rptMatches_ItemCommand">
                            <HeaderTemplate><div class="list-group mt-2"></HeaderTemplate>
                            <ItemTemplate>
                                <div class="list-group-item d-flex justify-content-between align-items-center">
                                    <span><b><%# Server.HtmlEncode(Convert.ToString(Eval("MemberName"))) %></b>
                                        <small class="text-muted">s/o <%# Server.HtmlEncode(Convert.ToString(Eval("MemberFatherName"))) %>
                                        &middot; <%# Server.HtmlEncode(Convert.ToString(Eval("MemberShipNo"))) %></small></span>
                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-success" CommandName="mark" CommandArgument='<%# Eval("MemberId") %>'>Mark present</asp:LinkButton>
                                </div>
                            </ItemTemplate>
                            <FooterTemplate></div></FooterTemplate>
                        </asp:Repeater>
                    </asp:Panel>

                    <asp:Panel ID="pnlClosed" runat="server" Visible="false" CssClass="alert alert-secondary py-2">
                        This event is closed. Reopen it on the Events page to mark more members.
                    </asp:Panel>

                    <div class="at-tabs d-flex flex-wrap gap-2 mb-2">
                        <asp:LinkButton ID="btnShowPresent" runat="server" CssClass="btn btn-sm btn-success" OnClick="btnShowPresent_Click" CausesValidation="false">Present</asp:LinkButton>
                        <asp:LinkButton ID="btnShowAbsent" runat="server" CssClass="btn btn-sm btn-outline-danger" OnClick="btnShowAbsent_Click" CausesValidation="false">Absent</asp:LinkButton>
                        <asp:LinkButton ID="btnExport" runat="server" CssClass="btn btn-sm btn-outline-secondary ms-auto" OnClick="btnExport_Click" CausesValidation="false">
                            <i class="fa-solid fa-file-excel me-1"></i> Download this list</asp:LinkButton>
                    </div>

                    <asp:GridView ID="gvPresent" runat="server" AutoGenerateColumns="false" CssClass="table table-sm table-striped"
                        GridLines="None" OnRowCommand="gv_RowCommand" EmptyDataText="Nobody has been marked present yet.">
                        <Columns>
                            <asp:BoundField DataField="MemberShipNo" HeaderText="Membership no" />
                            <asp:BoundField DataField="MemberName" HeaderText="Name" />
                            <asp:BoundField DataField="MemberFatherName" HeaderText="Father" />
                            <asp:BoundField DataField="MarkedOn" HeaderText="Time" DataFormatString="{0:dd MMM HH:mm}" />
                            <asp:BoundField DataField="Method" HeaderText="How" />
                            <asp:TemplateField>
                                <ItemTemplate>
                                    <asp:LinkButton runat="server" CssClass="small text-danger" CommandName="unmark" CommandArgument='<%# Eval("MemberId") %>'
                                        OnClientClick="return confirm('Remove this member from the present list?');">remove</asp:LinkButton>
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>

                    <asp:GridView ID="gvAbsent" runat="server" AutoGenerateColumns="false" CssClass="table table-sm table-striped"
                        GridLines="None" OnRowCommand="gv_RowCommand" Visible="false" EmptyDataText="Everyone is present.">
                        <Columns>
                            <asp:BoundField DataField="MemberShipNo" HeaderText="Membership no" />
                            <asp:BoundField DataField="MemberName" HeaderText="Name" />
                            <asp:BoundField DataField="MemberFatherName" HeaderText="Father" />
                            <asp:BoundField DataField="CellNo" HeaderText="Cell" />
                            <asp:TemplateField>
                                <ItemTemplate>
                                    <asp:LinkButton runat="server" CssClass="small" CommandName="mark" CommandArgument='<%# Eval("MemberId") %>'>mark present</asp:LinkButton>
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>

                </ContentTemplate>
                <Triggers>
                    <asp:PostBackTrigger ControlID="btnExport" />
                </Triggers>
            </asp:UpdatePanel>

        </div>
    </div>

    <script src="https://cdnjs.cloudflare.com/ajax/libs/html5-qrcode/2.3.8/html5-qrcode.min.js"></script>
    <script>
        (function () {
            var btn = document.getElementById('btnCam'), box = document.getElementById('camBox');
            var scanner = null, last = '', lastAt = 0;

            if (!btn || typeof Html5Qrcode === 'undefined' || !navigator.mediaDevices) return;
            btn.style.display = '';

            btn.onclick = function () {
                if (scanner) {
                    scanner.stop().then(function () { scanner.clear(); scanner = null; box.style.display = 'none'; });
                    btn.innerHTML = '<i class="fa-solid fa-camera me-1"></i> Scan with camera';
                    return;
                }

                box.style.display = '';
                scanner = new Html5Qrcode('camBox');
                scanner.start({ facingMode: 'environment' }, { fps: 10, qrbox: 220 }, function (text) {
                    var now = Date.now();
                    if (text === last && now - lastAt < 4000) return;   // same card held in front of the camera
                    last = text; lastAt = now;

                    document.getElementById('<%= txtScan.ClientID %>').value = text;
                    __doPostBack('<%= btnScan.UniqueID %>', '');
                }).catch(function () { box.style.display = 'none'; scanner = null; alert('The camera could not be started.'); });
                btn.innerHTML = '<i class="fa-solid fa-stop me-1"></i> Stop camera';
            };
        })();
    </script>
</asp:Content>
