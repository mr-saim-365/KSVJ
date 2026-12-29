<%@ Page Title="Public Donations" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true"
    CodeFile="PublicTransactionHistory.aspx.cs" Inherits="Admin_PublicTransactionHistory" %>

<asp:Content ID="HeadArea" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .pdh-card {
            background: #fff;
            border: 1px solid #e3e7ee;
            border-radius: 6px;
            padding: 22px 18px 16px;
        }

        .pdh-head {
            display: flex;
            justify-content: space-between;
            align-items: flex-start;
            gap: 12px;
            margin-bottom: 14px;
        }

            .pdh-head h4 {
                font-weight: 700;
                color: #16243b;
                margin: 0;
                font-size: 22px;
            }

            .pdh-head .sub {
                color: #7a8597;
                font-size: 13px;
                margin-top: 2px;
            }

        .pdh-search .input-group-text {
            background: #fff;
            border-right: 0;
        }

        .pdh-search .form-control {
            border-left: 0;
            font-size: 14px;
        }

            .pdh-search .form-control:focus {
                box-shadow: none;
            }

        .pdh-search .input-group:focus-within {
            box-shadow: 0 0 0 3px rgba(59,142,194,.15);
            border-radius: 6px;
        }

        .btn-pdh-search {
            background: #3b8ec2;
            color: #fff;
            border-color: #3b8ec2;
        }

            .btn-pdh-search:hover {
                background: #2f7aab;
                color: #fff;
            }

        .pdh-tabs {
            display: flex;
            gap: 4px;
            border-bottom: 1px solid #e3e7ee;
            margin: 18px 0 14px;
            overflow-x: auto;
            overflow-y: hidden;
            scrollbar-width: none;
        }

            .pdh-tabs::-webkit-scrollbar {
                display: none;
            }

        .pdh-tab {
            display: inline-flex;
            align-items: center;
            gap: 7px;
            padding: 10px 14px;
            color: #6b778c;
            font-weight: 600;
            font-size: 14.5px;
            text-decoration: none;
            border-bottom: 3px solid transparent;
            white-space: nowrap;
        }

            .pdh-tab:hover {
                color: #16243b;
            }

            .pdh-tab.active {
                color: #16243b;
                border-bottom-color: #3b8ec2;
            }

        .pdh-tabs {
            align-items: flex-end;
        }

            .pdh-tabs .pdh-tab {
                margin-bottom: 0;
            }

        .pdh-tab .cnt {
            background: #eef1f5;
            color: #4a5568;
            border-radius: 999px;
            padding: 1px 8px;
            font-size: 12px;
            font-weight: 700;
        }

        .pdh-tab.active .cnt {
            background: #3b8ec2;
            color: #fff;
        }

        .pdh-tab.t-pending.active {
            border-bottom-color: #d58a00;
        }

            .pdh-tab.t-pending.active .cnt {
                background: #d58a00;
            }

        .pdh-tab.t-ack.active {
            border-bottom-color: #1e6b47;
        }

            .pdh-tab.t-ack.active .cnt {
                background: #1e6b47;
            }

        .pdh-tab.t-dec.active {
            border-bottom-color: #c0392b;
        }

            .pdh-tab.t-dec.active .cnt {
                background: #c0392b;
            }

        .pdh-table {
            width: 100%;
            margin: 0;
            font-size: 14px;
        }

            .pdh-table thead th {
                background: #f4f6f9;
                color: #4a5568;
                font-weight: 600;
                font-size: 13px;
                padding: 9px 10px;
                border-bottom: 1px solid #e3e7ee;
                white-space: nowrap;
            }

            .pdh-table td {
                padding: 10px;
                border-bottom: 1px solid #edf0f4;
                vertical-align: middle;
            }

            .pdh-table tbody tr:hover {
                background: #fafbfd;
            }

            .pdh-table .amt {
                text-align: right;
                white-space: nowrap;
                font-weight: 600;
            }

            .pdh-table .act {
                text-align: right;
                white-space: nowrap;
            }

        .pdh-ref {
            font-weight: 700;
            color: #16243b;
            font-size: 13px;
            white-space: nowrap;
        }

        .pdh-name {
            font-weight: 700;
            color: #16243b;
            text-transform: uppercase;
        }

        .pdh-small {
            color: #7a8597;
            font-size: 12.5px;
        }

        .pdh-note {
            color: #7a8597;
            font-size: 12.5px;
            max-width: 260px;
            overflow: hidden;
            text-overflow: ellipsis;
            white-space: nowrap;
        }

        .btn-ack {
            background: #1e6b47;
            border-color: #1e6b47;
            color: #fff;
            font-weight: 600;
        }

            .btn-ack:hover {
                background: #17573a;
                border-color: #17573a;
                color: #fff;
            }

        .btn-dec {
            color: #c0392b;
            border-color: #c0392b;
            background: #fff;
            font-weight: 600;
        }

            .btn-dec:hover {
                background: #c0392b;
                color: #fff;
            }

        .lnk-view {
            color: #2f7aab;
            text-decoration: none;
            font-weight: 500;
            white-space: nowrap;
            background: none;
            border: 0;
            padding: 0;
        }

            .lnk-view:hover {
                text-decoration: underline;
            }

        .pdh-status {
            display: inline-flex;
            align-items: center;
            gap: 5px;
            padding: 3px 10px;
            border-radius: 999px;
            font-size: 12px;
            font-weight: 700;
        }

            .pdh-status.ack {
                background: #e7f4ec;
                color: #1e6b47;
            }

            .pdh-status.dec {
                background: #fbeaea;
                color: #c0392b;
            }

        .pdh-empty {
            text-align: center;
            padding: 40px 10px;
            color: #7a8597;
        }

            .pdh-empty i {
                font-size: 30px;
                color: #c3cad5;
                margin-bottom: 10px;
                display: block;
            }

        .pdh-foot {
            display: flex;
            justify-content: space-between;
            align-items: center;
            flex-wrap: wrap;
            gap: 10px;
            margin-top: 14px;
        }

            .pdh-foot .pager {
                display: flex;
                align-items: center;
                gap: 8px;
            }

                .pdh-foot .pager .aspNetDisabled, .pdh-foot .pager a.disabled {
                    pointer-events: none;
                    opacity: .5;
                }

        /* details modal */
        .pdh-dl {
            display: grid;
            grid-template-columns: 130px 1fr;
            gap: 8px 12px;
            font-size: 14px;
            margin: 0;
        }

            .pdh-dl dt {
                color: #7a8597;
                font-weight: 500;
            }

            .pdh-dl dd {
                margin: 0;
                color: #16243b;
                font-weight: 600;
                word-break: break-word;
            }

        .pdh-receipt {
            background: #f4f6f9;
            border: 1px solid #e3e7ee;
            border-radius: 8px;
            min-height: 360px;
            display: flex;
            align-items: center;
            justify-content: center;
            overflow: hidden;
        }

            .pdh-receipt img {
                max-width: 100%;
                max-height: 520px;
                display: block;
            }

            .pdh-receipt iframe {
                width: 100%;
                height: 520px;
                border: 0;
            }

        .pdh-amount-big {
            font-size: 22px;
            font-weight: 700;
            color: #16243b;
        }

        .pdh-confirm-sum {
            background: #f4f6f9;
            border-radius: 8px;
            padding: 12px 14px;
            font-size: 14px;
            margin-bottom: 14px;
        }

            .pdh-confirm-sum .r {
                display: flex;
                justify-content: space-between;
                gap: 10px;
                padding: 3px 0;
            }

                .pdh-confirm-sum .r span:first-child {
                    color: #7a8597;
                }

                .pdh-confirm-sum .r span:last-child {
                    font-weight: 600;
                    color: #16243b;
                    text-align: right;
                }
    </style>
