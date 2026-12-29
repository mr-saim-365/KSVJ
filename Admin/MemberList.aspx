<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberList.aspx.cs" Inherits="MemberList" %>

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

        .member-menu-item {
            display: flex !important;
            align-items: center;
            padding: 4px 16px;
            white-space: nowrap;
            width: 100%;
            text-decoration: none !important;
            transition: all 0.18s ease;
        }

            .member-menu-item:hover {
                transform: translateX(2px);
            }

        /* Icon container */
        .menu-icon {
            width: 38px;
            height: 38px;
            min-width: 38px;
            display: flex;
            align-items: center;
            justify-content: center;
            border-radius: 10px;
            font-size: 15px;
            transition: transform 0.18s ease;
        }

        .member-menu-item:hover .menu-icon {
            transform: scale(1.06);
        }

        /* Text container */
        .menu-content {
            display: flex;
            flex-direction: column;
            min-width: 0;
            margin-left: 11px;
        }

        /* Main title */
        .menu-item-title {
            font-size: 13px;
            font-weight: 600;
            color: #252a34;
            line-height: 1.4;
        }

        /* Small description */
        .menu-item-description {
            margin-top: 2px;
            font-size: 10.5px;
            color: #9299a5;
            line-height: 1.35;
        }

        /* Right arrow */
        .menu-arrow {
            margin-left: auto;
            margin-right: 4px;
            font-size: 9px;
            color: #b6bdc8;
            transition: all 0.18s ease;
        }

        /* compact action menu */
        .member-card-actions .dropdown-menu {
            min-width: 0;
            padding: 4px !important;
        }

            .member-card-actions .dropdown-menu .py-2 {
                padding-top: 3px !important;
                padding-bottom: 3px !important;
            }

        .member-card-actions .member-menu-item {
            padding: 2px 10px;
        }

        .member-card-actions .menu-icon {
            width: 26px;
            height: 26px;
            min-width: 26px;
            border-radius: 7px;
            font-size: 12px;
        }

        .member-card-actions .menu-content {
            margin-left: 8px;
        }

        .member-card-actions .menu-item-title {
            font-size: 12.5px;
            line-height: 1.3;
        }

        .member-card-actions .menu-item-description,
        .member-card-actions .menu-arrow {
            display: none;
        }

        .member-menu-item:hover .menu-arrow {
            color: #6c757d;
            transform: translateX(2px);
        }

        .member-search-group .form-control,
        .member-search-group .input-group-text {
            border-color: #9aa3b0;
        }

            .member-search-group .form-control:focus {
                border-color: #6c757d;
                box-shadow: 0 0 0 0.2rem rgba(108, 117, 125, 0.18);
            }

        /* ---- Member card grid ---- */
        .member-grid {
            display: grid;
            grid-template-columns: repeat(auto-fill, minmax(260px, 1fr));
            gap: 1rem;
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
            margin-bottom: 0.75rem;
        }

        .member-avatar-wrap {
            position: relative;
            width: 56px;
            height: 56px;
            flex: 0 0 auto;
        }

        .member-avatar-lg {
            width: 56px;
            height: 56px;
            border-radius: 50%;
            object-fit: cover;
            box-shadow: 0 0 0 1px #eef0f2;
        }

        .status-dot {
            position: absolute;
            right: 1px;
            bottom: 1px;
            width: 13px;
            height: 13px;
            border-radius: 50%;
            border: 2px solid #fff;
        }

            .status-dot.status-active {
                background: #22c55e;
            }

            .status-dot.status-inactive {
                background: #adb5bd;
            }

        .member-card-top-right {
            display: flex;
            align-items: center;
            gap: 8px;
        }

        .member-qr {
            width: 60px;
            height: 60px;
            border-radius: 6px;
            border: 1px solid #eef0f2;
            object-fit: contain;
            background: #fff;
        }

        .member-card-actions .btn {
            border: none;
            background: transparent;
            color: #adb5bd;
            padding: 0.25rem 0.5rem;
        }

            .member-card-actions .btn:hover,
            .member-card-actions .btn:focus {
                color: #3b6fe0;
                background: #f4f6fb;
            }

        .member-name-link {
            font-weight: 600;
            color: #20242c;
            text-decoration: none;
            font-size: 0.98rem;
            display: block;
            overflow: hidden;
            text-overflow: ellipsis;
            white-space: nowrap;
        }

            .member-name-link:hover {
                color: #3b6fe0;
                text-decoration: underline;
            }

        .member-shipno {
            font-size: 0.72rem;
            color: #8a92a3;
            font-weight: 700;
            letter-spacing: 0.03em;
            margin-bottom: 0.55rem;
        }

        .member-meta-row {
            display: flex;
            gap: 0.35rem;
            flex-wrap: wrap;
            margin-bottom: 0.6rem;
        }

            .member-meta-row .badge {
                font-weight: 500;
                font-size: 0.7rem;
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
            padding-top: 0.75rem;
            border-top: 1px dashed #eef0f2;
            display: flex;
            justify-content: space-between;
            align-items: center;
        }

        .dues-pill {
            border: none;
            background: none;
            padding: 0;
            font-weight: 700;
            font-size: 0.85rem;
            text-decoration: none;
        }

            .dues-pill.due {
                color: #dc3545;
            }

            .dues-pill.credit {
                color: #198754;
            }

            .dues-pill.clear {
                color: #8a92a3;
            }

            .dues-pill:hover {
                text-decoration: underline;
            }

        .badge {
            font-size: 12px !important;
        }

        /* Rendered server-side on cards past the first page so they start
           hidden before any script runs - avoids a flash of the full,
           unpaginated list on first paint. */
        .member-card.member-card-hidden {
            display: none;
        }

   #memberTable thead { display: none; }
