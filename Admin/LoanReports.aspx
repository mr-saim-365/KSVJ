<%@ Page Title="Loan Reports" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="LoanReports.aspx.cs" Inherits="Admin_LoanReports" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .rk-page { background: #fff; border: 1px solid #d9dee5; border-radius: 8px; padding: 14px; }
        .rk-filters { background: #f6f8fb; border: 1px solid #e3e8ef; border-radius: 8px; padding: 10px 12px; margin-bottom: 12px; }
        .rk-filters label { font-size: 12px; font-weight: 600; color: #52667d; margin-bottom: 2px; }
        .rk-actions { display: flex; flex-wrap: wrap; gap: 8px; align-items: end; }
        .rk-area { overflow-x: auto; padding-bottom: 4px; }
        .rk-area .rk-table .rk-n { min-width: 74px; }

        /* S # column: left aligned and narrow (group and total rows keep their own alignment) */
        .rk-area .rk-table thead tr:first-child th:first-child { text-align: left !important; width: 1%; white-space: nowrap; }
        .rk-area .rk-table tbody tr:not(.rk-group):not(.rk-sub):not(.rk-total) td.rk-n:first-child { text-align: left; min-width: 0; }

        .rk-tabs.nav-tabs { gap: 4px; border-bottom: 2px solid #1d2440; }
        .rk-tabs.nav-tabs .nav-link { background: #eef0f6; color: #1d2440; border: 1px solid #cfd5e3; border-bottom: 0; font-weight: 600; }
        .rk-tabs.nav-tabs .nav-link:hover { background: #dde2ee; color: #1d2440; }
        .rk-tabs.nav-tabs .nav-link.active { background: #1d2440; color: #fff; border-color: #1d2440; }

        @media print {
            @page { size: A4 landscape; margin: 8mm; }
            body * { visibility: hidden !important; }
            #rkPrintArea, #rkPrintArea * { visibility: visible !important; }
            #rkPrintArea { position: absolute; left: 0; top: 0; width: 100%; }
            .rk-area { overflow: visible !important; }
            .rk-area .rk-table { font-size: 8px !important; }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid">
        <div class="rk-page">

            <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
                <h5 class="mb-0">Loan Reports <small class="text-muted" style="font-size: 12px;">loan issued, received, position, guarantors, borrower detail</small></h5>
                <div class="d-flex gap-2">
                    <asp:HyperLink ID="hlBackToDashboard" runat="server" NavigateUrl="~/Admin/Dashboard.aspx" CssClass="btn btn-outline-secondary btn-sm" ToolTip="Back to Dashboard">
                        <i class="fa-solid fa-arrow-left"></i> Dashboard
                    </asp:HyperLink>
                    <a href="LoanRegister.aspx" class="btn btn-outline-secondary btn-sm"><i class="fa-solid fa-list me-1"></i> Loan Register</a>
                </div>
            </div>

            <ul class="nav nav-tabs rk-tabs mb-3">
                <li class="nav-item"><asp:LinkButton ID="tabIssued" runat="server" CssClass="nav-link" CommandArgument="issued" OnClick="tab_Click">Loan Paid</asp:LinkButton></li>
                <li class="nav-item"><asp:LinkButton ID="tabReceived" runat="server" CssClass="nav-link" CommandArgument="received" OnClick="tab_Click">Loan Received</asp:LinkButton></li>
                <li class="nav-item"><asp:LinkButton ID="tabPosition" runat="server" CssClass="nav-link" CommandArgument="position" OnClick="tab_Click">Final Position</asp:LinkButton></li>
                <li class="nav-item"><asp:LinkButton ID="tabGuarantors" runat="server" CssClass="nav-link" CommandArgument="guarantors" OnClick="tab_Click">Guarantors</asp:LinkButton></li>
                <li class="nav-item"><asp:LinkButton ID="tabDetail" runat="server" CssClass="nav-link" CommandArgument="detail" OnClick="tab_Click">Borrower Detail</asp:LinkButton></li>
            </ul>

            <div class="rk-filters">
                <div class="row g-2">
                    <asp:DropDownList ID="ddlReport" runat="server" Visible="false">
                            <asp:ListItem Text="Loan Issued (paid to borrower, month wise)" Value="issued" />
                            <asp:ListItem Text="Loan Received (installments, month wise)" Value="received" />
                            <asp:ListItem Text="Final Loan Position" Value="position" />
                            <asp:ListItem Text="Guarantors" Value="guarantors" />
                            <asp:ListItem Text="Borrower Loan Detail" Value="detail" />
                        </asp:DropDownList>

                    <asp:PlaceHolder ID="phPeriod" runat="server">
                        <div class="col-6 col-md-2">
                            <label>Fiscal Year</label>
                            <asp:DropDownList ID="ddlFiscalYear" runat="server" CssClass="chzn-select" data-chosen-width="100%" AutoPostBack="true" OnSelectedIndexChanged="ddlFiscalYear_SelectedIndexChanged" />
                        </div>
                        <div class="col-6 col-md-2">
                            <label>Date From</label>
                            <asp:TextBox ID="txtFrom" runat="server" CssClass="form-control" TextMode="Date" />
                        </div>
                    </asp:PlaceHolder>

                    <asp:PlaceHolder ID="phTo" runat="server">
                        <div class="col-6 col-md-2">
                            <label><asp:Literal ID="litToLabel" runat="server" Text="Date To" /></label>
                            <asp:TextBox ID="txtTo" runat="server" CssClass="form-control" TextMode="Date" />
                        </div>
                    </asp:PlaceHolder>

                    <asp:PlaceHolder ID="phFilters" runat="server">
                        <div class="col-6 col-md-1">
                            <label>Category</label>
                            <asp:DropDownList ID="ddlCategory" runat="server" CssClass="chzn-select" data-chosen-width="100%" AutoPostBack="true" OnSelectedIndexChanged="filter_Changed" />
                        </div>
                        <div class="col-6 col-md-2">
                            <label>Status</label>
                            <asp:DropDownList ID="ddlStatus" runat="server" CssClass="chzn-select" data-chosen-width="100%" AutoPostBack="true" OnSelectedIndexChanged="filter_Changed">
                                <asp:ListItem Text="All" Value="" />
                                <asp:ListItem Text="Running" Value="Running" />
                                <asp:ListItem Text="Cleared" Value="Cleared" />
                                <asp:ListItem Text="Not paid" Value="Not paid" />
                            </asp:DropDownList>
                        </div>
                    </asp:PlaceHolder>

                    <asp:PlaceHolder ID="phBorrower" runat="server" Visible="false">
                        <div class="col-12 col-md-5">
                            <label>Borrower</label>
                            <asp:DropDownList ID="ddlLoan" runat="server" CssClass="chzn-select" data-chosen-width="100%" AutoPostBack="true" OnSelectedIndexChanged="filter_Changed" />
                        </div>
                    </asp:PlaceHolder>
                </div>
                <div class="rk-actions mt-2">
                    <asp:LinkButton ID="btnShow" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnShow_Click">
                        <i class="fa-solid fa-table-list me-1"></i> Show</asp:LinkButton>
                    <button type="button" id="btnPrint" runat="server" class="btn btn-outline-secondary btn-sm" onclick="window.print();" visible="false">
                        <i class="fa-solid fa-print me-1"></i> Print</button>
                    <asp:LinkButton ID="btnPdf" runat="server" CssClass="btn btn-danger btn-sm" OnClick="btnPdf_Click">
                        <i class="fa-solid fa-file-pdf me-1"></i> PDF</asp:LinkButton>
                    <asp:LinkButton ID="btnExcel" runat="server" CssClass="btn btn-success btn-sm" OnClick="btnExcel_Click">
                        <i class="fa-solid fa-file-excel me-1"></i> Excel</asp:LinkButton>
                    <asp:LinkButton ID="btnExcelAll" runat="server" CssClass="btn btn-outline-success btn-sm" OnClick="btnExcelAll_Click"
                        ToolTip="One workbook: Loan Issued, Loan Rcvd, Final Loan Position, Guarantors and a P. Out sheet per borrower (fiscal year / dates, category and status chosen above)">
                        <i class="fa-solid fa-file-excel me-1"></i> Excel (all sheets)</asp:LinkButton>
                </div>
            </div>

            <asp:Literal ID="litMsg" runat="server" />

            <div id="rkPrintArea" class="rk-area">
                <asp:Literal ID="litReport" runat="server" />
            </div>

        </div>
    </div>
</asp:Content>
