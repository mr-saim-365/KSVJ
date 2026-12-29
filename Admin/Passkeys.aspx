<%@ Page Title="Fingerprint Login" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="Passkeys.aspx.cs" Inherits="Admin_Passkeys" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .pk-page { background: #fff; border: 1px solid #d9dee5; border-radius: 8px; padding: 14px; max-width: 760px; }
        .pk-dev { display: flex; align-items: center; gap: 12px; border: 1px solid #e3e8ef; border-radius: 10px; padding: 10px 12px; margin-bottom: 8px; }
        .pk-dev i.big { font-size: 22px; color: #0d1f3c; }
        .pk-meta { color: #6b7785; font-size: 12px; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid">
        <div class="pk-page">

            <div class="d-flex justify-content-between align-items-center mb-1">
                <h5 class="mb-0">Fingerprint login</h5>
                <asp:HyperLink ID="hlBackToDashboard" runat="server" NavigateUrl="~/Admin/Dashboard.aspx" CssClass="btn btn-outline-secondary btn-sm" ToolTip="Back to Dashboard">
                    <i class="fa-solid fa-arrow-left"></i> Dashboard
                </asp:HyperLink>
            </div>
            <p class="text-muted small">
                Sign in with the fingerprint, face or screen lock of your own phone or laptop &mdash; no CNIC or password to type.
                Your fingerprint stays on your device; the website keeps only a secret key for it.
                Add each phone or laptop you use. Your CNIC and password keep working as before.
            </p>

            <div id="pkSupport" class="alert alert-warning py-2 small" style="display:none">
                This browser or device cannot use fingerprint login. Use Chrome or Safari on a phone or laptop with a fingerprint or screen lock, over https.
            </div>

            <div id="pkAdd" class="flex-wrap gap-2 align-items-center mb-3" style="display:none">
                <input type="text" id="pkName" class="form-control" style="max-width:260px" maxlength="100" placeholder="Device name (e.g. My phone)" />
                <button type="button" id="btnPkAdd" class="btn btn-success">
                    <i class="fa-solid fa-fingerprint me-1"></i> Add this device
                </button>
            </div>

            <asp:Repeater ID="rptDevices" runat="server" OnItemCommand="rptDevices_ItemCommand">
                <ItemTemplate>
                    <div class="pk-dev">
                        <i class="fa-solid fa-mobile-screen big"></i>
                        <div class="flex-grow-1">
                            <b><%# Server.HtmlEncode(Convert.ToString(Eval("DeviceName"))) %></b>
                            <div class="pk-meta">
                                Added <%# Convert.ToDateTime(Eval("CreatedOn")).ToString("dd MMM yyyy") %>
                                &middot; Last used <%# Eval("LastUsedOn") == DBNull.Value ? "never" : Convert.ToDateTime(Eval("LastUsedOn")).ToString("dd MMM yyyy HH:mm") %>
                            </div>
                        </div>
                        <asp:LinkButton runat="server" CssClass="btn btn-outline-danger btn-sm" CausesValidation="false"
                            CommandName="remove" CommandArgument='<%# Eval("PasskeyId") %>'
                            OnClientClick="return confirm('Remove this device? It will no longer sign in with a fingerprint.');">
                            <i class="fa-solid fa-trash"></i></asp:LinkButton>
                    </div>
                </ItemTemplate>
            </asp:Repeater>

            <asp:Panel ID="pnlNone" runat="server" Visible="false" CssClass="text-muted py-2">
                No device added yet.
            </asp:Panel>

            <%-- Office / staff only: all registered devices, to remove one for a member who lost a phone --%>
            <asp:Panel ID="pnlStaff" runat="server" Visible="false" CssClass="mt-4">
                <h6 class="mb-1">All registered devices (office)</h6>
                <p class="text-muted small">Remove a device when a member loses a phone. The member can register a new one after signing in with the password.</p>
                <asp:GridView ID="gvAll" runat="server" AutoGenerateColumns="false" CssClass="table table-sm table-striped"
                    GridLines="None" OnRowCommand="gvAll_RowCommand" EmptyDataText="No device is registered yet.">
                    <Columns>
                        <asp:BoundField DataField="MemberShipNo" HeaderText="Membership no" />
                        <asp:BoundField DataField="FullName" HeaderText="Name" />
                        <asp:BoundField DataField="UserName" HeaderText="User" />
                        <asp:BoundField DataField="DeviceName" HeaderText="Device" />
                        <asp:BoundField DataField="LastUsedOn" HeaderText="Last used" DataFormatString="{0:dd MMM yyyy HH:mm}" NullDisplayText="never" />
                        <asp:TemplateField>
                            <ItemTemplate>
                                <asp:LinkButton runat="server" CssClass="small text-danger" CommandName="remove" CommandArgument='<%# Eval("PasskeyId") %>'
                                    OnClientClick="return confirm('Remove this device?');">remove</asp:LinkButton>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </asp:Panel>

        </div>
    </div>

    <script src="<%= ResolveUrl("~/js/passkey.js") %>?v=2"></script>
    <script>
        (function () {
            var add = document.getElementById('pkAdd'), btn = document.getElementById('btnPkAdd');

            if (!window.KsvjPasskey || !KsvjPasskey.supported()) {
                document.getElementById('pkSupport').style.display = '';
                return;
            }

            window.PASSKEY_URL = '<%= ResolveUrl("~/Passkey.ashx") %>';
            add.style.display = 'flex';

            btn.onclick = function () {
                btn.disabled = true;

                KsvjPasskey.register(document.getElementById('pkName').value).then(function () {
                    window.location.reload();
                }).catch(function (e) {
                    btn.disabled = false;
                    if (window.toastr) toastr.error(KsvjPasskey.friendly(e));
                });
            };
        })();
    </script>
</asp:Content>
