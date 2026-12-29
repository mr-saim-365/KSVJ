<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberFeeReceipt.aspx.cs" Inherits="MemberFeeReceipt" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <script src="../lib/chartjs/chart.umd.min.js"></script>
    <style>
        .dh-sum {
            border: 1px solid #e3e8ef;
            border-radius: 12px;
            background: #fff;
            padding: 16px;
            margin-bottom: 1rem;
            box-shadow: 0 4px 12px rgba(31,42,68,.08);
        }

        .dh-kpis {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(170px, 1fr));
            gap: 10px;
            margin-bottom: 14px;
        }

        .dh-kpi {
            border: 1px solid #e3e8ef;
            border-radius: 10px;
            padding: 10px 14px;
            background: #f9fafc;
        }

            .dh-kpi .l {
                font-size: 11px;
                font-weight: 700;
                letter-spacing: .04em;
                text-transform: uppercase;
                color: #6b7a90;
            }

            .dh-kpi .v {
                font-size: 22px;
                font-weight: 800;
                color: #1f2a44;
                line-height: 1.2;
                margin-top: 2px;
            }

            .dh-kpi .s {
                font-size: 12px;
                color: #6b7a90;
            }

            .dh-kpi.good .v {
                color: #1b7a3d;
            }

            .dh-kpi.bad .v {
                color: #b3261e;
            }

            .dh-kpi.warn .v {
                color: #a8610a;
            }

        .dh-chart {
            position: relative;
            height: 270px;
        }

        .dh-chart-title {
            font-size: 13px;
            font-weight: 700;
            color: #344054;
            margin-bottom: 6px;
        }

        .dh-empty {
            text-align: center;
            color: #6b7a90;
            padding: 26px 0;
            font-size: 13px;
        }