</asp:Content>

<asp:Content ID="MainArea" ContentPlaceHolderID="MainContent" runat="server">

    <div class="pdh-card">

        <div class="pdh-head">
            <div>
                <h4>Public Donation History</h4>
                <div class="sub">Outsider donations, online and walk-in. Check the money or receipt, then acknowledge or decline.</div>
            </div>
            <div class="d-flex gap-2 flex-wrap align-items-center justify-content-end col-md-6">
                <div class="col-md-4">
                    <asp:DropDownList ID="ddlSource" runat="server" CssClass="form-select chzn-select" AutoPostBack="true" OnSelectedIndexChanged="ddlSource_Changed">
                        <asp:ListItem Value="" Text="Online and walk-in" />
                        <asp:ListItem Value="Online" Text="Online only" />
                        <asp:ListItem Value="Walk-in" Text="Walk-in only" />
                    </asp:DropDownList>
                </div>

                <asp:LinkButton ID="btnNewWalkIn" runat="server" CssClass="btn btn-sm btn-ack text-nowrap" OnClick="btnNewWalkIn_Click" CausesValidation="false">
                    <i class="fa-solid fa-plus"></i> Walk-in donation
                </asp:LinkButton>
                <a href="<%= ResolveUrl("~/Admin/Dashboard.aspx") %>" class="btn btn-sm btn-outline-secondary text-nowrap">
                    <i class="fa-solid fa-arrow-left"></i>Dashboard
                </a>
            </div>
        </div>

        <asp:Panel ID="pnlWalkIn" runat="server" Visible="false" DefaultButton="btnSaveWalkIn" CssClass="pdh-confirm-sum">
            <div class="fw-bold mb-2">Walk-in donation</div>
            <div class="row g-2">
                <div class="col-md-4">
                    <label class="form-label mb-1">Donor name *</label><asp:TextBox ID="txtWName" runat="server" CssClass="form-control" MaxLength="150" /></div>
                <div class="col-md-4">
                    <label class="form-label mb-1">Father / husband name</label><asp:TextBox ID="txtWFather" runat="server" CssClass="form-control" MaxLength="150" /></div>
                <div class="col-md-4">
                    <label class="form-label mb-1">Mobile</label><asp:TextBox ID="txtWMobile" runat="server" CssClass="form-control" MaxLength="30" /></div>
                <div class="col-md-4">
                    <label class="form-label mb-1">Email</label><asp:TextBox ID="txtWEmail" runat="server" CssClass="form-control" MaxLength="200" /></div>
                <div class="col-md-8">
                    <label class="form-label mb-1">Address</label><asp:TextBox ID="txtWAddress" runat="server" CssClass="form-control" MaxLength="500" /></div>
                <div class="col-md-3">
                    <label class="form-label mb-1">Payment for *</label><asp:DropDownList ID="ddlWFor" runat="server" CssClass="form-select" /></div>
                <div class="col-md-3">
                    <label class="form-label mb-1">Amount (Rs.) *</label><asp:TextBox ID="txtWAmount" runat="server" CssClass="form-control" MaxLength="15" inputmode="decimal" /></div>
                <div class="col-md-3">
                    <label class="form-label mb-1">Received as *</label>
                    <asp:DropDownList ID="ddlWMethod" runat="server" CssClass="form-select">
                        <asp:ListItem Text="Cash" />
                        <asp:ListItem Text="Cheque" />
                        <asp:ListItem Text="Pay Order" />
                        <asp:ListItem Text="Bank Transfer" />
                    </asp:DropDownList>
                </div>
                <div class="col-md-3">
                    <label class="form-label mb-1">Date *</label><asp:TextBox ID="txtWDate" runat="server" CssClass="form-control calendar" /></div>
                <div class="col-md-8">
                    <label class="form-label mb-1">Note (cheque number, etc.)</label><asp:TextBox ID="txtWNote" runat="server" CssClass="form-control" MaxLength="1000" /></div>
                <div class="col-md-4">
                    <label class="form-label mb-1">Slip (optional, image or PDF, 5 MB)</label><asp:FileUpload ID="fuWReceipt" runat="server" CssClass="form-control" accept=".jpg,.jpeg,.png,.pdf" /></div>
            </div>
            <div class="mt-3 d-flex gap-2">
                <asp:Button ID="btnSaveWalkIn" runat="server" Text="Save donation" CssClass="btn btn-ack" OnClick="btnSaveWalkIn_Click" />
                <asp:Button ID="btnCancelWalkIn" runat="server" Text="Cancel" CssClass="btn btn-outline-secondary" OnClick="btnCancelWalkIn_Click" CausesValidation="false" />
            </div>
        </asp:Panel>

        <!-- search -->
        <asp:Panel ID="pnlSearch" runat="server" DefaultButton="btnSearch" CssClass="pdh-search">
            <div class="input-group">
                <span class="input-group-text"><i class="fa-solid fa-magnifying-glass"></i></span>
                <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control" MaxLength="200"
                    placeholder="Search by donor name, email, mobile, reference #, payment for or amount..." />
                <asp:Button ID="btnSearch" runat="server" Text="Search" CssClass="btn btn-pdh-search" OnClick="btnSearch_Click" />
                <asp:Button ID="btnClear" runat="server" Text="Clear" CssClass="btn btn-outline-secondary" OnClick="btnClear_Click" CausesValidation="false" />
            </div>
        </asp:Panel>

        <!-- tabs -->
        <div class="pdh-tabs">
            <%-- tab text (icon + label + count) is set from code-behind: a LinkButton with child controls loses them on postback --%>
            <asp:LinkButton ID="lnkTabPending" runat="server" CssClass="pdh-tab t-pending" CommandArgument="Pending" OnCommand="Tab_Command" />
            <asp:LinkButton ID="lnkTabAck" runat="server" CssClass="pdh-tab t-ack" CommandArgument="Acknowledged" OnCommand="Tab_Command" />
            <asp:LinkButton ID="lnkTabDec" runat="server" CssClass="pdh-tab t-dec" CommandArgument="Declined" OnCommand="Tab_Command" />
        </div>

        <!-- list -->
        <asp:Panel ID="pnlList" runat="server" CssClass="table-responsive">
            <asp:Repeater ID="rptDonations" runat="server">
                <HeaderTemplate>
                    <table class="pdh-table">
                        <thead>
                            <tr>
                                <th>Ref #</th>
                                <th>Donor</th>
                                <th>Sent On</th>
                                <th>Payment Date</th>
                                <th>Payment For</th>
                                <th class="amt">Amount</th>
                                <th>Receipt</th>
                                <th class="act"><%# IsPendingTab ? "Action" : (CurrentTab == "Acknowledged" ? "Acknowledged" : "Declined") %></th>
                            </tr>
                        </thead>
                        <tbody>
                </HeaderTemplate>
                <ItemTemplate>
                    <tr class="pdh-row"
                        data-id="<%# Eval("DonationID") %>"
                        data-ref="<%#: Eval("ReferenceNo") %>"
                        data-name="<%#: Eval("DonorName") %>"
                        data-father="<%#: Eval("FatherName") %>"
                        data-email="<%#: Eval("Email") %>"
                        data-mobile="<%#: Eval("Mobile") %>"
                        data-address="<%#: Eval("Address") %>"
                        data-for="<%#: Eval("PaymentForName") %>"
                        data-method="<%#: Eval("PaymentMethod") %>"
                        data-amount="<%# FormatAmount(Eval("Amount")) %>"
                        data-paydate="<%# FormatDate(Eval("PaymentDate"), "dd-MMM-yyyy") %>"
                        data-sent="<%# FormatDate(Eval("SubmittedOn"), "dd-MMM-yyyy hh:mm tt") %>"
                        data-remarks="<%#: Eval("Remarks") %>"
                        data-status="<%#: Eval("Status") %>"
                        data-adminremarks="<%#: Eval("AdminRemarks") %>"
                        data-verifiedon="<%# FormatDate(Eval("VerifiedOn"), "dd-MMM-yyyy hh:mm tt") %>"
                        data-verifiedby="<%#: Eval("VerifiedBy") %>"
                        data-receipt="<%# ReceiptUrl(Eval("DonationID"), Eval("ReceiptFile")) %>"
                        data-receipttype="<%# ReceiptType(Eval("ReceiptFile")) %>"
                        data-pending="<%# IsPendingTab ? "1" : "0" %>">
                        <td><span class="pdh-ref"><%#: Eval("ReferenceNo") %></span><div class="pdh-small"><%#: Eval("Source") %></div>
                        </td>
                        <td>
                            <div class="pdh-name"><%#: Eval("DonorName") %></div>
                            <div class="pdh-small"><%#: (Convert.ToString(Eval("Email")) + " " + Convert.ToString(Eval("Mobile"))).Trim() %></div>
                        </td>
                        <td class="text-nowrap"><%# FormatDate(Eval("SubmittedOn"), "dd-MMM-yyyy hh:mm tt") %></td>
                        <td class="text-nowrap"><%# FormatDate(Eval("PaymentDate"), "dd-MMM-yyyy") %></td>
                        <td>
                            <div><%#: Eval("PaymentForName") %></div>
                            <div class="pdh-note" title="<%#: Eval("Remarks") %>"><%#: Eval("Remarks") %></div>
                        </td>
                        <td class="amt">Rs. <%# FormatAmount(Eval("Amount")) %></td>
                        <td>
                            <button type="button" class="lnk-view js-view"><i class="fa-regular fa-image"></i>View</button>
                        </td>
                        <td class="act">
                            <asp:PlaceHolder runat="server" Visible="<%# IsPendingTab %>">
                                <button type="button" class="btn btn-sm btn-ack js-action" data-action="Acknowledged"><i class="fa-solid fa-check"></i>Acknowledge</button>
                                <button type="button" class="btn btn-sm btn-dec js-action ms-1" data-action="Declined"><i class="fa-solid fa-xmark"></i>Decline</button>
                            </asp:PlaceHolder>
                            <asp:PlaceHolder runat="server" Visible="<%# !IsPendingTab %>">
                                <span class='<%# CurrentTab == "Acknowledged" ? "pdh-status ack" : "pdh-status dec" %>'>
                                    <i class='<%# CurrentTab == "Acknowledged" ? "fa-solid fa-check" : "fa-solid fa-xmark" %>'></i><%#: Eval("Status") %>
                                </span>
                                <div class="pdh-small mt-1"><%# FormatDate(Eval("VerifiedOn"), "dd-MMM-yyyy hh:mm tt") %></div>
                                <div class="pdh-small mt-1" style='<%# VoucherText(Eval("VoucherId")).Length == 0 ? "display:none": "" %>'><a href='<%# "VoucherPrint.ashx?id=" + HttpUtility.UrlEncode(Convert.ToString(Eval("VoucherId"))) + "&print=1" %>' target="_blank" rel="noopener" title="Print receipt voucher"><i class="fa-solid fa-print me-1"></i>Voucher <strong><%# VoucherText(Eval("VoucherId")) %></strong></a></div>
                                <div class="pdh-note ms-auto" title="<%#: Eval("AdminRemarks") %>"><%#: Eval("AdminRemarks") %></div>
                            </asp:PlaceHolder>
                        </td>
                    </tr>
                </ItemTemplate>
                <FooterTemplate>
                    </tbody>
                    </table>
                </FooterTemplate>
            </asp:Repeater>
        </asp:Panel>

        <asp:Panel ID="pnlEmpty" runat="server" Visible="false" CssClass="pdh-empty">
            <i class="fa-regular fa-folder-open"></i>
            <asp:Literal ID="litEmpty" runat="server" Text="No donations found." />
        </asp:Panel>

        <!-- footer / paging -->
        <div class="pdh-foot">
            <asp:Label ID="lblShowing" runat="server" CssClass="pdh-small" />
            <div class="pager">
                <asp:LinkButton ID="lnkPrev" runat="server" CssClass="btn btn-sm btn-outline-secondary" OnClick="lnkPrev_Click">
                    <i class="fa-solid fa-chevron-left"></i> Previous
                </asp:LinkButton>
                <asp:Label ID="lblPage" runat="server" CssClass="pdh-small" />
                <asp:LinkButton ID="lnkNext" runat="server" CssClass="btn btn-sm btn-outline-secondary" OnClick="lnkNext_Click">
                    Next <i class="fa-solid fa-chevron-right"></i>
                </asp:LinkButton>
            </div>
        </div>
    </div>

    <!-- ================= DETAILS + RECEIPT MODAL ================= -->
    <div class="modal fade" id="pdhDetailModal" tabindex="-1" aria-hidden="true">
        <div class="modal-dialog modal-xl modal-dialog-scrollable">
            <div class="modal-content">
                <div class="modal-header">
                    <h5 class="modal-title">Donation <span id="dRef" class="text-muted"></span></h5>
                    <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Close"></button>
                </div>
                <div class="modal-body">
                    <div class="row g-4">
                        <div class="col-lg-5">
                            <div class="pdh-small mb-1">Amount</div>
                            <div class="pdh-amount-big mb-3">Rs. <span id="dAmount"></span></div>
                            <dl class="pdh-dl">
                                <dt>Donor</dt>
                                <dd id="dName"></dd>
                                <dt>Father's name</dt>
                                <dd id="dFather"></dd>
                                <dt>Email</dt>
                                <dd id="dEmail"></dd>
                                <dt>Mobile</dt>
                                <dd id="dMobile"></dd>
                                <dt>Address</dt>
                                <dd id="dAddress"></dd>
                                <dt>Payment for</dt>
                                <dd id="dFor"></dd>
                                <dt>Method</dt>
                                <dd id="dMethod"></dd>
                                <dt>Payment date</dt>
                                <dd id="dPayDate"></dd>
                                <dt>Sent on</dt>
                                <dd id="dSent"></dd>
                                <dt>Donor remarks</dt>
                                <dd id="dRemarks"></dd>
                                <dt>Status</dt>
                                <dd id="dStatus"></dd>
                                <dt class="js-processed">Processed on</dt>
                                <dd class="js-processed" id="dVerifiedOn"></dd>
                                <dt class="js-processed">Processed by</dt>
                                <dd class="js-processed" id="dVerifiedBy"></dd>
                                <dt class="js-processed">Admin remarks</dt>
                                <dd class="js-processed" id="dAdminRemarks"></dd>
                            </dl>
                        </div>
                        <div class="col-lg-7">
                            <div class="d-flex justify-content-between align-items-center mb-2">
                                <strong>Payment receipt</strong>
                                <div class="d-flex gap-2">
                                    <a id="dOpen" href="#" target="_blank" rel="noopener" class="btn btn-sm btn-outline-secondary"><i class="fa-solid fa-up-right-from-square"></i>Open</a>
                                    <a id="dDownload" href="#" class="btn btn-sm btn-outline-secondary"><i class="fa-solid fa-download"></i>Download</a>
                                </div>
                            </div>
                            <div class="pdh-receipt" id="dReceipt"></div>
                        </div>
                    </div>
                </div>
                <div class="modal-footer" id="dFooterActions">
                    <button type="button" class="btn btn-dec js-modal-action" data-action="Declined"><i class="fa-solid fa-xmark"></i>Decline</button>
                    <button type="button" class="btn btn-ack js-modal-action" data-action="Acknowledged"><i class="fa-solid fa-check"></i>Acknowledge</button>
                </div>
            </div>
        </div>
    </div>

    <!-- ================= ACKNOWLEDGE / DECLINE MODAL ================= -->
    <div class="modal fade" id="pdhActionModal" tabindex="-1" aria-hidden="true">
        <div class="modal-dialog modal-dialog-centered">
            <div class="modal-content">
                <div class="modal-header">
                    <h5 class="modal-title" id="aTitle">Acknowledge donation</h5>
                    <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Close"></button>
                </div>
                <div class="modal-body">
                    <p id="aText" class="mb-3"></p>
                    <div class="pdh-confirm-sum">
                        <div class="r"><span>Reference</span><span id="aRef"></span></div>
                        <div class="r"><span>Donor</span><span id="aName"></span></div>
                        <div class="r"><span>Payment for</span><span id="aFor"></span></div>
                        <div class="r"><span>Amount</span><span>Rs. <span id="aAmount"></span></span></div>
                        <div class="r"><span>Payment date</span><span id="aPayDate"></span></div>
                    </div>

                    <div id="aVoucherBox" class="mb-3">
                        <label class="form-label fw-semibold" for="<%= ddlBankAccount.ClientID %>">Bank account (Debit) <span class="text-danger">*</span></label>
                        <asp:DropDownList ID="ddlBankAccount" runat="server" CssClass="form-select mb-2" />
                        <label class="form-label fw-semibold" for="<%= ddlRevenueAccount.ClientID %>">Revenue account (Credit) <span class="text-danger">*</span></label>
                        <asp:DropDownList ID="ddlRevenueAccount" runat="server" CssClass="form-select" />
                        <div id="aVoucherErr" class="text-danger small mt-1" style="display: none">Please choose both the bank account and the revenue account.</div>
                        <div id="aMapNote" class="form-text"></div>
                        <div class="form-text"><i class="fa-solid fa-file-invoice me-1"></i>A posted Receipt Voucher dated the payment date is created.</div>
                    </div>
                    <label class="form-label fw-semibold" for="<%= txtAdminRemarks.ClientID %>">
                        <span id="aRemarksLabel">Remarks</span>
                    </label>
                    <asp:TextBox ID="txtAdminRemarks" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="3" MaxLength="1000" />
                    <div id="aRemarksErr" class="text-danger small mt-1" style="display: none">Please give the reason for declining. It is sent to the donor.</div>
                    <div class="form-text"><i class="fa-regular fa-envelope me-1"></i>The donor will be emailed about this decision.</div>

                    <asp:HiddenField ID="hfDonationID" runat="server" />
                    <asp:HiddenField ID="hfAction" runat="server" />
                </div>
                <div class="modal-footer">
                    <button type="button" class="btn btn-outline-secondary" data-bs-dismiss="modal">Cancel</button>
                    <asp:Button ID="btnConfirmAction" runat="server" Text="Confirm" CssClass="btn btn-ack" OnClick="btnConfirmAction_Click" />
                </div>
            </div>
        </div>
    </div>

    <script>
