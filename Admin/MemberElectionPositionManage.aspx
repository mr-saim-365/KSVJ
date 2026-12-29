<%@ Page Title="Election Positions/Sits" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberElectionPositionManage.aspx.cs" Inherits="MemberElectionPositionManage" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.css" />
    <script src="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.js"></script>

    <style>
        .form-section {
            border-radius: 0.75rem;
            border: 1px solid #eef0f2;
            padding: 1.25rem;
            margin-bottom: 1rem;
        }

        .form-section h6 {
            font-weight: 700;
            margin-bottom: 1rem;
            color: #344054;
        }

        .required-mark {
            color: #d33;
        }

        #gvPosition th {
            white-space: nowrap;
            font-size: 0.85rem;
            text-transform: uppercase;
            letter-spacing: 0.03em;
            color: #6c757d;
        }

        .status-badge {
            padding: 0.35em 0.75em;
            border-radius: 50px;
            font-size: 0.8rem;
            font-weight: 600;
        }

        .status-open {
            background-color: #d1f5e0;
            color: #0f9d58;
        }

        #gvPositionBox tr.year-head td {
            background: #eef1f6;
            font-weight: 700;
            color: #16243b;
        }

        .status-closed {
            background-color: #f1f3f5;
            color: #6c757d;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="container-fluid py-3">

    <div class="d-flex justify-content-between align-items-center mb-3">
        <div>
            <h4 class="mb-0">Election Positions / Sits</h4>
            <small class="text-muted">Manage the positions/sits contested for each election year</small>
        </div>
    </div>

    <asp:UpdatePanel ID="upContent" runat="server">
        <ContentTemplate>

            <div class="row g-2 align-items-center mb-3">
                <div class="col-12 col-md-5">
                    <label class="form-label mb-1 small text-muted">Filter by Election Year</label>
                    <asp:DropDownList ID="ddlElectionYearSearch" runat="server" CssClass="form-select chzn-select" AutoPostBack="true" OnSelectedIndexChanged="btnSearch_Click" />
                </div>
                <div class="col-6 col-md-2 align-self-end">
                    <asp:LinkButton ID="btnSearch" runat="server" CssClass="btn btn-outline-primary w-100" OnClick="btnSearch_Click" CausesValidation="false">
                        <i class="fa-solid fa-filter me-1"></i> Search
                    </asp:LinkButton>
                </div>
                <div class="col-6 col-md-2 align-self-end">
                    <asp:LinkButton ID="btnAddNew" runat="server" CssClass="btn btn-primary w-100" OnClick="btnAddNew_Click" CausesValidation="false">
                        <i class="fa-solid fa-plus me-1"></i> Add New
                    </asp:LinkButton>
                </div>
            </div>

            <asp:Panel ID="pnlPositionForm" runat="server" Visible="false" CssClass="card form-section" style="max-width:600px;">
                <h6><asp:Literal ID="litFormTitle" runat="server" Text="Add Position/Sit" /></h6>
                <asp:HiddenField ID="hdnPositionId" runat="server" />

                <div class="row g-3">
                    <div class="col-md-6">
                        <label class="form-label">Election Year <span class="required-mark">*</span></label>
                        <asp:DropDownList ID="ddlElectionYear" runat="server" CssClass="form-select chzn-select" />
                    </div>
                    <div class="col-md-6">
                        <label class="form-label">Position Name <span class="required-mark">*</span></label>
                        <asp:DropDownList ID="ddlPositionName" runat="server" CssClass="form-select" AutoPostBack="true"
                            CausesValidation="false" OnSelectedIndexChanged="ddlPositionName_Changed" />
                        <div class="form-text">Not in the list? Add it in <a href="ElectionPositionList.aspx">Position List</a>.</div>
                    </div>

                    <div class="col-md-6">
                        <label class="form-label"># of Seats <span class="required-mark">*</span></label>
                        <asp:TextBox ID="txtNoOfSeats" runat="server" CssClass="form-control" />
                        <asp:RequiredFieldValidator runat="server" ControlToValidate="txtNoOfSeats"
                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="PositionForm"
                            ErrorMessage="Number of seats is required." />
                    </div>
                    <div class="col-md-6">
                        <label class="form-label">Opposed / Unopposed</label>
                        <asp:DropDownList ID="ddlVotingRequired" runat="server" CssClass="form-select chzn-select">
                            <asp:ListItem Text="Opposed" Value="1" Selected="True" />
                            <asp:ListItem Text="Unopposed" Value="0" />
                        </asp:DropDownList>
                    </div>
                </div>

                <div class="d-flex justify-content-end gap-2 mt-3">
                    <asp:LinkButton ID="btnFormCancel" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnFormCancel_Click" CausesValidation="false">
                        Cancel
                    </asp:LinkButton>
                    <asp:LinkButton ID="btnSavePosition" runat="server" CssClass="btn btn-primary" OnClick="btnSavePosition_Click" ValidationGroup="PositionForm">
                        <i class="fa-solid fa-floppy-disk me-1"></i> Save
                    </asp:LinkButton>
                </div>
            </asp:Panel>

            <div class="table-responsive" id="gvPositionBox">
                <asp:GridView ID="gvPosition" runat="server"
                    CssClass="table table-hover align-middle"
                    AutoGenerateColumns="false"
                    DataKeyNames="ElectionPositionID"
                    OnRowCommand="gvPosition_RowCommand"
                    OnRowDataBound="gvPosition_RowDataBound"
                    ShowHeaderWhenEmpty="True"
                    EmptyDataText=""
                    GridLines="None">
                    <Columns>
                        <asp:BoundField DataField="OrderID" HeaderText="Position Order" />
                        <asp:BoundField DataField="PositionName" HeaderText="Position Name" />
                        <asp:BoundField DataField="Sits" HeaderText="No of Sits" />
                        <asp:BoundField DataField="VotingRequired1" HeaderText="Opposed / Unopposed" />
                        <asp:TemplateField HeaderText="Election Status">
                            <ItemTemplate>
                                <span class='status-badge <%# Eval("ElectionStatus").ToString() == "Open" ? "status-open" : "status-closed" %>'>
                                    <%# Eval("ElectionStatus") %>
                                </span>
                            </ItemTemplate>
                        </asp:TemplateField>

                        <asp:TemplateField HeaderText="Actions">
                            <ItemTemplate>
                                <div class="btn-group btn-group-sm">
                                    <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline-primary"
                                        CommandName="EditPosition" CommandArgument='<%# Eval("ElectionPositionID") %>' ToolTip="Edit">
                                        <i class="fa-solid fa-pen"></i>
                                    </asp:LinkButton>
                                    <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger"
                                        CommandName="DeletePosition" CommandArgument='<%# Eval("ElectionPositionID") %>'
                                        OnClientClick="return ShowConfirm(this,'Delete Position?','A record that is in use cannot be deleted. Otherwise it moves to the Recycle Bin.','warning','Delete','#d33');" ToolTip="Delete">
                                        <i class="fa-solid fa-trash"></i>
                                    </asp:LinkButton>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>

        </ContentTemplate>
    </asp:UpdatePanel>
</div>

<script>
    // a heading row for each election year, above its positions
    Sys.Application.add_load(function () {
        var table = document.querySelector('#gvPositionBox table');
        if (!table || table.querySelector('tr.year-head')) return;
        var last = null;
        Array.prototype.slice.call(table.querySelectorAll('tr[data-year]')).forEach(function (row) {
            var year = row.getAttribute('data-year');
            if (year === last) return;
            last = year;
            var head = document.createElement('tr'), cell = document.createElement('td');
            head.className = 'year-head';
            cell.colSpan = row.cells.length;
            cell.textContent = 'Election Year ' + year;
            head.appendChild(cell);
            row.parentNode.insertBefore(head, row);
        });
    });
</script>
</asp:Content>
