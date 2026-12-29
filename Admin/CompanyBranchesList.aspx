<%@ Page Title="Branches" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="CompanyBranchesList.aspx.cs" Inherits="CompanyBranchesList" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">

    <style>
        .status-badge, .steps-badge {
            display: inline-block;
            padding: 3px 10px;
            border-radius: 50px;
            font-size: 11.5px;
            font-weight: 600;
        }

        .st-active {
            background: #e8f5e9;
            color: #2e7d32;
            border: 1px solid #a5d6a7;
        }

        .st-inactive {
            background: #ffebee;
            color: #c62828;
            border: 1px solid #ef9a9a;
        }

        .steps-badge {
            background: #e3f2fd;
            color: #1565c0;
            border: 1px solid #90caf9;
        }

        #gvBranches th {
            white-space: nowrap;
            font-size: 0.85rem;
            text-transform: uppercase;
            letter-spacing: 0.03em;
            color: #6c757d;
            border-bottom: 2px solid #eef0f2;
        }

        #gvDepartments td {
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
                <h4 class="mb-0">Branches</h4>
                <small class="text-muted">Manage company branches</small>
            </div>
            <asp:LinkButton ID="btnAddBranch" runat="server" CssClass="btn btn-primary" OnClick="btnAddBranch_Click">
            <i class="fa-solid fa-plus me-1"></i> Add Branch
        </asp:LinkButton>
        </div>

        <div class="card">
            <div class="card-body">

                <div class="row g-2 align-items-center mb-3">
                    <div class="col-12 col-md-5">
                        <div class="input-group">
                            <span class="input-group-text bg-white"><i class="fa-solid fa-magnifying-glass"></i></span>
                            <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control" placeholder="Search by branch name..." />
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

                <asp:UpdatePanel ID="upBranches" runat="server">
                    <ContentTemplate>

                        <div class="table-responsive">
                            <asp:GridView ID="gvBranches" runat="server"
                                CssClass="table table-hover align-middle"
                                AutoGenerateColumns="false"
                                DataKeyNames="BranchID"
                                AllowPaging="true"
                                PageSize="25"
                                OnPageIndexChanging="gvBranches_PageIndexChanging"
                                OnRowCommand="gvBranches_RowCommand"
                                EmptyDataText=""
                                GridLines="None">
                                <Columns>
                                     <asp:BoundField DataField="BranchName" SortExpression="BranchName" HeaderText="Branch Name"></asp:BoundField>
                                <asp:BoundField DataField="Address" SortExpression="Address" HeaderText="Address"></asp:BoundField>
                                <asp:BoundField DataField="EmailId" SortExpression="EmailId" HeaderText="Email"></asp:BoundField>
                                <asp:BoundField DataField="Phone" SortExpression="Phone" HeaderText="Phone"></asp:BoundField>


                                    <asp:TemplateField HeaderText="Actions">
                                        <ItemTemplate>
                                            <div class="btn-group btn-group-sm">
                                                <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline-primary"
                                                    CommandName="EditBranch" CommandArgument='<%# Eval("BranchID") %>' ToolTip="Edit">
                                                <i class="fa-solid fa-pen"></i>
                                            </asp:LinkButton>
                                                <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger"
                                                    CommandName="DeleteBranch" CommandArgument='<%# Eval("BranchID") %>'
                                                    OnClientClick="return ShowConfirm(this,'Delete Branch?','A record that is in use cannot be deleted. Otherwise it moves to the Recycle Bin.','warning','Delete','#d33');" ToolTip="Delete">
                                                <i class="fa-solid fa-trash"></i>
                                            </asp:LinkButton>
                                            </div>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                </Columns>
                            </asp:GridView>

                            <asp:Panel ID="pnlEmpty" runat="server" CssClass="empty-state" Visible="false">
                                <i class="fa-solid fa-sitemap d-block"></i>
                                <div class="fw-semibold">No Branches found</div>
                                <div class="small">Try adjusting your search, or add a new branch to get started.</div>
                            </asp:Panel>
                        </div>

                    </ContentTemplate>
                </asp:UpdatePanel>

            </div>
        </div>
    </div>
</asp:Content>
