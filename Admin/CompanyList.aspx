<%@ Page Title="Company Management" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="CompanyList.aspx.cs" Inherits="CompanyList" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">

    <style>
        #gvCompany th {
            white-space: nowrap;
            font-size: 0.85rem;
            text-transform: uppercase;
            letter-spacing: 0.03em;
            color: #6c757d;
            border-bottom: 2px solid #eef0f2;
        }

        #gvCompany td {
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
            <h4 class="mb-0">Company Management</h4>
            <small class="text-muted">Manage companies, contact details, and branding</small>
        </div>
        <asp:LinkButton ID="btnAddCompany" runat="server" CssClass="btn btn-primary" OnClick="btnAddCompany_Click">
            <i class="fa-solid fa-plus me-1"></i> Add Company
        </asp:LinkButton>
    </div>

    <div class="card">
        <div class="card-body">

            <div class="row g-2 align-items-center mb-3">
                <div class="col-12 col-md-5">
                    <div class="input-group">
                        <span class="input-group-text bg-white"><i class="fa-solid fa-magnifying-glass"></i></span>
                        <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control" placeholder="Search by name or code..." />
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

            <asp:UpdatePanel ID="upCompany" runat="server">
                <ContentTemplate>

                    <div class="table-responsive">
                        <asp:GridView ID="gvCompany" runat="server"
                            CssClass="table table-hover align-middle"
                            AutoGenerateColumns="false"
                            DataKeyNames="CompanyId"
                            AllowPaging="true"
                            PageSize="25"
                            OnPageIndexChanging="gvCompany_PageIndexChanging"
                            OnRowCommand="gvCompany_RowCommand"
                            EmptyDataText=""
                            GridLines="None">
                            <Columns>
                                <asp:BoundField DataField="CompanyName" HeaderText="Company Name" />
                                <asp:BoundField DataField="CompanyCode" HeaderText="Code" />
                                <asp:BoundField DataField="CountryName" HeaderText="Country" />
                                <asp:BoundField DataField="EmailId" HeaderText="Email" />
                                      <asp:BoundField DataField="Address" HeaderText="Address" />
                                <asp:BoundField DataField="Phone" HeaderText="Phone" />

                                <asp:TemplateField HeaderText="Actions">
                                    <ItemTemplate>
                                        <div class="btn-group btn-group-sm">
                                            <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline-primary"
                                                CommandName="EditCompany" CommandArgument='<%# Eval("CompanyId") %>' ToolTip="Edit">
                                                <i class="fa-solid fa-pen"></i>
                                            </asp:LinkButton>
                                            <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger"
                                                CommandName="DeleteCompany" CommandArgument='<%# Eval("CompanyId") %>'
                                                OnClientClick="return ShowConfirm(this,'Delete Company?','A record that is in use cannot be deleted. Otherwise it moves to the Recycle Bin.','warning','Delete','#d33');" ToolTip="Delete">
                                                <i class="fa-solid fa-trash"></i>
                                            </asp:LinkButton>
                                        </div>
                                    </ItemTemplate>
                                </asp:TemplateField>
                            </Columns>
                        </asp:GridView>

                        <asp:Panel ID="pnlEmpty" runat="server" CssClass="empty-state" Visible="false">
                            <i class="fa-solid fa-building d-block"></i>
                            <div class="fw-semibold">No companies found</div>
                            <div class="small">Try adjusting your search, or add a new company to get started.</div>
                        </asp:Panel>
                    </div>

                </ContentTemplate>
            </asp:UpdatePanel>

        </div>
    </div>
</div>
</asp:Content>
