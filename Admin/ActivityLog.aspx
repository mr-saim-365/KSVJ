<%@ Page Title="Activity Log" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="ActivityLog.aspx.cs" Inherits="ActivityLog" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.css" />
    <script src="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.js"></script>

    <style>
        .action-badge {
            padding: 0.3em 0.7em;
            border-radius: 50px;
            font-size: 0.78rem;
            font-weight: 600;
        }

        .action-created { background-color: #d1f5e0; color: #0f9d58; }
        .action-updated  { background-color: #fff2d6; color: #e08e0b; }
        .action-deleted  { background-color: #fde2e1; color: #d33; }
        .action-other    { background-color: #f1f3f5; color: #6c757d; }

        #gvLog th {
            white-space: nowrap;
            font-size: 0.8rem;
            text-transform: uppercase;
            letter-spacing: 0.03em;
            color: #6c757d;
            border-bottom: 2px solid #eef0f2;
        }

        #gvLog td {
            vertical-align: middle;
            font-size: 0.9rem;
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
            <h4 class="mb-0">Activity Log</h4>
            <small class="text-muted">Audit trail of create/update/delete actions across the system</small>
        </div>
        <asp:LinkButton ID="btnRefresh" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnRefresh_Click">
            <i class="fa-solid fa-rotate me-1"></i> Refresh
        </asp:LinkButton>
    </div>

    <div class="card mb-3">
        <div class="card-body">
            <div class="row g-2 align-items-end">
                <div class="col-6 col-md-2">
                    <label class="form-label small mb-1">Table</label>
                    <asp:DropDownList ID="ddlTable" runat="server" CssClass="form-select">
                        <asp:ListItem Text="All Tables" Value="" />
                        <asp:ListItem Text="Users" Value="User_mst" />
                        <asp:ListItem Text="Roles" Value="User_RoleType" />
                    </asp:DropDownList>
                </div>
                <div class="col-6 col-md-2">
                    <label class="form-label small mb-1">Action</label>
                    <asp:DropDownList ID="ddlAction" runat="server" CssClass="form-select">
                        <asp:ListItem Text="All Actions" Value="" />
                        <asp:ListItem Text="Created" Value="Created" />
                        <asp:ListItem Text="Updated" Value="Updated" />
                        <asp:ListItem Text="Deleted" Value="Deleted" />
                    </asp:DropDownList>
                </div>
                <div class="col-6 col-md-2">
                    <label class="form-label small mb-1">From</label>
                    <asp:TextBox ID="txtDateFrom" runat="server" CssClass="form-control" TextMode="Date" />
                </div>
                <div class="col-6 col-md-2">
                    <label class="form-label small mb-1">To</label>
                    <asp:TextBox ID="txtDateTo" runat="server" CssClass="form-control" TextMode="Date" />
                </div>
                <div class="col-6 col-md-2">
                    <label class="form-label small mb-1">Show last</label>
                    <asp:DropDownList ID="ddlTopN" runat="server" CssClass="form-select">
                        <asp:ListItem Text="200 records" Value="200" Selected="True" />
                        <asp:ListItem Text="500 records" Value="500" />
                        <asp:ListItem Text="1000 records" Value="1000" />
                    </asp:DropDownList>
                </div>
                <div class="col-6 col-md-2">
                    <asp:LinkButton ID="btnApply" runat="server" CssClass="btn btn-primary w-100" OnClick="btnApply_Click">
                        <i class="fa-solid fa-filter me-1"></i> Apply
                    </asp:LinkButton>
                </div>
            </div>
        </div>
    </div>

    <div class="card">
        <div class="card-body">
            <asp:UpdatePanel ID="upLog" runat="server">
                <ContentTemplate>

                    <div class="table-responsive">
                        <asp:GridView ID="gvLog" runat="server"
                            CssClass="table table-hover align-middle"
                            AutoGenerateColumns="false"
                            DataKeyNames="HistoryId"
                            AllowPaging="true"
                            PageSize="25"
                            OnPageIndexChanging="gvLog_PageIndexChanging"
                            EmptyDataText=""
                            GridLines="None">
                            <Columns>
                                <asp:BoundField DataField="ExecDateText" HeaderText="Date/Time" />
                                <asp:BoundField DataField="TableName" HeaderText="Table" />

                                <asp:TemplateField HeaderText="Action">
                                    <ItemTemplate>
                                        <span class='action-badge <%# GetActionBadgeClass(Eval("WorkDid")) %>'><%# Eval("WorkDid") %></span>
                                    </ItemTemplate>
                                </asp:TemplateField>

                                <asp:BoundField DataField="UserName" HeaderText="User" />
                                <asp:BoundField DataField="RecordId" HeaderText="Record ID" />
                                <asp:BoundField DataField="Remarks" HeaderText="Details" />
                                <asp:BoundField DataField="IPAddress" HeaderText="IP Address" />
                                <asp:BoundField DataField="MachineName" HeaderText="Server/Machine Name" />
                            </Columns>
                        </asp:GridView>

                        <asp:Panel ID="pnlEmpty" runat="server" CssClass="empty-state" Visible="false">
                            <i class="fa-solid fa-clock-rotate-left d-block"></i>
                            <div class="fw-semibold">No activity found</div>
                            <div class="small">Try widening the date range or clearing filters.</div>
                        </asp:Panel>
                    </div>

                    <small class="text-muted">
                        <asp:Literal ID="litSummary" runat="server" />
                    </small>

                </ContentTemplate>
            </asp:UpdatePanel>
        </div>
    </div>
</div>
</asp:Content>
