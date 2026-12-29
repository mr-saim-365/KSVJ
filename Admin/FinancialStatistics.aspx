<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="FinancialStatistics.aspx.cs" Inherits="Admin_FinancialStatistics" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">

    <script src="../lib/chartjs/chart.umd.min.js"></script>


    <style>
        /* =====================================
   FINANCIAL SUMMARY
===================================== */

        .financial-summary {
            display: flex;
            align-items: center;
            gap: 50px;
            padding: 20px;
            background: #e9ecef;
            border-radius: 8px;
        }

        .financial-chart-section {
            width: 45%;
            display: flex;
            flex-direction: column;
            align-items: center;
        }

        .chart-wrapper {
            width: 200px;
            height: 200px;
        }

        .financial-summary-section {
            width: 55%;
        }

        .summary-buttons {
            display: flex;
            gap: 16px;
        }


        /* =====================================
   SUMMARY BUTTONS
===================================== */

        .pay-now {
            display: flex;
            align-items: center;
            justify-content: center;
            gap: 10px;
        }

            .pay-now:hover .pay-icon {
                background: white;
                border: none;
                color: #222222 !important;
            }

            .pay-now::before {
                background-color: #10b981 !important;
            }

        .summary-btn {
            position: relative;
            flex: 1;
            height: 52px;
            border: none;
            border-radius: 30px;
            background-color: transparent;
            font-weight: 600;
            box-shadow: 0 8px 18px rgba(0,0,0,.08);
            cursor: pointer;
            overflow: hidden;
            z-index: 1;
            transition: color 0.4s ease, transform 0.3s cubic-bezier(0.25, 1, 0.5, 1);
        }

            .summary-btn::before {
                content: "";
                position: absolute;
                top: 0;
                left: 0;
                width: 100%;
                height: 100%;
                background-color: #007bff;
                z-index: -1;
                transform: scaleX(0);
                transform-origin: left;
                transition: transform 0.4s ease;
            }

            .summary-btn:hover {
                color: #ffffff;
                transform: scale(1.03);
            }

                .summary-btn:hover::before {
                    transform: scaleX(1);
                }

        .pay-icon {
            width: 32px;
            height: 32px;
            border: 1px solid #333;
            border-radius: 50%;
            display: flex;
            align-items: center;
            justify-content: center;
        }


        /* =====================================
   FORM SECTIONS
===================================== */

        .form-section {
            border-radius: 0.75rem;
            border: 1px solid #eef0f2;
            padding: 1.25rem;
            margin-bottom: 1rem;
        }

            .form-section h6 {
                font-weight: 700;
                margin-bottom: 1rem;
                color: #344054;
            }

        .required-mark {
            color: #d33;
        }


        /* =====================================
   MEMBER CONTEXT
===================================== */

        .member-context .form-label {
            font-size: 0.8rem;
            color: #6c757d;
            margin-bottom: 4px;
        }

        .member-context .value {
            font-weight: 600;
        }

        .member-context-photo {
            width: 48px;
            height: 48px;
            border-radius: 50%;
            object-fit: cover;
            flex-shrink: 0;
        }


        /* =====================================
   FINANCIAL AMOUNTS
===================================== */

        .donation-amount {
            color: #dc3545 !important;
            font-weight: 500;
        }

        .received-amount {
            color: #198754 !important;
            font-weight: 500;
        }


        /* =====================================
   PAYMENT PAGE
===================================== */

        .payment-page {
            display: flex;
            justify-content: center;
            width: 100%;
        }

        .payment-card {
            display: flex;
            flex-direction: column;
            align-items: stretch;
            width: 100%;
            max-width: 1400px;
            background: #fff;
            border: 1px solid #e5e7eb;
            border-radius: 16px;
            padding: 20px;
            box-shadow: 0 10px 30px rgba(0, 0, 0, 0.06);
        }


        .payment-card-header {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            justify-content: space-between;
            gap: 10px;
            margin-bottom: 16px;
            color: #1d2939;
        }

            .payment-card-header h5 i {
                color: #3c8dbc;
            }

        /* =====================================
   PAYMENT TOP ROW
   MEMBER | BANK | PAYMENT FORM
===================================== */

        .payment-top-row {
            display: grid;
            grid-template-columns: 0.85fr 1.1fr 1.8fr;
            gap: 16px;
            align-items: stretch;
        }


        /* =====================================
   COMMON PAYMENT PANELS
===================================== */

        .payment-panel {
            min-width: 0;
            display: flex;
            flex-direction: column;
            padding: 16px 18px;
            border: 1px solid #e4e7ec;
            border-radius: 14px;
            background: #fff;
            box-shadow: 0 1px 2px rgba(16, 24, 40, 0.05);
        }

            .payment-panel h6 {
                font-weight: 700;
                font-size: 15px;
                color: #1d2939;
                margin-bottom: 16px;
                padding-bottom: 12px;
                border-bottom: 1px solid #eef0f2;
            }

                .payment-panel h6 i {
                    color: #3c8dbc;
                }

        /* Total dues sits at the bottom of the member panel as a summary strip */
        .member-info-item.member-dues {
            margin-top: auto;
            padding: 10px 12px;
            background: #f6f8fa;
            border-radius: 10px;
        }

            .member-info-item.member-dues .value {
                font-size: 15px;
            }

        .payment-history-panel {
            margin-top: 16px;
        }

        .payment-history-empty {
            padding: 14px;
            text-align: center;
            font-size: 13px;
            color: #98a2b3;
        }

        .payment-history-table {
            font-size: 13px;
        }

            .payment-history-table th {
                font-size: 12px;
                font-weight: 600;
                color: #667085;
                white-space: nowrap;
                border-bottom: 1px solid #e4e7ec;
            }

            .payment-history-table td {
                vertical-align: middle;
                color: #344054;
            }

            .payment-history-table a {
                text-decoration: none;
            }

            .payment-history-table .payment-status-badge {
                white-space: nowrap;
            }

        .advance-amount {
            margin-top: 4px;
            font-size: 13px;
            font-weight: 600;
            color: #175cd3;
        }

        .bank-copy-row {
            display: flex;
            align-items: center;
            gap: 8px;
        }

            .bank-copy-row strong {
                font-variant-numeric: tabular-nums;
                letter-spacing: 0.2px;
            }

        .bank-copy-btn {
            flex: 0 0 auto;
            width: 26px;
            height: 26px;
            padding: 0;
            border: 1px solid #e4e7ec;
            border-radius: 6px;
            background: #fff;
            color: #667085;
            font-size: 12px;
            cursor: pointer;
            transition: all 0.15s ease;
        }

            .bank-copy-btn:hover {
                border-color: #3c8dbc;
                color: #3c8dbc;
            }

            .bank-copy-btn.copied {
                border-color: #12b76a;
                color: #12b76a;
            }


        /* =====================================
   MEMBER INFORMATION PANEL
===================================== */

        .member-info-item {
            margin-bottom: 15px;
        }

            .member-info-item:last-child {
                margin-bottom: 0;
            }

            .member-info-item .form-label {
                font-size: 12px;
                color: #6c757d;
                margin-bottom: 4px;
            }

            .member-info-item .value {
                font-weight: 600;
                font-size: 14px;
                color: #344054;
                overflow-wrap: anywhere;
            }


        /* =====================================
   BANK DETAILS PANEL
===================================== */

        .bank-info-item {
            display: flex;
            flex-direction: column;
            gap: 5px;
            margin-bottom: 15px;
            overflow-wrap: anywhere;
        }

            .bank-info-item span {
                font-size: 12px;
                color: #6c757d;
            }

            .bank-info-item strong {
                font-size: 13px;
                color: #344054;
                font-weight: 600;
                line-height: 1.5;
            }

            .bank-info-item:last-child {
                margin-bottom: 0;
            }


        /* =====================================
   PAYMENT FORM PANEL
===================================== */

        .receipt-panel {
            width: 100%;
        }

            .receipt-panel .form-label {
                font-size: 13px;
                font-weight: 500;
                color: #475467;
                margin-bottom: 6px;
            }

            .receipt-panel .form-control[readonly] {
                background: #f6f8fa;
                color: #475467;
                cursor: default;
            }

        .amount-field {
            position: relative;
        }

            .amount-field .amount-prefix {
                position: absolute;
                left: 10px;
                top: 50%;
                transform: translateY(-50%);
                font-size: 13px;
                color: #667085;
                pointer-events: none;
            }

            .amount-field .form-control {
                padding-left: 36px;
                font-weight: 600;
            }

        /* =====================================
   PAYMENT BALANCE
===================================== */

        .payment-balance {
            display: flex;
            gap: 10px;
            align-items: center;
            padding: 8px;
            background: #f5f6f8;
            border-radius: 10px;
        }

            .payment-balance span {
                font-size: 16px;
            }

            .payment-balance strong {
                font-size: 20px;
            }


        /* =====================================
   SCREENSHOT UPLOAD SECTION
===================================== */

        /* Attach button on the left, the attached receipt on the right */
        .receipt-dropzone {
            display: flex;
            align-items: stretch;
            gap: 14px;
            padding: 12px;
            border: 1px dashed #cfd4dc;
            border-radius: 12px;
            background: #fafbfc;
        }

        .receipt-hint {
            display: block;
            margin-top: 6px;
            font-size: 12px;
            color: #98a2b3;
        }

        .custom-file-wrapper {
            display: flex;
            flex: 0 0 auto;
            flex-direction: column;
            align-items: flex-start;
            justify-content: center;
            gap: 6px;
            max-width: 45%;
            position: relative;
        }

            .custom-file-wrapper input[type="file"] {
                position: absolute;
                left: 0;
                top: 0;
                opacity: 0;
                width: 100%;
                height: 100%;
                cursor: pointer;
            }

        .btn-choose-file {
            background-color: #3c8dbc;
            color: #ffffff;
            padding: 8px 16px;
            border-radius: 8px;
            font-size: 13px;
            font-weight: 600;
            cursor: pointer;
            transition: background 0.2s ease;
            margin-bottom: 0;
            white-space: nowrap;
        }

            .btn-choose-file:hover {
                background-color: #172554;
            }

        .file-name-text {
            font-size: 12px;
            color: #6c757d;
            overflow-wrap: anywhere;
        }

        .image-preview-container {
            margin-top: 20px;
            padding: 15px;
            border: 1px dashed #cfd4dc;
            border-radius: 10px;
            text-align: center;
            background: #f8f9fa;
        }

        .payment-submit-row {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            justify-content: space-between;
            gap: 10px;
            margin-top: 14px;
            padding-top: 14px;
            border-top: 1px solid #eef0f2;
        }

        .payment-actions {
            display: flex;
            flex-wrap: wrap;
            gap: 8px;
        }

            .payment-submit-row .btn {
                padding: 8px 20px;
                font-weight: 600;
                border-radius: 8px;
            }

        .payment-status-msg {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            gap: 8px;
            font-size: 13px;
        }

        .payment-status-label {
            font-weight: 600;
            color: #475467;
        }

        .payment-status-hint {
            display: none;
        }

        .payment-reference {
            font-weight: 600;
            color: #344054;
        }

        .payment-status-badge {
            padding: 4px 12px;
            border-radius: 50px;
            font-weight: 600;
            font-size: 12px;
        }

            .payment-status-badge.status-draft {
                background: #eef0f2;
                color: #475467;
            }

            .payment-status-badge.status-review {
                background: #fff4d6;
                color: #8a5a00;
            }

            .payment-status-badge.status-acknowledged {
                background: #d9f2e3;
                color: #146c43;
            }

            .payment-status-badge.status-declined {
                background: #fde4e1;
                color: #b42318;
            }

        .payment-voucher-note {
            margin-top: 4px;
            font-size: 12px;
            color: #146c43;
            white-space: nowrap;
        }

        .payment-decline-reason {
            margin-top: 4px;
            max-width: 260px;
            font-size: 12px;
            color: #b42318;
            white-space: normal;
        }

        .receipt-upload .image-preview-container {
            flex: 1 1 auto;
            min-width: 0;
            margin-top: 0;
            padding: 8px;
            min-height: 72px;
            display: flex;
            align-items: center;
            justify-content: center;
            border: 0;
            border-left: 1px solid #e4e7ec;
            border-radius: 0;
            background: transparent;
        }

        .receipt-placeholder {
            display: flex;
            flex-direction: column;
            align-items: center;
            gap: 4px;
            color: #98a2b3;
            font-size: 12px;
            text-align: center;
        }

            .receipt-placeholder i {
                font-size: 20px;
            }

        .receipt-pdf {
            font-size: 14px;
        }

            .receipt-pdf i {
                color: #d92d20;
                font-size: 28px;
                vertical-align: middle;
                margin-right: 8px;
            }

        .receipt-upload .image-preview {
            max-height: 120px;
        }

        .image-preview {
            max-width: 100%;
            max-height: 220px;
            border-radius: 8px;
            object-fit: contain;
        }


        /* =====================================
   RESPONSIVE DESIGN
===================================== */

        @media (max-width: 1100px) {

            .payment-top-row {
                grid-template-columns: 1fr 1fr;
            }

            .receipt-panel {
                grid-column: 1 / -1;
            }
        }

        @media (max-width: 768px) {

            /* Financial Summary */

            .financial-summary {
                flex-direction: column;
                gap: 30px;
            }

            .financial-chart-section,
            .financial-summary-section {
                width: 100%;
            }

            .summary-buttons {
                flex-direction: column;
            }


            /* Payment Page */

            .payment-card {
                padding: 12px;
            }

            .payment-top-row {
                grid-template-columns: 1fr;
            }

            .receipt-panel {
                grid-column: auto;
            }

            .payment-panel {
                padding: 15px;
            }

            .receipt-dropzone {
                flex-direction: column;
            }

            .receipt-upload .image-preview-container {
                border-left: 0;
                border-top: 1px solid #e4e7ec;
            }

            .bank-info-item {
                margin-bottom: 15px;
            }

            .custom-file-wrapper {
                max-width: 100%;
            }
        }
    </style>