#memberTable tbody {
    display: grid;
    grid-template-columns: repeat(auto-fill, minmax(260px, 1fr));
    gap: 0.5rem;
}

#memberTable tbody td { display: block; padding: 0; border: 0; }

.ml-pager a { display: inline-block; min-width: 32px; padding: 4px 10px; margin: 0 2px; border: 1px solid #dee2e6; border-radius: 6px; text-align: center; font-size: 0.85rem; text-decoration: none; color: #0d6efd; background: #fff; }
.ml-pager a.current { background: #5b50d6; border-color: #5b50d6; color: #fff; font-weight: 600; pointer-events: none; }

/* DataTables pager/info spacing */
#memberTable_wrapper .dt-info,
#memberTable_wrapper .dataTables_info { margin-top: 1rem; }
#memberTable_wrapper .dt-paging,
#memberTable_wrapper .dataTables_paginate { margin-top: 1rem; }
    </style>

</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-3">

        <div class="d-flex justify-content-between align-items-center mb-3">
            <div>
                <h4 class="mb-0">Members</h4>
                <small class="text-muted">Manage member records</small>
            </div>
            <div class="d-flex align-items-center gap-2">
                <asp:HyperLink ID="hlBackToDashboard" runat="server" NavigateUrl="~/Admin/Dashboard.aspx" CssClass="btn btn-outline-secondary" ToolTip="Back to Dashboard">
                    <i class="fa-solid fa-arrow-left"></i> Dashboard
                </asp:HyperLink>
                <asp:HyperLink ID="hlPrintReport" runat="server" NavigateUrl="~/Admin/MemberListDetail.aspx" CssClass="btn btn-outline-secondary" ToolTip="Members List Detail: print, PDF or Excel">
                    <i class="fa-solid fa-print"></i> Print
                </asp:HyperLink>
                <asp:LinkButton ID="btnDeleted" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnDeleted_Click" Visible="false" CausesValidation="false" />
                <asp:LinkButton ID="btnAddMember" runat="server" CssClass="btn btn-primary" OnClick="btnAddMember_Click">
                <i class="fa-solid fa-plus "></i>
                </asp:LinkButton>
            </div>
        </div>

        <%-- Deleted members: super user only (MemberList.aspx.cs) --%>
        <asp:Panel ID="pnlDeleted" runat="server" Visible="false" CssClass="card mb-3">
            <div class="card-body">
                <div class="fw-semibold mb-2"><asp:Literal ID="litDeletedCount" runat="server" /></div>
                <div class="table-responsive">
                    <table class="table table-hover align-middle mb-0">
                        <thead>
                            <tr>
                                <th>Membership #</th>
                                <th>Name</th>
                                <th>Father Name</th>
                                <th>CNIC</th>
                                <th>Cell</th>
                                <th class="text-end">Action</th>
                            </tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptDeleted" runat="server" OnItemCommand="rptDeleted_ItemCommand">
                                <ItemTemplate>
                                    <tr>
                                        <td><%#: Eval("MemberShipNo") %></td>
                                        <td><%#: Eval("MemberName") %></td>
                                        <td><%#: Eval("MemberFatherName") %></td>
                                        <td><%#: Eval("CNICNo") %></td>
                                        <td><%#: Eval("CellNo") %></td>
                                        <td class="text-end text-nowrap">
                                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-success"
                                                CommandName="Restore" CommandArgument='<%# Eval("MemberID") %>'
                                                OnClientClick="return ShowConfirm(this,'Restore Member?','The member will appear in the member list again.','question','Restore','#198754');">
                                                <i class="fa-solid fa-rotate-left"></i> Restore
                                            </asp:LinkButton>
                                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger"
                                                CommandName="Purge" CommandArgument='<%# Eval("MemberID") %>'
                                                OnClientClick='<%# PurgeConfirm(Eval("MemberName"), Eval("MemberShipNo")) %>'>
                                                <i class="fa-solid fa-user-xmark"></i> Delete Permanently
                                            </asp:LinkButton>
                                        </td>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>
                </div>
            </div>
        </asp:Panel>

        <div class="card" id="cardMembers" runat="server">            <div class="card-body">

                <div class="row g-2 align-items-center mb-3">
                    <div class="col-12">
                        <div class="input-group member-search-group">
                            <span class="input-group-text bg-white"><i class="fa-solid fa-magnifying-glass"></i></span>
                            <asp:TextBox
                                ID="txtSearch"
                                runat="server"
                                CssClass="form-control" AutoPostBack="true" OnTextChanged="txtSearch_TextChanged"
                                placeholder="Search by name, membership no, CNIC, cell, or family..." />
                            <button type="button" id="btnClearMemberSearch" class="btn btn-outline-secondary" title="Clear search">
                                <i class="fa-solid fa-xmark"></i>
                            </button>
                        </div>
                    </div>
                </div>

                <asp:UpdatePanel ID="upMembers" runat="server">
                    <Triggers>
                        <asp:AsyncPostBackTrigger ControlID="txtSearch" EventName="TextChanged" />
                    </Triggers>
                    <ContentTemplate>

                        <%-- no "dt-grid" class: paging is done in the database (one page of cards per request), not by DataTables in the browser --%>
                        <table id="memberTable" class="member-dt" style="width: 100%">
                            <thead>
                                <tr>
                                    <th>Member</th>
                                </tr>
                            </thead>
                            <tbody>
                                <asp:Repeater ID="rptMembers" runat="server" OnItemCommand="rptMembers_ItemCommand">
                                    <ItemTemplate>
                                        <tr>
                                            <td data-search='<%# (Eval("MemberShipNo") + " " + Eval("MemberName") + " " + Eval("CNICNo") + " " + Eval("MemberFamilyName") + " " + Eval("CellNo")).ToString().ToLower() %>'>

                                                <div class="member-card">

                                                    <div class="member-card-top">
                                                        <div class="member-avatar-wrap">
                                                            <img class="member-avatar-lg" loading="lazy" src='<%# GetAvatarUrl(Eval("PicPath")) %>' alt="" />
                                                            <span class="status-dot <%# GetStatusDotClass(Eval("Status")) %>"></span>
                                                        </div>

                                                        <div class="member-card-top-right">
                                                            <img class="member-qr <%# HasValue(Eval("CNICNo")) ? "" : "d-none" %>"
                                                                loading="lazy"
                                                                src='<%# GetMemberQrUrl(Eval("CNICNo")) %>'
                                                                alt="Member QR code" />

                                                            <div class="dropdown member-card-actions">
                                                                <button type="button" class="btn btn-sm" data-bs-toggle="dropdown" aria-expanded="false">
                                                                    <i class="fa-solid fa-ellipsis-vertical"></i>
                                                                </button>

                                                                <ul class="dropdown-menu dropdown-menu-end shadow border-0 rounded-3 p-2">
                                                                    <li>
                                                                        <%-- a real link (not a postback) so "open in new tab" works --%>
                                                                        <asp:PlaceHolder runat="server" Visible='<%# CanOpenMember(Eval("MemberID")) %>'>
                                                                        <a class="rounded-2 py-2 member-menu-item"
                                                                            href='<%# ResolveUrl("~/Admin/MemberManage.aspx") %>?id=<%# Server.UrlEncode(Convert.ToString(Eval("MemberID"))) %>&mode=edit'>
                                                            <span class="menu-icon bg-primary bg-opacity-10 text-primary">
                                                                <i class="fa-solid fa-user-pen"></i>
                                                            </span>
                                                            <span class="menu-content">
                                                                <span class="menu-item-title">Member Manage</span>
                                                                <span class="menu-item-description">Edit member profile and details</span>
                                                            </span>
                                                            <i class="fa-solid fa-chevron-right menu-arrow"></i>
                                                                        </a>
                                                                        </asp:PlaceHolder>
                                                                    </li>

                                                                    <li>
                                                                        <asp:PlaceHolder runat="server" Visible='<%# CanOpenMember(Eval("MemberID")) %>'>
                                                                        <a class="rounded-2 py-2 member-menu-item"
                                                                            href='<%# ResolveUrl("~/Admin/MemberFeeReceipt.aspx") %>?id=<%# Server.UrlEncode(Convert.ToString(Eval("MemberID"))) %>'>
                                                            <span class="menu-icon bg-success bg-opacity-10 text-success">
                                                                <i class="fa-solid fa-receipt"></i>
                                                            </span>
                                                            <span class="menu-content">
                                                                <span class="menu-item-title">Donation History</span>
                                                                <span class="menu-item-description">View member donation history</span>
                                                            </span>
                                                            <i class="fa-solid fa-chevron-right menu-arrow"></i>
                                                                        </a>
                                                                        </asp:PlaceHolder>
                                                                    </li>

                                                                    <li>
                                                                        <button type="button"
                                                                            class="rounded-2 py-2 member-menu-item border-0 bg-transparent w-100 text-start"
                                                                            onclick="openMemberDocs('<%# Eval("MemberID") %>', '<%# HttpUtility.JavaScriptStringEncode(Eval("MemberName1").ToString()) %>', '<%# HttpUtility.JavaScriptStringEncode(Eval("MemberShipNo").ToString()) %>')">
                                                                            <span class="menu-icon bg-warning bg-opacity-10 text-warning">
                                                                                <i class="fa-solid fa-folder-open"></i>
                                                                            </span>
                                                                            <span class="menu-content">
                                                                                <span class="menu-item-title">Documents</span>
                                                                                <span class="menu-item-description">Upload and view member documents</span>
                                                                            </span>
                                                                            <i class="fa-solid fa-chevron-right menu-arrow"></i>
                                                                        </button>
                                                                    </li>

                                                                    <li>
                                                                        <hr class="dropdown-divider my-1" />
                                                                    </li>

                                                                    <li>
                                                                        <asp:LinkButton
                                                                            ID="btnDelete"
                                                                            runat="server"
                                                                            CssClass="rounded-2 py-2 member-menu-item"
                                                                            CommandName="DeleteMember"
                                                                            CommandArgument='<%# Eval("MemberID") %>'
                                                                            OnClientClick="return ShowConfirm(this,'Delete Member?','The member will be deactivated and hidden from lists. This can be reversed by an administrator.','warning','Delete','#d33');">
                                                            <span class="menu-icon bg-danger bg-opacity-10 text-danger">
                                                                <i class="fa-solid fa-trash"></i>
                                                            </span>
                                                            <span class="menu-content">
                                                                <span class="menu-item-title">Delete</span>
                                                                <span class="menu-item-description">Deactivate this member</span>
                                                            </span>
                                                            <i class="fa-solid fa-chevron-right menu-arrow"></i>
                                                                        </asp:LinkButton>
                                                                    </li>

                                                                    <asp:PlaceHolder runat="server" Visible='<%# IsSuperUser %>'>
                                                                    <li>
                                                                        <asp:LinkButton
                                                                            ID="btnPurge"
                                                                            runat="server"
                                                                            CssClass="rounded-2 py-2 member-menu-item"
                                                                            CommandName="PurgeMember"
                                                                            CommandArgument='<%# Eval("MemberID") %>'
                                                                            OnClientClick='<%# PurgeConfirm(Eval("MemberName1"), Eval("MemberShipNo")) %>'>
                                                            <span class="menu-icon bg-danger text-white">
                                                                <i class="fa-solid fa-user-xmark"></i>
                                                            </span>
                                                            <span class="menu-content">
                                                                <span class="menu-item-title text-danger">Delete Permanently</span>
                                                                <span class="menu-item-description">Only without payment or loan history</span>
                                                            </span>
                                                            <i class="fa-solid fa-chevron-right menu-arrow"></i>
                                                                        </asp:LinkButton>
                                                                    </li>
                                                                    </asp:PlaceHolder>
                                                                </ul>
                                                            </div>
                                                        </div>
                                                    </div>

                                                    <asp:LinkButton runat="server"
                                                        CssClass="member-name-link"
                                                        CommandName="MemberManage"
                                                        CommandArgument='<%# Eval("MemberID") %>'
                                                        ToolTip='<%# Eval("MemberName1") %>'>
                                        <%# Eval("MemberName1") %>
                                                    </asp:LinkButton>
                                                    <div class="member-shipno">#<%# Eval("MemberShipNo") %></div>

                                                    <div class="member-meta-row">
                                                        <span class="badge bg-light text-dark border"><%# Eval("Age181") %></span>
                                                        <span class="badge bg-light text-dark border"><%# Eval("Gender1") %></span>
                                                        <span class="badge bg-danger-subtle text-danger-emphasis <%# HasValue(Eval("BloodGroup")) ? "" : "d-none" %>">
                                                            <i class="fa-solid fa-droplet"></i><%# Eval("BloodGroup") %>
                                                        </span>
                                                    </div>

                                                    <div class="member-info-line">
                                                        <i class="fa-solid fa-id-card"></i><%# HasValue(Eval("CNICNo")) ? Eval("CNICNo") : "&mdash;" %>
                                                    </div>
                                                    <div class="member-info-line">
                                                        <i class="fa-solid fa-phone"></i><%# HasValue(Eval("CellNo")) ? Eval("CellNo") : "&mdash;" %>
                                                    </div>
                                                    <div class="member-info-line">
                                                        <i class="fa-solid fa-people-roof"></i><%# Eval("MemberFamilyName") %>
                                                    </div>

                                                    <div class="member-card-footer">
                                                        <asp:LinkButton runat="server"
                                                            CssClass='<%# "dues-pill " + GetDuesCss(Eval("Dues")) %>'
                                                            CommandName="ViewDues"
                                                            CommandArgument='<%# Eval("MemberID") %>'>
                                            <%# GetDuesText(Eval("Dues")) %>
                                                        </asp:LinkButton>
                                                        <span class="badge <%# Eval("Status").ToString() == "0" ? "bg-success-subtle text-success-emphasis" : "bg-secondary-subtle text-secondary-emphasis" %>">
                                                            <%# Eval("Statu") %>
                                                        </span>
                                                    </div>

                                                </div>
                                            </td>
                                        </tr>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </tbody>
                        </table>

                        <asp:Panel ID="pnlPager" runat="server" Visible="false"
                            CssClass="d-flex flex-wrap justify-content-between align-items-center gap-2 mt-3">
                            <div class="ml-pager">
                                <asp:Repeater ID="rptPager" runat="server" OnItemCommand="rptPager_ItemCommand">
                                    <ItemTemplate>
                                        <asp:LinkButton runat="server"
                                            CommandName="Page"
                                            CommandArgument='<%# Eval("Page") %>'
                                            CssClass='<%# Eval("Css") %>'
                                            CausesValidation="false"><%# Eval("Text") %></asp:LinkButton>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </div>
                            <div class="small text-muted">
                                <asp:Literal ID="litPageInfo" runat="server" />
                            </div>
                        </asp:Panel>

                        <asp:Panel ID="pnlEmpty" runat="server" CssClass="empty-state" Visible="false">
                            <i class="fa-solid fa-users d-block"></i>
                            <div class="fw-semibold">No members found</div>
                            <div class="small">Try adjusting your search, or add a new member to get started.</div>
                        </asp:Panel>

                    </ContentTemplate>
                </asp:UpdatePanel>



            </div>
        </div>

        <!-- Fee History Modal -->
        <div class="modal fade" id="feeHistoryModal" tabindex="-1" aria-labelledby="feeHistoryModalLabel" aria-hidden="true">
            <div class="modal-dialog modal-lg modal-dialog-centered">
                <div class="modal-content">
                    <div class="modal-header">
                        <h5 class="modal-title" id="feeHistoryModalLabel">Monthly Member Payment Detail</h5>
                        <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Close"></button>
                    </div>
                    <div class="modal-body">
                        <asp:UpdatePanel ID="upFeeHistory" runat="server">
                            <ContentTemplate>
                                <div class="table-responsive">
                                    <asp:GridView ID="gvFeeDetail" runat="server"
                                        CssClass="table table-bordered table-hover"
                                        AutoGenerateColumns="false"
                                        DataKeyNames="ID"
                                        EmptyDataText="No fee history found."
                                        GridLines="None">
                                        <Columns>
                                            <asp:BoundField DataField="Month" HeaderText="Month" />
                                            <asp:BoundField DataField="Rs" HeaderText="Amount" DataFormatString="{0:n}" />
                                            <asp:BoundField DataField="Remarks" HeaderText="Status" />
                                            <asp:BoundField DataField="BalanceOrDues" HeaderText="Balance / Dues" />
                                        </Columns>
                                    </asp:GridView>
                                </div>
                            </ContentTemplate>
                        </asp:UpdatePanel>
                    </div>
                    <div class="modal-footer">
                        <button type="button" class="btn btn-outline-secondary" data-bs-dismiss="modal">Close</button>
                    </div>
                </div>
            </div>
        </div>

        <!-- Member Documents Modal (Css/member-docs.css, js/member-docs.js) -->
        <div class="modal fade" id="memberDocsModal" tabindex="-1" aria-labelledby="memberDocsModalLabel" aria-hidden="true"
            data-url='<%= ResolveUrl("~/Admin/MemberDocUpload.ashx") %>'>
            <div class="modal-dialog modal-xl modal-dialog-centered modal-dialog-scrollable">
                <div class="modal-content">
                    <div class="modal-header py-2">
                        <h5 class="modal-title" id="memberDocsModalLabel">Documents</h5>
                        <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Close"></button>
                    </div>
                    <div class="modal-body">

                        <div class="md-upload">
                            <div class="md-fields">
                                <div>
                                    <span class="md-label">Document type</span>
                                    <div class="md-kinds">
                                        <label><input type="radio" name="mdKind" value="" checked="checked" /><span>Other</span></label>
                                        <label><input type="radio" name="mdKind" value="CNIC FRONT" /><span><i class="fa-solid fa-id-card"></i> CNIC Front</span></label>
                                        <label><input type="radio" name="mdKind" value="CNIC BACK" /><span><i class="fa-regular fa-id-card"></i> CNIC Back</span></label>
                                    </div>
                                </div>
                                <div class="md-grow">
                                    <label class="md-label" for="memberDocTitle">Document name</label>
                                    <input type="text" id="memberDocTitle" class="form-control" maxlength="200" placeholder="e.g. Application Form" />
                                </div>
                            </div>

                            <label class="md-drop" id="memberDocDrop">
                                <input type="file" id="memberDocFile" accept=".pdf,.doc,.docx,.xls,.xlsx,.jpg,.jpeg,.png,.gif" />
                                <i class="fa-solid fa-cloud-arrow-up"></i>
                                <span id="memberDocDropText">Click or drop files here (PDF / image / Word / Excel, max 3 MB each)</span>
                            </label>

                            <div class="md-hint">Choose the type and name first. Files upload as soon as you pick or drop them.</div>
                        </div>

                        <div id="memberDocsStatus" class="md-status"></div>
                        <div id="memberDocsList" class="md-grid"></div>
                        <div id="memberDocsNote" class="md-note"></div>

                    </div>
                </div>
            </div>
        </div>

    </div>

    <script>
        (function () {
            var box = document.getElementById('<%= txtSearch.ClientID %>');
            var clearBtn = document.getElementById('btnClearMemberSearch');
            var timer = null;

            function go() { __doPostBack('<%= txtSearch.UniqueID %>', ''); }

            if (box) {
                box.addEventListener('input', function () {
                    clearTimeout(timer);
                    timer = setTimeout(go, 600);
                });
                box.addEventListener('keydown', function (e) {
                    if (e.key === 'Enter') { e.preventDefault(); clearTimeout(timer); go(); }
                });
            }

            if (clearBtn) {
                clearBtn.addEventListener('click', function () {
                    if (box) { box.value = ''; box.focus(); }
                    clearTimeout(timer);
                    go();
                });
            }
        })();
    </script>

    <script>
        function showFeeHistoryModal() {
            var modalEl = document.getElementById('feeHistoryModal');
            var modal = bootstrap.Modal.getOrCreateInstance(modalEl);
            modal.show();
        }
    </script>




    <link rel="stylesheet" href="<%= ResolveUrl("~/Css/member-docs.css") %>?v=5" />
    <script src="<%= ResolveUrl("~/js/member-docs.js") %>?v=5"></script>

</asp:Content>
