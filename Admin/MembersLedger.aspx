<%@ Page Title="Member Ledger" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MembersLedger.aspx.cs" Inherits="Admin_MembersLedger" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .rk-page {
            background: #fff;
            border: 1px solid #d9dee5;
            border-radius: 8px;
            padding: 14px;
        }

        .rk-filters {
            background: #f6f8fb;
            border: 1px solid #e3e8ef;
            border-radius: 8px;
            padding: 10px 12px;
            margin-bottom: 12px;
        }

            .rk-filters label {
                font-size: 12px;
                font-weight: 600;
                color: #52667d;
                margin-bottom: 2px;
            }

        .rk-actions {
            display: flex;
            flex-wrap: wrap;
            gap: 8px;
            align-items: end;
        }

        .ledger-info {
            font-size: 13px;
            color: #344054;
            margin-bottom: 8px;
        }

        .ledger-head {
            margin-bottom: 10px;
        }

            .ledger-head .ledger-title {
                font-size: 20px;
                font-weight: 700;
                color: #212529;
                margin: 0;
            }

            .ledger-head .ledger-org {
                font-size: 13px;
                font-weight: 600;
                color: #344054;
                margin-top: 2px;
            }

            .ledger-head .ledger-meta {
                font-size: 12px;
                color: #52667d;
                margin-top: 4px;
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

        @media print {
            @page {
                size: A4 portrait;
                margin: 10mm;
            }

            body * {
                visibility: hidden !important;
            }

            #rkPrintArea, #rkPrintArea * {
                visibility: visible !important;
            }

            #rkPrintArea {
                position: absolute;
                left: 0;
                top: 0;
                width: 100%;
            }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid">
        <div class="rk-page">

            <h5 class="fw-semibold mb-3">Member Ledger</h5>

            <div class="rk-filters">
                <div class="row g-2">
                    <div class="col-12 col-md-4">
                        <label>Member</label>
                        <asp:DropDownList ID="ddlMembers" runat="server" CssClass="chzn-select" data-chosen-width="100%" />
                    </div>
                    <div class="col-12 col-md-3">
                        <label>Receipt Nature</label>
                        <asp:DropDownList ID="ddlNature" runat="server" CssClass="chzn-select" data-chosen-width="100%" />
                    </div>

                    <div class="col-6 col-md-2">
                        <label>Date From</label>
                        <asp:TextBox ID="txtFrom" runat="server" CssClass="form-control calendar" />
                    </div>
                    <div class="col-6 col-md-2">
                        <label>Date To</label>
                        <asp:TextBox ID="txtTo" runat="server" CssClass="form-control calendar" />
                    </div>
                </div>
                <div class="rk-actions mt-2">
                    <asp:LinkButton ID="btnShow" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnShow_Click" CausesValidation="false">
                        <i class="fa-solid fa-table-list me-1"></i> Proceed</asp:LinkButton>
                    <button type="button" id="btnPrint" runat="server" class="btn btn-outline-secondary btn-sm" onclick="window.print();" visible="false">
                        <i class="fa-solid fa-print me-1"></i>Print</button>
                    <asp:LinkButton ID="lnkExcel" runat="server" CssClass="btn btn-success btn-sm"
                        OnClick="lnkExcel_Click" CausesValidation="false" Visible="false">
                        <i class="fa-solid fa-file-excel me-1"></i> Excel</asp:LinkButton>
                    <asp:LinkButton ID="lnkEmail" runat="server" CssClass="btn btn-outline-success btn-sm"
                        OnClick="lnkEmail_Click" CausesValidation="false" Visible="false"
                        OnClientClick="return ShowConfirm(this,'Email the ledger to the member?','The ledger of the chosen period is sent to the email address of this member as a PDF.','question','Send','#198754');">
                        <i class="fa-solid fa-envelope me-1"></i> Email to member</asp:LinkButton>
                </div>
            </div>

            <asp:Literal ID="litEmailMsg" runat="server" EnableViewState="false" />

            <div id="rkPrintArea">
                <asp:Literal ID="litInfo" runat="server" />

                <div class="table-responsive">
                    <asp:GridView ID="gvLedger" runat="server"
                        CssClass="table table-bordered table-hover mc-cards"
                        AutoGenerateColumns="false"
                        AllowPaging="false"
                        ShowFooter="true"
                        Visible="false"
                        OnRowDataBound="gvLedger_RowDataBound">
                        <Columns>
                            <asp:BoundField DataField="Date" HeaderText="Date" ItemStyle-Width="90px" />
                            <asp:BoundField DataField="Voucher" HeaderText="Voucher" ItemStyle-Width="80px" />
                            <asp:BoundField DataField="LedgerStatus" HeaderText="Ledger" ItemStyle-Width="120px" />
                            <asp:BoundField DataField="MemberNo" HeaderText="Membership No" ItemStyle-Width="110px" ItemStyle-Wrap="false" />
                            <asp:BoundField DataField="MemberId" HeaderText="Member ID" ItemStyle-Width="70px" />
                            <asp:BoundField DataField="Nature" HeaderText="Nature of Payment" ItemStyle-Width="150px" />
                            <asp:BoundField DataField="Particulars" HeaderText="Particulars" />
                            <asp:BoundField DataField="Debit" HeaderText="Debit" DataFormatString="{0:n2}"
                                HeaderStyle-HorizontalAlign="Right" ItemStyle-HorizontalAlign="Right" ItemStyle-Width="100px" />
                            <asp:BoundField DataField="Credit" HeaderText="Credit" DataFormatString="{0:n2}"
                                HeaderStyle-HorizontalAlign="Right" ItemStyle-HorizontalAlign="Right" ItemStyle-Width="100px" />
                            <asp:BoundField DataField="Balance" HeaderText="Balance"
                                HeaderStyle-HorizontalAlign="Right" ItemStyle-HorizontalAlign="Right" ItemStyle-Width="120px" />
                        </Columns>
                    </asp:GridView>

                    <asp:Panel ID="pnlEmpty" runat="server" CssClass="empty-state" Visible="false">
                        <i class="fa-solid fa-book d-block"></i>
                        <div class="fw-semibold">No records found</div>
                        <div class="small">There are no ledger entries to display.</div>
                    </asp:Panel>
                </div>
            </div>

        </div>
    </div>
</asp:Content>
