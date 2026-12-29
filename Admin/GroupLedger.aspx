<%@ Page Title="Group Ledger" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="GroupLedger.aspx.cs" Inherits="Admin_GroupLedger" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .rk-page { background: #fff; border: 1px solid #d9dee5; border-radius: 8px; padding: 14px; }
        .rk-filters { background: #f6f8fb; border: 1px solid #e3e8ef; border-radius: 8px; padding: 10px 12px; margin-bottom: 12px; }
        .rk-filters label { font-size: 12px; font-weight: 600; color: #52667d; margin-bottom: 2px; }
        .rk-actions { display: flex; flex-wrap: wrap; gap: 8px; align-items: end; }
        .rk-area { overflow-x: auto; }

        @media print {
            @page { size: A4 portrait; margin: 10mm; }
            body * { visibility: hidden !important; }
            #rkPrintArea, #rkPrintArea * { visibility: visible !important; }
            #rkPrintArea { position: absolute; left: 0; top: 0; width: 100%; }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid">
        <div class="rk-page">

            <h5 class="mb-3">Group Ledger <small class="text-muted" style="font-size:12px;">all accounts under a group, with a total for each account and a grand total (a big group, e.g. Assets, takes about half a minute)</small></h5>

            <div class="rk-filters">
                <div class="row g-2">
                    <div class="col-6 col-md-2">
                        <label>Fiscal Year</label>
                        <asp:DropDownList ID="ddlFiscalYear" runat="server" CssClass="chzn-select" data-chosen-width="100%" AutoPostBack="true" OnSelectedIndexChanged="ddlFiscalYear_SelectedIndexChanged" />
                    </div>
                    <div class="col-12 col-md-5">
                        <label>Group account</label>
                        <asp:DropDownList ID="ddlGroup" runat="server" CssClass="chzn-select" data-chosen-width="100%" />
                    </div>
                    <div class="col-6 col-md-2">
                        <label>Date From</label>
                        <asp:TextBox ID="txtFrom" runat="server" CssClass="form-control calendar"/>
                    </div>
                    <div class="col-6 col-md-2">
                        <label>Date To</label>
                        <asp:TextBox ID="txtTo" runat="server" CssClass="form-control calendar" />
                    </div>
                </div>
                <div class="rk-actions mt-2">
                    <asp:LinkButton ID="btnShow" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnShow_Click">
                        <i class="fa-solid fa-table-list me-1"></i> Proceed</asp:LinkButton>
                    <button type="button" id="btnPrint" runat="server" class="btn btn-outline-secondary btn-sm" onclick="window.print();" visible="false">
                        <i class="fa-solid fa-print me-1"></i> Print</button>
                    <asp:LinkButton ID="btnPdf" runat="server" CssClass="btn btn-danger btn-sm" OnClick="btnPdf_Click">
                        <i class="fa-solid fa-file-pdf me-1"></i> PDF</asp:LinkButton>
                    <asp:LinkButton ID="btnExcel" runat="server" CssClass="btn btn-success btn-sm" OnClick="btnExcel_Click">
                        <i class="fa-solid fa-file-excel me-1"></i> Excel</asp:LinkButton>
                    <asp:LinkButton ID="btnYearExcel" runat="server" CssClass="btn btn-dark btn-sm" OnClick="btnYearExcel_Click"
                        ToolTip="One click: the ledger of every account for the whole chosen fiscal year, as one Excel file (takes a minute or two)">
                        <i class="fa-solid fa-calendar-days me-1"></i> Whole year (Excel)</asp:LinkButton>
                    <span id="rkToggleBtns" style="display: none;">
                        <button type="button" class="btn btn-outline-secondary btn-sm" onclick="rkSetAll(false);"><i class="fa-solid fa-angles-up me-1"></i> Collapse all</button>
                        <button type="button" class="btn btn-outline-secondary btn-sm" onclick="rkSetAll(true);"><i class="fa-solid fa-angles-down me-1"></i> Expand all</button>
                    </span>
                </div>
            </div>

            <asp:Literal ID="litMsg" runat="server" />

            <div id="rkPrintArea" class="rk-area">
                <asp:Literal ID="litReport" runat="server" />
            </div>

        </div>
    </div>

    <script>
        // Collapse / expand: click an account's grey header row (or use the buttons). A collapsed account keeps its header (with the
        // closing balance) and its "Account total" row, only the transactions are hidden. Printing always prints everything.
        (function () {
            var groups = [];

            function setOpen(g, open) {
                g.open = open;
                g.caret.textContent = open ? String.fromCharCode(0x25BE) : String.fromCharCode(0x25B8);

                for (var i = 0; i < g.rows.length; i++)
                    g.rows[i].style.display = open ? '' : 'none';
            }

            window.rkSetAll = function (open) {
                for (var i = 0; i < groups.length; i++) setOpen(groups[i], open);
            };

            function init() {
                var t = document.querySelector('#rkPrintArea table.rk-table');
                if (!t || !t.tBodies.length) return;

                var rows = t.tBodies[0].rows, cur = null;

                for (var i = 0; i < rows.length; i++) {
                    var tr = rows[i];

                    if (tr.classList.contains('rk-group')) {
                        var td = tr.cells[0];
                        var caret = document.createElement('span');
                        caret.style.cssText = 'display:inline-block;width:16px;color:#52667d;';
                        td.insertBefore(caret, td.firstChild);
                        td.style.cursor = 'pointer';
                        td.title = 'Click to collapse / expand';
                        cur = { rows: [], caret: caret, open: true };
                        groups.push(cur);
                        (function (g) { td.addEventListener('click', function () { setOpen(g, !g.open); }); })(cur);
                        setOpen(cur, true);
                    } else if (cur && !tr.classList.contains('rk-sub') && !tr.classList.contains('rk-total')) {
                        cur.rows.push(tr);
                    } else if (tr.classList.contains('rk-total')) {
                        cur = null;
                    }
                }

                if (groups.length) document.getElementById('rkToggleBtns').style.display = 'inline-block';
            }

            window.addEventListener('beforeprint', function () { window.rkSetAll(true); });
            if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init); else init();
        })();
    </script>
</asp:Content>
