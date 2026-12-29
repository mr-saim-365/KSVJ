<%@ Page Title="My Email" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MyEmail.aspx.cs" Inherits="MyEmailPage" %>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-3">
        <div class="mb-3">
            <h4 class="mb-0">My Email</h4>
            <small class="text-muted">Save your mailbox password once and the mail you send goes from your own address.</small>
        </div>

        <div class="card">
            <div class="card-body">
                <div class="row g-3">
                    <div class="col-md-6">
                        <label class="form-label">My email address</label>
                        <asp:TextBox ID="txtEmail" runat="server" CssClass="form-control" ReadOnly="true" />
                        <small class="text-muted">The administrator changes it on the user record.</small>
                    </div>
                    <div class="col-md-6">
                        <label class="form-label">Mailbox password</label>
                        <asp:TextBox ID="txtPassword" runat="server" CssClass="form-control" TextMode="Password" MaxLength="200" autocomplete="new-password" />
                        <small class="text-muted"><asp:Literal ID="litState" runat="server" /></small>
                    </div>
                </div>
                <div class="mt-3">
                    <asp:Button ID="btnSave" runat="server" CssClass="btn btn-primary" Text="Save" OnClick="btnSave_Click" />
                    <asp:Button ID="btnTest" runat="server" CssClass="btn btn-outline-primary" Text="Send me a test" OnClick="btnTest_Click" />
                    <asp:Button ID="btnRemove" runat="server" CssClass="btn btn-outline-secondary" Text="Remove password" OnClick="btnRemove_Click" />
                </div>
            </div>
        </div>
    </div>
</asp:Content>
