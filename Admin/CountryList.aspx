<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="CountryList.aspx.cs" Inherits="CountryList" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">

    <style>
        #gvCountry th {
            white-space: nowrap;
            font-size: 0.85rem;
            text-transform: uppercase;
            letter-spacing: 0.03em;
            color: #6c757d;
            border-bottom: 2px solid #eef0f2;
        }

        #gvCountry td {
            vertical-align: middle;
        }

        .empty-state {
            padding: 3rem 1rem;
            text-align: center;
            color: #6c757d;
        }

            .empty-state i {
                font-size: 2.5rem;
                opacity: 0.4;
                margin-bottom: 0.75rem;
            }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-3">

        <div class="d-flex justify-content-between align-items-center mb-3">
            <div>
                <h4 class="mb-0">Country Management</h4>
                <small class="text-muted">Manage countries and their currencies</small>
            </div>
            <asp:LinkButton ID="btnAddCountry" runat="server" CssClass="btn btn-primary" OnClick="btnAddCountry_Click">
            <i class="fa-solid fa-plus me-1"></i> Add Country
            </asp:LinkButton>
        </div>

        <div class="card">
            <div class="card-body">

                <div class="row g-2 align-items-center mb-3">
                    <div class="col-12 col-md-5">
                        <div class="input-group">
                            <span class="input-group-text bg-white"><i class="fa-solid fa-magnifying-glass"></i></span>
                            <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control live-search" placeholder="Search by country name or code..." />
                        </div>
                    </div>
                    <div class="col-6 col-md-2">
                        <asp:LinkButton ID="btnSearch" runat="server" CssClass="btn btn-outline-primary w-100" OnClick="btnSearch_Click">
                        <i class="fa-solid fa-filter me-1"></i> Search
                        </asp:LinkButton>
                    </div>
                    <div class="col-6 col-md-2">
                        <asp:LinkButton ID="btnRefresh" runat="server" CssClass="btn btn-outline-secondary w-100" OnClick="btnRefresh_Click">
                        <i class="fa-solid fa-rotate me-1"></i> Refresh
                        </asp:LinkButton>
                    </div>
                </div>

                <asp:UpdatePanel ID="upCountry" runat="server">
                    <ContentTemplate>

                        <div class="table-responsive">
                            <asp:GridView ID="gvCountry" runat="server"
                                CssClass="table table-hover align-middle dt-grid"
                                AutoGenerateColumns="false"
                                DataKeyNames="CountryID"
                                           ShowHeaderWhenEmpty="True"
                                OnRowCommand="gvCountry_RowCommand"
                                EmptyDataText=""
                                GridLines="None">
                                <columns>
                                    <asp:BoundField DataField="CountryName" HeaderText="Country Name" ItemStyle-Width="300px" />
                                    <asp:BoundField DataField="CountryCode" HeaderText="Code" />

                                    <asp:BoundField DataField="CurrencyCode" HeaderText="Currency" />

                                    <asp:TemplateField HeaderText="Actions">
                                        <itemtemplate>
                                            <div class="btn-group btn-group-sm">
                                                <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline-primary"
                                                    CommandName="EditCountry" CommandArgument='<%# Eval("CountryID") %>' ToolTip="Edit">
                                                <i class="fa-solid fa-pen"></i>
                                                </asp:LinkButton>
                                                <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger"
                                                    CommandName="DeleteCountry" CommandArgument='<%# Eval("CountryID") %>'
                                                    OnClientClick="return ShowConfirm(this,'Delete Country?','A record that is in use cannot be deleted. Otherwise it moves to the Recycle Bin.','warning','Delete','#d33');" ToolTip="Delete">
                                                <i class="fa-solid fa-trash"></i>
                                                </asp:LinkButton>
                                            </div>
                                        </itemtemplate>
                                    </asp:TemplateField>
                                </columns>
                            </asp:GridView>


                            <asp:Panel ID="pnlEmpty" runat="server" CssClass="empty-state" Visible="false">
                                <i class="fa-solid fa-globe d-block"></i>
                                <div class="fw-semibold">No countries found</div>
                                <div class="small">Try adjusting your search, or add a new country to get started.</div>
                            </asp:Panel>
                        </div>

                    </ContentTemplate>
                </asp:UpdatePanel>

            </div>
        </div>
    </div>
</asp:Content>
