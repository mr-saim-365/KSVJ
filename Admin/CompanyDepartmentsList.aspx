<%@ Page Title="Departments" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="CompanyDepartmentsList.aspx.cs" Inherits="CompanyDepartmentsList" %>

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

        #gvDepartments th {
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
                <h4 class="mb-0">Departments</h4>
                <small class="text-muted">Manage company departments and approval steps</small>
            </div>
            <asp:LinkButton ID="btnAddDepartment" runat="server" CssClass="btn btn-primary" OnClick="btnAddDepartment_Click">
            <i class="fa-solid fa-plus me-1"></i> Add Department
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

                <asp:UpdatePanel ID="upDepartments" runat="server">
                    <ContentTemplate>

                        <div class="table-responsive">
                            <asp:GridView ID="gvDepartments" runat="server"
                                CssClass="table table-hover align-middle"
                                AutoGenerateColumns="false"
                                DataKeyNames="DepartmentId"
                                AllowPaging="true"
                                PageSize="25"
                                OnPageIndexChanging="gvDepartments_PageIndexChanging"
                                OnRowCommand="gvDepartments_RowCommand"
                                EmptyDataText=""
                                GridLines="None">
                                <Columns>
                                                 <asp:BoundField DataField="BranchName" HeaderText="Branch" />
                                    <asp:BoundField DataField="DepartmentName" HeaderText="Department" />
                                    <asp:BoundField DataField="DepartmentCode" HeaderText="Code" />

                                    <asp:TemplateField HeaderText="Approval Steps">
                                        <ItemTemplate>
                                            <span class="steps-badge"><%# Eval("ApprovalSteps") %> step(s)</span>
                                        </ItemTemplate>
                                    </asp:TemplateField>

                                    <asp:TemplateField HeaderText="Status">
                                        <ItemTemplate>
                                            <span class='status-badge <%# Eval("StatusText").ToString() == "Active" ? "st-active" : "st-inactive" %>'>
                                                <%# Eval("StatusText") %>
                                        </span>
                                        </ItemTemplate>
                                    </asp:TemplateField>

                                    <asp:TemplateField HeaderText="Actions">
                                        <ItemTemplate>
                                            <div class="btn-group btn-group-sm">
                                                <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline-primary"
                                                    CommandName="EditDepartment" CommandArgument='<%# Eval("DepartmentId") %>' ToolTip="Edit">
                                                <i class="fa-solid fa-pen"></i>
                                            </asp:LinkButton>
                                                <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger"
                                                    CommandName="DeleteDepartment" CommandArgument='<%# Eval("DepartmentId") %>'
                                                    OnClientClick="return ShowConfirm(this,'Delete Department?','The department will be deactivated and hidden from active use. This can be reversed by an administrator.','warning','Delete','#d33');" ToolTip="Delete">
                                                <i class="fa-solid fa-trash"></i>
                                            </asp:LinkButton>
                                            </div>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                </Columns>
                            </asp:GridView>

                            <asp:Panel ID="pnlEmpty" runat="server" CssClass="empty-state" Visible="false">
                                <i class="fa-solid fa-sitemap d-block"></i>
                                <div class="fw-semibold">No departments found</div>
                                <div class="small">Try adjusting your search, or add a new department to get started.</div>
                            </asp:Panel>
                        </div>

                    </ContentTemplate>
                </asp:UpdatePanel>

            </div>
        </div>
    </div>
</asp:Content>