</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

    <div class="container-fluid py-3">

        <div id="financialStatisticsSection" runat="server">

            <div class="d-flex justify-content-between align-items-center mb-3">
                <div>
                    <h4 class="mb-0">Financial Statistics</h4>
                    <small class="text-muted">Monthly fee contributions and other donations of this member
                    </small>
                </div>

                <asp:LinkButton ID="btnBack"
                    runat="server"
                    CssClass="btn btn-outline-secondary"
                    OnClick="btnBack_Click"
                    CausesValidation="false">

                <i class="fa-solid fa-arrow-left me-1"></i>
                Back

                </asp:LinkButton>
            </div>

            <div class="card p-2 mt-2 mb-2 member-context">
                <div class="row g-3">
                    <div class="col-md-3">
                        <div class="form-label">Membership #</div>
                        <div class="value">
                            <asp:Literal ID="litMembershipNo" runat="server" />
                        </div>
                    </div>
                    <div class="col-md-3">
                        <div class="form-label">Name</div>
                        <div class="value">
                            <asp:Literal ID="litMemberName" runat="server" />
                        </div>
                    </div>

                </div>
            </div>


            <div class="card">
                <div class="card-body">

                    <asp:UpdatePanel ID="upContent" runat="server">

                        <ContentTemplate>


                            <div class="financial-summary">

                                <div class="financial-chart-section">

                                    <div class="chart-wrapper">
                                        <canvas id="paymentChart"></canvas>
                                    </div>

                                    <div class="text-center mt-2">

                                        <div class="text-muted small">
                                            Paid this year
                                       
                                        </div>

                                        <div id="paidPercentage"
                                            class="fw-bold fs-3">
                                            0%
                                       
                                        </div>

                                        <div id="paymentText"
                                            class="text-muted small">
                                            Received 0 of 0
                                       
                                        </div>

                                    </div>

                                </div>

                                <div class="financial-summary-section">

                                    <h5 class="mb-3">Summary
                                    </h5>


                                    <div id="paymentStatus"
                                        class="alert alert-success mb-3 text-center">

                                        <i class="fa-solid fa-square-check me-1"></i>

                                        <span id="paymentStatusText">Your Dues are all cleared
                                        </span>

                                    </div>


                                    <div class="summary-buttons">

                                        <button type="button"
                                            class="summary-btn pay-now"
                                            onclick="openPayNow();">

                                            <span>Online Pay</span>

                                            <span class="pay-icon">
                                                <i class="fa-solid fa-arrow-up-right-from-square"></i>
                                            </span>

                                        </button>


                                        <button type="button"
                                            id="btnToggleDonation"
                                            class="summary-btn">

                                            <span id="toggleDonationText" style="font-weight: bold">Show Monthly Donation
                                            </span>

                                        </button>

                                        <button type="button"
                                            id="btnToggleOtherContribution"
                                            class="summary-btn w-100">
                                            <span id="toggleOtherContributionText">Show Other Contributions
                                            </span>
                                        </button>

                                    </div>

                                </div>

                            </div>

                            <div id="monthlyDonationSection"
                                style="display: none;">

                                <h6 class="mb-2 mt-4">Monthly Donation
                                </h6>

                                <div class="table-responsive mb-3">

                                    <asp:GridView ID="gvPaymentHistory"
                                        runat="server"
                                        CssClass="table table-hover align-middle dt-grid"
                                        AutoGenerateColumns="false"
                                        DataKeyNames="MemberFeeID"
                                        ShowHeaderWhenEmpty="True"
                                        EmptyDataText="No fee contributions found."
                                        GridLines="None"
                                        OnRowDataBound="gvPaymentHistory_RowDataBound">

                                        <Columns>

                                            <asp:BoundField
                                                DataField="memberFeeID"
                                                HeaderText="Trans ID" />

                                            <asp:BoundField
                                                DataField="TransDate"
                                                HeaderText="Date"
                                                DataFormatString="{0:dd-MMM-yyyy}" />

                                            <asp:BoundField
                                                DataField="MonthName"
                                                HeaderText="Month Name" />

                                            <asp:BoundField
                                                DataField="Debit"
                                                HeaderText="Monthly Donation"
                                                DataFormatString="{0:n2}" />

                                            <asp:BoundField
                                                DataField="Credit"
                                                HeaderText="Received"
                                                DataFormatString="{0:n2}" />

                                            <asp:BoundField
                                                DataField="Balance"
                                                HeaderText="Balance"
                                                DataFormatString="{0:n2}" />

                                            <asp:BoundField
                                                DataField="VoucherID"
                                                HeaderText="Payment ID" />


                                            <asp:TemplateField HeaderText="PDF">
                                                <ItemTemplate>
                                                    <asp:LinkButton
                                                        ID="btnDownloadPaymentPdf"
                                                        runat="server"
                                                        CssClass="btn btn-sm btn-outline-danger"
                                                        CommandArgument='<%# Eval("MemberFeeID") %>'
                                                        OnClick="btnDownloadPaymentPdf_Click"
                                                        CausesValidation="false"
                                                        Visible="false">
            <i class="fa-solid fa-file-pdf"></i>
                                                    </asp:LinkButton>
                                                </ItemTemplate>
                                            </asp:TemplateField>

                                        </Columns>

                                    </asp:GridView>

                                </div>

                            </div>

                            <div id="otherContributionSection" style="display: none;">
                                <h6 class="mb-2">Other Contributions
                                </h6>

                                <div class="table-responsive mb-3">

                                    <asp:GridView ID="gvDonation"
                                        runat="server"
                                        CssClass="table table-hover align-middle dt-grid"
                                        AutoGenerateColumns="false"
                                        DataKeyNames="MemberFeeID"
                                        ShowHeaderWhenEmpty="True"
                                        EmptyDataText="No other contributions found."
                                        OnRowDataBound="gvDonation_RowDataBound"
                                        GridLines="None">

                                        <Columns>

                                            <asp:BoundField
                                                DataField="TransTypeName"
                                                HeaderText="Nature" />

                                            <asp:BoundField
                                                DataField="TransDate"
                                                HeaderText="Date"
                                                DataFormatString="{0:dd-MMM-yyyy}" />

                                            <asp:BoundField
                                                DataField="Credit"
                                                HeaderText="Amount"
                                                DataFormatString="{0:n2}" />

                                            <asp:BoundField
                                                DataField="VoucherID"
                                                HeaderText="Voucher" />

                                            <asp:TemplateField HeaderText="PDF">
                                                <ItemTemplate>
                                                    <asp:LinkButton
                                                        ID="btnDownloadDonationPdf"
                                                        runat="server"
                                                        CssClass="btn btn-sm btn-outline-danger"
                                                        CommandArgument='<%# Eval("VoucherID") %>'
                                                        OnClick="btnDownloadDonationPdf_Click"
                                                        CausesValidation="false"
                                                        Visible="false">
            <i class="fa-solid fa-file-pdf"></i>
                                                    </asp:LinkButton>
                                                </ItemTemplate>
                                            </asp:TemplateField>

                                        </Columns>


                                    </asp:GridView>

                                </div>
                            </div>



                        </ContentTemplate>

                    </asp:UpdatePanel>

                </div>
            </div>
        </div>



        <div id="payNowSection"
            runat="server"
            class="payment-page"
            visible="false">

            <div class="payment-card">

                <div class="payment-card-header">

                    <h5 class="mb-0 fw-bold">
                        <i class="fa-solid fa-money-bill-transfer me-2"></i>
                        Online Payment
                    </h5>

                    <a class="btn btn-outline-secondary"
                        href='<%= ResolveUrl("~/Admin/Dashboard.aspx") %>'>
                        <i class="fa-solid fa-arrow-left me-1"></i>
                        Back to Dashboard
                    </a>

                </div>

                <!-- TOP ROW: THREE SECTIONS -->

                <div class="payment-top-row">

                    <!-- 1. MEMBER INFORMATION -->

                    <div class="payment-panel member-panel">

                        <h6>
                            <i class="fa-solid fa-user me-2"></i>
                            Member Information
                </h6>

                        <div class="member-info-item">
                            <div class="form-label">Membership #</div>
                            <div class="value" id="slipMembershipNo">
                                <asp:Literal ID="litMembershipNo1" runat="server" />
                            </div>
                        </div>

                        <div class="member-info-item">
                            <div class="value d-flex align-items-center gap-2">

                                <asp:Image ID="imgMember"
                                    runat="server"
                                    CssClass="member-context-photo"
                                    AlternateText="Member Photo" />

                                <div>
                                    <div class="form-label">Name</div>
                                    <span id="slipMemberName"><asp:Literal ID="litMemberName1" runat="server" /></span>
                                </div>

                            </div>
                        </div>

                        <div class="member-info-item">
                            <div class="form-label">Father Name</div>
                            <div class="value" id="slipFatherName">
                                <asp:Literal ID="litFatherName" runat="server" />
                            </div>
                        </div>

                        <div class="member-info-item">
                            <div class="form-label">Family</div>
                            <div class="value" id="slipFamilyName">
                                <asp:Literal ID="litFamilyName" runat="server" />
                            </div>
                        </div>

                        <div class="member-info-item member-dues">
                            <div class="form-label">Total Dues</div>
                            <div class="value">
                                <asp:Literal ID="litTotalDues" runat="server" />
                            </div>
                        </div>

                    </div>


                    <!-- 2. BANK DETAILS -->

                    <div class="payment-panel bank-panel">

                        <h6>
                            <i class="fa-solid fa-building-columns me-2"></i>
                            Bank Account Details
                </h6>

                        <div class="bank-info-item">
                            <span>Account Title</span>
                            <strong>Kathiawar Sunni Vohra Jamat (General Fund)
                    </strong>
                        </div>

                        <div class="bank-info-item">
                            <span>A/C No.</span>
                            <div class="bank-copy-row">
                                <strong>0122-0100004301</strong>
                                <button type="button"
                                    class="bank-copy-btn"
                                    title="Copy account number"
                                    onclick="copyBankValue(this, '0122-0100004301');">
                                    <i class="fa-regular fa-copy"></i>
                                </button>
                            </div>
                        </div>

                        <div class="bank-info-item">
                            <span>IBAN</span>
                            <div class="bank-copy-row">
                                <strong>PK78MEZN0001220100004301</strong>
                                <button type="button"
                                    class="bank-copy-btn"
                                    title="Copy IBAN"
                                    onclick="copyBankValue(this, 'PK78MEZN0001220100004301');">
                                    <i class="fa-regular fa-copy"></i>
                                </button>
                            </div>
                        </div>

                        <div class="bank-info-item">
                            <span>Bank</span>
                            <strong>Meezan Bank Ltd.</strong>
                        </div>

                        <div class="bank-info-item">
                            <span>Branch</span>
                            <strong>Dhoraji Branch, Karachi</strong>
                        </div>

                    </div>


                    <!-- 3. PAYMENT FORM -->

                    <div id="ReceiptForm"
                        runat="server"
                        class="payment-panel receipt-panel">

                        <h6>
                            <i class="fa-solid fa-receipt me-2"></i>
                            Payment Details
                </h6>

                        <asp:HiddenField ID="hdnFeeId" runat="server" />
                        <asp:HiddenField ID="hdnFormToken" runat="server" />

                        <div class="row g-3">

                            <div class="col-md-4">
                                <label class="form-label">
                                    Payment Date <span class="required-mark">*</span>
                                </label>

                                <asp:TextBox ID="txtReceiptDate"
                                    runat="server"
                                    CssClass="form-control TextBox calendar"
                                    placeholder="dd-mm-yyyy" />
                            </div>

                            <div class="col-md-4">
                                <label class="form-label">
                                    Payment Method <span class="required-mark">*</span>
                                </label>

                                <asp:TextBox ID="txtPaymentMethod"
                                    runat="server"
                                    CssClass="form-control TextBox"
                                    ReadOnly="true"
                                    Text="Online" />
                            </div>

                            <div class="col-md-4">
                                <label class="form-label">
                                    Amount Paid <span class="required-mark">*</span>
                                </label>

                                <div class="amount-field">
                                    <span class="amount-prefix">Rs.</span>
                                    <asp:TextBox ID="txtCredit"
                                        runat="server"
                                        CssClass="form-control num-input TextBox"
                                        placeholder="0" />
                                </div>
                            </div>

                            <div class="col-md-6">
                                <label class="form-label">
                                    Payment For <span class="required-mark">*</span>
                                </label>

                                <asp:DropDownList ID="ddlPaymentFor"
                                    runat="server"
                                    CssClass="form-select chzn-select" />
                            </div>

                            <div class="col-md-6">
                                <label class="form-label">
                                    Payment Remarks
                                </label>

                                <asp:TextBox ID="txtNarration"
                                    runat="server"
                                    CssClass="form-control TextBox"
                                    placeholder="Additional information (optional)" />
                            </div>

                            <!-- RECEIPT UPLOAD -->

                            <div class="col-12 receipt-upload">

                                <label class="form-label">
                                    Payment Receipt <span class="required-mark">*</span>
                                </label>

                                <div class="receipt-dropzone">

                                    <div class="custom-file-wrapper">

                                        <label for="<%= fuTransactionScreenshot.ClientID %>"
                                            class="btn-choose-file">
                                            <i class="fa-solid fa-paperclip me-1"></i>
                                            Attach Payment Receipt
                                        </label>

                                        <span id="fileNameDisplay"
                                            class="file-name-text">No file chosen</span>

                                        <asp:FileUpload ID="fuTransactionScreenshot"
                                            runat="server"
                                            accept=".jpg,.jpeg,.png,.gif,.pdf"
                                            onchange="previewTransactionImage(this);" />

                                    </div>

                                    <div id="imagePreviewContainer"
                                        class="image-preview-container">

                                        <div id="receiptPlaceholder"
                                            class="receipt-placeholder">
                                            <i class="fa-regular fa-image"></i>
                                            <span>Attached receipt will show here</span>
                                        </div>

                                        <img id="imagePreview"
                                            src=""
                                            alt="Payment receipt"
                                            class="image-preview"
                                            style="display: none;" />

                                        <div id="pdfPreview"
                                            class="receipt-pdf"
                                            style="display: none;">
                                            <i class="fa-solid fa-file-pdf"></i>
                                            <a id="pdfPreviewLink"
                                                href="#"
                                                target="_blank"
                                                rel="noopener"></a>
                                        </div>

                                    </div>

                                </div>

                                <small class="receipt-hint">
                                    Bank transaction receipt or payment confirmation.
                                    JPG, PNG, GIF or PDF, up to 5 MB.
                                </small>

                                <div id="uploadError"
                                    class="text-danger small mt-2">
                                </div>

                                <div class="payment-submit-row">

                                    <div class="payment-status-msg">
                                        <span class="payment-status-label">Status:</span>
                                        <asp:Label ID="lblPaymentStatus"
                                            runat="server"
                                            CssClass="payment-status-badge status-draft"
                                            Text="Draft" />
                                        <span id="paymentReference"
                                            class="payment-reference"
                                            style="display: none;"></span>
                                        <asp:Label ID="lblPaymentStatusHint"
                                            runat="server"
                                            CssClass="payment-status-hint"
                                            Text="Not submitted yet." />
                                    </div>

                                    <div class="payment-actions">

                                        <button type="button"
                                            id="btnPrintSlip"
                                            class="btn btn-outline-secondary"
                                            disabled="disabled"
                                            onclick="printPaymentSlip();">
                                            <i class="fa-solid fa-print me-1"></i>
                                            Print
                                        </button>

                                        <a id="btnNewPayment"
                                            class="btn btn-outline-primary"
                                            style="display: none;"
                                            href="FinancialStatistics.aspx?pay=1">
                                            <i class="fa-solid fa-plus me-1"></i>
                                            New Payment
                                        </a>

                                        <%-- UseSubmitBehavior=false posts back through __doPostBack,
                                             so the button can be disabled on click without losing the click.
                                             It must NOT be Enabled="false" here: ASP.NET leaves the postback
                                             script off a server-disabled button, so the click would do nothing.
                                             It is disabled in the browser instead until a receipt is attached. --%>
                                        <asp:Button ID="btnUploadScreenshot"
                                            runat="server"
                                            Text="Send to Office"
                                            CssClass="btn btn-primary"
                                            UseSubmitBehavior="false"
                                            OnClientClick="if (!sendToOffice(this)) return false;"
                                            OnClick="btnUploadScreenshot_Click" />

                                    </div>
                                </div>

                            </div>

                        </div>

                    </div>

                </div>


                <!-- PAYMENT HISTORY: every payment the member has sent to the office -->

                <div class="payment-panel payment-history-panel">

                    <h6>
                        <i class="fa-solid fa-clock-rotate-left me-2"></i>
                        My Payment History
                    </h6>

                    <asp:Panel ID="pnlNoPaymentHistory"
                        runat="server"
                        CssClass="payment-history-empty">
                        No payments sent to the office yet.
                    </asp:Panel>

                    <asp:Repeater ID="rptPaymentHistory" runat="server">

                        <HeaderTemplate>
                            <div class="table-responsive">
                                <table class="table payment-history-table mb-0">
                                    <thead>
                                        <tr>
                                            <th>Reference #</th>
                                            <th>Sent On</th>
                                            <th>Payment Date</th>
                                            <th>Payment For</th>
                                            <th class="text-end">Amount</th>
                                            <th>Receipt</th>
                                            <th>Status</th>
                                            <th class="text-end">Print</th>
                                        </tr>
                                    </thead>
                                    <tbody>
                        </HeaderTemplate>

                        <ItemTemplate>
                            <tr>
                                <td class="fw-semibold"><%# Eval("PaymentID") %></td>
                                <td><%# Eval("SubmittedOn", "{0:dd-MMM-yyyy hh:mm tt}") %></td>
                                <td><%# Eval("PaymentDate", "{0:dd-MM-yyyy}") %></td>
                                <td><%# Server.HtmlEncode(Eval("PaymentForName").ToString()) %></td>
                                <td class="text-end">Rs. <%# Eval("AmountPaid", "{0:N2}") %></td>
                                <td>
                                    <a href='<%# ResolveUrl("~/Uploads/" + Eval("ReceiptFile")) %>'
                                        target="_blank"
                                        rel="noopener">
                                        <i class='<%# Eval("ReceiptFile").ToString().ToLower().EndsWith(".pdf") ? "fa-solid fa-file-pdf" : "fa-regular fa-image" %> me-1'></i>View
                                    </a>
                                </td>
                                <td>
                                    <span class='payment-status-badge <%# Eval("Status").ToString() == "Acknowledged" ? "status-acknowledged" : Eval("Status").ToString() == "Declined" ? "status-declined" : "status-review" %>'>
                                        <%# Eval("StatusText") %>
                                    </span>
                                    <%# Eval("Status").ToString() == "Declined"
                                        ? "<div class='payment-decline-reason'>Reason: " + HttpUtility.HtmlEncode(Eval("DeclineReason").ToString()) + "</div>"
                                        : "" %>
                                    <%# Eval("Status").ToString() == "Acknowledged"
                                        ? "<div class='payment-voucher-note'>Receipt voucher # " + HttpUtility.HtmlEncode(Eval("VoucherID").ToString()) + (Eval("AcknowledgedOn") == DBNull.Value ? "" : " &middot; " + Convert.ToDateTime(Eval("AcknowledgedOn")).ToString("dd-MMM-yyyy")) + "</div>"
                                        : "" %>
                                </td>
                                <td class="text-end">
                                    <button type="button"
                                        class="btn btn-sm btn-outline-secondary"
                                        title="Print slip"
                                        data-reference='<%# Eval("PaymentID") %>'
                                        data-status='<%# Eval("StatusText") %>'
                                        data-voucher='<%# Eval("VoucherID") %>'
                                        data-payment-date='<%# Eval("PaymentDate", "{0:dd-MM-yyyy}") %>'
                                        data-payment-for='<%# HttpUtility.HtmlAttributeEncode(Eval("PaymentForName").ToString()) %>'
                                        data-payment-method='<%# HttpUtility.HtmlAttributeEncode(Eval("PaymentMethod").ToString()) %>'
                                        data-amount='Rs. <%# Eval("AmountPaid", "{0:N2}") %>'
                                        data-remarks='<%# HttpUtility.HtmlAttributeEncode(Eval("Remarks").ToString()) %>'
                                        data-receipt='<%# ResolveUrl("~/Uploads/" + Eval("ReceiptFile")) %>'
                                        onclick="printHistorySlip(this);">
                                        <i class="fa-solid fa-print"></i>
                                    </button>
                                </td>
                            </tr>
                        </ItemTemplate>

                        <FooterTemplate>
                                    </tbody>
                                </table>
                            </div>
                        </FooterTemplate>

                    </asp:Repeater>

                </div>

            </div>

        </div>


    </div>


    <script>

        function toggleMonthlyDonation() {
            var section = document.getElementById("monthlyDonationSection");
            var text = document.getElementById("toggleDonationText");

            if (section.style.display === "none" || section.style.display === "") {
                section.style.display = "block";
                text.innerText = "Hide Monthly Donation";
            } else {
                section.style.display = "none";
                text.innerText = "Show Monthly Donation";
            }
        }


        function toggleOtherContribution() {
            var section = document.getElementById("otherContributionSection");
            var text = document.getElementById("toggleOtherContributionText");

            if (section.style.display === "none" || section.style.display === "") {
                section.style.display = "block";
                text.innerText = "Hide Other Contributions";
            } else {
                section.style.display = "none";
                text.innerText = "Show Other Contributions";
            }
        }


        document.addEventListener("DOMContentLoaded", function () {

            var donationBtn = document.getElementById("btnToggleDonation");

            if (donationBtn) {
                donationBtn.addEventListener("click", toggleMonthlyDonation);
            }


            var otherContributionBtn =
                document.getElementById("btnToggleOtherContribution");

            if (otherContributionBtn) {
                otherContributionBtn.addEventListener(
                    "click",
                    toggleOtherContribution
                );
            }


            // Send to Office stays off until a receipt is attached
            var sendButton =
                document.getElementById("<%= btnUploadScreenshot.ClientID %>");

            if (sendButton && !window.receiptForPrint) {
                sendButton.disabled = true;
            }

        });

        // Payment date cannot be after today: later days are greyed out in the
        // calendar. On window load so the master page has created the calendar.
        window.addEventListener("load", function () {

            var paymentDate = $("#<%= txtReceiptDate.ClientID %>");

            if (paymentDate.length && paymentDate.hasClass("hasDatepicker")) {
                paymentDate.datepicker("option", "maxDate", 0);
            }
        });

        // dd-mm-yyyy -> Date, or null when it is not a real date
        function parsePaymentDate(text) {

            var parts = /^(\d{1,2})-(\d{1,2})-(\d{4})$/.exec(text);

            if (!parts) {
                return null;
            }

            var date = new Date(+parts[3], +parts[2] - 1, +parts[1]);

            return date.getDate() === +parts[1] && date.getMonth() === +parts[2] - 1
                ? date
                : null;
        }

        function openPayNow() {

            // No amount in the address: the Pay Now page works the dues out itself
            window.location.href = 'FinancialStatistics.aspx?pay=1';
        }

        function copyBankValue(button, value) {

            if (!navigator.clipboard) {
                return;
            }

            navigator.clipboard.writeText(value).then(function () {

                var icon = button.querySelector("i");

                icon.className = "fa-solid fa-check";
                button.classList.add("copied");

                setTimeout(function () {
                    icon.className = "fa-regular fa-copy";
                    button.classList.remove("copied");
                }, 1500);
            });
        }

        // =====================================
        // SEND TO OFFICE
        // =====================================

        // Checks the required fields, then shows the waiting text on the
        // button while the form is posted. Returns false to cancel the post.
        function sendToOffice(button) {

            var date = document.getElementById("<%= txtReceiptDate.ClientID %>").value.trim();
            var paymentFor = document.getElementById("<%= ddlPaymentFor.ClientID %>").selectedIndex > 0;
            var amount = parseFloat(
                document.getElementById("<%= txtCredit.ClientID %>").value.replace(/,/g, "")
            );

            var message = "";

            var parsedDate = parsePaymentDate(date);

            if (!date) {
                message = "Please enter the payment date.";
            } else if (!parsedDate) {
                message = "Please enter the payment date as dd-mm-yyyy.";
            } else if (parsedDate > new Date()) {
                message = "Payment date cannot be after today.";
            } else if (!paymentFor) {
                message = "Please select what the payment is for.";
            } else if (!(amount > 0)) {
                message = "Please enter the amount paid.";
            }

            if (message) {
                toastr.error(message);
                return false;
            }

            button.value = "Waiting for Acknowledgement";
            button.disabled = true;

            return true;
        }


        // =====================================
        // PRINT SLIP
        // =====================================

        // The receipt the print slip will carry: { isPdf, src, name } or null.
        function setReceiptForPrint(receipt) {

            window.receiptForPrint = receipt;

            document.getElementById("btnPrintSlip").disabled = !receipt;
        }

        // Called by the server after a successful submit: the file input is
        // empty again after the postback, so the receipt is shown from its
        // saved copy and stays printable.
        function showSavedReceipt(url, name, isPdf, referenceNo) {

            // PaymentID of the saved row: shown beside the status and
            // printed on the slip
            window.paymentReferenceNo = referenceNo || "";

            if (window.paymentReferenceNo) {

                var reference = document.getElementById("paymentReference");

                reference.innerText = "Reference # " + window.paymentReferenceNo;
                reference.style.display = "";
            }

            document.getElementById("receiptPlaceholder").style.display = "none";
            document.getElementById("fileNameDisplay").innerText = name;

            if (isPdf) {

                var pdfLink = document.getElementById("pdfPreviewLink");

                pdfLink.href = url;
                pdfLink.innerText = name;

                document.getElementById("pdfPreview").style.display = "";

            } else {

                var preview = document.getElementById("imagePreview");

                preview.src = url;
                preview.style.display = "";
            }

            setReceiptForPrint({ isPdf: isPdf, src: url, name: name });

            // This payment is sent; offer a clean form for the next one
            document.getElementById("btnNewPayment").style.display = "";
        }

        function slipEscape(text) {

            var div = document.createElement("div");

            div.innerText = text == null ? "" : String(text);

            return div.innerHTML;
        }

        function slipText(id) {

            var element = document.getElementById(id);

            return element ? element.innerText.trim() : "";
        }

        function loadPdfJs() {

            if (window.pdfjsLib) {
                return Promise.resolve();
            }

            var base = "https://cdnjs.cloudflare.com/ajax/libs/pdf.js/3.11.174/";

            return new Promise(function (resolve, reject) {

                var script = document.createElement("script");

                script.src = base + "pdf.min.js";

                script.onload = function () {
                    window.pdfjsLib.GlobalWorkerOptions.workerSrc =
                        base + "pdf.worker.min.js";
                    resolve();
                };

                script.onerror = reject;

                document.head.appendChild(script);
            });
        }

        // Turns every page of the PDF receipt into an image so it prints
        // inside the slip like an image receipt does.
        function pdfToImages(url) {

            return loadPdfJs()
                .then(function () {
                    return window.pdfjsLib.getDocument(url).promise;
                })
                .then(function (pdf) {

                    var pages = [];

                    for (var i = 1; i <= pdf.numPages; i++) {
                        pages.push(i);
                    }

                    return pages.reduce(function (chain, pageNumber) {

                        return chain.then(function (images) {

                            return pdf.getPage(pageNumber).then(function (page) {

                                var viewport = page.getViewport({ scale: 2 });
                                var canvas = document.createElement("canvas");

                                canvas.width = viewport.width;
                                canvas.height = viewport.height;

                                return page.render({
                                    canvasContext: canvas.getContext("2d"),
                                    viewport: viewport
                                }).promise.then(function () {
                                    images.push(canvas.toDataURL("image/jpeg", 0.9));
                                    return images;
                                });
                            });
                        });

                    }, Promise.resolve([]));
                });
        }

        // The payment details the slip prints, taken from the form
        function currentSlipDetails() {

            var paymentFor =
                document.getElementById("<%= ddlPaymentFor.ClientID %>");

            var paymentForText = paymentFor.selectedIndex > 0
                ? paymentFor.options[paymentFor.selectedIndex].text
                : "";

            var amount = parseFloat(
                document.getElementById("<%= txtCredit.ClientID %>").value.replace(/,/g, "")
            );

            var amountText = amount > 0
                ? "Rs. " + amount.toLocaleString("en-US", {
                    minimumFractionDigits: 2,
                    maximumFractionDigits: 2
                })
                : "";

            return {
                reference: window.paymentReferenceNo || "",
                status: slipText("<%= lblPaymentStatus.ClientID %>"),
                paymentDate: document.getElementById("<%= txtReceiptDate.ClientID %>").value,
                paymentFor: paymentForText,
                paymentMethod: document.getElementById("<%= txtPaymentMethod.ClientID %>").value,
                amount: amountText,
                remarks: document.getElementById("<%= txtNarration.ClientID %>").value
            };
        }

        // details: { reference, status, paymentDate, paymentFor, paymentMethod, amount, remarks }
        function buildSlipHtml(receipt, receiptImages, details) {

            var rows = [
                ["Membership #", slipText("slipMembershipNo"),
                    "Payment Date", details.paymentDate],
                ["Name", slipText("slipMemberName"),
                    "Payment For", details.paymentFor],
                ["Father Name", slipText("slipFatherName"),
                    "Payment Method", details.paymentMethod],
                ["Family", slipText("slipFamilyName"),
                    "Amount Paid", details.amount]
            ];

            var html = "";

            rows.forEach(function (row) {
                html +=
                    "<tr>" +
                    "<td class='label'>" + slipEscape(row[0]) + "</td>" +
                    "<td>" + slipEscape(row[1]) + "</td>" +
                    "<td class='label'>" + slipEscape(row[2]) + "</td>" +
                    "<td>" + slipEscape(row[3]) + "</td>" +
                    "</tr>";
            });

            html +=
                "<tr>" +
                "<td class='label'>Remarks</td>" +
                "<td colspan='3'>" +
                slipEscape(details.remarks) +
                "</td>" +
                "</tr>";

            var receiptHtml = "";

            receiptImages.forEach(function (src) {
                receiptHtml += "<img class='receipt' src='" + src + "' />";
            });

            if (!receiptHtml) {
                receiptHtml =
                    "<p class='note'>The receipt (" + slipEscape(receipt.name) +
                    ") could not be included here. Please print it separately.</p>";
            }

            var now = new Date();

            return "<!DOCTYPE html><html><head><meta charset='utf-8' />" +
                "<title>Payment Submission Slip</title>" +
                "<style>" +
                "@page { size: A4; margin: 15mm; }" +
                "body { font-family: Arial, sans-serif; font-size: 12px; color: #1d2939; margin: 0; }" +
                ".header { text-align: center; padding-bottom: 12px; border-bottom: 2px solid #333; }" +
                ".logo { font-size: 26px; font-weight: bold; letter-spacing: 2px; }" +
                ".jamat { font-size: 18px; font-weight: bold; margin-top: 2px; }" +
                ".small { font-size: 11px; margin-top: 4px; color: #475467; }" +
                ".title-row { display: flex; justify-content: space-between; align-items: center; margin: 16px 0 10px; }" +
                ".title { font-size: 16px; font-weight: bold; }" +
                ".reference { font-size: 13px; }" +
                ".status { border: 1px solid #333; border-radius: 20px; padding: 3px 12px; font-weight: bold; font-size: 11px; }" +
                "table { width: 100%; border-collapse: collapse; table-layout: fixed; }" +
                "td { border: 1px solid #999; padding: 8px; vertical-align: top; overflow-wrap: anywhere; }" +
                "td.label { width: 17%; font-weight: bold; background: #f3f3f3; }" +
                "h3 { font-size: 13px; margin: 18px 0 8px; }" +
                ".paid-to { font-size: 11px; color: #475467; margin-top: 8px; }" +
                ".receipt-box { border: 1px solid #999; padding: 10px; text-align: center; }" +
                // Sized so the header, details, one receipt and the signatures fit a single A4 page
                "img.receipt { display: block; margin: 0 auto 6px; max-width: 100%; max-height: 100mm; page-break-inside: avoid; }" +
                ".note { color: #475467; }" +
                ".sign { width: 100%; margin-top: 34px; border: 0; page-break-inside: avoid; }" +
                ".sign td { border: 0; text-align: center; width: 50%; }" +
                ".line { border-top: 1px solid #333; width: 180px; margin: 0 auto 6px; }" +
                ".footer { margin-top: 12px; text-align: center; font-size: 10px; color: #667085; }" +
                "</style></head><body>" +
                "<div class='header'>" +
                "<div class='logo'>KSVJ</div>" +
                "<div class='jamat'>Kathiawar Sunni Vohra Jamat</div>" +
                "<div class='small'>553/C, Haji Suleman Haji Omer Street, Adamjee Nagar, K.C.H.S. Karachi-75350</div>" +
                "<div class='small'>Email: ksvj_karachi@yahoo.com &nbsp;&nbsp; Phone: 021-34931434</div>" +
                "</div>" +
                "<div class='title-row'>" +
                "<div class='title'>Payment Submission Slip</div>" +
                "<div class='reference'>Reference #: " +
                (details.reference
                    ? "<b>" + slipEscape(details.reference) + "</b>"
                    : "not sent yet") +
                (details.voucher ? " &nbsp;&middot;&nbsp; Receipt voucher #: <b>" + slipEscape(details.voucher) + "</b>" : "") +
                "</div>" +
                "<div class='status'>" + slipEscape(details.status) + "</div>" +
                "</div>" +
                "<table>" + html + "</table>" +
                "<div class='paid-to'>Paid to: Kathiawar Sunni Vohra Jamat (General Fund), " +
                "A/C 0122-0100004301, IBAN PK78MEZN0001220100004301, " +
                "Meezan Bank Ltd., Dhoraji Branch, Karachi</div>" +
                "<h3>Payment Receipt Attached by Member</h3>" +
                "<div class='receipt-box'>" + receiptHtml + "</div>" +
                "<table class='sign'><tr>" +
                "<td><div class='line'></div>Member Signature</td>" +
                "<td><div class='line'></div>Office Acknowledgement</td>" +
                "</tr></table>" +
                "<div class='footer'>Printed on " + slipEscape(now.toLocaleString()) + "</div>" +
                "</body></html>";
        }

        // Print button on the form: the payment being entered / just sent
        function printPaymentSlip() {

            printSlip(window.receiptForPrint, currentSlipDetails());
        }

        // Print button on a row of the payment history grid: the same slip,
        // built from what was saved for that payment
        function printHistorySlip(button) {

            var data = button.dataset;

            printSlip(
                {
                    isPdf: /\.pdf$/i.test(data.receipt),
                    src: data.receipt,
                    name: data.receipt.split("/").pop()
                },
                {
                    reference: data.reference,
                    voucher: data.voucher,
                    status: data.status,
                    paymentDate: data.paymentDate,
                    paymentFor: data.paymentFor,
                    paymentMethod: data.paymentMethod,
                    amount: data.amount,
                    remarks: data.remarks
                }
            );
        }

        function printSlip(receipt, details) {

            if (!receipt) {
                return;
            }

            // Opened straight away, while still inside the click, so the
            // browser does not block it as a pop-up.
            var printWindow = window.open("", "_blank");

            if (!printWindow) {
                toastr.error("Please allow pop-ups to print the slip.");
                return;
            }

            printWindow.document.write(
                "<p style='font-family: Arial; padding: 20px;'>Preparing the slip...</p>"
            );

            var images = receipt.isPdf
                ? pdfToImages(receipt.src).catch(function () { return []; })
                : Promise.resolve([receipt.src]);

            images.then(function (receiptImages) {

                printWindow.document.open();
                printWindow.document.write(buildSlipHtml(receipt, receiptImages, details));
                printWindow.document.close();

                // Wait for the receipt images before the print dialog opens
                var pending = Array.prototype.filter.call(
                    printWindow.document.images,
                    function (img) { return !img.complete; }
                );

                var loaded = pending.map(function (img) {
                    return new Promise(function (resolve) {
                        img.onload = resolve;
                        img.onerror = resolve;
                    });
                });

                Promise.all(loaded).then(function () {
                    printWindow.focus();
                    printWindow.print();
                });
            });
        }

        function previewTransactionImage(input) {

            var preview =
                document.getElementById("imagePreview");

            var placeholder =
                document.getElementById("receiptPlaceholder");

            var pdfPreview =
                document.getElementById("pdfPreview");

            var pdfLink =
                document.getElementById("pdfPreviewLink");

            var error =
                document.getElementById("uploadError");

            var fileNameDisplay =
                document.getElementById("fileNameDisplay");

            var uploadButton =
                document.getElementById(
            "<%= btnUploadScreenshot.ClientID %>"
                );


            // Reset the receipt area back to its empty state
            error.innerText = "";
            preview.src = "";
            preview.style.display = "none";
            pdfPreview.style.display = "none";
            placeholder.style.display = "";
            fileNameDisplay.innerText = "No file chosen";

            if (pdfLink.href.indexOf("blob:") === 0) {
                URL.revokeObjectURL(pdfLink.href);
            }

            pdfLink.removeAttribute("href");

            uploadButton.disabled = true;

            setReceiptForPrint(null);


            if (!input.files || input.files.length === 0) {
                return;
            }


            var file = input.files[0];


            var imageTypes = [
                "image/jpeg",
                "image/png",
                "image/gif"
            ];

            var isImage = imageTypes.indexOf(file.type) !== -1;
            var isPdf = file.type === "application/pdf";


            if (!isImage && !isPdf) {

                error.innerText =
                    "Only images (JPG, PNG, GIF) and PDF files are allowed.";

                input.value = "";

                return;
            }


            var maxSize = 5 * 1024 * 1024;


            if (file.size > maxSize) {

                error.innerText =
                    "File size must not exceed 5 MB.";

                input.value = "";

                return;
            }


            fileNameDisplay.innerText = file.name;
            placeholder.style.display = "none";


            if (isPdf) {

                pdfLink.href = URL.createObjectURL(file);
                pdfLink.innerText = file.name;

                pdfPreview.style.display = "";

                uploadButton.disabled = false;

                setReceiptForPrint({
                    isPdf: true,
                    src: pdfLink.href,
                    name: file.name
                });

                return;
            }


            var reader = new FileReader();


            reader.onload = function (e) {

                preview.src = e.target.result;

                preview.style.display = "";

                uploadButton.disabled = false;

                setReceiptForPrint({
                    isPdf: false,
                    src: e.target.result,
                    name: file.name
                });
            };


            reader.readAsDataURL(file);
        }


    </script>

    <script>
        var paymentChart = null;

        function renderPaymentChart(totalDue, totalReceived) {

            var canvas =
                document.getElementById("paymentChart");

            if (!canvas)
                return;


            var remaining =
                Math.max(totalDue - totalReceived, 0);


            if (paymentChart) {
                paymentChart.destroy();
            }


            paymentChart = new Chart(canvas, {

                type: "doughnut",

                data: {

                    labels: [
                        "Received",
                        "Remaining"
                    ],

                    datasets: [{
                        data: [
                            totalReceived,
                            remaining
                        ]
                    }]

                },

                options: {

                    responsive: true,

                    maintainAspectRatio: false,

                    cutout: "72%",

                    plugins: {

                        legend: {
                            display: false
                        },

                        tooltip: {
                            callbacks: {
                                label: function (context) {

                                    return context.label +
                                        ": " +
                                        context.raw.toLocaleString();

                                }
                            }
                        }

                    }

                }

            });
        }
    </script>

</asp:Content>


