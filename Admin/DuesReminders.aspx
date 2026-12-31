<%@ Page Title="Dues Reminders" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="DuesReminders.aspx.cs" Inherits="Admin_DuesReminders" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .dr-box {
            background: #fff;
            border-radius: 0.75rem;
            border: 1px solid #eef0f2;
            padding: 14px;
            margin-bottom: 1rem;
            box-shadow: 0 4px 6px -1px rgba(0,0,0,.08);
        }

            .dr-box label.dr-l {
                font-size: 12px;
                font-weight: 600;
                color: #52667d;
                margin-bottom: 2px;
            }

            .dr-box th {
                white-space: nowrap;
                font-size: .8rem;
                color: #6c757d;
            }

            .dr-box td {
                vertical-align: middle;
                font-size: 13px;
            }

        .dr-st {
            font-size: 11px;
            padding: 2px 9px;
            border-radius: 10px;
            font-weight: 600;
            white-space: nowrap;
        }

        .dr-ok {
            background: #e1f5e8;
            color: #1b7a3d;
        }

        .dr-bad {
            background: #fbe0dd;
            color: #b3261e;
        }

        .dr-wait {
            background: #fdeccd;
            color: #8a4f08;
        }

        #drFrame {
            width: 100%;
            height: 540px;
            border: 1px solid #e3e8ef;
            border-radius: 8px;
            background: #fff;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-2">

        <div class="mb-3">
            <h4 class="mb-0">Dues Reminders</h4>
            <small class="text-muted">Active members with unpaid monthly fee. Select members and send them a reminder by email.</small>
        </div>

        <asp:Panel ID="pnlTest" runat="server" CssClass="alert alert-warning">
            <b>Test mode.</b> Members will not get any email. The reminders of the selected members go only to this address:
            <div class="mt-2" style="max-width: 360px">
                <asp:TextBox ID="txtTestTo" runat="server" CssClass="form-control form-control-sm TextBox" placeholder="your email address" MaxLength="200" />
            </div>
        </asp:Panel>

        <asp:Panel ID="pnlLive" runat="server" CssClass="alert alert-danger py-2">
            <b>Live.</b> Send will email the selected members.
        </asp:Panel>

        <asp:Literal ID="litMsg" runat="server" EnableViewState="false" />

        <div class="dr-box">
            <div class="row g-2 align-items-end">

                <div class="col-8 col-md-3">
                    <label class="dr-l">Search</label>
                    <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control form-control-sm TextBox live-search" placeholder="name, membership no, email..." autocomplete="off" />
                </div>

                <div class="col-12 col-md-3">
                    <label class="dr-l">Family</label>
                    <asp:DropDownList ID="ddlFamily" runat="server" CssClass="form-select form-select-sm chzn-select" data-chosen-width="100%" />
                </div>
                <div class="col-6 col-md-2">
                    <label class="dr-l">Months due (about)</label>
                    <asp:DropDownList ID="ddlMonths" runat="server" CssClass="form-select form-select-sm chzn-select">
                        <asp:ListItem Text="Any" Value="0" Selected="True" />
                        <asp:ListItem Text="3 or more" Value="3" />
                        <asp:ListItem Text="6 or more" Value="6" />
                        <asp:ListItem Text="12 or more" Value="12" />
                        <asp:ListItem Text="24 or more" Value="24" />
                    </asp:DropDownList>
                </div>
                <div class="col-6 col-md-2">
                    <label class="dr-l">Show</label>
                    <asp:DropDownList ID="ddlShow" runat="server" CssClass="form-select form-select-sm chzn-select">
                        <asp:ListItem Text="Ready to send" Value="ready" Selected="True" />
                        <asp:ListItem Text="All with dues" Value="all" />
                        <asp:ListItem Text="No valid email" Value="noemail" />
                    </asp:DropDownList>
                </div>

                <div class="col-4 col-md-2">
                    <asp:LinkButton ID="btnSearch" runat="server" CssClass="btn btn-primary" OnClick="btnSearch_Click" CausesValidation="false">Apply filters</asp:LinkButton>
                </div>
            </div>
        </div>

        <div class="dr-box">
            <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-2">
                <div class="small text-muted">
                    <asp:Literal ID="litCount" runat="server" /></div>
                <div class="d-flex align-items-center gap-2">
                    <span class="small"><b id="drSelected">0</b> selected (up to <%= MaxPerSend %>)</span>
                    <asp:LinkButton ID="btnSend" runat="server" CssClass="btn btn-success btn-sm" OnClick="btnSend_Click" OnClientClick="return drConfirm(this);" CausesValidation="false">
                        <i class="fa-solid fa-paper-plane me-1"></i> Send reminder</asp:LinkButton>
                </div>
            </div>
            <div class="table-responsive">
                <asp:GridView ID="gvMembers" runat="server" ClientIDMode="Static" CssClass="table table-hover align-middle" AutoGenerateColumns="false" GridLines="None"
                    DataKeyNames="memberId" ShowHeaderWhenEmpty="true" EmptyDataText="No member found for this filter."
                    OnRowDataBound="gvMembers_RowDataBound" OnRowCommand="gvMembers_RowCommand">
                    <Columns>
                        <asp:TemplateField>
                            <HeaderTemplate>
                                <input type="checkbox" id="drAll" title="Select the first members of the list" /></HeaderTemplate>
                            <ItemTemplate>
                                <asp:CheckBox ID="chk" runat="server" CssClass="dr-chk" /></ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField HeaderText="Member">
                            <ItemTemplate>
                                <asp:Literal ID="litMember" runat="server" /></ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="FamilyName" HeaderText="Family" />
                        <asp:BoundField DataField="EmailID" HeaderText="Email" />
                        <asp:BoundField DataField="CellNo" HeaderText="Contact" />
                        <asp:BoundField DataField="Dues" HeaderText="Dues (Rs.)" DataFormatString="{0:N0}" HeaderStyle-CssClass="text-end" ItemStyle-CssClass="text-end fw-semibold" />
                        <asp:BoundField DataField="MonthsDue" HeaderText="Months (about)" HeaderStyle-CssClass="text-end" ItemStyle-CssClass="text-end" />
                        <asp:TemplateField HeaderText="Status">
                            <ItemTemplate>
                                <asp:Literal ID="litStatus" runat="server" /></ItemTemplate>
                        </asp:TemplateField>
                        <asp:TemplateField>
                            <ItemTemplate>
                                <asp:LinkButton ID="btnPreview" runat="server" CssClass="btn btn-outline-primary btn-sm" CommandName="Preview"
                                    CommandArgument='<%# Eval("memberId") %>' CausesValidation="false" ToolTip="Show the email of this member">
                                    <i class="fa-solid fa-eye"></i></asp:LinkButton>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>
        </div>

        <div class="dr-box">
            <h6>Reminders sent (newest 200)</h6>
            <div class="table-responsive">
                <asp:GridView ID="gvLog" runat="server" CssClass="table table-hover align-middle" AutoGenerateColumns="false" GridLines="None"
                    ShowHeaderWhenEmpty="true" EmptyDataText="No reminder has been sent yet." OnRowDataBound="gvLog_RowDataBound">
                    <Columns>
                        <asp:BoundField DataField="SentOn" HeaderText="Date" DataFormatString="{0:dd-MMM-yy HH:mm}" ItemStyle-Wrap="false" />
                        <asp:BoundField DataField="MemberShipNo" HeaderText="Membership No" />
                        <asp:BoundField DataField="MemberName" HeaderText="Member" />
                        <asp:BoundField DataField="SentTo" HeaderText="Email" />
                        <asp:BoundField DataField="DuesAmount" HeaderText="Dues then (Rs.)" DataFormatString="{0:N0}" HeaderStyle-CssClass="text-end" ItemStyle-CssClass="text-end" />
                        <asp:BoundField DataField="PaidSince" HeaderText="Paid since (Rs.)" DataFormatString="{0:N0}" HeaderStyle-CssClass="text-end" ItemStyle-CssClass="text-end fw-semibold" />
                        <asp:TemplateField HeaderText="Result">
                            <ItemTemplate>
                                <asp:Literal ID="litResult" runat="server" /></ItemTemplate>
                        </asp:TemplateField>
                        <asp:BoundField DataField="SentByUser" HeaderText="Sent by" />
                    </Columns>
                </asp:GridView>
            </div>
        </div>

        <div class="modal fade" id="drModal" tabindex="-1" aria-hidden="true">
            <div class="modal-dialog modal-lg modal-dialog-centered">
                <div class="modal-content">
                    <div class="modal-header py-2">
                        <h6 class="modal-title mb-0" id="drTitle">Preview</h6>
                        <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Close"></button>
                    </div>
                    <div class="modal-body">
                        <iframe id="drFrame" sandbox="" title="Email preview"></iframe>
                    </div>
                </div>
            </div>
        </div>
    </div>

    <script type="text/javascript">
