<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="UserList.aspx.cs" Inherits="UserList" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">

    <style>
        .user-avatar {
            width: 38px;
            height: 38px;
            border-radius: 50%;
            object-fit: cover;
            border: 1px solid #dee2e6;
        }

        .status-badge {
            padding: 0.35em 0.75em;
            border-radius: 50px;
            font-size: 0.8rem;
            font-weight: 600;
        }

        .status-active {
            background-color: #d1f5e0;
            color: #0f9d58;
        }

        .status-inactive {
            background-color: #f1f3f5;
            color: #6c757d;
        }

        .stat-card {
            border-radius: 0.75rem;
            border: none;
            box-shadow: 0 1px 3px rgba(0,0,0,0.08);
        }

            .stat-card .stat-number {
                font-size: 1.75rem;
                font-weight: 700;
            }

            .stat-card .stat-icon {
                width: 46px;
                height: 46px;
                border-radius: 0.6rem;
                display: flex;
                align-items: center;
                justify-content: center;
                font-size: 1.1rem;
            }

        .users-toolbar .form-control,
        .users-toolbar .btn {
            border-radius: 0.5rem;
        }

        #gvUsers th {
            white-space: nowrap;
            font-size: 0.85rem;
            text-transform: uppercase;
            letter-spacing: 0.03em;
            color: #6c757d;
            border-bottom: 2px solid #eef0f2;
        }

        #gvUsers td {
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

        .ajax-loading-overlay {
            position: fixed;
            inset: 0;
            background: rgba(255,255,255,0.5);
            display: flex;
            align-items: center;
            justify-content: center;
            z-index: 2000;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

    <asp:UpdateProgress ID="upProgress" runat="server" AssociatedUpdatePanelID="upUsers">
        <ProgressTemplate>
            <div class="ajax-loading-overlay">
                <div class="spinner-border text-primary" role="status"></div>
            </div>
        </ProgressTemplate>
    </asp:UpdateProgress>

    <div class="container-fluid py-3">

        <div class="d-flex justify-content-between align-items-center mb-3">
            <div>
                <h4 class="mb-0">User Management</h4>
                <small class="text-muted">Manage system users, roles, and access</small>
            </div>
            <div>
                <asp:LinkButton ID="btnAddUser" runat="server" CssClass="btn btn-primary" OnClick="btnAddUser_Click">
                <i class="fa-solid fa-plus me-1"></i> Add User
                </asp:LinkButton>
            </div>
        </div>

        <!-- Shown instead of everything below when the SP reports IsAuthorized = 0 -->
        <asp:Panel ID="pnlAccessDenied" runat="server" CssClass="empty-state" Visible="false">
            <i class="fa-solid fa-lock d-block"></i>
            <div class="fw-semibold">Access Denied</div>
            <div class="small">You don't have permission to view this list. Contact your administrator if you believe this is a mistake.</div>
        </asp:Panel>

        <asp:Panel ID="pnlContent" runat="server">

            <!-- Stat Cards -->
            <div class="row g-3 mb-3">
                <div class="col-6 col-md-3">
                    <div class="card stat-card p-3 d-flex flex-row align-items-center justify-content-between">
                        <div>
                            <div class="stat-number">
                                <asp:Literal ID="litTotalUsers" runat="server" Text="0" />
                            </div>
                            <div class="text-muted small">Total Users</div>
                        </div>
                        <div class="stat-icon" style="background: #e7edff; color: #3b5bdb;">
                            <i class="fa-solid fa-users"></i>
                        </div>
                    </div>
                </div>
                <div class="col-6 col-md-3">
                    <div class="card stat-card p-3 d-flex flex-row align-items-center justify-content-between">
                        <div>
                            <div class="stat-number">
                                <asp:Literal ID="litActiveUsers" runat="server" Text="0" />
                            </div>
                            <div class="text-muted small">Active Users</div>
                        </div>
                        <div class="stat-icon" style="background: #d1f5e0; color: #0f9d58;">
                            <i class="fa-solid fa-user-check"></i>
                        </div>
                    </div>
                </div>
                <div class="col-6 col-md-3">
                    <div class="card stat-card p-3 d-flex flex-row align-items-center justify-content-between">
                        <div>
                            <div class="stat-number">
                                <asp:Literal ID="litInactiveUsers" runat="server" Text="0" />
                            </div>
                            <div class="text-muted small">Inactive Users</div>
                        </div>
                        <div class="stat-icon" style="background: #f1f3f5; color: #6c757d;">
                            <i class="fa-solid fa-user-xmark"></i>
                        </div>
                    </div>
                </div>
                <div class="col-6 col-md-3">
                    <div class="card stat-card p-3 d-flex flex-row align-items-center justify-content-between">
                        <div>
                            <div class="stat-number">
                                <asp:Literal ID="litNewThisMonth" runat="server" Text="0" />
                            </div>
                            <div class="text-muted small">New This Month</div>
                        </div>
                        <div class="stat-icon" style="background: #fff2d6; color: #e08e0b;">
                            <i class="fa-solid fa-user-plus"></i>
                        </div>
                    </div>
                </div>
            </div>

            <div class="card">
                <div class="card-body">

                    <!-- Toolbar -->
                    <div class="row users-toolbar g-2 align-items-center mb-3">
                        <div class="col-12 col-md-5">
                            <div class="input-group">
                                <span class="input-group-text bg-white"><i class="fa-solid fa-magnifying-glass"></i></span>
                                <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control live-search" placeholder="Search by username, name, role, branch, employee code..." />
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
                        <div class="col-12 col-md-3 text-md-end">
                            <div class="btn-group">
                                <button type="button" class="btn btn-outline-success" onclick="exportGrid('excel')">
                                    <i class="fa-solid fa-file-excel me-1"></i>Excel
                                </button>
                                <button type="button" class="btn btn-outline-danger" onclick="exportGrid('pdf')">
                                    <i class="fa-solid fa-file-pdf me-1"></i>PDF
                                </button>
                                <button type="button" class="btn btn-outline-secondary" onclick="window.print()">
                                    <i class="fa-solid fa-print me-1"></i>Print
                                </button>
                            </div>
                        </div>
                    </div>

                    <asp:UpdatePanel ID="upUsers" runat="server">
                        <ContentTemplate>

                            <div class="table-responsive">
                                <asp:GridView ID="gvUsers" runat="server"
                                    CssClass="table table-hover align-middle dt-grid"
                                    AutoGenerateColumns="false"
                                    data-no-sort="0,5"
                                    DataKeyNames="UserId"
                                     ShowHeaderWhenEmpty="True"
                                    OnRowCommand="gvUsers_RowCommand"
                                    OnRowDataBound="gvUsers_RowDataBound"
                                    EmptyDataText=""
                                    GridLines="None">
                                    <Columns>

                                        <asp:TemplateField HeaderText="Photo">
                                            <ItemTemplate>
                                                <asp:Image ID="imgPhoto"
                                                    runat="server"
                                                    CssClass="user-avatar"
                                                    ImageUrl='<%# string.IsNullOrEmpty(Eval("ProfilePhoto")?.ToString())
                            ? "~/Images/avatar.jpg"
                            : Eval("ProfilePhoto").ToString() %>' />
                                            </ItemTemplate>
                                        </asp:TemplateField>

                                        <asp:BoundField DataField="UserName" HeaderText="Username" />
                                        <asp:BoundField DataField="FullName" HeaderText="Full Name" />
                                        <asp:BoundField DataField="Email" HeaderText="Email" />

                                        <asp:TemplateField HeaderText="Status">
                                            <ItemTemplate>
                                                <span class='status-badge <%# Eval("Status").ToString() == "Active" ? "status-active" : "status-inactive" %>'>
                                                    <%# Eval("Status") %>
                                                </span>
                                            </ItemTemplate>
                                        </asp:TemplateField>

                                        <asp:TemplateField HeaderText="Actions">
                                            <ItemTemplate>
                                                <div class="btn-group btn-group-sm">
                                                    <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline-primary"
                                                        CommandName="EditUser" CommandArgument='<%# Eval("UserId") %>' ToolTip="Edit">
                                                    <i class="fa-solid fa-pen"></i>
                                                    </asp:LinkButton>
                                                    <asp:LinkButton ID="btnResetPwd" runat="server" CssClass="btn btn-outline-secondary"
                                                        CommandName="ResetPassword" CommandArgument='<%# Eval("UserId") %>' ToolTip="Reset Password">
                                                    <i class="fa-solid fa-key"></i>
                                                    </asp:LinkButton>
                                                    <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger"
                                                        CommandName="DeleteUser" CommandArgument='<%# Eval("UserId") %>'
                                                        OnClientClick="return ShowConfirm(this,'Delete Record?','The user will be deactivated and hidden from lists. This can be reversed by an administrator.','warning','Delete','#d33');" ToolTip="Delete">
                                                    <i class="fa-solid fa-trash"></i>
                                                    </asp:LinkButton>
                                                </div>
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                    </Columns>
                                </asp:GridView>

                                <asp:Panel ID="pnlEmpty" runat="server" CssClass="empty-state" Visible="false">
                                    <i class="fa-solid fa-user-slash d-block"></i>
                                    <div class="fw-semibold">No users found</div>
                                    <div class="small">Try adjusting your search, or add a new user to get started.</div>
                                </asp:Panel>
                            </div>

                            <asp:HiddenField ID="hdnDeleteUserId" runat="server" />

                        </ContentTemplate>
                    </asp:UpdatePanel>

                </div>
            </div>

        </asp:Panel>

    </div>

    <script>

        function exportGrid(type) {
            toastr.info('Preparing ' + type.toUpperCase() + ' export...');
            // Wired to a server-side export handler separately
        }
    </script>

</asp:Content>
