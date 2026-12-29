<%@ Page Title="Email Settings" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="EmailSettings.aspx.cs" Inherits="EmailSettingsPage" %>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-3">
        <div class="mb-3">
            <h4 class="mb-0">Email Settings</h4>
            <small class="text-muted"><asp:Literal ID="litSource" runat="server" /></small>
        </div>

        <div class="card mb-3">
            <div class="card-body">
                <div class="row g-3">
                    <div class="col-md-8">
                        <label class="form-label">Company domain (optional)</label>
                        <asp:TextBox ID="txtDomain" runat="server" CssClass="form-control" MaxLength="100" placeholder="example.org" />
                        <small class="text-muted">When set, mail is sent only from addresses of this domain. Recipients can be any address.</small>
                    </div>
                    <div class="col-md-6">
                        <label class="form-label">SMTP server</label>
                        <asp:TextBox ID="txtHost" runat="server" CssClass="form-control" MaxLength="200" />
                    </div>
                    <div class="col-md-2">
                        <label class="form-label">Port</label>
                        <asp:TextBox ID="txtPort" runat="server" CssClass="form-control" MaxLength="5" />
                    </div>
                    <div class="col-md-6">
                        <label class="form-label">General email ID (user name)</label>
                        <asp:TextBox ID="txtUser" runat="server" CssClass="form-control" MaxLength="200" autocomplete="off" />
                    </div>
                    <div class="col-md-6">
                        <label class="form-label">Password</label>
                        <asp:TextBox ID="txtPassword" runat="server" CssClass="form-control" TextMode="Password" autocomplete="new-password" />
                        <small class="text-muted">Leave empty to keep the current one. It is stored encrypted and never shown.</small>
                    </div>
                    <div class="col-md-6">
                        <label class="form-label">General email shown as From</label>
                        <asp:TextBox ID="txtFrom" runat="server" CssClass="form-control" MaxLength="200" />
                    </div>
                </div>
                <p class="text-muted mt-3 mb-0">Staff who save their mailbox password (My Email, or the user record) send from their own address. Everyone else, and sign-in and password mails, use the general email above.</p>
                <div class="mt-3">
                    <asp:Button ID="btnSave" runat="server" CssClass="btn btn-primary" Text="Save" OnClick="btnSave_Click" />
                    <asp:Button ID="btnReset" runat="server" CssClass="btn btn-outline-secondary" Text="Use Web.config values" OnClick="btnReset_Click" />
                </div>
            </div>
        </div>

        <div class="card">
            <div class="card-body">
                <label class="form-label">Send a test email to (save first)</label>
                <div class="d-flex flex-wrap gap-2">
                    <asp:TextBox ID="txtTestTo" runat="server" CssClass="form-control" style="flex: 0 1 360px;" />
                    <asp:Button ID="btnTest" runat="server" CssClass="btn btn-outline-primary" Text="Send test" OnClick="btnTest_Click" />
                </div>
            </div>
        </div>
    </div>
</asp:Content>
