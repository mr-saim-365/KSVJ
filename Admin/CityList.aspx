<%@ Page Title="City Management" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="CityList.aspx.cs" Inherits="CityList" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">

    <style>
        #gvCity th {
            white-space: nowrap;
            font-size: 0.85rem;
            text-transform: uppercase;
            letter-spacing: 0.03em;
            color: #6c757d;
            border-bottom: 2px solid #eef0f2;
        }

        #gvCity td {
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
                <h4 class="mb-0">City Management</h4>
                <small class="text-muted">Manage cities and their country association</small>
            </div>
            <asp:LinkButton ID="btnAddCity" runat="server" CssClass="btn btn-primary" OnClick="btnAddCity_Click">
            <i class="fa-solid fa-plus me-1"></i> Add City
            </asp:LinkButton>
        </div>

        <div class="card">
            <div class="card-body">

                <div class="row g-2 align-items-center mb-3">
                    <div class="col-12 col-md-5">
                        <div class="input-group">
                            <span class="input-group-text bg-white"><i class="fa-solid fa-magnifying-glass"></i></span>
                            <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control live-search" placeholder="Search by city or country..." />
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

                <asp:UpdatePanel ID="upCity" runat="server">
                    <ContentTemplate>

                        <div class="table-responsive">
                            <asp:GridView ID="gvCity" runat="server"
                                CssClass="table table-hover align-middle dt-grid"
                                AutoGenerateColumns="false"
                                DataKeyNames="CityId"
                                           ShowHeaderWhenEmpty="True"
                                OnRowCommand="gvCity_RowCommand"
                                EmptyDataText=""
                                GridLines="None">
                                <Columns>
                                    <asp:BoundField DataField="CityName" HeaderText="City Name" />
                                    <asp:BoundField DataField="CityCode" HeaderText="Code" />

                                    <asp:BoundField DataField="CountryName" HeaderText="Country" />
                                    <asp:BoundField DataField="CountryCode" HeaderText="Country Code" />


                                    <asp:TemplateField HeaderText="Actions">
                                        <ItemTemplate>
                                            <div class="btn-group btn-group-sm">
                                                <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline-primary"
                                                    CommandName="EditCity" CommandArgument='<%# Eval("CityId") %>' ToolTip="Edit">
                                                <i class="fa-solid fa-pen"></i>
                                                </asp:LinkButton>
                                                <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger"
                                                    CommandName="DeleteCity" CommandArgument='<%# Eval("CityId") %>'
                                                    OnClientClick="return ShowConfirm(this,'Delete City?','A record that is in use cannot be deleted. Otherwise it moves to the Recycle Bin.','warning','Delete','#d33');" ToolTip="Delete">
                                                <i class="fa-solid fa-trash"></i>
                                                </asp:LinkButton>
                                            </div>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                </Columns>
                            </asp:GridView>

                            <asp:Panel ID="pnlEmpty" runat="server" CssClass="empty-state" Visible="false">
                                <i class="fa-solid fa-city d-block"></i>
                                <div class="fw-semibold">No cities found</div>
                                <div class="small">Try adjusting your search, or add a new city to get started.</div>
                            </asp:Panel>
                        </div>

                    </ContentTemplate>
                </asp:UpdatePanel>

            </div>
        </div>
    </div>
</asp:Content>
