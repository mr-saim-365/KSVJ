<%@ Page Title="Contributor List" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberElectionContributorList.aspx.cs" Inherits="MemberElectionContributorList" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.css" />
    <script src="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.js"></script>

    <style>
        #gvContributorBox th {
            white-space: nowrap;
            font-size: 0.8rem;
            text-transform: uppercase;
            letter-spacing: 0.03em;
            color: #6c757d;
        }

        #gvContributorBox tr.group-head td {
            background: #eef1f6;
            font-weight: 700;
            color: #16243b;
        }

        .contributor-pic {
            width: 48px;
            height: 48px;
            border-radius: 50%;
            object-fit: cover;
            border: 1px solid #dee2e6;
        }

        .cl-name { font-weight: 700; color: #16243b; }
        .cl-small { font-size: 0.82rem; color: #6c757d; }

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

        .status-closed {
            background-color: #f1f3f5;
            color: #6c757d;
        }

        .required-mark {
            color: #d33;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="container-fluid py-3">

    <div class="d-flex justify-content-between align-items-center mb-3">
        <div>
            <h4 class="mb-0">Contributor List</h4>
            <small class="text-muted">Nominees for each election position</small>
        </div>
        <asp:LinkButton ID="btnAddNew" runat="server" CssClass="btn btn-primary" OnClick="btnAddNew_Click">
            <i class="fa-solid fa-plus me-1"></i> Add New
        </asp:LinkButton>
    </div>

    <asp:UpdatePanel ID="upContent" runat="server">
        <ContentTemplate>

            <div class="row g-2 align-items-end mb-3">
                <div class="col-12 col-md-4">
                    <label class="form-label mb-1 small text-muted">Election Year <span class="required-mark">*</span></label>
                    <asp:DropDownList ID="ddlElectionYearSearch" runat="server" CssClass="form-select chzn-select" AutoPostBack="true" OnSelectedIndexChanged="btnSearch_Click" />
                </div>
                <div class="col-6 col-md-2">
                    <asp:LinkButton ID="btnSearch" runat="server" CssClass="btn btn-outline-primary w-100" OnClick="btnSearch_Click" CausesValidation="false">
                        <i class="fa-solid fa-filter me-1"></i> Search
                    </asp:LinkButton>
                </div>
                <div class="col-12 col-md-6 text-md-end">
                    <asp:Label ID="lblSummary" runat="server" />
                </div>
            </div>

            <div class="table-responsive" id="gvContributorBox">
                <asp:GridView ID="gvContributor" runat="server"
                    CssClass="table table-hover align-middle"
                    AutoGenerateColumns="false"
                    DataKeyNames="ElectionContributorsID"
                    ShowHeaderWhenEmpty="True"
                    OnRowCommand="gvContributor_RowCommand"
                    OnRowDataBound="gvContributor_RowDataBound"
                    EmptyDataText="No contributors for this election year yet."
                    GridLines="None">
                    <Columns>
                        <asp:TemplateField HeaderText="Contributor">
                            <ItemTemplate>
                                <div class="d-flex align-items-center gap-3">
                                    <asp:Image runat="server" ID="imgContributor" CssClass="contributor-pic" ImageUrl='<%# Eval("PicPath") %>' onerror="this.onerror=null;this.src='../Images/avatar.jpg';" />
                                    <div>
                                        <div class="cl-name"><%#: Eval("MemberName") %></div>
                                        <div class="cl-small"><%#: Eval("MemberFatherName") %> &middot; <%#: Eval("FamilyName") %></div>
                                        <div class="cl-small"><%#: Eval("MemberShipNo") %></div>
                                    </div>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="RecommendedName1" HeaderText="Proposed By" />
                        <asp:BoundField DataField="RecommendedName2" HeaderText="Seconded By" />
                        <asp:TemplateField HeaderText="Computer" ItemStyle-HorizontalAlign="Right" HeaderStyle-HorizontalAlign="Right">
                            <ItemTemplate><asp:Literal ID="litComputer" runat="server" /></ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Paper" ItemStyle-HorizontalAlign="Right" HeaderStyle-HorizontalAlign="Right">
                            <ItemTemplate><asp:Literal ID="litPaper" runat="server" /></ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Total Votes" ItemStyle-HorizontalAlign="Right" HeaderStyle-HorizontalAlign="Right" ItemStyle-Font-Bold="true">
                            <ItemTemplate><asp:Literal ID="litTotal" runat="server" /></ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="% of Voters" ItemStyle-HorizontalAlign="Right" HeaderStyle-HorizontalAlign="Right">
                            <ItemTemplate><asp:Literal ID="litPercent" runat="server" /></ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Result">
                            <ItemTemplate>
                                <span class="badge bg-success" runat="server" visible='<%# Convert.ToString(Eval("Elected1")) == "Yes" %>'>Elected</span>
                                <span class="badge bg-info text-dark" runat="server" visible='<%# Convert.ToString(Eval("Unopposed1")) == "Yes" %>'>Unopposed</span>
                                <span class="badge bg-danger" runat="server" visible='<%# Eval("Withdraw") != DBNull.Value %>'>Withdrawn <%# Eval("Withdraw", "{0:dd-MMM-yyyy}") %></span>
                            </ItemTemplate>
                        </asp:TemplateField>

                        <asp:TemplateField HeaderText="Actions">
                            <ItemTemplate>
                                <div class="btn-group btn-group-sm">
                                    <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline-primary"
                                        CommandName="EditContributor" CommandArgument='<%# Eval("ElectionContributorsID") %>' ToolTip="Edit">
                                        <i class="fa-solid fa-pen"></i>
                                    </asp:LinkButton>
                                    <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger"
                                        CommandName="DeleteContributor" CommandArgument='<%# Eval("ElectionContributorsID") %>'
                                        OnClientClick="return ShowConfirm(this,'Delete Contributor?','A record that is in use cannot be deleted. Otherwise it moves to the Recycle Bin.','warning','Delete','#d33');" ToolTip="Delete">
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
    // a heading row for each position, above its contributors
    Sys.Application.add_load(function () {
        var table = document.querySelector('#gvContributorBox table');
        if (!table || table.querySelector('tr.group-head')) return;
        var rows = Array.prototype.slice.call(table.querySelectorAll('tr[data-position]')), count = {}, last = null;
        rows.forEach(function (row) { var p = row.getAttribute('data-position'); count[p] = (count[p] || 0) + 1; });
        rows.forEach(function (row) {
            var position = row.getAttribute('data-position');
            if (position === last) return;
            last = position;
            var head = document.createElement('tr'), cell = document.createElement('td');
            head.className = 'group-head';
            cell.colSpan = row.cells.length;
            var seats = row.getAttribute('data-seats');
            var gone = rows.filter(function (r) { return r.getAttribute('data-position') === position && r.hasAttribute('data-withdrawn'); }).length;
            cell.textContent = position + (seats ? ' \u2014 ' + seats + ' seat(s), ' : ' \u2014 ') + count[position] + ' nominee(s)' + (gone ? ', ' + gone + ' withdrawn' : '');
            head.appendChild(cell);
            row.parentNode.insertBefore(head, row);
        });
    });
</script>
</asp:Content>
