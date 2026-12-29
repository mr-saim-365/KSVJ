<%@ Page Title="TransactionHistory" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="TransactionHistory.aspx.cs" Inherits="Admin_TransactionHistory" %>

<asp:Content ID="Content1"
    ContentPlaceHolderID="HeadContent"
    runat="server">

    <style>
        .transaction-title {
            font-weight: 700;
            font-size: 20px;
            margin-bottom: 20px;
        }

        /* tabs */
        .txn-tabs {
            display: flex;
            flex-wrap: wrap;
            gap: 8px;
            margin-bottom: 14px;
            border-bottom: 1px solid #e4e7ec;
        }

        a.txn-tab {
            border-bottom: 3px solid transparent;
            padding: 8px 14px;
            font-size: 14px;
            font-weight: 600;
            color: #667085;
            text-decoration: none;
        }

            a.txn-tab:hover {
                color: #10243e;
            }

            a.txn-tab.active {
                color: #10243e;
                border-bottom-color: #3c8dbc;
            }

        .txn-count {
            display: inline-block;
            min-width: 22px;
            margin-left: 4px;
            padding: 1px 7px;
            border-radius: 50px;
            background: #eef0f2;
            font-size: 12px;
            text-align: center;
        }

        /* grid */
        .txn-table {
            font-size: 13px;
        }

            .txn-table th {
                font-size: 12px;
                font-weight: 600;
                color: #667085;
                white-space: nowrap;
                background: #f6f8fa;
                border-bottom: 1px solid #e4e7ec;
            }

            .txn-table td {
                vertical-align: middle;
                color: #24364b;
            }

            .txn-table .member-name {
                font-weight: 600;
                color: #10243e;
            }

            .txn-table .member-sub {
                font-size: 12px;
                color: #667085;
            }

        .txn-ok {
            color: #146c43;
            font-weight: 600;
        }

        .txn-bad {
            color: #b42318;
            font-weight: 600;
        }

        .txn-reason {
            max-width: 260px;
            font-size: 12px;
            color: #b42318;
            white-space: normal;
        }

        .txn-actions {
            display: flex;
            gap: 6px;
            justify-content: flex-end;
            white-space: nowrap;
        }

        a.btn-approve, a.btn-decline {
            padding: 4px 12px;
            border-radius: 6px;
            font-size: 12px;
            font-weight: 600;
            text-decoration: none;
            cursor: pointer;
        }

        a.btn-approve {
            border: 1px solid #216a4a;
            background: #216a4a;
            color: #fff;
        }

            a.btn-approve:hover {
                background: #19543b;
                color: #fff;
            }

        a.btn-decline {
            border: 1px solid #b42318;
            background: #fff;
            color: #b42318;
        }

            a.btn-decline:hover {
                background: #b42318;
                color: #fff;
            }

        /* acknowledge pop-up */
        .ack-summary {
            text-align: left;
            font-size: 14px;
            line-height: 1.8;
            margin-bottom: 12px;
        }

            .ack-summary b {
                display: inline-block;
                min-width: 130px;
                color: #475467;
            }

        .ack-accounts {
            text-align: left;
            font-size: 14px;
            line-height: 1.9;
            padding: 10px 12px;
            margin-bottom: 4px;
            border-radius: 8px;
            background: #f6f8fa;
        }

            .ack-accounts div {
                white-space: nowrap;
                overflow: hidden;
                text-overflow: ellipsis;
            }

        .ack-dr, .ack-cr {
            display: inline-block;
            width: 26px;
            margin-right: 8px;
            border-radius: 4px;
            font-size: 11px;
            font-weight: 700;
            text-align: center;
            line-height: 20px;
        }

        .ack-dr {
            background: #d9f2e3;
            color: #146c43;
        }

        .ack-cr {
            background: #dbeafe;
            color: #1d4ed8;
        }

        .ack-label {
            display: block;
            text-align: left;
            font-size: 13px;
            font-weight: 600;
            color: #475467;
        }

        .ack-select {
            width: 100% !important;
            margin: 6px 0 0 !important;
            font-size: 14px;
        }

        .ack-note {
            margin-top: 12px;
            font-size: 12px;
            color: #667085;
            text-align: left;
        }

        /* search and pager */
        .txn-pager {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            justify-content: space-between;
            gap: 10px;
            margin-top: 12px;
            font-size: 13px;
            color: #667085;
        }

        .txn-pager-nav {
            display: flex;
            align-items: center;
            gap: 8px;
        }

        a.txn-page-btn {
            padding: 4px 12px;
            border: 1px solid #d0d5dd;
            border-radius: 6px;
            color: #344054;
            text-decoration: none;
        }

            a.txn-page-btn.disabled {
                color: #c4c9d1;
                pointer-events: none;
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
                    <div class="transaction-title">
                        Online Donation History
                    </div>
                    <asp:HyperLink ID="hlBackToDashboard" runat="server" NavigateUrl="~/Admin/Dashboard.aspx" CssClass="btn btn-outline-secondary btn-sm" ToolTip="Back to Dashboard">
                        <i class="fa-solid fa-arrow-left"></i> Dashboard
                    </asp:HyperLink>
                </div>

                <%-- Filled by the browser's pop-up, read by the server: the reason typed when declining --%>
                <asp:HiddenField ID="hdnDeclineReason" runat="server" />

                <%-- Search runs in the database (name, membership #, member ID, reference # or payment for) --%>
                <asp:Panel ID="pnlSearch" runat="server" DefaultButton="btnSearch" CssClass="mb-3">
                    <div class="input-group">
                        <span class="input-group-text bg-white"><i class="fa fa-search"></i></span>
                        <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control"
                            placeholder="Search by name, membership #, member ID, reference # or payment for..."
                            MaxLength="100" />
                        <asp:LinkButton ID="btnSearch" runat="server" CssClass="btn btn-primary"
                            OnClick="btnSearch_Click">Search</asp:LinkButton>
                        <asp:LinkButton ID="btnClearSearch" runat="server" CssClass="btn btn-outline-secondary"
                            OnClick="btnClearSearch_Click">Clear</asp:LinkButton>
                    </div>
                </asp:Panel>

                <div class="txn-tabs">
                    <asp:LinkButton ID="lnkTabWaiting" runat="server" CommandArgument="Waiting" OnCommand="Tab_Command" />
                    <asp:LinkButton ID="lnkTabAcknowledged" runat="server" CommandArgument="Acknowledged" OnCommand="Tab_Command" />
                    <asp:LinkButton ID="lnkTabDeclined" runat="server" CommandArgument="Declined" OnCommand="Tab_Command" />
                </div>

                <div class="table-responsive">
                    <table class="table table-hover txn-table mb-0">
                        <thead>
                            <tr>
                                <th>Ref #</th>
                                <th>Member</th>
                                <th>Sent On</th>
                                <th>Payment Date</th>
                                <th>Payment For</th>
                                <th class="text-end">Amount</th>
                                <th>Receipt</th>
                                <% if (ActiveTab == "Acknowledged") { %><th>Acknowledged On / Receipt</th><% } %>
                                <% if (ActiveTab == "Declined") { %><th>Declined On / Reason</th><% } %>
                                <% if (ActiveTab == "Waiting") { %><th class="text-end">Action</th><% } %>
                            </tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptTransactions" runat="server"
                                OnItemCommand="rptTransactions_ItemCommand">
                                <ItemTemplate>
                                    <tr data-ref='<%# Eval("PaymentID") %>'
                                        data-member='<%# HttpUtility.HtmlAttributeEncode(Convert.ToString(Eval("MemberName")) + " (" + Convert.ToString(Eval("MembershipNo")) + ")") %>'
                                        data-for='<%# HttpUtility.HtmlAttributeEncode(Convert.ToString(Eval("PaymentForName"))) %>'
                                        data-date='<%# Eval("PaymentDate", "{0:dd-MMM-yyyy}") %>'
                                        data-amount='Rs. <%# Eval("AmountPaid", "{0:N2}") %>'
                                        data-credit='<%# CreditAccountText(Container.DataItem) %>'
                                        data-debit='<%# HttpUtility.HtmlAttributeEncode(DebitAccountText(Container.DataItem)) %>'>
                                        <td class="fw-semibold"><%# Eval("PaymentID") %></td>
                                        <td>
                                            <div class="member-name"><%# Enc(Eval("MemberName")) %></div>
                                            <div class="member-sub">
                                                <%# Enc(Eval("MembershipNo")) %> &middot; ID <%# Eval("MemberID") %>
                                            </div>
                                        </td>
                                        <td><%# Eval("SubmittedOn", "{0:dd-MMM-yyyy hh:mm tt}") %></td>
                                        <td><%# Eval("PaymentDate", "{0:dd-MMM-yyyy}") %></td>
                                        <td>
                                            <%# Enc(Eval("PaymentForName")) %>
                                            <%# string.IsNullOrWhiteSpace(Convert.ToString(Eval("Remarks")))
                                                ? ""
                                                : "<div class='member-sub'>" + Enc(Eval("Remarks")) + "</div>" %>
                                        </td>
                                        <td class="text-end">Rs. <%# Eval("AmountPaid", "{0:N2}") %></td>
                                        <td>
                                            <a href='<%# HttpUtility.HtmlAttributeEncode(ResolveUrl("~/Uploads/" + Eval("ReceiptFile"))) %>'
                                                target="_blank"
                                                rel="noopener">
                                                <i class='<%# Eval("ReceiptFile").ToString().ToLower().EndsWith(".pdf") ? "fa-solid fa-file-pdf" : "fa-regular fa-image" %> me-1'></i>View
                                            </a>
                                        </td>
                                        <asp:PlaceHolder runat="server" Visible='<%# ActiveTab != "Waiting" %>'>
                                            <td><%# Decision(Container.DataItem) %></td>
                                        </asp:PlaceHolder>
                                        <asp:PlaceHolder runat="server" Visible='<%# ActiveTab == "Waiting" %>'>
                                            <td>
                                                <div class="txn-actions">

                                                    <asp:LinkButton
                                                        ID="btnAcknowledge"
                                                        runat="server"
                                                        CommandName="Acknowledge"
                                                        CommandArgument='<%# Eval("PaymentID") %>'
                                                        CssClass="btn-approve"
                                                        OnClientClick="return askAcknowledge(this);">
                                                        <i class="fa fa-check me-1"></i>Acknowledge
                                                    </asp:LinkButton>

                                                    <asp:LinkButton
                                                        ID="btnDecline"
                                                        runat="server"
                                                        CommandName="Decline"
                                                        CommandArgument='<%# Eval("PaymentID") %>'
                                                        CssClass="btn-decline"
                                                        OnClientClick="return askDeclineReason(this);">
                                                        <i class="fa fa-xmark me-1"></i>Decline
                                                    </asp:LinkButton>

                                                </div>
                                            </td>
                                        </asp:PlaceHolder>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>
                </div>

                <div class="txn-pager">
                    <asp:Label ID="lblPagerInfo" runat="server" />

                    <div class="txn-pager-nav">
                        <asp:LinkButton ID="lnkPrev" runat="server" CssClass="txn-page-btn" OnClick="lnkPrev_Click">
                            <i class="fa-solid fa-chevron-left"></i> Previous
                        </asp:LinkButton>
                        <asp:Label ID="lblPageNo" runat="server" />
                        <asp:LinkButton ID="lnkNext" runat="server" CssClass="txn-page-btn" OnClick="lnkNext_Click">
                            Next <i class="fa-solid fa-chevron-right"></i>
                        </asp:LinkButton>
                    </div>
                </div>

            </div>

        </div>

    </div>

    <script>


        function escapeHtml(text) {

            var div = document.createElement("div");

            div.appendChild(document.createTextNode(text == null ? "" : String(text)));

            return div.innerHTML;
        }

        // Acknowledging posts a receipt to the ledger: Dr the online payment
        // bank account, Cr the income account of the payment's "Payment For".
        function askAcknowledge(button) {

            var row = button.closest("tr").dataset;

            // Dr = Rv Account and Cr = R Account of the payment type (Setup > Member > Payment Type Accounts)
            if (!row.debit || !row.credit) {

                Swal.fire({
                    icon: "warning",
                    title: "Accounts not set",
                    text: '"' + (row.for || "") + '" has no debit / credit account. Set its R Account and Rv Account in Setup > Member > Payment Type Accounts, then acknowledge the payment.',
                    confirmButtonText: "Close"
                });

                return false;
            }

            Swal.fire({
                title: "Acknowledge this payment?",
                width: "46rem",
                html:
                    '<div class="ack-summary">' +
                    '<div><b>Reference #</b> ' + escapeHtml(row.ref) + '</div>' +
                    '<div><b>Member</b> ' + escapeHtml(row.member) + '</div>' +
                    '<div><b>Payment for</b> ' + escapeHtml(row.for) + '</div>' +
                    '<div><b>Payment date</b> ' + escapeHtml(row.date) + '</div>' +
                    '<div><b>Amount</b> ' + escapeHtml(row.amount) + '</div>' +
                    '</div>' +
                    '<div class="ack-accounts">' +
                    '<div title="Debit account"><span class="ack-dr">Dr</span>' + escapeHtml(row.debit) + '</div>' +
                    '<div title="Credit account"><span class="ack-cr">Cr</span>' + escapeHtml(row.credit) + '</div>' +
                    '</div>' +
                    '<div class="ack-note">A receipt voucher is created and posted to the ledger. ' +
                    'It also shows in the member\'s Donation History.</div>',
                showCancelButton: true,
                confirmButtonText: "Acknowledge & Post",
                cancelButtonText: "Cancel",
                confirmButtonColor: "#198754",
                reverseButtons: true
            }).then(function (result) {

                if (result.isConfirmed) {

                    // Prevent a loop, then run the original ASP.NET click
                    button.onclick = null;
                    button.click();
                }
            });

            return false;
        }
        // The receipt details, after the payment was acknowledged
        function showAcknowledged(info) {

            Swal.fire({
                icon: "success",
                title: "Payment acknowledged",
                width: "46rem",
                html:
                    '<div class="ack-summary">' +
                    '<div><b>Receipt voucher #</b> ' + escapeHtml(info.voucher) + '</div>' +
                    '<div><b>Reference #</b> ' + escapeHtml(info.reference) + '</div>' +
                    '<div><b>Member</b> ' + escapeHtml(info.member) + '</div>' +
                    '<div><b>Payment for</b> ' + escapeHtml(info.paymentFor) + '</div>' +
                    '<div><b>Amount</b> ' + escapeHtml(info.amount) + '</div>' +
                    '</div>' +
                    '<div class="ack-accounts">' +
                    '<div title="Debit account"><span class="ack-dr">Dr</span>' + escapeHtml(info.debitAccount) + '</div>' +
                    '<div title="Credit account"><span class="ack-cr">Cr</span>' + escapeHtml(info.creditAccount) + '</div>' +
                    '</div>' +
                    '<div class="ack-note">Posted to the ledger. ' +
                    (info.emailed === "1" ? "The member was emailed." : "The member could not be emailed.") + '</div>',
                showCancelButton: true,
                confirmButtonText: "Open Donation History",
                cancelButtonText: "Close",
                confirmButtonColor: "#3c8dbc",
                reverseButtons: true
            }).then(function (result) {

                if (result.isConfirmed) {
                    window.location.href = info.historyUrl;
                }
            });
        }

        // Declining needs a reason: it is shown to the member
        function askDeclineReason(button) {

            Swal.fire({
                title: "Decline this payment?",
                text: "The member will see the reason.",
                input: "text",
                inputPlaceholder: "Reason for declining",
                inputAttributes: { maxlength: 500 },
                inputValidator: function (value) {
                    return !value || !value.trim() ? "Please enter a reason." : undefined;
                },
                icon: "warning",
                showCancelButton: true,
                confirmButtonText: "Decline",
                cancelButtonText: "Cancel",
                confirmButtonColor: "#b42318",
                reverseButtons: true
            }).then(function (result) {

                if (result.isConfirmed) {

                    document.getElementById("<%= hdnDeclineReason.ClientID %>").value =
                        result.value.trim();

                    // Prevent a loop, then run the original ASP.NET click
                    button.onclick = null;
                    button.click();
                }
            });

            return false;
        }

    </script>

</asp:Content>
