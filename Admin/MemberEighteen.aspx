<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberEighteen.aspx.cs" Inherits="MemberEighteen" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">

    <style>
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

        .member-search-group .form-control,
        .member-search-group .input-group-text {
            border-color: #9aa3b0;
        }

            .member-search-group .form-control:focus {
                border-color: #6c757d;
                box-shadow: 0 0 0 0.2rem rgba(108, 117, 125, 0.18);
            }


        .member-card {
            position: relative;
            display: flex;
            flex-direction: column;
            background: #fff;
            border: 1px solid #b9bec7;
            border-radius: 14px;
            padding: 1rem;
            transition: transform 0.15s ease, box-shadow 0.15s ease, border-color 0.15s ease;
        }

            .member-card:hover {
                transform: translateY(-3px);
                box-shadow: 0 12px 28px rgba(20, 20, 43, 0.09);
                border-color: #8b93a1;
            }

        .member-card-top {
            display: flex;
            justify-content: space-between;
            align-items: flex-start;
            margin-bottom: 0.6rem;
        }

        .child-avatar {
            width: 44px;
            height: 44px;
            border-radius: 50%;
            display: flex;
            align-items: center;
            justify-content: center;
            background: #f0f4ff;
            color: #4361ee;
            font-size: 1.15rem;
            flex: 0 0 auto;
        }

        .member-name-link {
            font-weight: 600;
            color: #20242c;
            font-size: 0.98rem;
            display: block;
            overflow: hidden;
            text-overflow: ellipsis;
            white-space: nowrap;
        }

        .member-shipno {
            font-size: 0.72rem;
            color: #8a92a3;
            font-weight: 700;
            letter-spacing: 0.03em;
            margin-bottom: 0.55rem;
        }

        .member-info-line {
            font-size: 0.8rem;
            color: #5b6373;
            display: flex;
            align-items: center;
            gap: 0.45rem;
            margin-bottom: 0.3rem;
        }

            .member-info-line i {
                width: 14px;
                color: #adb5bd;
            }

        .member-card-footer {
            margin-top: auto;
            padding-top: 0.6rem;
            border-top: 1px dashed #eef0f2;
            display: flex;
            justify-content: space-between;
            align-items: center;
        }

        #childTable thead { display: none; }
#childTable tbody {
    display: grid;
    grid-template-columns: repeat(auto-fill, minmax(260px, 1fr));
    gap:0.5rem;

}
#childTable tbody td { padding: 0; border: 0; }

#childTable_wrapper .dt-info,
#childTable_wrapper .dataTables_info,
#childTable_wrapper .dt-paging,
#childTable_wrapper .dataTables_paginate { margin-top: 1rem; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-3">

        <div class="d-flex justify-content-between align-items-center mb-3">
            <div>
                <h4 class="mb-0">Over 18, Non-Member</h4>
                <small class="text-muted">Children aged 18+ who are not yet registered as members</small>
            </div>
            <asp:HyperLink ID="hlBackToDashboard" runat="server" NavigateUrl="~/Admin/Dashboard.aspx" CssClass="btn btn-outline-secondary" ToolTip="Back to Dashboard">
                <i class="fa-solid fa-arrow-left"></i> Dashboard
            </asp:HyperLink>
        </div>

        <div class="card">
            <div class="card-body">

                <div class="row g-2 align-items-center mb-3">
                    <div class="col-12">
                        <div class="input-group member-search-group">
                            <span class="input-group-text bg-white"><i class="fa-solid fa-magnifying-glass"></i></span>
                            <asp:TextBox
                                ID="txtSearch"
                                runat="server"
                                CssClass="form-control live-search"
                                placeholder="Search by family name, child name, father, or cell..." />
                            <button type="button" id="btnClearMemberSearch" class="btn btn-outline-secondary" title="Clear search">
                                <i class="fa-solid fa-xmark"></i>
                            </button>
                        </div>
                    </div>
                </div>

                <asp:UpdatePanel ID="upMembers" runat="server">
                    <ContentTemplate>

                        <table id="childTable" class="member-dt dt-grid" style="width: 100%">
                            <thead>
                                <tr>
                                    <th>Child</th>
                                </tr>
                            </thead>
                            <tbody>
                                <asp:Repeater ID="rptMembers" runat="server">
                                    <ItemTemplate>
                                        <tr>
                                            <td data-search='<%# (Eval("MemberFamilyName") + " " + Eval("ChildName") + " " + Eval("MemeberFather") + " " + Eval("CellNo")).ToString().ToLower() %>'>

                                                <div class="member-card">

                                                    <div class="member-card-top">
                                                        <div class="child-avatar"><i class="fa-solid fa-user"></i></div>
                                                    </div>

                                                    <span class="member-name-link" title='<%# Eval("ChildName") %>'><%# Eval("ChildName") %></span>
                                                    <div class="member-shipno"><%# Eval("MemberFamilyName") %></div>

                                                    <div class="member-info-line">
                                                        <i class="fa-solid fa-venus-mars"></i><%# HasValue(Eval("Genders")) ? Eval("Genders") : "&mdash;" %>
                                                    </div>
                                                    <div class="member-info-line">
                                                        <i class="fa-solid fa-user-tie"></i><%# HasValue(Eval("MemeberFather")) ? Eval("MemeberFather") : "&mdash;" %>
                                                    </div>
                                                    <div class="member-info-line">
                                                        <i class="fa-solid fa-phone"></i><%# HasValue(Eval("CellNo")) ? Eval("CellNo") : "&mdash;" %>
                                                    </div>
                                                    <div class="member-info-line">
                                                        <i class="fa-solid fa-droplet"></i><%# HasValue(Eval("BloodGroup")) ? Eval("BloodGroup") : "&mdash;" %>
                                                    </div>

                                                    <div class="member-card-footer">
                                                        <span class="text-muted small"><%# FormatDob(Eval("DOB")) %></span>
                                                        <span class="badge bg-light text-dark border"><%# Eval("Age") %></span>
                                                    </div>

                                                </div>
                                            </td>
                                        </tr>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </tbody>
                        </table>

                        <asp:Panel ID="pnlEmpty" runat="server" CssClass="empty-state" Visible="false">
                            <i class="fa-solid fa-users d-block"></i>
                            <div class="fw-semibold">No matching children found</div>
                            <div class="small">Children aged 18+ without their own member record will show up here.</div>
                        </asp:Panel>

                    </ContentTemplate>
                </asp:UpdatePanel>

            </div>
        </div>

    </div>



</asp:Content>
