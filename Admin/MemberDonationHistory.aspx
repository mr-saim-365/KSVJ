<%@ Page Title="Member Donation History" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberDonationHistory.aspx.cs" Inherits="Admin_MemberDonationHistory" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-3">

        <div class="d-flex justify-content-between align-items-center mb-3">
            <div>
                <h4 class="mb-0">Member Donation History</h4>
                <small class="text-muted">Choose a member to open the monthly fee contributions and other donations of that member</small>
            </div>
            <asp:HyperLink ID="hlBackToDashboard" runat="server" NavigateUrl="~/Admin/Dashboard.aspx" CssClass="btn btn-outline-secondary" ToolTip="Back to Dashboard">
                <i class="fa-solid fa-arrow-left"></i> Dashboard
            </asp:HyperLink>
        </div>

        <asp:Literal ID="litMsg" runat="server" EnableViewState="false"></asp:Literal>

        <div class="card">
            <div class="card-body">
                <div class="row g-3">
                    <div class="col-md-7">
                        <label class="form-label">Member</label>
                        <asp:DropDownList ID="ddlMembers" runat="server" CssClass="form-select chzn-select" data-chosen-width="100%"
                            AutoPostBack="true" OnSelectedIndexChanged="ddlMembers_SelectedIndexChanged" />
                        <div class="form-text">Type a name, membership number or CNIC to search.</div>
                    </div>
                </div>
            </div>
        </div>

    </div>
</asp:Content>
