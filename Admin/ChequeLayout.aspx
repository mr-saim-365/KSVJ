<%@ Page Title="Cheque Layout" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="ChequeLayout.aspx.cs" Inherits="Admin_ChequeLayout" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .cl-box { background: #fff; border-radius: .75rem; border: 1px solid #eef0f2; padding: 16px; margin-bottom: 1rem; box-shadow: 0 4px 6px -1px rgba(0,0,0,.08); }
        .cl-box label.cl-l { font-size: 12px; font-weight: 600; color: #52667d; margin-bottom: 2px; display: block; }
        #clSvg { width: 100%; max-width: 1000px; display: block; border: 1px solid #9aa7b5; background: #fff; touch-action: none; user-select: none; }
        #clSvg .f { cursor: move; } #clSvg .f:focus { outline: none; }
        #clSvg text { font-family: Helvetica, Arial, sans-serif; font-weight: 700; fill: #0b3d91; }
        #clSvg .room { fill: rgba(13,110,253,.08); stroke: #0d6efd; stroke-width: .2; stroke-dasharray: 1 .7; }
        #clSvg .sel .room { fill: rgba(253,126,20,.16); stroke: #fd7e14; stroke-width: .35; }
        #clTable th { font-size: 12px; color: #6c757d; white-space: nowrap; } #clTable td { vertical-align: middle; font-size: 13px; }
        #clTable input[type=number] { width: 84px; } #clTable tr.sel td { background: #fff4ea; }
        #clFrame { width: 100%; height: 480px; border: 1px solid #e3e8ef; border-radius: 8px; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-2">
        <div class="mb-3">
            <h4 class="mb-0">Cheque Layout</h4>
            <small class="text-muted">Where each detail goes on the cheque of each bank. All numbers are millimetres from the top-left corner of the cheque.</small>
        </div>

        <asp:Literal ID="litMsg" runat="server" EnableViewState="false" />

        <div class="cl-box">
            <div class="row g-3 align-items-end">
                <div class="col-12 col-md-5">
                    <label class="cl-l">Bank account</label>
                    <asp:DropDownList ID="ddlBank" runat="server" CssClass="form-select chzn-select" AutoPostBack="true" OnSelectedIndexChanged="ddlBank_Changed" />
                </div>
                <div class="col-6 col-md-2">
                    <label class="cl-l">Cheque width (mm)</label>
                    <asp:TextBox ID="txtWidth" runat="server" ClientIDMode="Static" CssClass="form-control " MaxLength="6" />
                </div>
                <div class="col-6 col-md-2">
                    <label class="cl-l">Cheque height (mm)</label>
                    <asp:TextBox ID="txtHeight" runat="server" ClientIDMode="Static" CssClass="form-control " MaxLength="6" />
                </div>
                <div class="col-12 col-md-3">
                    <label class="cl-l">Scan of an empty cheque (JPG, PNG)</label>
                    <asp:FileUpload ID="fuScan" runat="server" CssClass="form-control" accept="image/png,image/jpeg" />
                </div>
            </div>
            <small class="text-muted d-block mt-2">Cut the scan exactly at the edges of the cheque. Cover the account number, cheque number and the number strip at the bottom first.
                The picture is only a guide here, it is never printed. Press Save to upload it.</small>
        </div>

        <div class="cl-box">
            <p class="mb-2">Drag each detail to its place. Click one and use the arrow keys for small steps (0.5 mm). The text stands on the bottom line of its blue box. If one cannot go further right, make its Width smaller.</p>
            <svg id="clSvg" xmlns="http://www.w3.org/2000/svg" role="img" aria-label="Cheque with the details to place"></svg>

            <div class="table-responsive mt-3">
                <table class="table table-sm mb-0" id="clTable">
                    <thead><tr><th>Print</th><th>Detail</th><th>X (from left)</th><th>Y (from top)</th><th>Width</th><th>Text size</th><th>Box step</th><th>Gap after day / month</th></tr></thead>
                    <tbody></tbody>
                </table>
            </div>
            <small class="text-muted">Box step: from the start of one date box to the start of the next. Use 0 if the cheque has no date boxes.</small>

            <asp:HiddenField ID="hdnFields" runat="server" ClientIDMode="Static" />
            <asp:HiddenField ID="hdnScan" runat="server" ClientIDMode="Static" EnableViewState="false" />
        </div>

        <div class="cl-box">
            <h6>Printer</h6>
            <div class="row g-3 align-items-end">
                <div class="col-12 col-md-3">
                    <label class="cl-l">Printer</label>
                    <asp:DropDownList ID="ddlPrinter" runat="server" CssClass="form-select chzn-select" AutoPostBack="true" OnSelectedIndexChanged="ddlPrinter_Changed" />
                </div>
                <div class="col-12 col-md-3">
                    <label class="cl-l">Name</label>
                    <asp:TextBox ID="txtPrinter" runat="server" CssClass="form-control " MaxLength="100" placeholder="for example: Office HP" />
                </div>
                <div class="col-12 col-md-3">
                    <label class="cl-l">Paper and place of the cheque</label>
                    <asp:DropDownList ID="ddlMode" runat="server" CssClass="form-select chzn-select">
                        <asp:ListItem Value="cheque" Text="Page of the cheque size" />
                        <asp:ListItem Value="A4C" Text="A4 page, cheque in the centre" />
                        <asp:ListItem Value="A4L" Text="A4 page, cheque at the left" />
                        <asp:ListItem Value="A4R" Text="A4 page, cheque at the right" />
                    </asp:DropDownList>
                </div>
                <div class="col-12 col-md-3">
                    <label class="cl-l">How the cheque goes in</label>
                    <asp:DropDownList ID="ddlTurn" runat="server" CssClass="form-select chzn-select">
                        <asp:ListItem Value="0" Text="Long edge first (straight)" />
                        <asp:ListItem Value="90" Text="Short edge first, left side first" />
                        <asp:ListItem Value="270" Text="Short edge first, right side first" />
                    </asp:DropDownList>
                </div>
                <div class="col-6 col-md-2">
                    <label class="cl-l">Correction X (mm)</label>
                    <asp:TextBox ID="txtShiftX" runat="server" CssClass="form-control " MaxLength="6" />
                </div>
                <div class="col-6 col-md-2">
                    <label class="cl-l">Correction Y (mm)</label>
                    <asp:TextBox ID="txtShiftY" runat="server" CssClass="form-control " MaxLength="6" />
                </div>
                <div class="col-12 col-md-8">
                    <asp:LinkButton ID="btnSavePrinter" runat="server" CssClass="btn btn-outline-primary" OnClick="btnSavePrinter_Click" OnClientClick="clKeep();">Save printer</asp:LinkButton>
                    <asp:LinkButton ID="btnDeletePrinter" runat="server" CssClass="btn btn-outline-danger" OnClick="btnDeletePrinter_Click"
                        OnClientClick="clKeep(); return ShowConfirm(this,'Delete this printer?','Only its settings here are deleted.','warning','Delete','#d33');">Delete</asp:LinkButton>
                </div>
            </div>
            <small class="text-muted d-block mt-2">Everything too far right: X -2 moves it 2 mm left. Everything too low: Y -1 moves it 1 mm up. Only one detail wrong: move that detail above.</small>
        </div>

        <div class="cl-box d-flex align-items-center flex-wrap gap-3">
            <asp:LinkButton ID="btnTest" runat="server" CssClass="btn btn-outline-primary" OnClick="btnTest_Click" OnClientClick="clKeep();">
                <i class="fa-solid fa-print me-1"></i> Test on plain paper</asp:LinkButton>
            <asp:CheckBox ID="chkReady" runat="server" Text="&nbsp;Tested, it fits. Staff may print cheques of this bank." />
            <asp:LinkButton ID="btnSave" runat="server" CssClass="btn btn-primary" OnClick="btnSave_Click" OnClientClick="clKeep();">
                <i class="fa-solid fa-floppy-disk me-1"></i> Save layout</asp:LinkButton>
        </div>

        <asp:Panel ID="pnlPdf" runat="server" Visible="false" EnableViewState="false" CssClass="cl-box">
            <div class="alert alert-info py-2" id="clTestBox">Print this on <b>plain paper</b> with <b>Actual size</b> or <b>Scale 100%</b>. First measure the line at the bottom: it must be exactly 80 mm.
                Then hold the paper over a real cheque against the light.</div>
            <iframe id="clFrame" title="Test PDF" src="ChequeFile.ashx?t=<%= HttpUtility.UrlEncode(PdfToken) %>"></iframe>
            <a class="btn btn-outline-primary btn-sm mt-2" target="_blank" href="ChequeFile.ashx?t=<%= HttpUtility.UrlEncode(PdfToken) %>"><i class="fa-solid fa-up-right-from-square me-1"></i> Open in a new tab</a>
        </asp:Panel>
    </div>

    <script src="<%= ResolveUrl("~/js/cheque-layout.js") %>"></script>
    <script>
        document.addEventListener('DOMContentLoaded', function () {
            var box = document.getElementById('clTestBox');
            if (box) box.scrollIntoView({ block: 'start' });
        });
    </script>
</asp:Content>
