<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="VouchersList.aspx.cs" Inherits="Admin_VouchersList" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">

    <style>
        .voucher-create-dropdown .create-voucher-btn {
            padding: 4px 10px !important;
            font-weight: 600;
            box-shadow: 0 4px 12px rgba(13, 110, 253, 0.18);
            transition: all 0.2s ease;
        }

            .voucher-create-dropdown .create-voucher-btn:hover {
                transform: translateY(-1px);
                box-shadow: 0 6px 16px rgba(13, 110, 253, 0.25);
            }

            .voucher-create-dropdown .create-voucher-btn i {
                font-size: 13px;
            }

        .voucher-create-dropdown .dropdown-menu {
            min-width: 170px;
            padding: 6px;
            margin-top: 8px !important;
            border: 1px solid #eef0f2;
            border-radius: 14px;
            box-shadow: 0 12px 35px rgba(0, 0, 0, 0.12);
            animation: voucherDropdownShow 0.16s ease-out;
        }

        @keyframes voucherDropdownShow {
            from {
                opacity: 0;
                transform: translateY(-5px) scale(0.98);
            }

            to {
                opacity: 1;
                transform: translateY(0) scale(1);
            }
        }

        .voucher-create-dropdown .dropdown-header {
            padding: 4px 10px 6px;
            font-size: 10px;
            font-weight: 700;
            color: #8a929a;
            text-transform: uppercase;
            letter-spacing: 0.08em;
        }

        .voucher-create-dropdown .dropdown-item {
            display: flex;
            align-items: center;
            gap: 10px;
            padding: 6px 10px;
            margin-bottom: 2px;
            border-radius: 9px;
            color: #343a40;
            font-size: 14px;
            font-weight: 500;
            transition: all 0.15s ease;
        }

            .voucher-create-dropdown .dropdown-item:last-child {
                margin-bottom: 0;
            }

            .voucher-create-dropdown .dropdown-item:hover {
                background: #f5f8ff;
                color: #0d6efd;
                transform: translateX(2px);
            }

        .voucher-create-dropdown .voucher-icon {
            width: 28px;
            height: 28px;
            flex: 0 0 28px;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            border-radius: 9px;
            background: #f1f5f9;
            color: #495057;
            font-size: 13px;
            transition: all 0.15s ease;
        }

        .voucher-create-dropdown .dropdown-item:hover .voucher-icon {
            background: #e7f0ff;
            color: #0d6efd;
        }

        .voucher-create-dropdown .voucher-text {
            display: flex;
            flex-direction: column;
            line-height: 1.25;
        }

        .voucher-create-dropdown .voucher-title {
            font-size: 13px;
            font-weight: 600;
            color: #343a40;
        }

        .voucher-create-dropdown .voucher-description {
            margin-top: 2px;
            font-size: 11px;
            color: #8a929a;
            font-weight: 400;
        }

        .voucher-create-dropdown .dropdown-item:hover .voucher-title {
            color: #0d6efd;
        }

        .voucher-create-dropdown .dropdown-divider {
            margin: 7px 4px;
            border-color: #eef0f2;
        }

        .voucher-create-dropdown .payment-bill .voucher-icon {
            background: #fff7e6;
            color: #d98b00;
        }

        .voucher-create-dropdown .payment-bill:hover .voucher-icon {
            background: #fff0cc;
            color: #c47d00;
        }

        .voucher-create-dropdown .dropdown-item .fa-chevron-right {
            margin-left: auto;
            font-size: 10px;
            color: #adb5bd;
            transition: transform 0.15s ease;
        }

        .voucher-create-dropdown .dropdown-item:hover .fa-chevron-right {
            color: #0d6efd;
            transform: translateX(2px);
        }

        .form-section {
            border-radius: 0.75rem;
            border: 1px solid #eef0f2;
            padding: 12px;
            margin-bottom: 1rem;
            box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.1), 0 2px 4px -1px rgba(0, 0, 0, 0.06);
        }

        .vl-pager td {
            padding: 10px 4px !important;
            border: 0 !important;
        }

        .vl-pager table {
            margin-left: auto;
            border: 0;
        }

            .vl-pager table td {
                padding: 0 !important;
            }

        .vl-pager a, .vl-pager span {
            display: inline-block;
            min-width: 30px;
            padding: 4px 9px;
            margin: 0 2px;
            border: 1px solid #dee2e6;
            border-radius: 6px;
            text-align: center;
            font-size: 0.85rem;
            text-decoration: none;
            color: #0d6efd;
            background: #fff;
        }

        .vl-pager span {
            background: #5b50d6;
            border-color: #5b50d6;
            color: #fff;
            font-weight: 600;
        }

        .voucher-grid th {
            white-space: nowrap;
            font-size: 0.85rem;
            text-transform: uppercase;
            letter-spacing: 0.03em;
            color: #6c757d;
            border-bottom: 2px solid #eef0f2;
        }

        .voucher-grid td {
            vertical-align: middle;
        }


        .rk-filters {
            background: #f6f8fb;
            border: 1px solid #e3e8ef;
            border-radius: 8px;
            padding: 10px 12px;
            margin-bottom: 12px;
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

        .vd-drop {
            border: 2px dashed #b9c6d8;
            background: #f6f8fb;
            border-radius: 10px;
            padding: 14px;
            text-align: center;
            cursor: pointer;
            color: #5b6b82;
            font-size: 13px;
        }

            .vd-drop.over {
                background: #e7f0ff;
                border-color: #0d6efd;
            }

            .vd-drop i {
                font-size: 22px;
                color: #6c7a90;
                vertical-align: middle;
                margin-right: 8px;
            }

        .vd-grid {
            display: grid;
            grid-template-columns: repeat(auto-fill, minmax(190px, 1fr));
            gap: 14px;
            margin-top: 16px;
        }

        .vd-card {
            border: 1px solid #d5dde8;
            border-radius: 10px;
            overflow: hidden;
            background: #fff;
        }

        .vd-prev {
            height: 110px;
            background: #f1f3f6;
            display: flex;
            align-items: center;
            justify-content: center;
        }

            .vd-prev img {
                max-width: 100%;
                max-height: 100%;
                object-fit: contain;
            }

            .vd-prev i {
                font-size: 42px;
                color: #d6453d;
            }

        .vd-name {
            padding: 8px 10px 0;
            font-size: 13px;
            font-weight: 600;
            word-break: break-all;
        }

        .vd-meta {
            padding: 0 10px 8px;
            font-size: 11px;
            color: #8a929a;
        }

        .vd-act {
            display: flex;
            gap: 6px;
            padding: 8px;
            border-top: 1px solid #eef0f2;
        }

            .vd-act .btn {
                flex: 1;
            }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-2">

        <div class="d-flex justify-content-between align-items-center mb-3">
            <div>
                <h4 class="mb-0">Vouchers</h4>
            </div>
        </div>

        <div class="card">
            <div class="card-body">
                <asp:UpdatePanel ID="upVouchers" runat="server">
                    <ContentTemplate>

                        <!-- Toolbar: Create Voucher -->
                        <div class="d-flex justify-content-end gap-2 mb-3">
                            <asp:Literal ID="litYearNote" runat="server" />

                            <asp:Panel ID="pnlCreate" runat="server">
                                <div class="dropdown voucher-create-dropdown">

                                    <button class="btn btn-primary dropdown-toggle create-voucher-btn"
                                        type="button"
                                        data-bs-toggle="dropdown"
                                        aria-expanded="false">

                                        <i class="fa-solid fa-plus me-1"></i>
                                        Create Voucher
       
                               
                                    </button>

                                    <ul class="dropdown-menu dropdown-menu-end">

                                        <li>
                                            <div class="dropdown-header">New voucher</div>
                                        </li>

                                        <li>
                                            <a class="dropdown-item" href="VoucherEntry.aspx?id=add&amp;ty=PV">

                                                <span class="voucher-icon">
                                                    <i class="fa-solid fa-money-bill-transfer"></i>
                                                </span>

                                                <span class="voucher-text">
                                                    <span class="voucher-title">Payment</span>
                                                </span>

                                            </a>
                                        </li>

                                        <li>
                                            <a class="dropdown-item" href="VoucherEntry.aspx?id=add&amp;ty=RV">

                                                <span class="voucher-icon">
                                                    <i class="fa-solid fa-hand-holding-dollar"></i>
                                                </span>

                                                <span class="voucher-text">
                                                    <span class="voucher-title">Receipt</span>
                                                </span>

                                            </a>
                                        </li>

                                        <li>
                                            <a class="dropdown-item" href="VoucherEntry.aspx?id=add&amp;ty=JV">

                                                <span class="voucher-icon">
                                                    <i class="fa-solid fa-right-left"></i>
                                                </span>

                                                <span class="voucher-text">
                                                    <span class="voucher-title">Journal</span>
                                                </span>

                                            </a>
                                        </li>

                                    </ul>
                                </div>
                            </asp:Panel>
                        </div>

                        <!-- Filters -->
                        <asp:Panel ID="pnlFilters" runat="server" DefaultButton="lnkSearch" CssClass="rk-filters">
                            <div class="row g-3 align-items-end">



                                <%-- the Voucher Type filter was removed (not shown): the list shows every voucher type --%>
                                <div class="col-md-3" runat="server" visible="false">
                                    <label class="form-label">Voucher Type</label>
                                    <asp:DropDownList ID="cboVoucherType" runat="server"
                                        CssClass="form-select chzn-select" data-chosen-width="100%" />
                                </div>

                                <div class="col-md-2">
                                    <label class="form-label">Voucher No</label>
                                    <asp:TextBox ID="txtVoucherNo" runat="server" CssClass="form-control" AutoComplete="off" />
                                </div>

                                <%-- Hidden in the VB version as well --%>
                                <asp:Panel ID="pnlChequeFilter" runat="server" Visible="false" CssClass="col-md-2">
                                    <label class="form-label">Cheque #</label>
                                    <asp:TextBox ID="txtChequeNo" runat="server" CssClass="form-control" AutoComplete="off" />
                                </asp:Panel>

                                <div class="col-md-2">
                                    <label class="form-label">Date From</label>
                                    <asp:TextBox ID="txtDateFrom" runat="server" CssClass="form-control calendar" AutoComplete="off" />
                                </div>

                                <div class="col-md-2">
                                    <label class="form-label">Date To</label>
                                    <asp:TextBox ID="txtDateTo" runat="server" CssClass="form-control calendar" AutoComplete="off" />
                                </div>

                                <div class="col-md-auto">
                                    <asp:LinkButton ID="lnkSearch" runat="server" CssClass="btn btn-primary"
                                        OnClick="lnkSearch_Click" CausesValidation="false">
                                        <i class="fa-solid fa-magnifying-glass me-1"></i>Search
                                    </asp:LinkButton>
                                </div>

                            </div>
                        </asp:Panel>

                        <!-- Grid -->
                        <div class="table-responsive">
                            <asp:GridView ID="gvVoucher" runat="server"
                                CssClass="table table-hover table-bordered align-middle voucher-grid mc-cards"
                                AutoGenerateColumns="false"
                                DataKeyNames="VoucherId"
                                ShowHeaderWhenEmpty="True"
                                OnRowCommand="gvVoucher_RowCommand"
                                OnRowDataBound="gvVoucher_RowDataBound"
                                EmptyDataText=""
                                GridLines="None"
                                AllowPaging="true" PageSize="25"
                                OnPageIndexChanging="gvVoucher_PageIndexChanging">
                                <PagerSettings Mode="NumericFirstLast" PageButtonCount="10" FirstPageText="&laquo;" LastPageText="&raquo;" />
                                <PagerStyle CssClass="vl-pager" HorizontalAlign="Right" />
                                <Columns>

                                    <asp:TemplateField HeaderText="V. #">
                                        <ItemTemplate>
                                            <a class="fw-semibold text-decoration-none" href='<%# "VoucherEntry.aspx?id=" + Eval("VoucherId") %>'><%# Eval("VoucherId") %></a>
                                        </ItemTemplate>
                                        <ItemStyle Width="60px" />
                                    </asp:TemplateField>

                                    <asp:BoundField DataField="VoucherType" HeaderText="V. Type">
                                        <ItemStyle Width="60px" />
                                    </asp:BoundField>

                                    <asp:BoundField DataField="VoucherDate" HeaderText="V. Date" DataFormatString="{0:dd-MMM-yyyy}">
                                        <ItemStyle Width="115px" Wrap="false" />
                                    </asp:BoundField>

                                    <asp:BoundField DataField="Narration" HeaderText="Narration" />

                                    <asp:BoundField DataField="ChequeNo" HeaderText="Cheque #">
                                        <ItemStyle Width="120px" />
                                    </asp:BoundField>

                                    <%-- NOTE: RowDataBound highlights Cells[5] (this column) for held payments.
                                         If you add/remove columns before it, update that index. --%>
                                    <asp:BoundField DataField="DebitCredit" HeaderText="Amount" DataFormatString="{0:n2}">
                                        <HeaderStyle HorizontalAlign="Right" />

                                        <ItemStyle Width="120px" HorizontalAlign="Right" CssClass="text-nowrap" />
                                    </asp:BoundField>

                                    <asp:TemplateField HeaderText="Actions">
                                        <ItemTemplate>
                                            <div class="btn-group btn-group-sm">

                                                <button type="button" class="btn btn-outline-secondary" title="Documents" onclick='vdOpen(<%# Eval("VoucherId") %>);'>
                                                    <i class="fa-solid fa-paperclip"></i>
                                                </button>

                                                <a class="btn btn-outline-secondary" target="_blank" title="Print" href='<%# "VoucherPrint.ashx?id=" + Eval("VoucherId") + "&print=1" %>'>
                                                    <i class="fa-solid fa-print"></i>
                                                </a>

                                                <%# ManageLink(Eval("VoucherId"), Eval("IsPost")) %>

                                                <asp:LinkButton ID="btnCopy" runat="server" CssClass="btn btn-outline-secondary"
                                                    CommandName="CopyVoucher" CommandArgument='<%# Eval("VoucherId") %>'
                                                    CausesValidation="false" ToolTip="Copy"
                                                    OnClientClick="return ShowConfirm(this,'Create a copy?','A copy of this voucher will be created.','question','Copy','#3085d6');">
                                                    <i class="fa-solid fa-copy"></i>
                                                </asp:LinkButton>

                                                <asp:LinkButton ID="btnUnpost" runat="server" CssClass="btn btn-outline-warning"
                                                    CommandName="UnpostVoucher" CommandArgument='<%# Eval("VoucherId") %>'
                                                    CausesValidation="false" ToolTip="Unpost"
                                                    OnClientClick="return ShowConfirm(this,'Unpost Voucher?','This voucher will be unposted.','warning','Unpost','#f0ad4e');">
                                                    <i class="fa-solid fa-rotate-left"></i>
                                                </asp:LinkButton>

                                                <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger"
                                                    CommandName="DeleteVoucher" CommandArgument='<%# Eval("VoucherId") %>'
                                                    CausesValidation="false" ToolTip="Delete"
                                                    OnClientClick="return ShowConfirm(this,'Delete Voucher?','It moves to the Recycle Bin, where a super user can restore it.','warning','Delete','#d33');">
                                                    <i class="fa-solid fa-trash"></i>
                                                </asp:LinkButton>

                                            </div>
                                        </ItemTemplate>
                                        <ItemStyle CssClass="text-nowrap" />
                                    </asp:TemplateField>

                                </Columns>
                            </asp:GridView>

                            <asp:Panel ID="pnlEmpty" runat="server" CssClass="empty-state" Visible="false">
                                <i class="fa-solid fa-receipt d-block"></i>
                                <div class="fw-semibold">No vouchers found</div>
                                <div class="small">Adjust the filters or create a new voucher to get started.</div>
                            </asp:Panel>
                        </div>

                    </ContentTemplate>
                </asp:UpdatePanel>
            </div>
        </div>

    </div>


    <div class="modal fade" id="vdModal" tabindex="-1" aria-hidden="true">
        <div class="modal-dialog modal-lg modal-dialog-scrollable">
            <div class="modal-content">
                <div class="modal-header">
                    <h5 class="modal-title">Voucher Documents <small class="text-muted ms-1" id="vdTitleId"></small></h5>
                    <button type="button" class="btn-close" data-bs-dismiss="modal"></button>
                </div>
                <div class="modal-body">
                    <div class="vd-drop" id="vdDrop">
                        <i class="fa-solid fa-cloud-arrow-up"></i><b>Click to upload or drag &amp; drop</b> &bull; PDF or images, max 3 MB each
                    </div>
                    <input type="file" id="vdFile" multiple accept=".pdf,.jpg,.jpeg,.png,.gif,.webp" style="display: none;" />
                    <div class="vd-grid" id="vdGrid"></div>
                </div>
            </div>
        </div>
    </div>

    <script>
        (function () {
            var vid = 0, canEdit = true;
            var MAX = 3 * 1024 * 1024, OK = ['pdf', 'jpg', 'jpeg', 'png', 'gif', 'webp'];

            function el(i) { return document.getElementById(i); }
            function esc(s) { return String(s).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; }); }
            function size(b) { return b >= 1048576 ? (b / 1048576).toFixed(1) + ' MB' : Math.max(1, Math.round(b / 1024)) + ' KB'; }
            function msg(t, ok) { if (window.toastr) (ok ? toastr.success : toastr.error)(t); else alert(t); }
            function doc(a, d) { return 'VoucherDocs.ashx?action=' + a + '&doc=' + d; }

            window.vdOpen = function (id) {
                vid = id;
                el('vdTitleId').textContent = '#' + id;
                el('vdGrid').innerHTML = '';
                load();
                bootstrap.Modal.getOrCreateInstance(el('vdModal')).show();
            };

            function load() {
                fetch('VoucherDocs.ashx?action=list&id=' + vid, { credentials: 'same-origin' })
                    .then(function (r) { return r.json(); })
                    .then(function (d) {
                        if (!d.ok) { msg(d.message || 'Could not load the documents.', false); return; }
                        canEdit = d.canEdit;
                        el('vdDrop').style.display = canEdit ? '' : 'none';
                        render(d.files);
                    })
                    .catch(function () { msg('Could not load the documents.', false); });
            }

            function render(files) {
                if (!files.length) { el('vdGrid').innerHTML = '<div class="text-muted small">No documents attached to this voucher.</div>'; return; }
                el('vdGrid').innerHTML = files.map(function (f) {
                    var prev = f.IsImage ? '<img src="' + doc('view', f.DocId) + '" alt="" />' : '<i class="fa-solid fa-file-pdf"></i>';
                    return '<div class="vd-card"><div class="vd-prev">' + prev + '</div>' +
                        '<div class="vd-name">' + esc(f.Name) + '</div>' +
                        '<div class="vd-meta">' + size(f.Size) + ' &bull; ' + esc(f.By || '') + '<br/>' + esc(f.On) + '</div>' +
                        '<div class="vd-act">' +
                        '<a class="btn btn-sm btn-outline-secondary" target="_blank" title="View" href="' + doc('view', f.DocId) + '"><i class="fa-solid fa-eye"></i></a>' +
                        '<a class="btn btn-sm btn-outline-secondary" title="Download" href="' + doc('download', f.DocId) + '"><i class="fa-solid fa-download"></i></a>' +
                        (canEdit ? '<button type="button" class="btn btn-sm btn-outline-secondary" title="Delete" data-del="' + f.DocId + '"><i class="fa-solid fa-trash"></i></button>' : '') +
                        '</div></div>';
                }).join('');
            }

            function upload(list) {
                var picked = [];
                Array.prototype.forEach.call(list, function (f) {
                    var ext = f.name.split('.').pop().toLowerCase();
                    if (OK.indexOf(ext) < 0) { msg(f.name + ': only PDF or images are allowed.', false); return; }
                    if (f.size > MAX) { msg(f.name + ': larger than 3 MB.', false); return; }
                    picked.push(f);
                });
                if (!picked.length) return;

                // one request per file, so many files together do not exceed the server's request limit
                var id = vid, saved = 0;
                picked.reduce(function (chain, f) {
                    return chain.then(function () {
                        var fd = new FormData();
                        fd.append('files', f, f.name);
                        return fetch('VoucherDocs.ashx?action=upload&id=' + id, { method: 'POST', body: fd, credentials: 'same-origin' })
                            .then(function (r) { return r.json(); })
                            .then(function (d) { if (d.message) msg(d.message, false); saved += d.saved || 0; })
                            .catch(function () { msg(f.name + ': upload failed.', false); });
                    });
                }, Promise.resolve()).then(function () {
                    if (saved) msg(saved + ' document(s) uploaded.', true);
                    if (id === vid) load();
                });
            }
            function remove(id) {
                fetch(doc('delete', id), { method: 'POST', credentials: 'same-origin' })
                    .then(function (r) { return r.json(); })
                    .then(function (d) { if (d.ok) { msg('Document deleted.', true); load(); } else msg(d.message || 'Could not delete.', false); });
            }

            function confirmDelete(id) {
                if (window.Swal)
                    Swal.fire({ title: 'Delete document?', text: 'This document will be removed from the voucher.', icon: 'warning', showCancelButton: true, confirmButtonColor: '#d33', confirmButtonText: 'Delete' })
                        .then(function (r) { if (r.isConfirmed) remove(id); });
                else if (confirm('Delete this document?')) remove(id);
            }

            document.addEventListener('DOMContentLoaded', function () {
                var drop = el('vdDrop'), file = el('vdFile');
                drop.addEventListener('click', function () { file.click(); });
                file.addEventListener('change', function () { if (file.files.length) upload(file.files); file.value = ''; });
                ['dragenter', 'dragover'].forEach(function (e) { drop.addEventListener(e, function (ev) { ev.preventDefault(); drop.classList.add('over'); }); });
                ['dragleave', 'drop'].forEach(function (e) { drop.addEventListener(e, function (ev) { ev.preventDefault(); drop.classList.remove('over'); }); });
                drop.addEventListener('drop', function (ev) { if (ev.dataTransfer.files.length) upload(ev.dataTransfer.files); });
                el('vdGrid').addEventListener('click', function (ev) {
                    var b = ev.target.closest('[data-del]');
                    if (b) confirmDelete(b.getAttribute('data-del'));
                });
            });
        })();
    </script>


</asp:Content>
