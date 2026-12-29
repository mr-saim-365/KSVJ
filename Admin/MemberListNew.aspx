<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberListNew.aspx.cs" Inherits="MemberListNew" %>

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
            justify-content: flex-end;
            align-items: center;
            gap: 0.5rem;
        }



        #regTable thead {
            display: none;
        }

        #regTable tbody {
            display: grid;
            grid-template-columns: repeat(auto-fill, minmax(260px, 1fr));
            gap: 0.5rem;
        }

            #regTable tbody td {
                display: block;
                padding: 0;
                border: 0;
            }

        #regTable_wrapper .dt-info,
        #regTable_wrapper .dataTables_info,
        #regTable_wrapper .dt-paging,
        #regTable_wrapper .dataTables_paginate {
            margin-top: 1rem;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-3">

        <div class="d-flex justify-content-between align-items-center mb-3">
            <div>
                <h4 class="mb-0">New Request</h4>
                <small class="text-muted">Pending new member registration requests</small>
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
                                placeholder="Search by name, email, or CNIC..." />
                            <button type="button" id="btnClearMemberSearch" class="btn btn-outline-secondary" title="Clear search">
                                <i class="fa-solid fa-xmark"></i>
                            </button>
                        </div>
                    </div>
                </div>

                <asp:UpdatePanel ID="upMembers" runat="server">
                    <ContentTemplate>

                        <table id="regTable" class="member-dt dt-grid" style="width: 100%">
                            <thead>
                                <tr>
                                    <th>Member</th>
                                </tr>
                            </thead>
                            <tbody>
                                <asp:Repeater ID="rptMembers" runat="server" OnItemCommand="rptMembers_ItemCommand">
                                    <ItemTemplate>
                                        <tr>
                                            <td data-search='<%# (Eval("MemberName") + " " + Eval("EmailID") + " " + Eval("CNICNo") + " " + Eval("MemberFamilyName")).ToString().ToLower() %>'>

                                                <div class="member-card">

                                                    <div class="member-card-top">
                                                        <div class="member-avatar-wrap">
                                                            <img class="member-avatar-lg" loading="lazy" src='<%# GetAvatarUrl(Eval("PicPath")) %>' alt="" />
                                                        </div>

                                                        <div class="member-card-top-right">
                                                            <img class="member-qr <%# HasValue(Eval("CNICNo")) ? "" : "d-none" %>"
                                                                loading="lazy"
                                                                src='<%# GetMemberQrUrl(Eval("CNICNo")) %>'
                                                                alt="Member QR code" />
                                                        </div>
                                                    </div>

                                                    <asp:LinkButton runat="server"
                                                        CssClass="member-name-link"
                                                        CommandName="PreviewReg"
                                                        CommandArgument='<%# Eval("memberId") %>'
                                                        ToolTip='<%# Eval("MemberTitle") + " " + Eval("MemberName") %>'>
                                        <%# Eval("MemberTitle") %> <%# Eval("MemberName") %>
                                                    </asp:LinkButton>

                                                    <div class="member-info-line" style="margin-top: 0.5rem;">
                                                        <i class="fa-solid fa-envelope"></i><%# HasValue(Eval("EmailID")) ? Eval("EmailID") : "&mdash;" %>
                                                    </div>
                                                    <div class="member-info-line">
                                                        <i class="fa-solid fa-id-card"></i><%# HasValue(Eval("CNICNo")) ? Eval("CNICNo") : "&mdash;" %>
                                                    </div>
                                                    <div class="member-info-line">
                                                        <i class="fa-solid fa-people-roof"></i><%# HasValue(Eval("MemberFamilyName")) ? Eval("MemberFamilyName") : "&mdash;" %>
                                                    </div>

                                                    <div class="member-card-footer">
                                                        <asp:LinkButton runat="server"
                                                            CssClass="btn btn-outline-danger btn-sm"
                                                            CommandName="RejectReg"
                                                            CommandArgument='<%# Eval("memberId") %>'
                                                            OnClientClick="return ShowConfirm(this,'Reject Registration?','This request will be removed.','warning','Reject','#d33');">
                                            <i class="fa-solid fa-trash"></i>
                                                        </asp:LinkButton>
                                                        <asp:LinkButton runat="server"
                                                            CssClass="btn btn-outline-primary btn-sm"
                                                            CommandName="PreviewReg"
                                                            CommandArgument='<%# Eval("memberId") %>'>
                                            <i class="fa-solid fa-eye"></i> Preview
                                                        </asp:LinkButton>
                                                    </div>

                                                </div>
                                            </td>
                                        </tr>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </tbody>
                        </table>

                        <asp:Panel ID="pnlEmpty" runat="server" CssClass="empty-state" Visible="false">
                            <i class="fa-solid fa-user-plus d-block"></i>
                            <div class="fw-semibold">No pending registration requests</div>
                            <div class="small">New member sign-ups will show up here.</div>
                        </asp:Panel>

                    </ContentTemplate>
                </asp:UpdatePanel>

            </div>
        </div>

    </div>



</asp:Content>
