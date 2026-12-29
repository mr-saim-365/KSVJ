<%@ Page Title="Election Year Management" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="ElectionYear.aspx.cs" Inherits="ElectionYear" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">

    <style>
        #gvFiscal th {
            white-space: nowrap;
            font-size: 0.85rem;
            text-transform: uppercase;
            letter-spacing: 0.03em;
            color: #6c757d;
            border-bottom: 2px solid #eef0f2;
        }

        #gvFiscal td {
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
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-3">

        <div class="d-flex justify-content-between align-items-center mb-3">
            <div>
                <h4 class="mb-0">Election Year Management</h4>
                <small class="text-muted">Manage Election Year</small>
            </div>
            <asp:LinkButton ID="btnAddElectionYear" runat="server" CssClass="btn btn-primary" OnClick="btnAddElectionYear_Click">
            <i class="fa-solid fa-plus me-1"></i> Add Election Year
            </asp:LinkButton>
        </div>

        <div class="card">
            <div class="card-body">

                <div class="row g-2 align-items-center mb-3">
                    <div class="col-12 col-md-5">
                        <div class="input-group">
                            <span class="input-group-text bg-white"><i class="fa-solid fa-magnifying-glass"></i></span>
                            <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control" placeholder="Search by ElectionYear name or code..." />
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

                <asp:UpdatePanel ID="upElectionYear" runat="server">
                    <ContentTemplate>

                        <div class="table-responsive">
                            <asp:GridView ID="gvFiscal" runat="server"
                                CssClass="table table-hover align-middle dt-grid"
                                AutoGenerateColumns="false"
                                DataKeyNames="ElectionYearID"
                                OnRowCommand="gvFiscal_RowCommand"
                                EmptyDataText=""
                                GridLines="None">
                                <Columns>
                                    <asp:BoundField DataField="ElectionYear" SortExpression="ElectionYear" HeaderText="Election Year"></asp:BoundField>
                                    <asp:BoundField DataField="ElectionDate" SortExpression="ElectionDate" DataFormatString="{0:dd-MM-yyyy}" HeaderText="Election Date"></asp:BoundField>
                                    <asp:BoundField DataField="StartDate" SortExpression="StartDate" DataFormatString="{0:dd-MM-yyyy}" HeaderText="Starting Period"></asp:BoundField>
                                    <asp:BoundField DataField="EndDate" SortExpression="EndDate" DataFormatString="{0:dd-MM-yyyy}" HeaderText="Ending Period"></asp:BoundField>
                                    <%--       <asp:BoundField DataField="Active" SortExpression="Active" HeaderText="Status"></asp:BoundField>--%>

                                    <asp:TemplateField HeaderText="Status">
                                        <ItemTemplate>
                                            <span class='status-badge <%# Convert.ToString(Eval("Active")) == "True" ? "status-inactive" : "status-active" %>'>
                                                <%# Convert.ToString(Eval("Active")) == "True" ? "Closed" : "Open" %>
                                            </span>
                                        </ItemTemplate>
                                    </asp:TemplateField>

                                    <asp:TemplateField HeaderText="Actions">
                                        <ItemTemplate>
                                            <span class="text-muted small" runat="server" visible='<%# Convert.ToString(Eval("Active")) == "True" %>'><i class="fa-solid fa-lock me-1"></i>Locked</span>
                                            <div class="btn-group btn-group-sm" runat="server" visible='<%# Convert.ToString(Eval("Active")) != "True" %>'>
                                                <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline-primary"
                                                    CommandName="EditYear" CommandArgument='<%# Eval("ElectionYearID") %>' ToolTip="Edit">
                                                <i class="fa-solid fa-pen"></i>
                                                </asp:LinkButton>
                                                <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger"
                                                    CommandName="DeleteYear" CommandArgument='<%# Eval("ElectionYearID") %>'
                                                    OnClientClick="return ShowConfirm(this,'Delete ElectionYear?','A record that is in use cannot be deleted. Otherwise it moves to the Recycle Bin.','warning','Delete','#d33');" ToolTip="Delete">
                                                <i class="fa-solid fa-trash"></i>
                                                </asp:LinkButton>
                                            </div>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                </Columns>
                            </asp:GridView>


                            <asp:Panel ID="pnlEmpty" runat="server" CssClass="empty-state" Visible="false">
                                <i class="fa-solid fa-globe d-block"></i>
                                <div class="fw-semibold">No Election Year found</div>
                                <div class="small">Try adjusting your search, or add a new Election Year to get started.</div>
                            </asp:Panel>
                        </div>

                    </ContentTemplate>
                </asp:UpdatePanel>

            </div>
        </div>
    </div>
</asp:Content>