var drMax = <%= MaxPerSend %>, drLive = <%= clsMemberReminder.IsLive ? "true" : "false" %>;

        // The grid is a DataTable (class dt-grid, Site.master): rows on other pages or hidden by the live search are not in the
        // page, so the boxes are always read through the DataTable.
        function drTable() {
            var $t = jQuery('#gvMembers');
            return jQuery.fn.DataTable && jQuery.fn.DataTable.isDataTable($t) ? $t.DataTable() : null;
        }
        function drBoxes(filteredOnly) {
            var t = drTable();
            var rows = t ? t.rows({ search: filteredOnly ? 'applied' : 'none' }).nodes().toArray() : document.querySelectorAll('#gvMembers tr');
            return jQuery(rows).find('.dr-chk input:not(:disabled)').toArray();
        }
        function drCount() {
            var n = drBoxes().filter(function (c) { return c.checked; }).length;
            document.getElementById('drSelected').textContent = n;
            return n;
        }
        // before a postback: put every row back in the page, otherwise the ticked members that are not visible are not sent
        function drShowAllRows() {
            var t = drTable();
            if (t) t.search('').page.len(-1).draw();
        }

        document.addEventListener('change', function (e) {
            if (e.target.id === 'drAll') {
                drBoxes().forEach(function (c) { c.checked = false; });
                if (e.target.checked) drBoxes(true).slice(0, drMax).forEach(function (c) { c.checked = true; });
            }
            drCount();
        });
        document.getElementById('gvMembers').addEventListener('click', function (e) {
            if (e.target.closest('a[href*="__doPostBack"]')) drShowAllRows();
        });

        // after a postback: the text typed before is still in the box, so filter by it again
        window.addEventListener('load', function () {
            var box = document.getElementById('<%= txtSearch.ClientID %>');
            box.addEventListener('keydown', function (e) { if (e.key === 'Enter') e.preventDefault(); });
            if (box.value) box.dispatchEvent(new Event('input', { bubbles: true }));
            drCount();
        });

        function drConfirm(btn) {
            var n = drCount();
            if (n === 0 || n > drMax) {
                Swal.fire({
                    icon: 'warning',
                    title: n === 0 ? 'No member selected' : 'Too many members',
                    text: n === 0 ? 'Select at least one member first.' : 'You selected ' + n + '. Select up to ' + drMax + ' members at a time.'
                });
                return false;
            }

            Swal.fire({
                icon: drLive ? 'warning' : 'question',
                title: drLive ? 'Send reminders?' : 'Send test email?',
                text: drLive ? n + ' member(s) will get the reminder email now.'
                             : 'The reminder goes only to the test address. No member is emailed.',
                showCancelButton: true,
                confirmButtonText: 'Send',
                cancelButtonText: 'Cancel',
                confirmButtonColor: '#28a745',
                reverseButtons: true
            }).then(function (result) {
                if (!result.isConfirmed) return;

                drShowAllRows();
                Swal.fire({
                    title: 'Sending...', text: 'Please wait and do not close this page.',
                    allowOutsideClick: false, allowEscapeKey: false, showConfirmButton: false,
                    didOpen: function () { Swal.showLoading(); }
                });
                btn.onclick = null;     // now the original ASP.NET click
                btn.click();
            });
            return false;
        }
        // called from the server after a Preview click
        function drPreview(d) {
            document.getElementById('drTitle').textContent = d.title;
            document.getElementById('drFrame').srcdoc = d.html;
            bootstrap.Modal.getOrCreateInstance(document.getElementById('drModal')).show();
        }
    </script>
</asp:Content>
