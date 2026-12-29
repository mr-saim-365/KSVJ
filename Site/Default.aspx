<%@ Page Title="Denim Crafts" Language="C#" MasterPageFile="~/Masters/Public.master"
    AutoEventWireup="true" CodeFile="Default.aspx.cs" Inherits="Site_Default" %>

<asp:Content ContentPlaceHolderID="HeroContent" runat="server">
    <div class="pub-hero">
        <h1>Quality Denim, Made to Order</h1>
        <p>Place your booking order online &mdash; our team will confirm within one business day.</p>
    </div>
</asp:Content>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <div class="pub-card">
        <h2>Welcome to Denim Crafts</h2>
        <p style="color:#444;line-height:1.6;">
            We manufacture premium denim and yarn for buyers worldwide. Whether you
            need a sample run or a bulk order, you can reserve production capacity by
            submitting a booking order. No account required.
        </p>
        <a class="btn-book" href="<%= ResolveUrl("~/Site/Booking.aspx") %>">
            <i class="fa fa-clipboard-list"></i> &nbsp;Book an Order
        </a>
    </div>
</asp:Content>
