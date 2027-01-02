<%@ Page Title="Voucher - Account" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="VoucherEntry.aspx.cs" Inherits="Admin_VoucherEntry" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .ve-card { background: #fff; border: 1px solid #d9dee5; border-radius: 8px; padding: 18px; }
        .ve-card label.lbl { font-size: 12px; font-weight: 600; color: #52667d; margin-bottom: 2px; }
        .ve-badge { font-size: 12px; font-weight: 600; border-radius: 12px; padding: 2px 10px; vertical-align: middle; }
        .ve-badge.posted { background: #d1e7dd; color: #0f5132; }
        .ve-badge.draft { background: #fff3cd; color: #664d03; }
        .ve-badge.closed { background: #f8d7da; color: #842029; }
        .ve-add { background: #f6f8fb; border: 1px solid #e3e8ef; border-radius: 8px; padding: 10px 12px; }
        table.ve-lines th { background: #2c3e50; color: #fff; font-size: 12.5px; font-weight: 600; white-space: nowrap; }
        table.ve-lines td { font-size: 13px; vertical-align: middle; }
        table.ve-lines tfoot td { font-weight: 700; background: #f1f4f8; }
        .ve-num { text-align: right; white-space: nowrap; }
        .ve-diff-bad { color: #b02a37; }
        .ve-diff-ok { color: #198754; }
        @media print {
            body * { visibility: hidden; }
            #voucherPrintArea, #voucherPrintArea * { visibility: visible; }
            #voucherPrintArea { position: absolute; left: 0; top: 0; width: 100%; }
            .no-print { display: none !important; }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-2">
        <div class="ve-card" id="voucherPrintArea">

            <div class="d-flex justify-content-between align-items-start flex-wrap gap-2 mb-3">
                <h5 class="mb-0">
                    <asp:Literal ID="litTitle" runat="server" />
                    <asp:Literal ID="litBadge" runat="server" />
                </h5>
                <div class="d-flex gap-2 flex-wrap no-print">
                    <asp:LinkButton ID="btnSave" runat="server" CssClass="btn btn-outline-primary btn-sm" OnClick="btnSave_Click"
                        OnClientClick="return veSubmit();">
                        <i class="fa-solid fa-floppy-disk me-1"></i> Save</asp:LinkButton>
                    <asp:LinkButton ID="btnSavePost" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnSavePost_Click"
                        OnClientClick="return veSubmit();">
                        <i class="fa-solid fa-check me-1"></i> Save &amp; Post</asp:LinkButton>
                    <asp:LinkButton ID="btnPost" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnPost_Click" CausesValidation="false"
                        OnClientClick="return ShowConfirm(this,'Post voucher?','The voucher will be posted to the accounts.','question','Post','#3085d6');">
                        <i class="fa-solid fa-check me-1"></i> Post</asp:LinkButton>
                    <asp:LinkButton ID="btnUnpost" runat="server" CssClass="btn btn-outline-warning btn-sm" OnClick="btnUnpost_Click" CausesValidation="false"
                        OnClientClick="return ShowConfirm(this,'Unpost voucher?','The voucher will be taken back from the accounts so it can be changed.','warning','Unpost','#f0ad4e');">
                        <i class="fa-solid fa-rotate-left me-1"></i> Unpost</asp:LinkButton>
                    <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger btn-sm" OnClick="btnDelete_Click" CausesValidation="false"
                        OnClientClick="return ShowConfirm(this,'Delete voucher?','It moves to the Recycle Bin, where a super user can restore it.','warning','Delete','#d33');">
                        <i class="fa-solid fa-trash me-1"></i> Delete</asp:LinkButton>
                    <a id="lnkPrint" runat="server" target="_blank" visible="false" class="btn btn-outline-secondary btn-sm"><i class="fa-solid fa-print me-1"></i> Print</a>
                    <a id="lnkPdf" runat="server" visible="false" class="btn btn-outline-danger btn-sm"><i class="fa-solid fa-file-pdf me-1"></i> PDF</a>
                    <a id="lnkCheque" runat="server" visible="false" class="btn btn-outline-success btn-sm"><i class="fa-solid fa-money-check me-1"></i> Print Cheque</a>
                    <a id="lnkClose" href="VouchersList.aspx?keep=1" class="btn btn-outline-secondary btn-sm"><i class="fa-solid fa-xmark me-1"></i> Close</a>
                </div>
            </div>

            <asp:Literal ID="litMsg" runat="server" />

            <asp:HiddenField ID="hdnId" runat="server" />
            <asp:HiddenField ID="hdnType" runat="server" />
            <asp:HiddenField ID="hdnReadOnly" runat="server" />
            <asp:HiddenField ID="hdnLines" runat="server" />

            <div class="row g-3 mb-3">
                <div class="col-6 col-md-2">
                    <label class="lbl">Voucher #</label>
                    <div class="form-control-plaintext fw-semibold"><asp:Literal ID="litNo" runat="server" /></div>
                </div>
                <div class="col-6 col-md-2">
                    <label class="lbl">Date <span class="text-danger">*</span></label>
                    <asp:TextBox ID="txtDate" runat="server" CssClass="form-control calendar" AutoComplete="off" MaxLength="10" />
                </div>
                <div class="col-12 col-md-4" id="divBank" runat="server">
                    <label class="lbl"><asp:Literal ID="litBankLabel" runat="server" /> <span class="text-danger">*</span></label>
                    <asp:DropDownList ID="ddlBank" runat="server" CssClass="form-select chzn-select" />
                </div>
                <div class="col-6 col-md-2" id="divMode" runat="server">
                    <label class="lbl">Mode</label>
                    <asp:DropDownList ID="ddlMode" runat="server" CssClass="form-select chzn-select">
                        <asp:ListItem Value="Cash" Text="Cash" />
                        <asp:ListItem Value="Bank" Text="Bank" />
                        <asp:ListItem Value="Cheque" Text="Cheque" />
                        <asp:ListItem Value="Online" Text="Online" />
                    </asp:DropDownList>
                </div>
                <div class="col-6 col-md-2">
                    <label class="lbl">Reference #</label>
                    <asp:TextBox ID="txtRef" runat="server" CssClass="form-control" MaxLength="50" />
                </div>
                <div class="col-12">
                    <label class="lbl">Voucher narration</label>
                    <asp:TextBox ID="txtNarration" runat="server" CssClass="form-control" MaxLength="500" />
                </div>
            </div>

            <!-- add / change one line -->
            <div class="ve-add mb-3 no-print" id="veAddRow">
                <div class="row g-2 align-items-end">
                    <div class="col-12 col-lg-4">
                        <label class="lbl" id="veLblAccount">Account</label>
                        <select id="veAccount" class="form-select chzn-select" data-placeholder="Select account">
                            <option value=""></option>
                            <asp:Literal ID="litAccounts" runat="server" EnableViewState="false" />
                        </select>
                    </div>
                    <div class="col-12 col-lg-3">
                        <label class="lbl">Narration</label>
                        <input type="text" id="veNarr" class="form-control" maxlength="500" />
                    </div>
                    <div class="col-6 col-lg-1 ve-chq">
                        <label class="lbl">Cheque #</label>
                        <input type="text" id="veChq" class="form-control" maxlength="50" />
                    </div>
                    <div class="col-6 col-lg-1 ve-chq">
                        <label class="lbl">Cheque date</label>
                        <input type="text" id="veChqDate" class="form-control calendar" autocomplete="off" maxlength="10" />
                    </div>
                    <div class="col-6 col-lg-1 ve-amt-single">
                        <label class="lbl">Amount</label>
                        <input type="text" id="veAmount" class="form-control text-end num-input" inputmode="decimal" autocomplete="off" />
                    </div>
                    <div class="col-6 col-lg-1 ve-amt-dc">
                        <label class="lbl">Debit</label>
                        <input type="text" id="veDebit" class="form-control text-end num-input" inputmode="decimal" autocomplete="off" />
                    </div>
                    <div class="col-6 col-lg-1 ve-amt-dc">
                        <label class="lbl">Credit</label>
                        <input type="text" id="veCredit" class="form-control text-end num-input" inputmode="decimal" autocomplete="off" />
                    </div>
                    <div class="col-12 col-lg-auto d-flex gap-1">
                        <button type="button" class="btn btn-primary btn-sm" id="veAddBtn"><i class="fa-solid fa-plus me-1"></i><span id="veAddText">Add</span></button>
                        <button type="button" class="btn btn-outline-secondary btn-sm d-none" id="veCancelBtn">Cancel</button>
                    </div>
                </div>
            </div>

            <div class="table-responsive">
                <table class="table table-bordered table-sm ve-lines mb-0" id="veTable">
                    <thead>
                        <tr>
                            <th style="width:36px">#</th>
                            <th>Account</th>
                            <th>Narration</th>
                            <th class="ve-chq">Cheque #</th>
                            <th class="ve-chq">Cheque date</th>
                            <th class="ve-num ve-amt-single">Amount</th>
                            <th class="ve-num ve-amt-dc">Debit</th>
                            <th class="ve-num ve-amt-dc">Credit</th>
                            <th class="no-print" style="width:90px"></th>
                        </tr>
                    </thead>
                    <tbody id="veBody"></tbody>
                    <tfoot>
                        <tr>
                            <td colspan="5" class="ve-foot-label text-end">Total</td>
                            <td class="ve-num ve-amt-single" id="veTotal">0.00</td>
                            <td class="ve-num ve-amt-dc" id="veTotalD">0.00</td>
                            <td class="ve-num ve-amt-dc" id="veTotalC">0.00</td>
                            <td class="no-print" id="veDiff"></td>
                        </tr>
                    </tfoot>
                </table>
            </div>
        </div>
    </div>

    <script type="text/javascript">
        document.addEventListener('DOMContentLoaded', function () {
            var VT = document.getElementById('<%= hdnType.ClientID %>').value;      // PV / RV / JV
            var RO = document.getElementById('<%= hdnReadOnly.ClientID %>').value === '1';
            var hdn = document.getElementById('<%= hdnLines.ClientID %>');
            var lines = [];
            var editing = -1;
            var titles = {};

            try { lines = JSON.parse(hdn.value || '[]') || []; } catch (e) { lines = []; }

            // account titles for display
            $('#veAccount option').each(function () { if (this.value) titles[this.value] = $(this).text(); });

            function esc(s) { return String(s == null ? '' : s).replace(/[&<>"]/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]; }); }
            function num(s) { var n = parseFloat(String(s == null ? '' : s).replace(/,/g, '')); return isNaN(n) ? 0 : Math.round(n * 100) / 100; }
            function fmt(n) { return n.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 }); }
            function toIso(d) { var m = /^(\d{2})-(\d{2})-(\d{4})$/.exec(d || ''); return m ? m[3] + '-' + m[2] + '-' + m[1] : ''; }

            var isJV = VT === 'JV';
            var isPV = VT === 'PV';
            $('.ve-amt-dc').toggle(isJV);
            $('.ve-amt-single').toggle(!isJV);
            $('.ve-chq').toggle(!isJV);
            $('#veLblAccount').text(isPV ? 'Debit account' : (VT === 'RV' ? 'Credit account' : 'Account'));
            $('.ve-foot-label').attr('colspan', isJV ? 2 : 4);
            if (RO) { $('#veAddRow').hide(); }

            function render() {
                var h = '', td = 0, tc = 0;
                lines.forEach(function (l, i) {
                    var d = num(l.debit), c = num(l.credit);
                    td += d; tc += c;
                    h += '<tr><td>' + (i + 1) + '</td>'
                       + '<td>' + esc(l.account) + ' - ' + esc(titles[l.account] || l.title || '') + '</td>'
                       + '<td>' + esc(l.narration) + '</td>'
                       + (isJV ? '' : '<td>' + esc(l.chequeNo) + '</td><td>' + esc(l.chequeDate) + '</td>')
                       + (isJV ? '<td class="ve-num">' + (d ? fmt(d) : '') + '</td><td class="ve-num">' + (c ? fmt(c) : '') + '</td>'
                               : '<td class="ve-num">' + fmt(isPV ? d : c) + '</td>')
                       + '<td class="no-print text-nowrap">' + (RO ? '' :
                            '<button type="button" class="btn btn-outline-primary btn-sm py-0 px-1 me-1" data-edit="' + i + '"><i class="fa-solid fa-pen"></i></button>'
                          + '<button type="button" class="btn btn-outline-danger btn-sm py-0 px-1" data-del="' + i + '"><i class="fa-solid fa-trash"></i></button>') + '</td></tr>';
                });
                if (!lines.length) h = '<tr><td colspan="9" class="text-center text-muted py-3">No lines yet.</td></tr>';
                $('#veBody').html(h);
                $('#veTotal').text(fmt(isPV ? td : tc));
                $('#veTotalD').text(fmt(td));
                $('#veTotalC').text(fmt(tc));
                if (isJV) {
                    var diff = Math.round((td - tc) * 100) / 100;
                    $('#veDiff').html(diff === 0 ? '<span class="ve-diff-ok">Balanced</span>' : '<span class="ve-diff-bad">Diff ' + fmt(Math.abs(diff)) + '</span>');
                }
            }

            function clearForm() {
                editing = -1;
                $('#veAccount').val('').trigger('chosen:updated');
                $('#veNarr,#veChq,#veChqDate,#veAmount,#veDebit,#veCredit').val('');
                $('#veAddText').text('Add');
                $('#veCancelBtn').addClass('d-none');
            }

            function toast(msg) { if (window.toastr) toastr.error(msg); else alert(msg); }

            $('#veAddBtn').on('click', function () {
                var acc = $('#veAccount').val();
                if (!acc) { toast('Choose the account.'); return; }
                var d = 0, c = 0;
                if (isJV) { d = num($('#veDebit').val()); c = num($('#veCredit').val()); }
                else if (isPV) { d = num($('#veAmount').val()); }
                else { c = num($('#veAmount').val()); }
                if (d <= 0 && c <= 0) { toast('Enter the amount.'); return; }
                if (d > 0 && c > 0) { toast('Enter either a debit or a credit, not both.'); return; }
                var line = { account: acc, title: titles[acc] || '', narration: $('#veNarr').val(), chequeNo: isJV ? '' : $('#veChq').val(),
                             chequeDate: isJV ? '' : $('#veChqDate').val(), debit: d, credit: c };
                if (editing >= 0) lines[editing] = line; else lines.push(line);
                clearForm();
                render();
            });

            $('#veCancelBtn').on('click', clearForm);

            $('#veBody').on('click', 'button', function () {
                var b = $(this);
                if (b.data('del') !== undefined) { lines.splice(b.data('del'), 1); if (editing >= 0) clearForm(); render(); return; }
                var i = b.data('edit'), l = lines[i];
                editing = i;
                $('#veAccount').val(l.account).trigger('chosen:updated');
                $('#veNarr').val(l.narration); $('#veChq').val(l.chequeNo); $('#veChqDate').val(l.chequeDate);
                $('#veAmount').val(num(isPV ? l.debit : l.credit) || '');
                $('#veDebit').val(num(l.debit) || ''); $('#veCredit').val(num(l.credit) || '');
                $('#veAddText').text('Update');
                $('#veCancelBtn').removeClass('d-none');
            });

            // called by Save / Save & Post: puts the lines in the hidden field
            window.veSubmit = function () {
                if (editing >= 0) { toast('Finish or cancel the line you are changing first.'); return false; }
                if (!lines.length) { toast('Add at least one line.'); return false; }
                if (isJV) {
                    var d = 0, c = 0;
                    lines.forEach(function (l) { d += num(l.debit); c += num(l.credit); });
                    if (Math.round((d - c) * 100) !== 0) { toast('Total debit and total credit must be equal.'); return false; }
                }
                hdn.value = JSON.stringify(lines.map(function (l) {
                    return { account: l.account, narration: l.narration, chequeNo: l.chequeNo, chequeDate: l.chequeDate, debit: num(l.debit), credit: num(l.credit) };
                }));
                return true;
            };

            render();
        });
    </script>
</asp:Content>
