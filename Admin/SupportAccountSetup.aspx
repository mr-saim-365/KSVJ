<%@ Page Title="Payment Type Accounts" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="SupportAccountSetup.aspx.cs" Inherits="Admin_SupportAccountSetup" %>

<asp:Content ID="Content1"
    ContentPlaceHolderID="HeadContent"
    runat="server">

    <style>
        .sas-title {
            font-weight: 700;
            font-size: 20px;
        }

        .sas-sub {
            font-size: 13px;
            color: #667085;
            margin-bottom: 14px;
        }

        .sas-legend {
            padding: 10px 14px;
            margin-bottom: 14px;
            border-radius: 8px;
            background: #f6f8fa;
            font-size: 13px;
            color: #475467;
            line-height: 1.7;
        }

        .sas-edit {
            padding: 16px 18px;
            margin-bottom: 16px;
            border: 1px solid #b9d7ea;
            border-radius: 12px;
            background: #f4faff;
        }

            .sas-edit h6 {
                font-weight: 700;
                margin-bottom: 12px;
            }

        .sas-label {
            font-size: 12px;
            font-weight: 600;
            color: #475467;
            margin-bottom: 4px;
        }

        .sas-table {
            font-size: 13px;
        }

            .sas-table th {
                font-size: 12px;
                font-weight: 600;
                color: #667085;
                white-space: nowrap;
                background: #f6f8fa;
                border-bottom: 1px solid #e4e7ec;
            }

            .sas-table td {
                vertical-align: middle;
                color: #24364b;
            }

        .sas-none {
            color: #98a2b3;
        }

        .sas-bad {
            color: #b42318;
            font-weight: 600;
        }

        .sas-id {
            font-weight: 600;
        }

        a.sas-btn {
            padding: 3px 12px;
            border: 1px solid #3c8dbc;
            border-radius: 6px;
            font-size: 12px;
            font-weight: 600;
            color: #3c8dbc;
            text-decoration: none;
        }

            a.sas-btn:hover {
                background: #3c8dbc;
                color: #fff;
            }
    </style>

</asp:Content>


<asp:Content ID="Content2"
    ContentPlaceHolderID="MainContent"
    runat="server">

    <div class="container-fluid">

        <div class="card">

            <div class="card-body">

                <div class="d-flex justify-content-between align-items-center">
                    <div class="sas-title">Payment Type Accounts</div>
                    <asp:HyperLink ID="hlBack" runat="server" NavigateUrl="~/Admin/Dashboard.aspx"
                        CssClass="btn btn-outline-secondary btn-sm">
                        <i class="fa-solid fa-arrow-left"></i> Dashboard
                    </asp:HyperLink>
                </div>

                <div class="sas-sub">
                    The accounts each payment type is linked to in the chart of accounts.
                </div>

                <div class="sas-legend">
                    <b>R Account</b> is the <b>income account a receipt of this type credits</b>: Donation History
                    (Save &amp; Lock) and acknowledged online payments post to it. A receipt type without an R Account
                    cannot be posted to the ledger.
                    <b>P</b>, <b>E</b> and <b>Rv Account</b> are used by the payment, support and fee screens; change them
                    only if you know what they do. Every change is logged (who, when, old and new account).
                </div>

                <%-- EDIT --%>
                <asp:Panel ID="pnlEdit" runat="server" CssClass="sas-edit" Visible="false">

                    <h6>
                        <i class="fa-solid fa-pen-to-square me-1"></i>
                        <asp:Literal ID="litEditTitle" runat="server" />
                    </h6>

                    <div class="row g-3">
                        <div class="col-md-6">
                            <div class="sas-label">R Account (income, credited by receipts)</div>
                            <asp:DropDownList ID="ddlR" runat="server" CssClass="form-select chzn-select" />
                        </div>
                        <div class="col-md-6">
                            <div class="sas-label">P Account</div>
                            <asp:DropDownList ID="ddlP" runat="server" CssClass="form-select chzn-select" />
                        </div>
                        <div class="col-md-6">
                            <div class="sas-label">E Account</div>
                            <asp:DropDownList ID="ddlE" runat="server" CssClass="form-select chzn-select" />
                        </div>
                        <div class="col-md-6">
                            <div class="sas-label">Rv Account</div>
                            <asp:DropDownList ID="ddlRv" runat="server" CssClass="form-select chzn-select" />
                        </div>
                    </div>

                    <div class="mt-3">
                        <asp:LinkButton ID="btnSave" runat="server" CssClass="btn btn-primary" OnClick="btnSave_Click">
                            <i class="fa-solid fa-floppy-disk me-1"></i>Save
                        </asp:LinkButton>
                        <asp:LinkButton ID="btnCancel" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnCancel_Click">
                            Cancel
                        </asp:LinkButton>
                    </div>

                </asp:Panel>

                <div class="row g-2 align-items-center mb-3">
                    <div class="col-auto">
                        <span class="sas-label">Payment type group</span>
                    </div>
                    <div class="col-md-5">
                        <asp:DropDownList ID="ddlType" runat="server" CssClass="form-select"
                            AutoPostBack="true" OnSelectedIndexChanged="ddlType_SelectedIndexChanged" />
                    </div>
                </div>

                <div class="table-responsive">
                    <table class="table table-hover sas-table mb-0">
                        <thead>
                            <tr>
                                <th>Id</th>
                                <th>Payment type</th>
                                <th>R Account (income)</th>
                                <th>P Account</th>
                                <th>E Account</th>
                                <th>Rv Account</th>
                                <th class="text-end">Action</th>
                            </tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptSupport" runat="server" OnItemCommand="rptSupport_ItemCommand">
                                <ItemTemplate>
                                    <tr>
                                        <td class="sas-id" data-label="Id"><%# Eval("SupportId") %></td>
                                        <td data-label="Payment type"><%# Enc(Eval("SupportName")) %></td>
                                        <td data-label="R Account"><%# AccountCell(Eval("RAccount"), Eval("RTitle"), true) %></td>
                                        <td data-label="P Account"><%# AccountCell(Eval("PAccount"), Eval("PTitle"), false) %></td>
                                        <td data-label="E Account"><%# AccountCell(Eval("EAccount"), Eval("ETitle"), false) %></td>
                                        <td data-label="Rv Account"><%# AccountCell(Eval("RvAccount"), Eval("RvTitle"), false) %></td>
                                        <td class="text-end" data-label="">
                                            <asp:LinkButton ID="btnEdit" runat="server" CssClass="sas-btn"
                                                CommandName="EditRow" CommandArgument='<%# Eval("SupportId") %>'>
                                                <i class="fa-solid fa-pen me-1"></i>Edit
                                            </asp:LinkButton>
                                        </td>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>
                </div>

                <asp:Label ID="lblEmpty" runat="server" CssClass="sas-none d-block mt-2" />

            </div>

        </div>

    </div>

</asp:Content>
