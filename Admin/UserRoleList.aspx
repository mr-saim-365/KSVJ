<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="UserRoleList.aspx.cs" Inherits="UserRoleList" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">

    <style>
        #gvRoles th {
            white-space: nowrap;
            font-size: 0.85rem;
            text-transform: uppercase;
            letter-spacing: 0.03em;
            color: #6c757d;
            border-bottom: 2px solid #eef0f2;
        }

        #gvRoles td {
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
                <h4 class="mb-0">Role Management</h4>
                <small class="text-muted">Manage system roles and access levels</small>
            </div>

            <div class="d-flex gap-2 align-items-center">
                <asp:LinkButton ID="btnBack" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnBack_Click" CausesValidation="false">
                        <i class="fa-solid fa-arrow-left me-1"></i> Back to Dashboard
                </asp:LinkButton>

                <asp:LinkButton ID="btnAddRole" runat="server" CssClass="btn btn-primary" OnClick="btnAddRole_Click">
                <i class="fa-solid fa-plus me-1"></i> Add Role
            </asp:LinkButton>


            </div>

        </div>

        <div class="card">
            <div class="card-body">

                <div class="row g-2 align-items-center mb-3">
                    <div class="col-12 col-md-5">
                        <div class="input-group">
                            <span class="input-group-text bg-white"><i class="fa-solid fa-magnifying-glass"></i></span>
                            <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control" placeholder="Search by role name..." />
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

                <asp:UpdatePanel ID="upRoles" runat="server">
                    <ContentTemplate>

                        <div class="table-responsive">
                            <asp:GridView ID="gvRoles" runat="server"
                                CssClass="table table-hover align-middle dt-grid"
                                AutoGenerateColumns="false"
                                DataKeyNames="RoleId"
                                ShowHeaderWhenEmpty="True"
                                OnRowCommand="gvRoles_RowCommand"
                                EmptyDataText=""
                                GridLines="None">
                                <Columns>
                                    <asp:BoundField DataField="RoleIDCompanyWise" HeaderText="#" />
                                    <asp:BoundField DataField="RoleName" HeaderText="Role Name" />

                                    <asp:TemplateField HeaderText="Actions">
                                        <ItemTemplate>
                                            <div class="btn-group btn-group-sm">
                                                <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline-primary"
                                                    CommandName="EditRole" CommandArgument='<%# Eval("RoleId") %>' ToolTip="Edit">
                                                <i class="fa-solid fa-pen"></i>
                                            </asp:LinkButton>
                                                <asp:LinkButton ID="btnPermissions" runat="server" CssClass="btn btn-outline-secondary"
                                                    CommandName="ManagePermissions" CommandArgument='<%# Eval("RoleId") %>' ToolTip="Manage Permissions">
                                                <i class="fa-solid fa-shield-halved"></i>
                                            </asp:LinkButton>
                                                <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger"
                                                    CommandName="DeleteRole" CommandArgument='<%# Eval("RoleId") %>'
                                                    OnClientClick="return ShowConfirm(this,'Delete Record?','The role will be deactivated and hidden from lists. This can be reversed by an administrator.','warning','Delete','#d33');" ToolTip="Delete">
                                                <i class="fa-solid fa-trash"></i>
                                            </asp:LinkButton>
                                            </div>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                </Columns>
                            </asp:GridView>

                            <asp:Panel ID="pnlEmpty" runat="server" CssClass="empty-state" Visible="false">
                                <i class="fa-solid fa-shield-halved d-block"></i>
                                <div class="fw-semibold">No roles found</div>
                                <div class="small">Try adjusting your search, or add a new role to get started.</div>
                            </asp:Panel>
                        </div>

                    </ContentTemplate>
                </asp:UpdatePanel>

            </div>
        </div>
    </div>

    <%--<script>
    document.addEventListener('click', function (e) {
        var btn = e.target.closest('.js-confirm-delete');
        if (!btn) return;

        e.preventDefault();
        var target = btn;

        Swal.fire({
            title: 'Delete this role?',
            text: 'The role will be deactivated and hidden from lists. This can be reversed by an administrator.',
            icon: 'warning',
            showCancelButton: true,
            confirmButtonText: 'Yes, delete',
            confirmButtonColor: '#d33',
            cancelButtonText: 'Cancel'
        }).then(function (result) {
            if (result.isConfirmed) {
                __doPostBack(target.name || target.getAttribute('name'), '');
            }
        });
    });
</script>--%>
</asp:Content>
