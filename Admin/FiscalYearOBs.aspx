<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="FiscalYearOBs.aspx.cs" Inherits="Admin_FiscalYearOBs" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">


    <style>
        .ob-messages .alert {
            margin-bottom: 0.5rem;
        }

        .form-section {
            border-radius: 0.75rem;
            border: 1px solid #eef0f2;
            padding: 12px;
            margin-bottom: 1rem;
            box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.1), 0 2px 4px -1px rgba(0, 0, 0, 0.06);
        }

            .form-section h6 {
                font-weight: 700;
                margin-bottom: 1rem;
                color: #344054;
            }

        .required-mark {
            color: #d33;
        }

        #gvFiscalYear th {
            white-space: nowrap;
            font-size: 0.85rem;
            text-transform: uppercase;
            letter-spacing: 0.03em;
            color: #6c757d;
            border-bottom: 2px solid #eef0f2;
        }

        #gvFiscalYear td {
            vertical-align: middle;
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
    </style>

    <script>
        // opening balances: numbers only, and Update is allowed only when total debit = total credit
        (function () {
            function num(v) { var n = parseFloat(v); return isNaN(n) ? 0 : n; }
            function fmt(n) { return n.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 }); }

            function recalc() {
                var d = 0, c = 0, any = false;
                document.querySelectorAll('input.ob-amount').forEach(function (i) {
                    any = true;
                    if (i.id.indexOf('txtDebit') > -1) d += num(i.value); else c += num(i.value);
                });
                if (!any) return;
                d = Math.round(d * 100) / 100; c = Math.round(c * 100) / 100;
                var diff = Math.round((d - c) * 100) / 100;
                var sd = document.getElementById('obTotD'), sc = document.getElementById('obTotC');
                if (sd) sd.textContent = fmt(d);
                if (sc) sc.textContent = fmt(c);
                var msg = document.getElementById('obBalanceMsg');
                var btn = document.querySelector('[id$=lnkUpdate]');
                if (msg) {
                    msg.classList.remove('d-none', 'alert-success', 'alert-danger');
                    msg.classList.add(diff === 0 ? 'alert-success' : 'alert-danger');
                    msg.textContent = diff === 0 ? 'Total debit and total credit match: ' + fmt(d)
                        : 'Total debit ' + fmt(d) + ' and total credit ' + fmt(c) + ' do not match (difference ' + fmt(Math.abs(diff)) + '). Update is allowed only when they match.';
                }
                if (btn) {
                    btn.classList.toggle('disabled', diff !== 0);
                    btn.style.pointerEvents = diff !== 0 ? 'none' : '';
                    btn.style.opacity = diff !== 0 ? '0.5' : '';
                }
            }

            document.addEventListener('input', function (e) {
                var t = e.target;
                if (!t.classList || !t.classList.contains('ob-amount')) return;
                var v = t.value.replace(/[^0-9.]/g, '');
                var p = v.indexOf('.');
                if (p > -1) v = v.substring(0, p + 1) + v.substring(p + 1).replace(/\./g, '');
                if (v !== t.value) t.value = v;
                recalc();
            });

            document.addEventListener('keypress', function (e) {
                var t = e.target;
                if (!t.classList || !t.classList.contains('ob-amount') || e.ctrlKey || e.metaKey) return;
                if (e.key.length === 1 && !/[0-9.]/.test(e.key)) e.preventDefault();
            });

            window.obRecalc = recalc;
            window.pageLoad = function () { recalc(); };
        })();
    </script></asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-2">

        <div class="d-flex justify-content-between align-items-center mb-3">
            <div>
                <h4 class="mb-0">Fiscal Year OBs</h4>
            </div>
        </div>

        <div class="card">
            <div class="card-body">
                <asp:UpdatePanel ID="upFicsalYearOBs" runat="server">
                    <ContentTemplate>

                        <div class="row g-3 ">

                            <!-- Fiscal Year -->
                            <div class="col-md-3">
                                <label class="form-label">Fiscal Year</label>

                                <asp:DropDownList
                                    ID="cboFiscalYear"
                                    runat="server"
                                    CssClass="form-select chzn-select"
                                    Width="100%"
                                    Enabled="false">
                                </asp:DropDownList>
                            </div>

                            <!-- Status -->
                            <div class="col-md-2">
                                <label class="form-label">Status</label>

                                <asp:TextBox
                                    ID="txtStatus"
                                    runat="server"
                                    CssClass="form-control"
                                    Enabled="false" />
                            </div>

                            <!-- Date From -->
                            <div class="col-md-2">
                                <label class="form-label">Date From</label>

                                <asp:TextBox
                                    ID="txtDateFrom"
                                    runat="server"
                                    CssClass="form-control calendar"
                                    AutoComplete="off"
                                    Enabled="false" />
                            </div>

                            <!-- Date To -->
                            <div class="col-md-2">
                                <label class="form-label">Date To</label>

                                <asp:TextBox
                                    ID="txtDateTo"
                                    runat="server"
                                    CssClass="form-control calendar"
                                    AutoComplete="off"
                                    Enabled="false" />
                            </div>

                            <!-- Buttons -->
                            <div class="col-md-3 d-flex align-items-end gap-2">

                                <asp:LinkButton
                                    ID="btnGetReport"
                                    runat="server"
                                    CssClass="btn btn-primary"
                                    OnClick="btnGetReport_Click">
    <i class="fa fa-bars me-1"></i>
    Get Report
                                </asp:LinkButton>

                                <asp:LinkButton
                                    ID="btnExcel"
                                    runat="server"
                                    CssClass="btn btn-success"
                                    OnClick="btnExcel_Click">
    <i class="fa-solid fa-file-excel me-1"></i>
    Excel
                                </asp:LinkButton>

                                <asp:LinkButton
                                    ID="lnkClose"
                                    runat="server"
                                    CssClass="btn btn-outline-secondary"
                                    OnClick="lnkClose_click">
    <i class="fa-solid fa-xmark me-1"></i>
    Close
                                </asp:LinkButton>

                            </div>

                        </div>

                        <div class="ob-messages mt-3">
                            <asp:Literal ID="litYearInfo" runat="server" />
                            <div id="obBalanceMsg" class="alert py-2 mb-0 d-none"></div>
                        </div>

                        <div class="table-responsive">

                            <div class="d-flex justify-content-end mb-3">

                                <asp:LinkButton
                                    ID="lnkUpdate"
                                    runat="server"
                                    CssClass="btn btn-primary"
                                    OnClick="lnkUpdate_Click">
    <i class="fa-solid fa-floppy-disk me-1"></i>
    Update
                                </asp:LinkButton>

                            </div>

                            <asp:GridView ID="gvFiscalYear"
                                runat="server"
                                CssClass="table table-bordered table-hover dataTable dt-grid"
                                ShowHeaderWhenEmpty="True"
                                EmptyDataText=""
                                GridLines="None"
                                AutoGenerateColumns="false"
                                DataKeyNames="ID"
                                ShowHeader="true"
                                ShowFooter="true"
                                OnRowDataBound="gvFiscalYear_RowDataBound">

                                <Columns>

                                    <asp:BoundField
                                        DataField="AccountID"
                                        SortExpression="AccountID"
                                        HeaderText="ID">
                                        <ItemStyle Width="100px" />
                                    </asp:BoundField>

                                    <asp:BoundField
                                        DataField="AccountTitle"
                                        SortExpression="AccountTitle"
                                        HeaderText="Account Title">
                                        <ItemStyle Width="450px" />
                                    </asp:BoundField>
                                    <asp:BoundField
                                        DataField="ActiveAccount"
                                        SortExpression="ActiveAccount"
                                        HeaderText="Active/Inactive">
                                        <ItemStyle Width="150px" />
                                    </asp:BoundField>

                                    <asp:TemplateField HeaderText="Debit" SortExpression="Debit">

                                        <ItemTemplate>

                                            <asp:TextBox
                                                ID="txtDebit"
                                                runat="server"
                                                Text='<%# Eval("Debit") %>'
                                                CssClass="form-control form-control-sm floattext ob-amount"
                                                Width="100%"
                                                Style="text-align: right; min-width: 150px;" MaxLength="18" AutoComplete="off">
                                            </asp:TextBox>

                                        </ItemTemplate>

                                        <ItemStyle Width="180px" HorizontalAlign="Right" />
                                        <FooterStyle HorizontalAlign="Right" />

                                    </asp:TemplateField>

                                    <asp:TemplateField HeaderText="Credit" SortExpression="Credit">

                                        <ItemTemplate>

                                            <asp:TextBox
                                                ID="txtCredit"
                                                runat="server"
                                                Text='<%# Eval("Credit") %>'
                                                CssClass="form-control form-control-sm floattext ob-amount"
                                                Width="100%"
                                                Style="text-align: right; min-width: 150px;" MaxLength="18" AutoComplete="off">
                                            </asp:TextBox>

                                        </ItemTemplate>

                                        <ItemStyle Width="180px" HorizontalAlign="Right" />
                                        <FooterStyle HorizontalAlign="Right" />

                                    </asp:TemplateField>

                                </Columns>

                            </asp:GridView>

                            <asp:Panel
                                ID="pnlEmpty"
                                runat="server"
                                CssClass="empty-state"
                                Visible="false">

                                <i class="fa-solid fa-tags d-block"></i>

                                <div class="fw-semibold">
                                    No Fiscal Year found
                                </div>

                                <div class="small">
                                    No opening balance records found.
                                </div>

                            </asp:Panel>

                        </div>

                    </ContentTemplate>
                    <Triggers>
                        <asp:PostBackTrigger ControlID="btnExcel" />
                    </Triggers>
                </asp:UpdatePanel>
            </div>

        </div>


    </div>
</asp:Content>