document.addEventListener('DOMContentLoaded', function () {
    var form = document.forms[0];
    var detailEl = document.getElementById('pdhDetailModal');
    var actionEl = document.getElementById('pdhActionModal');

    // keep the modals inside the <form> (postback fields) but out of any transformed container
    form.appendChild(detailEl);
    form.appendChild(actionEl);

    var detailModal = bootstrap.Modal.getOrCreateInstance(detailEl);
    var actionModal = bootstrap.Modal.getOrCreateInstance(actionEl);

    var hfId = document.getElementById('<%= hfDonationID.ClientID %>');
        var hfAction = document.getElementById('<%= hfAction.ClientID %>');
        var remarks = document.getElementById('<%= txtAdminRemarks.ClientID %>');
        var confirmBtn = document.getElementById('<%= btnConfirmAction.ClientID %>');
        var remarksErr = document.getElementById('aRemarksErr');
        var paymentTypeAccounts = <%= PaymentTypeAccountsJson %>;
        var voucherBox = document.getElementById('aVoucherBox');
        var voucherErr = document.getElementById('aVoucherErr');
        var ddlBank = document.getElementById('<%= ddlBankAccount.ClientID %>');
        var ddlRevenue = document.getElementById('<%= ddlRevenueAccount.ClientID %>');
        var currentRow = null;

        function set(id, v) { document.getElementById(id).textContent = v && v.trim() ? v : '\u2014'; }

        /* ---------- details + receipt ---------- */
        function openDetails(row) {
            currentRow = row;
            var d = row.dataset;
            set('dRef', d.ref); set('dAmount', d.amount); set('dName', d.name); set('dFather', d.father);
            set('dEmail', d.email); set('dMobile', d.mobile); set('dAddress', d.address); set('dFor', d.for);
            set('dMethod', d.method); set('dPayDate', d.paydate); set('dSent', d.sent); set('dRemarks', d.remarks);
            set('dStatus', d.status); set('dVerifiedOn', d.verifiedon); set('dVerifiedBy', d.verifiedby);
            set('dAdminRemarks', d.adminremarks);

            var pending = d.pending === '1';
            document.querySelectorAll('#pdhDetailModal .js-processed').forEach(function (e) { e.style.display = pending ? 'none' : ''; });
            document.getElementById('dFooterActions').style.display = pending ? '' : 'none';

            var box = document.getElementById('dReceipt'), open = document.getElementById('dOpen'), dl = document.getElementById('dDownload');
            box.innerHTML = '';
            if (!d.receipt) {
                box.innerHTML = '<div class="pdh-empty"><i class="fa-regular fa-file"></i>No receipt attached.</div>';
                open.style.display = dl.style.display = 'none';
            } else {
                open.style.display = dl.style.display = '';
                open.href = d.receipt;
                dl.href = d.receipt + '&dl=1';
                if (d.receipttype === 'pdf') {
                    var f = document.createElement('iframe'); f.src = d.receipt; f.title = 'Receipt';
                    box.appendChild(f);
                } else {
                    var img = document.createElement('img'); img.src = d.receipt; img.alt = 'Receipt';
                    img.onerror = function () { box.innerHTML = '<div class="pdh-empty"><i class="fa-regular fa-file"></i>Receipt file could not be loaded.</div>'; };
                    box.appendChild(img);
                }
            }
            detailModal.show();
        }
        detailEl.addEventListener('hidden.bs.modal', function () { document.getElementById('dReceipt').innerHTML = ''; });

        /* ---------- acknowledge / decline ---------- */
        function openAction(row, action) {
            var d = row.dataset, dec = action === 'Declined';
            hfId.value = d.id;
            hfAction.value = action;
            remarks.value = '';
            remarksErr.style.display = 'none';
            remarks.classList.remove('is-invalid');

            document.getElementById('aTitle').textContent = dec ? 'Decline donation' : 'Acknowledge donation';
            document.getElementById('aText').textContent = dec
                ? 'Decline this donation if the payment could not be found in the bank account or the receipt is not valid.'
                : (d.method === 'Cash' ? 'Confirm that this cash has been received by the office.' : 'Confirm that this payment has been received in the KSVJ bank account.');
            document.getElementById('aRemarksLabel').innerHTML = dec ? 'Reason for declining <span class="text-danger">*</span>' : 'Remarks <span class="text-muted fw-normal">(optional)</span>';
            remarks.placeholder = dec ? 'e.g. Payment not found in the bank statement for this date.' : 'e.g. Matched with Meezan statement, 19-Nov.';
            set('aRef', d.ref); set('aName', d.name); set('aFor', d.for); set('aAmount', d.amount); set('aPayDate', d.paydate);

            // acknowledging posts a receipt voucher: show the two accounts and pre-select the revenue account by payment type
            voucherBox.style.display = dec ? 'none' : '';
            voucherErr.style.display = 'none';
            if (!dec) {
                // accounts come from Setup > Member > Payment Type Accounts (R Account = credit, Rv Account = debit)
                var map = null, note = document.getElementById('aMapNote');
                paymentTypeAccounts.forEach(function (m) { if (m.name.toLowerCase() === (d.for || '').trim().toLowerCase()) map = m; });

                function pick(sel, value) {
                    sel.selectedIndex = 0;
                    for (var i = 0; i < sel.options.length; i++) {
                        if (value && sel.options[i].value === value) { sel.selectedIndex = i; break; }
                    }
                }

                pick(ddlRevenue, map ? map.r : '');
                pick(ddlBank, map ? map.rv : '');
                if (d.method === 'Cash') {                       // cash goes to cash in hand, not the bank
                    ddlBank.selectedIndex = 0;
                    for (var i = 1; i < ddlBank.options.length; i++) {
                        if (ddlBank.options[i].value.indexOf('1306') === 0) { ddlBank.selectedIndex = i; break; }
                    }
                }

                note.className = 'form-text' + (map && map.r && map.rv ? '' : ' text-danger');
                note.textContent = map && map.r && map.rv
                    ? 'Accounts taken from Payment Type Accounts for "' + d.for + '".'
                    : '"' + d.for + '" has no accounts set in Setup > Member > Payment Type Accounts: choose them here.';
            }

            confirmBtn.value = dec ? 'Decline donation' : 'Acknowledge donation';
            confirmBtn.className = 'btn ' + (dec ? 'btn-danger' : 'btn-ack');

            actionModal.show();
            setTimeout(function () { remarks.focus(); }, 400);
        }

        document.addEventListener('click', function (e) {
            var b = e.target.closest('.js-view, .js-action, .js-modal-action');
            if (!b) return;
            if (b.classList.contains('js-modal-action')) {
                detailModal.hide();
                if (currentRow) openAction(currentRow, b.getAttribute('data-action'));
                return;
            }
            var row = b.closest('.pdh-row');
            if (!row) return;
            if (b.classList.contains('js-view')) openDetails(row);
            else openAction(row, b.getAttribute('data-action'));
        });

        // decline needs a reason; block double submit
        var submitting = false;
        confirmBtn.addEventListener('click', function (e) {
            if (hfAction.value === 'Declined' && !remarks.value.trim()) {
                e.preventDefault();
                remarksErr.style.display = '';
                remarks.classList.add('is-invalid');
                remarks.focus();
                return;
            }
            if (hfAction.value === 'Acknowledged' && (!ddlBank.value || !ddlRevenue.value)) {
                e.preventDefault();
                voucherErr.style.display = '';
                (!ddlBank.value ? ddlBank : ddlRevenue).focus();
                return;
            }
            if (submitting) { e.preventDefault(); return; }
            submitting = true;
            setTimeout(function () { confirmBtn.disabled = true; confirmBtn.value = 'Saving...'; }, 0);
        });
        remarks.addEventListener('input', function () { remarksErr.style.display = 'none'; remarks.classList.remove('is-invalid'); });
    });
    </script>
</asp:Content>