/*
        @media print {
            @page {
                size: A4 portrait;
                margin: 12mm;
            }

            body * {
                visibility: hidden !important;
            }

            #dhLedgerArea, #dhLedgerArea * {
                visibility: visible !important;
            }

            #dhLedgerArea {
                position: absolute;
                left: 0;
                top: 0;
                width: 100%;
                overflow: visible !important;
            }
        }*/
    </style>
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.css" />
    <script src="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.js"></script>

    <style>
        .form-section {
            border-radius: 0.75rem;
            border: 2px solid #ccc;
            padding: 12px 20px;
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

        .member-context .form-label {
            font-size: 0.8rem;
            color: #6c757d;
            margin-bottom: 0;
        }

        .member-context .value {
            font-weight: 600;
        }

        .member-name-wrapper {
            display: flex;
            align-items: center;
            gap: 10px;
        }

        .member-context-photo {
            width: 50px;
            height: 50px;
            object-fit: cover;
            border-radius: 50%;
            border: 1px solid #ddd;
            flex-shrink: 0;
        }

        .donation-amount {
            color: #dc3545 !important;
            font-weight: 500;
        }

        .received-amount {
            color: #198754 !important;
            font-weight: 500;
        }

        .member-compact .member-field {
            flex: 0 0 100%;
            max-width: 100%;
        }

        table.dataTable thead th.text-end {
            text-align: right !important;
        }

        .payment-mode input[type=checkbox] {
            width: 16px;
            height: 16px;
            margin-right: 6px;
            vertical-align: middle;
            cursor: pointer;
        }

        .payment-mode label {
            margin-bottom: 0;
            cursor: pointer;
        }

        .contribution-col {
            border: 2px solid #ccc;
            border-radius: 10px;
            padding: 12px;
            margin: 8px;
        }

        @media (min-width:1024px) and (max-width:1450px) {
            .tableDiv {
                flex-direction: column;
            }
        }

        @media (min-width: 1450px) {
            .contribution-col {
                flex: 0 0 auto;
                width: 50%;
            }

            .donation-col {
                width: 45% !important;
            }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-3">



        <%-- shown while the page waits for the server (sending an email can take several seconds) --%>
        <asp:UpdateProgress ID="upProgress" runat="server" AssociatedUpdatePanelID="upContent" DisplayAfter="400">
            <ProgressTemplate>
                <div style="position: fixed; top: 80px; left: 50%; transform: translateX(-50%); z-index: 99999; background: #2c3e50; color: #fff; padding: 10px 22px; border-radius: 10px; box-shadow: 0 6px 20px rgba(0,0,0,.3); font-size: 14px;">
                    <span class="spinner-border spinner-border-sm me-2" role="status"></span>Please wait...
               
                </div>
            </ProgressTemplate>
        </asp:UpdateProgress>

        <asp:UpdatePanel ID="upContent" runat="server">
            <ContentTemplate>

                <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-3">
                    <div>
                        <h4 class="mb-0">Donation History</h4>
                        <small class="text-muted">Monthly fee contributions and other donations of this member</small>
                    </div>

                    <div class="d-flex flex-wrap justify-content-end align-items-center gap-2 col-md-6">
                        <div class="col-md-5">
                            <asp:DropDownList ID="ddlOpenMember" runat="server" CssClass="form-select chzn-select"
                                AutoPostBack="true" OnSelectedIndexChanged="ddlOpenMember_SelectedIndexChanged" ToolTip="Open another member" />
                        </div>


                        <asp:LinkButton ID="btnLedger" runat="server" CssClass="btn btn-outline-primary btn-sm text-nowrap" OnClick="btnLedger_Click" CausesValidation="false"
                            ToolTip="Ledger of this member: print or email it">
                    <i class="fa-solid fa-book me-1"></i> Ledger
                        </asp:LinkButton>

                        <asp:HyperLink ID="hlPivot" runat="server" NavigateUrl="~/Admin/DonationPivot.aspx" CssClass="btn btn-outline-primary btn-sm text-nowrap"
                            ToolTip="This member's donations by nature of payment and month">
                    <i class="fa-solid fa-table-cells me-1"></i> Pivot
                        </asp:HyperLink>

                        <asp:LinkButton ID="btnGenFee" runat="server" CssClass="btn btn-outline-success btn-sm text-nowrap" OnClick="btnGenFee_Click" CausesValidation="false" Visible="false"
                            ToolTip="Create the monthly fee of this member for past months (e.g. he came back from overseas)">
                    <i class="fa-solid fa-calendar-plus me-1"></i> Generate Fee
                        </asp:LinkButton>

                        <asp:LinkButton ID="btnAddNew" runat="server" CssClass="btn btn-primary btn-sm text-nowrap" OnClick="btnAddNew_Click" CausesValidation="false">
                    <i class="fa-solid fa-plus me-1"></i> Add New
                        </asp:LinkButton>

                        <asp:LinkButton ID="btnBack" runat="server" CssClass="btn btn-outline-secondary btn-sm text-nowrap" OnClick="btnBack_Click" CausesValidation="false">
         <i class="fa-solid fa-arrow-left me-1"></i> Back to Member
                        </asp:LinkButton>


                    </div>


                </div>

                <asp:Literal ID="litTypeNote" runat="server"></asp:Literal>

                <asp:Panel ID="pnlGenFee" runat="server" Visible="false" CssClass="card form-section mb-3">
                    <div class="card-body">
                        <h6 class="mb-1">Generate monthly fee from a month</h6>
                        <div class="text-muted small mb-3">
                            For a member who came back from overseas (or was changed to Member late). The monthly fee is created for every month from the
                            month you choose up to today, with the fee slab of each month. Months this member already has are skipped, so nothing is charged twice.
                       
                        </div>
                        <div class="row g-3 align-items-end">
                            <div class="col-md-3">
                                <label class="form-label">Charge from (date he became a normal member)</label>
                                <asp:TextBox ID="txtGenFrom" runat="server" CssClass="form-control calendar" AutoComplete="off" />
                            </div>
                            <div class="col-md-5">
                                <asp:LinkButton ID="btnGenFeeRun" runat="server" CssClass="btn btn-success" OnClick="btnGenFeeRun_Click" CausesValidation="false"
                                    OnClientClick="return ShowConfirm(this,'Generate the fee?','The monthly fee of this member is created from the chosen month up to today.','question','Generate','#198754');">
                                    <i class="fa-solid fa-money-bill-wave me-1"></i> Generate
                                </asp:LinkButton>
                                <asp:LinkButton ID="btnGenFeeCancel" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnGenFeeCancel_Click" CausesValidation="false">
                                    Cancel
                                </asp:LinkButton>
                            </div>
                        </div>
                    </div>
                </asp:Panel>

                <div class="row g-3 align-items-stretch mb-3">

                    <!-- Member details column: full width by default, narrow when form is open -->
                    <asp:Panel ID="pnlMemberCol" runat="server" CssClass="col-12">
                        <div class="card form-section member-context h-100 mb-0">
                            <div class="row g-3">
                                <div class="member-field col-md-3">
                                    <div class="form-label">Membership #</div>
                                    <div class="value">
                                        <asp:Literal ID="litMembershipNo" runat="server" />
                                    </div>
                                </div>
                                <div class="member-field col-md-3" style="margin-top: 10px!important">


                                    <div class="value member-name-wrapper">
                                        <asp:Image ID="imgMember" runat="server"
                                            CssClass="member-context-photo"
                                            AlternateText="Member Photo" />

                                        <div style="display: flex; flex-direction: column; justify-content: center">
                                            <div class="form-label">Name</div>
                                            <asp:Literal ID="litMemberName" runat="server" />
                                        </div>


                                    </div>
                                </div>
                                <div class="member-field col-md-3">
                                    <div class="form-label">Father Name</div>
                                    <div class="value">
                                        <asp:Literal ID="litFatherName" runat="server" />
                                    </div>
                                </div>
                                <div class="member-field col-md-3">
                                    <div class="form-label">Family</div>
                                    <div class="value">
                                        <asp:Literal ID="litFamilyName" runat="server" />
                                    </div>
                                </div>
                            </div>
                        </div>
                    </asp:Panel>


                    <asp:Panel ID="pnlFormCol" runat="server" CssClass="d-none">
                        <asp:Panel ID="pnlReceiptForm" runat="server" Visible="false" CssClass="card form-section h-100 mb-0">

                            <div class="d-flex align-items-center justify-content-between mb-3">
                                <h6 class="mb-0">
                                    <i class="fa-solid fa-receipt me-2"></i>
                                    <asp:Literal ID="litFormTitle" runat="server" Text="Add Payment Receipt" />
                                </h6>
                            </div>

                            <asp:HiddenField ID="hdnFeeId" runat="server" />

                            <div class="row g-3">


                                <div class="col-md-2">
                                    <label class="form-label">Receipt Date <span class="required-mark">*</span></label>
                                    <asp:TextBox ID="txtReceiptDate" runat="server" CssClass="form-control calendar" />
                                </div>

                                <div class="col-md-4">
                                    <label class="form-label">Receipt Nature <span class="required-mark">*</span></label>
                                    <asp:DropDownList ID="ddlPaymentFor" runat="server" CssClass="form-select chzn-select" />
                                </div>


                                <div class="col-md-2">
                                    <label class="form-label d-block">Payment Mode</label>
                                    <div class="d-flex align-items-center payment-mode">
                                        <asp:CheckBox ID="chkCheque" runat="server" Text="Cheque" CssClass="mb-0" />
                                    </div>
                                </div>


                                <div class="col-md-2">
                                    <label class="form-label">Cheque No</label>
                                    <asp:TextBox ID="txtChequeNo" runat="server" CssClass="form-control" />
                                </div>

                                <div class="col-md-2">
                                    <label class="form-label">Cheque Date</label>
                                    <asp:TextBox ID="txtChequeDate" runat="server" CssClass="form-control calendar" />
                                </div>

                                <div class="col-md-6">
                                    <label class="form-label">Debit Account <span class="required-mark">*</span></label>
                                    <asp:DropDownList ID="ddlDebitAccount" runat="server" CssClass="form-select chzn-select" />
                                </div>


                                <div class="col-md-2">
                                    <label class="form-label">Amount <span class="required-mark">*</span></label>
                                    <asp:TextBox ID="txtCredit" runat="server" CssClass="form-control num-input" />
                                </div>


                                <div class="col-12">
                                    <label class="form-label">Narration</label>
                                    <asp:TextBox ID="txtNarration" runat="server" CssClass="form-control"
                                        TextMode="MultiLine" Rows="2" />
                                </div>

                            </div>

                            <div class="d-flex justify-content-end gap-2 mt-3">

                                <asp:LinkButton
                                    ID="btnFormCancel"
                                    runat="server"
                                    CssClass="btn btn-outline-secondary"
                                    OnClick="btnFormCancel_Click"
                                    CausesValidation="false">
<i class="fa-solid fa-xmark me-1"></i>
Cancel
                                </asp:LinkButton>

                                <asp:LinkButton
                                    ID="btnSave"
                                    runat="server"
                                    CssClass="btn btn-primary"
                                    OnClick="btnSave_Click"
                                    CausesValidation="false">
<i class="fa-solid fa-floppy-disk me-1"></i>
Save
                                </asp:LinkButton>

                                <asp:LinkButton
                                    ID="btnLock"
                                    runat="server"
                                    CssClass="btn btn-success"
                                    OnClick="btnLock_Click"
                                    CausesValidation="false">
<i class="fa-solid fa-lock me-1"></i>
Save &amp; Lock
                                </asp:LinkButton>

                            </div>

                        </asp:Panel>
                    </asp:Panel>

                </div>


                <%-- member ledger: show, print, email to the member --%>
                <asp:Panel ID="pnlLedger" runat="server" Visible="false" CssClass="card mb-3">
                    <div class="card-body">
                        <div class="d-flex flex-wrap align-items-end gap-2 mb-3">
                            <h6 class="mb-0 me-3 fw-bold"><i class="fa-solid fa-book me-1 text-primary"></i>Member ledger</h6>
                            <div>
                                <label class="form-label small fw-bold mb-0">From</label>
                                <asp:TextBox ID="txtLedgerFrom" runat="server" CssClass="form-control TextBox calendar" Style="width: 130px;" AutoComplete="off" />
                            </div>
                            <div>
                                <label class="form-label small fw-bold mb-0">To</label>
                                <asp:TextBox ID="txtLedgerTo" runat="server" CssClass="form-control TextBox calendar" Style="width: 130px;" AutoComplete="off" />
                            </div>
                            <asp:LinkButton ID="btnLedgerShow" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnLedgerShow_Click" CausesValidation="false">
                                <i class="fa-solid fa-table-list me-1"></i> Show
                            </asp:LinkButton>
                            <button type="button" class="btn btn-outline-secondary btn-sm" onclick="dhPrintLedger();"><i class="fa-solid fa-print me-1"></i>Print</button>
                            <asp:LinkButton ID="btnLedgerEmail" runat="server" CssClass="btn btn-success btn-sm" OnClick="btnLedgerEmail_Click" CausesValidation="false"
                                OnClientClick="return ShowConfirm(this,'Email the ledger to the member?','The ledger of the chosen period is sent to the email address of this member as a PDF.','question','Send','#198754');">
                                <i class="fa-solid fa-envelope me-1"></i> Email to member
                            </asp:LinkButton>
                            <asp:LinkButton ID="btnLedgerClose" runat="server"
                                CssClass="btn btn-link  ms-auto text-muted p-0"
                                OnClick="btnLedger_Click"
                                CausesValidation="false"
                                ToolTip="Close">
    <i class="fas fa-times"></i>
                            </asp:LinkButton>
                        </div>
                        <asp:Literal ID="litLedgerMsg" runat="server"></asp:Literal>
                        <div id="dhLedgerArea" style="overflow-x: auto;">
                            <asp:Literal ID="litLedger" runat="server"></asp:Literal>
                        </div>
                    </div>
                </asp:Panel>

                <%-- donation summary: KPIs and charts of this member (follows the period chosen here) --%>
                <asp:Panel ID="pnlSummary" runat="server" CssClass="dh-sum">
                    <div class="d-flex justify-content-between align-items-center mb-2">
                        <h6 class="mb-0 fw-bold"><i class="fa-solid fa-chart-pie me-1 text-primary"></i>Donation summary</h6>
                        <div class="col-md-2">
                            <asp:DropDownList ID="ddlRange" runat="server" CssClass="form-select chzn-select" AutoPostBack="true" OnSelectedIndexChanged="ddlRange_SelectedIndexChanged">
                                <asp:ListItem Text="All time" Value="all" Selected="True" />
                                <asp:ListItem Text="Last 12 months" Value="12m" />
                                <asp:ListItem Text="This fiscal year (Jul-Jun)" Value="fy" />
                                <asp:ListItem Text="Last fiscal year" Value="pfy" />
                            </asp:DropDownList>
                        </div>

                    </div>
                    <asp:Literal ID="litKpis" runat="server"></asp:Literal>
                    <asp:Panel ID="pnlCharts" runat="server">
                        <div class="row g-3">
                            <div class="col-md-5">
                                <div class="dh-chart-title">By nature of payment</div>
                                <div class="dh-chart">
                                    <canvas id="khNature"></canvas>
                                </div>
                            </div>
                            <div class="col-md-7">
                                <asp:Literal ID="litTimeTitle" runat="server"></asp:Literal>
                                <div class="dh-chart">
                                    <canvas id="khTime"></canvas>
                                </div>
                            </div>
                            <div class="col-12">
                                <div class="dh-chart-title mt-2">Monthly fee charged vs paid per fiscal year (whole history)</div>
                                <div class="dh-chart" style="height: 230px;">
                                    <canvas id="khCharged"></canvas>
                                </div>
                            </div>
                        </div>
                    </asp:Panel>
                    <asp:Literal ID="litNoData" runat="server"></asp:Literal>
                </asp:Panel>

                <div class="row tableDiv">
                    <div class="col-lg-12 contribution-col">
                        <h6 class="mb-2 fw-bold">Monthly Fee Contribution</h6>
                        <div class="table-responsive mb-3">
                            <asp:GridView ID="gvPaymentHistory" runat="server"
                                CssClass="table table-hover table-bordered align-middle dt-grid"
                                AutoGenerateColumns="false"
                                DataKeyNames="MemberFeeID"
                                ShowHeaderWhenEmpty="True"
                                OnRowCommand="gvPaymentHistory_RowCommand"
                                OnRowDataBound="gvPaymentHistory_RowDataBound"
                                EmptyDataText="No fee contributions found."
                                GridLines="None">
                                <Columns>
                                    <asp:BoundField DataField="TransDate" HeaderText="Date" DataFormatString="{0:dd-MMM-yy}" />
                                    <asp:BoundField DataField="MonthName" HeaderText="Month" />
                                    <asp:BoundField DataField="Credit" HeaderText="Credit" DataFormatString="{0:n2}"
                                        ItemStyle-HorizontalAlign="Right" HeaderStyle-CssClass="text-end" />
                                    <asp:BoundField DataField="Debit" HeaderText="Debit" DataFormatString="{0:n2}"
                                        ItemStyle-HorizontalAlign="Right" HeaderStyle-CssClass="text-end" />
                                    <asp:BoundField DataField="RunningTotal" HeaderText="Running Total" DataFormatString="{0:n2}"
                                        ItemStyle-HorizontalAlign="Right" HeaderStyle-CssClass="text-end" />
                                    <asp:TemplateField HeaderText="Voucher">
                                        <ItemTemplate>
                                            <asp:LinkButton ID="lnkVoucherPreview" runat="server"
                                                CommandName="PreviewPayment"
                                                CommandArgument='<%# Eval("MemberFeeID") %>'
                                                CausesValidation="false"
                                                ToolTip="Click to preview receipt"
                                                Text='<%# Eval("VoucherID") %>' />
                                        </ItemTemplate>
                                    </asp:TemplateField>

                                    <asp:TemplateField HeaderText="Actions">
                                        <ItemTemplate>
                                            <div class="btn-group btn-group-sm">
                                                <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline-primary btn-sm"
                                                    CommandName="EditFee" CommandArgument='<%# Eval("MemberFeeID") %>' ToolTip="Edit">
                                                <i class="fa-solid fa-pen"></i>
                                                </asp:LinkButton>
                                                <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger btn-sm"
                                                    CommandName="DeleteFee" CommandArgument='<%# Eval("MemberFeeID") %>'
                                                    OnClientClick="return ShowConfirm(this,'Delete Record?','It moves to the Recycle Bin, where a super user can restore it.','warning','Delete','#d33');" ToolTip="Delete">
                                                <i class="fa-solid fa-trash"></i>
                                                </asp:LinkButton>
                                                <asp:LinkButton ID="btnPreviewPayment" runat="server" CssClass="btn btn-outline-secondary btn-sm"
                                                    CommandName="PreviewPayment" CommandArgument='<%# Eval("MemberFeeID") %>'
                                                    CausesValidation="false" ToolTip="Print Preview" Visible="false">
                                                <i class="fa-solid fa-print"></i>
                                                </asp:LinkButton>

                                                <asp:LinkButton
                                                    ID="btnDownloadPaymentPdf"
                                                    runat="server"
                                                    CssClass="btn btn-outline-danger btn-sm"
                                                    CommandArgument='<%# Eval("MemberFeeID") %>'
                                                    OnClick="btnDownloadPaymentPdf_Click"
                                                    CausesValidation="false"
                                                    Visible="false">
            <i class="fa-solid fa-file-pdf"></i>
                                                </asp:LinkButton>
                                                <asp:LinkButton ID="btnUnPost" runat="server" CssClass="btn btn-outline-success btn-sm"
                                                    CommandName="UnPostFee" CommandArgument='<%# Eval("MemberFeeID") %>'
                                                    OnClientClick="return ShowConfirm(this,'Unpost Record?','This will unlock the record and remove its posted voucher.','warning','Unpost','#ffc107');" ToolTip="UnPost">
                                                <i class="fa-solid fa-lock-open"></i>
                                                </asp:LinkButton>
                                            </div>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                </Columns>
                            </asp:GridView>
                        </div>
                    </div>

                    <div class="col-lg-12 contribution-col donation-col">
                        <h6 class="mb-2 fw-bold">Other Contributions</h6>
                        <div class="table-responsive mb-3">
                            <asp:GridView ID="gvDonation" runat="server"
                                CssClass="table table-hover table-bordered align-middle dt-grid"
                                AutoGenerateColumns="false"
                                DataKeyNames="MemberFeeID"
                                ShowHeaderWhenEmpty="True"
                                OnRowCommand="gvDonation_RowCommand"
                                OnRowDataBound="gvDonation_RowDataBound"
                                EmptyDataText="No other contributions found."
                                GridLines="None">
                                <Columns>
                                    <asp:BoundField DataField="TransTypeName" HeaderText="Nature" />
                                    <asp:BoundField DataField="TransDate" HeaderText="Date" DataFormatString="{0:dd-MMM-yy}" />
                                    <asp:BoundField DataField="Credit" HeaderText="Amount" DataFormatString="{0:n2}"
                                        ItemStyle-HorizontalAlign="Right" HeaderStyle-CssClass="text-end" />
                                    <asp:TemplateField HeaderText="Voucher">
                                        <ItemTemplate>
                                            <asp:LinkButton ID="lnkVoucherPreview" runat="server"
                                                CommandName="PreviewDonation"
                                                CommandArgument='<%# Eval("MemberFeeID") %>'
                                                CausesValidation="false"
                                                ToolTip="Click to preview receipt"
                                                Text='<%# Eval("VoucherID") %>' />
                                        </ItemTemplate>
                                    </asp:TemplateField>

                                    <asp:TemplateField HeaderText="Actions">
                                        <ItemTemplate>
                                            <div class="btn-group btn-group-sm">
                                                <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline-primary btn-sm"
                                                    CommandName="EditFee" CommandArgument='<%# Eval("MemberFeeID") %>' ToolTip="Edit">
                                                <i class="fa-solid fa-pen"></i>
                                                </asp:LinkButton>
                                                <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger btn-sm"
                                                    CommandName="DeleteFee" CommandArgument='<%# Eval("MemberFeeID") %>'
                                                    OnClientClick="return ShowConfirm(this,'Delete Record?','It moves to the Recycle Bin, where a super user can restore it.','warning','Delete','#d33');" ToolTip="Delete">
                                                <i class="fa-solid fa-trash"></i>
                                                </asp:LinkButton>

                                                <asp:LinkButton ID="btnPreviewDonation" runat="server" CssClass="btn btn-outline-secondary btn-sm"
                                                    CommandName="PreviewDonation" CommandArgument='<%# Eval("MemberFeeID") %>'
                                                    CausesValidation="false" ToolTip="Print Preview" Visible="false">
    <i class="fa-solid fa-print"></i>
                                                </asp:LinkButton>

                                                <asp:LinkButton
                                                    ID="btnDownloadDonationPdf"
                                                    runat="server"
                                                    CssClass="btn btn-outline-danger btn-sm"
                                                    CommandArgument='<%# Eval("VoucherID") %>'
                                                    OnClick="btnDownloadDonationPdf_Click"
                                                    CausesValidation="false"
                                                    Visible="false">
            <i class="fa-solid fa-file-pdf"></i>
                                                </asp:LinkButton>
                                                <asp:LinkButton ID="btnUnPost" runat="server" CssClass="btn btn-outline-success btn-sm"
                                                    CommandName="UnPostFee" CommandArgument='<%# Eval("MemberFeeID") %>'
                                                    OnClientClick="return ShowConfirm(this,'Unpost Record?','This will unlock the record and remove its posted voucher.','warning','Unpost','#ffc107');" ToolTip="UnPost">
                                                <i class="fa-solid fa-lock-open"></i>
                                                </asp:LinkButton>
                                            </div>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                </Columns>
                            </asp:GridView>
                        </div>
                    </div>
                </div>



            </ContentTemplate>
        </asp:UpdatePanel>

        <div class="modal fade" id="previewModal" tabindex="-1" aria-hidden="true">
            <div class="modal-dialog modal-xl modal-dialog-scrollable">
                <div class="modal-content">
                    <div class="modal-header">
                        <h5 class="modal-title">Print Preview</h5>
                        <button type="button" class="btn-close" data-bs-dismiss="modal"></button>
                    </div>
                    <div class="modal-body p-0" style="background: #e5e7eb;">
                        <iframe id="previewFrame" style="width: 100%; height: 80vh; border: 0; background: #fff;"></iframe>
                    </div>
                    <div class="modal-footer">
                        <button type="button" class="btn btn-outline-secondary" data-bs-dismiss="modal">Close</button>
                        <button type="button" class="btn btn-primary" onclick="printPreview()">
                            <i class="fa-solid fa-print me-1"></i>Print
                       
                        </button>
                    </div>
                </div>
            </div>
        </div>



    </div>


    <script>
        // after EVERY page load / partial update (Add New, Save, Lock, period change ...) draw the charts again from the last data,
        // because the update panel re-creates the canvas elements
        (function () {
            function again() { if (window.khData && document.getElementById('khNature')) khDraw(window.khData); }
            if (window.Sys && Sys.Application) Sys.Application.add_load(again);
            else window.addEventListener('load', again);
        })();

// prints only the ledger, from a hidden iframe (the rest of the page is not involved)
function dhPrintLedger() {
    var a = document.getElementById('dhLedgerArea');
    if (!a || !a.innerText.trim()) { alert('Press Show first, then Print.'); return; }

    var f = document.getElementById('dhPrintFrame');
    if (!f) {
        f = document.createElement('iframe');
        f.id = 'dhPrintFrame';
        f.style.cssText = 'position:fixed;right:0;bottom:0;width:0;height:0;border:0;';
        document.body.appendChild(f);
    }

    // same styles as the page, so the ledger looks the same as on screen
    var styles = '';
    document.querySelectorAll('link[rel=stylesheet], style').forEach(function (el) { styles += el.outerHTML; });

    var doc = f.contentWindow.document;
    doc.open();
    doc.write('<!DOCTYPE html><html><head><meta charset="utf-8">' + styles +
        '<style>' +
        '@page { size: A4 portrait; margin: 10mm 10mm 16mm 10mm;' +
        '  @bottom-center { content: "Page " counter(page) " of " counter(pages); font: 12px Arial, sans-serif; color: #6b7280; }' +
        '}' +
        'html, body { background: #fff !important; margin: 0; padding: 0; }' +
        'body * { visibility: visible !important; }' +
        '#dhLedgerArea { overflow: visible !important; }' +
        'thead { display: table-header-group; }' +
        'tr { page-break-inside: avoid; }' +
        '</style></head><body><div id="dhLedgerArea">' + a.innerHTML + '</div></body></html>');
    doc.close();

    // give the styles a moment to load, then print
    setTimeout(function () {
        f.contentWindow.focus();
        f.contentWindow.print();
    }, 500);
}

        // Donation summary charts: called from the server after every (partial) page update with the data of the chosen period
        function khDraw(d) {
            if (!window.Chart) return;
            window.khData = d || window.khData;      // kept: the canvases are replaced by every partial page update (Add New, Save ...) and are redrawn from this
            d = window.khData;
            ['khNature', 'khTime', 'khCharged'].forEach(function (id) { var c = Chart.getChart(id); if (c) c.destroy(); });
            var n = document.getElementById('khNature'), t = document.getElementById('khTime'), cp = document.getElementById('khCharged');
            if (!n || !t || !d) return;
            var rs = function (v) { return 'Rs. ' + Number(v).toLocaleString('en-US'); };
            var pal = ['#2c7be5', '#1b9e5a', '#f2a900', '#8e44ad', '#e5533d', '#17a2b8', '#6c757d', '#d63384', '#795548', '#00897b'];

            new Chart(n, {
                type: 'doughnut',
                data: { labels: d.nature.labels, datasets: [{ data: d.nature.values, backgroundColor: pal.slice(0, d.nature.values.length), borderWidth: 2, borderColor: '#fff' }] },
                options: {
                    maintainAspectRatio: false, cutout: '58%',
                    plugins: {
                        legend: { position: 'bottom', labels: { boxWidth: 12, font: { size: 11 } } },
                        tooltip: { callbacks: { label: function (c) {
                            var sum = c.dataset.data.reduce(function (a, b) { return a + b; }, 0);
                            return c.label + ': ' + rs(c.parsed) + ' (' + (sum ? Math.round(c.parsed * 100 / sum) : 0) + '%)'; } } }
                    }
                }
            });

            new Chart(t, {
                type: 'bar',
                data: { labels: d.time.labels, datasets: [
                    { label: 'Monthly fee', data: d.time.fee, backgroundColor: '#1b9e5a', borderRadius: 3 },
                    { label: 'Other donations', data: d.time.other, backgroundColor: '#2c7be5', borderRadius: 3 }] },
                options: {
                    maintainAspectRatio: false,
                    plugins: { legend: { position: 'bottom', labels: { boxWidth: 12, font: { size: 11 } } },
                               tooltip: { callbacks: { label: function (c) { return c.dataset.label + ': ' + rs(c.parsed.y); } } } },
                    scales: { x: { stacked: true, grid: { display: false } },
                              y: { stacked: true, beginAtZero: true, ticks: { callback: function (v) { return Number(v).toLocaleString('en-US'); } } } }
                }
            });

            if (cp && d.cp && d.cp.labels.length) {
                new Chart(cp, {
                    type: 'bar',
                    data: { labels: d.cp.labels, datasets: [
                        { label: 'Charged', data: d.cp.charged, backgroundColor: '#e5533d', borderRadius: 3 },
                        { label: 'Paid', data: d.cp.paid, backgroundColor: '#1b9e5a', borderRadius: 3 }] },
                    options: {
                        maintainAspectRatio: false,
                        plugins: { legend: { position: 'bottom', labels: { boxWidth: 12, font: { size: 11 } } },
                                   tooltip: { callbacks: { label: function (c) { return c.dataset.label + ': ' + rs(c.parsed.y); } } } },
                        scales: { x: { grid: { display: false } },
                                  y: { beginAtZero: true, ticks: { callback: function (v) { return Number(v).toLocaleString('en-US'); } } } }
                    }
                });
            }
        }
        function showPreview(html) {
            document.getElementById('previewFrame').srcdoc = html;
            bootstrap.Modal.getOrCreateInstance(document.getElementById('previewModal')).show();
        }
        function printPreview() {
            var f = document.getElementById('previewFrame');
            f.contentWindow.focus();
            f.contentWindow.print();
        }

function toggleChequeFields() {
    var cheque = document.getElementById('<%= chkCheque.ClientID %>');
    var chequeNo = document.getElementById('<%= txtChequeNo.ClientID %>');
    var chequeDate = document.getElementById('<%= txtChequeDate.ClientID %>');

    // Form panel is hidden (not rendered), nothing to do
    if (!cheque || !chequeNo || !chequeDate) return;

    var isCheque = cheque.checked;

    chequeNo.disabled = !isCheque;
    chequeDate.disabled = !isCheque;

    if (!isCheque) {
        chequeNo.value = '';
        chequeDate.value = '';
    }
}

document.addEventListener('change', function (e) {
    if (e.target.id === '<%= chkCheque.ClientID %>')
        toggleChequeFields();
});
        function pageLoad() {
            toggleChequeFields();
        }
    </script>
</asp:Content>
