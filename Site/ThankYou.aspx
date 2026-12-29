<%@ Page Title="Booking Received" Language="C#" MasterPageFile="~/Masters/Public.master"
    AutoEventWireup="true" CodeFile="ThankYou.aspx.cs" Inherits="Site_ThankYou" %>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <div class="pub-card" style="text-align:center;">
        <div style="font-size:54px;color:#1f9d57;margin-bottom:10px;">
            <i class="fa fa-circle-check"></i>
        </div>
        <h2 style="border:none;">Thank You — Booking Received</h2>
        <p style="color:#444;line-height:1.6;">
            Your booking has been submitted successfully. Our team will review it and
            contact you shortly to confirm.
        </p>

        <asp:Panel ID="pnlRef" runat="server" Visible="false"
            CssClass="pub-msg success" style="display:inline-block;">
            Your reference number: <strong><asp:Literal ID="litRef" runat="server" /></strong>
        </asp:Panel>

        <div style="margin-top:24px;">
            <a class="btn-book" href="<%= ResolveUrl("~/Site/Default.aspx") %>">
                <i class="fa fa-house"></i> &nbsp;Back to Home
            </a>
        </div>
    </div>
</asp:Content>
