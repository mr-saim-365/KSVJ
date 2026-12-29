<%@ Page Title="Donation Pivot" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="DonationPivot.aspx.cs" Inherits="Admin_DonationPivot" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .rk-page { background: #fff; border: 1px solid #d9dee5; border-radius: 8px; padding: 14px; }
        .rk-filters { background: #f6f8fb; border: 1px solid #e3e8ef; border-radius: 8px; padding: 10px 12px; margin-bottom: 12px; }
        .rk-filters label { font-size: 12px; font-weight: 600; color: #52667d; margin-bottom: 2px; }
        .rk-actions { display: flex; flex-wrap: wrap; gap: 8px; align-items: end; }
        .rk-area { overflow-x: scroll; padding-bottom: 4px; }
        .rk-area .rk-table .rk-n { min-width: 78px; }

/*        @media print {
            @page { size: A4 landscape; margin: 8mm; }
            body * { visibility: hidden !important; }
            #rkPrintArea, #rkPrintArea * { visibility: visible !important; }
            #rkPrintArea { position: absolute; left: 0; top: 0; width: 100%; }
            .rk-area { overflow: visible !important; }
            .rk-area .rk-table { font-size: 8px !important; }
        }*/

@media print {
    @page { size: A4 landscape; margin: 8mm; }
    body * { visibility: hidden !important; }
    #rkPrintArea, #rkPrintArea * { visibility: visible !important; }
    #rkPrintArea { position: absolute; left: 0; top: 0; width: 100%; }

    .rk-area { overflow: visible !important; padding: 0 !important; }

    .rk-area .rk-table {
        width: 100% !important;
        min-width: 0 !important;
        max-width: 100% !important;
        table-layout: auto !important;
        font-size: 7.5px !important;
    }

    .rk-area .rk-table th,
    .rk-area .rk-table td {
        padding: 2px 3px !important;
        min-width: 0 !important;
        width: auto !important;
    }

    /* month and total columns: no fixed minimum, keep the amount on one line */
    .rk-area .rk-table .rk-n {
        min-width: 0 !important;
        white-space: nowrap !important;
    }

    /* the nature column may wrap instead of pushing the table wider */
    .rk-area .rk-table th:first-child,
    .rk-area .rk-table td:first-child {
        white-space: normal !important;
        word-break: break-word;
    }
}
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid">
        <div class="rk-page">

            <h5 class="mb-3">Donation Pivot <small class="text-muted" style="font-size: 12px;">donations received by nature of payment, month by month (locked receipts)</small></h5>

            <div class="rk-filters">
                <div class="row g-2">
                    <div class="col-6 col-md-2">
                        <label>Fiscal Year</label>
                        <asp:DropDownList ID="ddlFiscalYear" runat="server" CssClass="chzn-select" data-chosen-width="100%" AutoPostBack="true" OnSelectedIndexChanged="ddlFiscalYear_SelectedIndexChanged" />
                    </div>
                    <div class="col-6 col-md-2">
                        <label>Date From</label>
                        <asp:TextBox ID="txtFrom" runat="server" CssClass="form-control calendar" />
                    </div>
                    <div class="col-6 col-md-2">
                        <label>Date To</label>
                        <asp:TextBox ID="txtTo" runat="server" CssClass="form-control calendar" />
                    </div>
                    <div class="col-12 col-md-3">
                        <label>Membership No (optional, one member)</label>
                        <asp:TextBox ID="txtMembershipNo" runat="server" CssClass="form-control" placeholder="all members" autocomplete="off" />
                    </div>
                    <div class="col-12 col-md-3 d-flex align-items-end">
                        <asp:Literal ID="litMember" runat="server" />
                    </div>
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
                </div>
            </div>

            <asp:HiddenField ID="hfMemberId" runat="server" />
            <asp:Literal ID="litMsg" runat="server" />

            <div id="rkPrintArea" class="rk-area">
                <asp:Literal ID="litReport" runat="server" />
            </div>

        </div>
    </div>
</asp:Content>
