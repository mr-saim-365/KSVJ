<%@ Page Title="Dashboard" Language="C#" MasterPageFile="~/Masters/Site.master"
    AutoEventWireup="true" CodeFile="Dashboard.aspx.cs" Inherits="Dashboard" %>

<asp:Content ContentPlaceHolderID="HeadContent" ID="Content1" runat="server">

    <link rel="stylesheet"
        href="https://cdnjs.cloudflare.com/ajax/libs/bootstrap-icons/1.11.3/font/bootstrap-icons.min.css" />

    <script src="../lib/chartjs/chart.umd.min.js"></script>

    <style>
        .insight-card { border: 1px solid #d5dbe5; border-radius: 12px; background: #fff; padding: 14px 16px; box-shadow: 0 4px 14px rgba(31,42,68,.10); height: 100%; }
        .insight-title { font-size: 13px; font-weight: 700; color: #344054; margin-bottom: 6px; }
        .insight-chart { position: relative; height: 260px; }
        .ins-kpis { display: grid; grid-template-columns: repeat(auto-fit, minmax(170px, 1fr)); gap: 10px; margin-bottom: 14px; }
        .ins-kpi { border: 1px solid #d5dbe5; border-radius: 12px; padding: 10px 14px; background: #fff; box-shadow: 0 4px 14px rgba(31,42,68,.10); }
        .ins-kpi .l { font-size: 11px; font-weight: 700; letter-spacing: .04em; text-transform: uppercase; color: #6b7a90; }
        .ins-kpi .v { font-size: 22px; font-weight: 800; color: #1f2a44; line-height: 1.2; margin-top: 2px; }
        .ins-kpi .s { font-size: 12px; color: #6b7a90; }
        .ln-follow { max-height: 260px; overflow: auto; }
        .ln-follow td, .ln-follow th { font-size: 12.5px; white-space: nowrap; }
        .ln-follow td { vertical-align: middle; }
        .ln-btn { border-radius: 8px; font-size: 12px; font-weight: 600; padding: 4px 12px; white-space: nowrap; }
        .ln-follow td.n, .ln-follow th.n { text-align: right; }
        .ins-kpi.good .v { color: #1b7a3d; } .ins-kpi.bad .v { color: #b3261e; }
    </style>

    <style>
        .feature-card {
            background: #fff;
            border: 1px solid #d5dbe5;
            border-radius: 12px;
            box-shadow: 0 4px 14px rgba(31, 42, 68, 0.14), 0 1px 3px rgba(31, 42, 68, 0.10);
            transition: transform 0.2s, box-shadow 0.2s, border-color 0.2s;
            cursor: pointer;
            height: 100%;
        }

            .feature-card:hover {
                transform: translateY(-2px);
                border-color: #b3bdd0;
                box-shadow: 0 10px 24px rgba(31, 42, 68, 0.22), 0 2px 6px rgba(31, 42, 68, 0.12);
            }

        /* the link around a card fills its column, so every card in a row has the same height */
        .col-md-4 > a { display: block; height: 100%; }

        .icon-box {
            width: 48px;
            height: 48px;
            border-radius: 50%;
            display: flex;
            align-items: center;
            justify-content: center;
            font-size: 1.5rem;
        }
        /* Muted background tint themes */
        .icon-info-bg {
            background-color: #f0f4ff;
            color: #4361ee;
        }

        .icon-letter-bg {
            background-color: #fbf0ff;
            color: #b5179e;
        }

        .icon-stats-bg {
            background-color: #fff0f5;
            color: #f72585;
        }
    </style>
</asp:Content>

<asp:Content ContentPlaceHolderID="MainContent" ID="Content2" runat="server">

    <asp:Panel runat="server" ID="pnlAdminCards">

        <div class="row g-4 mt-3 mb-3">


            <div class="col-12 col-md-4 ">
                <asp:LinkButton ID="btnAdminNewsletter" runat="server" OnClick="btnAdminNewsletter_Click" CssClass="text-decoration-none text-dark w-100 p-0 text-start ">
            <div class="feature-card p-4 d-flex align-items-center">
                <div class="icon-box icon-letter-bg flex-shrink-0 me-3">
                    <i class="bi bi-file-earmark-text"></i>
                </div>
                <div>
                    <h5 class="fw-bold mb-1 fs-6 text-dark">News Letter</h5>
                    <p class="text-muted mb-0 small">Upload important news, announcements and updates.</p>
                </div>
            </div>
        </asp:LinkButton>
            </div>


            <div class="col-12 col-md-4">
                <asp:LinkButton ID="btnPaymentHistoty" runat="server" OnClick="btnApprovePayment_Click" CssClass="text-decoration-none text-dark w-100 p-0 text-start">
            <div class="feature-card p-4 d-flex align-items-center">
             <div class="icon-box icon-letter-bg flex-shrink-0 me-3">
    <i class="bi bi-receipt"></i>
</div>

                <div>
                    <h5 class="fw-bold mb-1 fs-6 text-dark">Online Donation History</h5>
                    <p class="text-muted mb-0 small">View online payments sent by members and acknowledge or decline them.</p>
                </div>
            </div>
        </asp:LinkButton>
            </div>

                        <div class="col-12 col-md-4">
                <asp:LinkButton ID="btnPublicPaymentHistoty" runat="server" OnClick="btnApprovePublicPayment_Click" CssClass="text-decoration-none text-dark w-100 p-0 text-start">
            <div class="feature-card p-4 d-flex align-items-center">
             <div class="icon-box icon-letter-bg flex-shrink-0 me-3">
    <i class="bi bi-receipt"></i>
</div>

                <div>
                    <h5 class="fw-bold mb-1 fs-6 text-dark">Public  Donation History</h5>
                    <p class="text-muted mb-0 small">View online payments sent by public and acknowledge or decline them.</p>
                </div>
            </div>
        </asp:LinkButton>
            </div>


            <div class="col-12 col-md-4">
                <asp:LinkButton ID="btnMemberList" runat="server" OnClick="btnMemberList_Click" CssClass="text-decoration-none text-dark w-100 p-0 text-start">
            <div class="feature-card p-4 d-flex align-items-center">
             <div class="icon-box icon-info-bg flex-shrink-0 me-3">
    <i class="bi bi-people"></i>
</div>

                <div>
                    <h5 class="fw-bold mb-1 fs-6 text-dark">Member List</h5>
                    <p class="text-muted mb-0 small">Browse and manage all member records.</p>
                </div>
            </div>
        </asp:LinkButton>
            </div>


            <div class="col-12 col-md-4 >
                <asp:LinkButton ID="btnMemberDonationHistory" runat="server" OnClick="btnMemberDonationHistory_Click" CssClass="text-decoration-none text-dark w-100 p-0 text-start">
            <div class="feature-card p-4 d-flex align-items-center">
             <div class="icon-box icon-letter-bg flex-shrink-0 me-3">
    <i class="bi bi-cash-coin"></i>
</div>

                <div>
                    <h5 class="fw-bold mb-1 fs-6 text-dark">Member Donation History</h5>
                    <p class="text-muted mb-0 small">Open the donation history of any member.</p>
                </div>
            </div>
        </asp:LinkButton>
            </div>


            <div class="col-12 col-md-4 ">
                <asp:LinkButton ID="btnCheckNewUpdates" runat="server" OnClick="btnCheckNewUpdates_Click" CssClass="text-decoration-none text-dark w-100 p-0 text-start">
            <div class="feature-card p-4 d-flex align-items-center">
             <div class="icon-box icon-letter-bg flex-shrink-0 me-3">
    <i class="bi bi-eye"></i>
</div>

                <div>
                    <h5 class="fw-bold mb-1 fs-6 text-dark">Check New Updates</h5>
                    <p class="text-muted mb-0 small">Review members' pending profile update requests.</p>
                </div>
            </div>
        </asp:LinkButton>
            </div>


            <div class="col-12 col-md-4">
                <asp:LinkButton ID="btnNewRequest" runat="server" OnClick="btnNewRequest_Click" CssClass="text-decoration-none text-dark w-100 p-0 text-start">
            <div class="feature-card p-4 d-flex align-items-center">
             <div class="icon-box icon-info-bg flex-shrink-0 me-3">
    <i class="bi bi-person-plus"></i>
</div>

                <div>
                    <h5 class="fw-bold mb-1 fs-6 text-dark">New Request</h5>
                    <p class="text-muted mb-0 small">Review new member registration requests.</p>
                </div>
            </div>
        </asp:LinkButton>
            </div>


            <div class="col-12 col-md-4">
                <asp:LinkButton ID="btnOver18" runat="server" OnClick="btnOver18_Click" CssClass="text-decoration-none text-dark w-100 p-0 text-start ">
            <div class="feature-card p-4 d-flex align-items-center">
             <div class="icon-box icon-stats-bg flex-shrink-0 me-3">
    <i class="bi bi-person-check"></i>
</div>

                <div>
                    <h5 class="fw-bold mb-1 fs-6 text-dark">Over 18, Non-Member</h5>
                    <p class="text-muted mb-0 small">Children aged 18+ who are not yet registered as members.</p>
                </div>
            </div>
        </asp:LinkButton>
            </div>


            <div class="col-12 col-md-4 ">
                <asp:LinkButton ID="btnAdminIdCard" runat="server" OnClick="btnIdCard_Click" CssClass="text-decoration-none text-dark w-100 p-0 text-start ">
            <div class="feature-card p-4 d-flex align-items-center">
             <div class="icon-box icon-letter-bg flex-shrink-0 me-3">
    <i class="bi bi-person-badge"></i>
</div>

                <div>
                    <h5 class="fw-bold mb-1 fs-6 text-dark">Member ID Card</h5>
                    <p class="text-muted mb-0 small">View, print or download any member's ID card as a PDF.</p>
                </div>
            </div>
        </asp:LinkButton>
            </div>


            <div class="col-12 col-md-4 ">
                <asp:LinkButton ID="btnPasskeysAdmin" runat="server" OnClick="btnPasskeys_Click" CssClass="text-decoration-none text-dark w-100 p-0 text-start">
            <div class="feature-card p-4 d-flex align-items-center">
             <div class="icon-box icon-info-bg flex-shrink-0 me-3">
    <i class="bi bi-fingerprint"></i>
</div>

                <div>
                    <h5 class="fw-bold mb-1 fs-6 text-dark">Fingerprint Login</h5>
                    <p class="text-muted mb-0 small">Sign in with your phone's fingerprint or face, without typing a password.</p>
                </div>
            </div>
        </asp:LinkButton>
            </div>



            <div class="col-12 col-md-4 ">
                <asp:LinkButton ID="btnEmailHistory" runat="server" OnClick="btnEmailHistory_Click" CssClass="text-decoration-none text-dark w-100 p-0 text-start">
            <div class="feature-card p-4 d-flex align-items-center">
             <div class="icon-box icon-letter-bg flex-shrink-0 me-3">
    <i class="bi bi-envelope-paper"></i>
</div>

                <div>
                    <h5 class="fw-bold mb-1 fs-6 text-dark">Email History</h5>
                    <p class="text-muted mb-0 small">See every email sent to members: what kind, to whom, by which user, and whether it was sent.</p>
                </div>
            </div>
        </asp:LinkButton>
            </div>


            <div class="col-12 col-md-4">
                <asp:LinkButton ID="btnWhatsAppHistory" runat="server" OnClick="btnWhatsAppHistory_Click" CssClass="text-decoration-none text-dark w-100 p-0 text-start">
            <div class="feature-card p-4 d-flex align-items-center">
             <div class="icon-box icon-info-bg flex-shrink-0 me-3">
    <i class="bi bi-whatsapp"></i>
</div>

                <div>
                    <h5 class="fw-bold mb-1 fs-6 text-dark">WhatsApp History</h5>
                    <p class="text-muted mb-0 small">See the WhatsApp messages sent to members and send a test message.</p>
                </div>
            </div>
        </asp:LinkButton>
            </div>

            <div class="col-12 col-md-4 ">
                <asp:LinkButton ID="btnVouchers" runat="server" OnClick="btnVouchers_Click" CssClass="text-decoration-none text-dark w-100 p-0 text-start">
            <div class="feature-card p-4 d-flex align-items-center">
             <div class="icon-box icon-stats-bg flex-shrink-0 me-3">
    <i class="bi bi-receipt"></i>
</div>

                <div>
                    <h5 class="fw-bold mb-1 fs-6 text-dark">Vouchers</h5>
                    <p class="text-muted mb-0 small">Voucher list: view, print and manage payment, receipt and journal vouchers.</p>
                </div>
            </div>
        </asp:LinkButton>
            </div>

            <div class="col-12 col-md-4 ">
                <asp:LinkButton ID="btnLoanRegister" runat="server" OnClick="btnLoanRegister_Click" CssClass="text-decoration-none text-dark w-100 p-0 text-start">
            <div class="feature-card p-4 d-flex align-items-center">
             <div class="icon-box icon-letter-bg flex-shrink-0 me-3">
    <i class="bi bi-cash-coin"></i>
</div>

                <div>
                    <h5 class="fw-bold mb-1 fs-6 text-dark">Loan Register</h5>
                    <p class="text-muted mb-0 small">Every loan (members, students, staff): issue, recovery, guarantors and balance.</p>
                </div>
            </div>
        </asp:LinkButton>
            </div>

            <div class="col-12 col-md-4">
                <asp:LinkButton ID="btnLoanReports" runat="server" OnClick="btnLoanReports_Click" CssClass="text-decoration-none text-dark w-100 p-0 text-start">
            <div class="feature-card p-4 d-flex align-items-center">
             <div class="icon-box icon-info-bg flex-shrink-0 me-3">
    <i class="bi bi-bar-chart-line"></i>
</div>

                <div>
                    <h5 class="fw-bold mb-1 fs-6 text-dark">Loan Reports</h5>
                    <p class="text-muted mb-0 small">Loan issued and received by month, final loan position, guarantors and borrower detail, with Excel.</p>
                </div>
            </div>
        </asp:LinkButton>
            </div>

        </div>

        <%-- member insights for the office: KPIs and charts by type (Member, DOJ, Overseas) --%>
        <asp:Panel runat="server" ID="pnlMemberInsights" CssClass="mt-4">
            <div class="d-flex justify-content-between align-items-center mb-2">
                <h6 class="fw-bold mb-0"><i class="bi bi-people-fill me-1 text-primary"></i> Member insights <span class="text-muted fw-normal small">- Member, DOJ and Overseas</span></h6>
            </div>
            <asp:Literal ID="litMemberKpis" runat="server"></asp:Literal>
            <div class="row g-3">
                <div class="col-lg-4">
                    <div class="insight-card"><div class="insight-title">Active members by type</div><div class="insight-chart"><canvas id="mbTypes"></canvas></div></div>
                </div>
                <div class="col-lg-4">
                    <div class="insight-card"><div class="insight-title">Active and inactive by type</div><div class="insight-chart"><canvas id="mbStatus"></canvas></div></div>
                </div>
                <div class="col-lg-4">
                    <div class="insight-card"><div class="insight-title">Members added, last 12 months</div><div class="insight-chart"><canvas id="mbMonths"></canvas></div></div>
                </div>
            </div>
        </asp:Panel>

        <%-- donation insights for the office: KPIs, by nature, last 12 months, top donors, highest fee dues --%>
        <asp:Panel runat="server" ID="pnlInsights" CssClass="mt-4">
            <div class="d-flex justify-content-between align-items-center mb-2">
                <h6 class="fw-bold mb-0"><i class="bi bi-graph-up-arrow me-1 text-primary"></i> Donation insights <span class="text-muted fw-normal small">- fiscal year <asp:Literal ID="litFy" runat="server"></asp:Literal> (Jul-Jun), locked receipts</span></h6>
            </div>
            <asp:Literal ID="litInsightKpis" runat="server"></asp:Literal>
            <div class="row g-3">
                <div class="col-lg-4">
                    <div class="insight-card"><div class="insight-title">This fiscal year by nature</div><div class="insight-chart"><canvas id="dbNature"></canvas></div></div>
                </div>
                <div class="col-lg-8">
                    <div class="insight-card"><div class="insight-title">Last 12 months</div><div class="insight-chart"><canvas id="dbMonths"></canvas></div></div>
                </div>
                <div class="col-lg-6">
                    <div class="insight-card"><div class="insight-title">Top donors this fiscal year</div><div class="insight-chart"><canvas id="dbDonors"></canvas></div></div>
                </div>
                <div class="col-lg-6">
                    <div class="insight-card"><div class="insight-title">Highest unpaid monthly fee</div><div class="insight-chart"><canvas id="dbDues"></canvas></div></div>
                </div>
            </div>
        </asp:Panel>

        <%-- loan insights for the roles that may open the Loan Register; borrower names for the Admin only --%>
        <asp:Panel runat="server" ID="pnlLoanInsights" CssClass="mt-4" Visible="false">
            <div class="d-flex justify-content-between align-items-center mb-2">
                <h6 class="fw-bold mb-0"><i class="bi bi-cash-coin me-1 text-primary"></i> Loan insights <span class="text-muted fw-normal small">- same figures as the Loan Register</span></h6>
                <a href="LoanRegister.aspx" class="btn btn-primary btn-sm ln-btn"><i class="bi bi-journal-text me-1"></i> Loan Register</a>
            </div>
            <asp:Literal ID="litLoanKpis" runat="server"></asp:Literal>
            <div class="row g-3">
                <div class="col-lg-4">
                    <div class="insight-card"><div class="insight-title">Outstanding by category</div><div class="insight-chart"><canvas id="lnCats"></canvas></div></div>
                </div>
                <div class="col-lg-8">
                    <div class="insight-card"><div class="insight-title">Paid out and recovered, last 12 months</div><div class="insight-chart"><canvas id="lnMonths"></canvas></div></div>
                </div>
                <div class="col-12">
                    <div class="insight-card"><div class="insight-title">Loans to follow up: nothing recovered for 3 months or more (longest first)</div>
                        <div class="ln-follow"><asp:Literal ID="litLoanFollow" runat="server"></asp:Literal></div></div>
                </div>
            </div>
        </asp:Panel>

    </asp:Panel>

    <asp:Panel runat="server" ID="pnlMemberCards">

        <div class="row g-4 mt-3">

            <div class="col-12 col-md-4">
                <asp:LinkButton ID="btnUpdateInfo" runat="server" OnClick="btnUpdateInfo_Click" CssClass="text-decoration-none text-dark w-100 p-0 text-start">
                <div class="feature-card p-4 d-flex align-items-center">
                    <div class="icon-box icon-info-bg flex-shrink-0 me-3">
                        <i class="bi bi-info-circle"></i>
                    </div>
                    <div>
                        <h5 class="fw-bold mb-1 fs-6 text-dark">Update Information</h5>
                        <p class="text-muted mb-0 small">Manage and update your personal and professional details in one place.</p>
                    </div>
                </div>
            </asp:LinkButton>
            </div>

            <div class="col-12 col-md-4">
                <asp:LinkButton ID="btnNewsletter" runat="server" OnClick="btnNewsletter_Click" CssClass="text-decoration-none text-dark w-100 p-0 text-start ">
                <div class="feature-card p-4 d-flex align-items-center">
                    <div class="icon-box icon-letter-bg flex-shrink-0 me-3">
                        <i class="bi bi-file-earmark-text"></i>
                    </div>
                    <div>
                        <h5 class="fw-bold mb-1 fs-6 text-dark">News Letter</h5>
                        <p class="text-muted mb-0 small">Stay informed with the latest news, announcements and updates.</p>
                    </div>
                </div>
            </asp:LinkButton>
            </div>

            <div class="col-12 col-md-4">
                <asp:LinkButton ID="btnFinancials" runat="server" OnClick="btnFinancials_Click" CssClass="text-decoration-none text-dark w-100 p-0 text-start ">
                <div class="feature-card p-4 d-flex align-items-center">
                    <div class="icon-box icon-stats-bg flex-shrink-0 me-3">
                        <i class="bi bi-pie-chart"></i>
                    </div>
                    <div>
                        <h5 class="fw-bold mb-1 fs-6 text-dark">Financial Statistics</h5>
                        <p class="text-muted mb-0 small">Monitor and analyze your financial performance with real-time insights.</p>
                    </div>
                </div>
            </asp:LinkButton>
            </div>

            <div class="col-12 col-md-4 ">
                <asp:LinkButton ID="btnIdCard" runat="server" OnClick="btnIdCard_Click" CssClass="text-decoration-none text-dark w-100 p-0 text-start">
                <div class="feature-card p-4 d-flex align-items-center">
                    <div class="icon-box icon-letter-bg flex-shrink-0 me-3">
                        <i class="bi bi-person-badge"></i>
                    </div>
                    <div>
                        <h5 class="fw-bold mb-1 fs-6 text-dark">Member ID Card</h5>
                        <p class="text-muted mb-0 small">View, print or download your membership ID card as a PDF.</p>
                    </div>
                </div>
            </asp:LinkButton>
            </div>

            <div class="col-12 col-md-4">
                <asp:LinkButton ID="btnPasskeysMember" runat="server" OnClick="btnPasskeys_Click" CssClass="text-decoration-none text-dark w-100 p-0 text-start">
                <div class="feature-card p-4 d-flex align-items-center">
                    <div class="icon-box icon-info-bg flex-shrink-0 me-3">
                        <i class="bi bi-fingerprint"></i>
                    </div>
                    <div>
                        <h5 class="fw-bold mb-1 fs-6 text-dark">Fingerprint Login</h5>
                        <p class="text-muted mb-0 small">Sign in with your phone's fingerprint or face, without typing a password.</p>
                    </div>
                </div>
            </asp:LinkButton>
            </div>

        </div>

    </asp:Panel>

    <script>
        // Member insights (office): called from the server with the members per type and the members added per month
        function mbDraw(d) {
            if (!window.Chart || !d) return;
            var num = function (v) { return Number(v).toLocaleString('en-US'); };
            var col = ['#2c7be5', '#1b9e5a', '#f2a900'];
            ['mbTypes', 'mbStatus', 'mbMonths'].forEach(function (id) { var c = Chart.getChart(id); if (c) c.destroy(); });
            var el = function (id) { return document.getElementById(id); };
            var legend = { position: 'bottom', labels: { boxWidth: 12, font: { size: 11 } } };

            if (el('mbTypes'))
                new Chart(el('mbTypes'), { type: 'doughnut',
                    data: { labels: d.types.labels, datasets: [{ data: d.types.active, backgroundColor: col, borderWidth: 2, borderColor: '#fff' }] },
                    options: { maintainAspectRatio: false, cutout: '58%', plugins: { legend: legend, tooltip: { callbacks: { label: function (c) {
                        var sum = c.dataset.data.reduce(function (a, b) { return a + b; }, 0);
                        return c.label + ': ' + num(c.parsed) + ' (' + (sum ? Math.round(c.parsed * 100 / sum) : 0) + '%)'; } } } } } });

            if (el('mbStatus'))
                new Chart(el('mbStatus'), { type: 'bar',
                    data: { labels: d.types.labels, datasets: [
                        { label: 'Active', data: d.types.active, backgroundColor: '#1b9e5a', borderRadius: 3 },
                        { label: 'Inactive', data: d.types.inactive, backgroundColor: '#e5533d', borderRadius: 3 }] },
                    options: { maintainAspectRatio: false, plugins: { legend: legend },
                        scales: { x: { grid: { display: false } }, y: { beginAtZero: true, ticks: { callback: num, precision: 0 } } } } });

            if (el('mbMonths'))
                new Chart(el('mbMonths'), { type: 'bar',
                    data: { labels: d.months.labels, datasets: [
                        { label: 'Member', data: d.months.member, backgroundColor: col[0], borderRadius: 3 },
                        { label: 'DOJ', data: d.months.doj, backgroundColor: col[1], borderRadius: 3 },
                        { label: 'Overseas', data: d.months.overseas, backgroundColor: col[2], borderRadius: 3 }] },
                    options: { maintainAspectRatio: false, plugins: { legend: legend },
                        scales: { x: { stacked: true, grid: { display: false } }, y: { stacked: true, beginAtZero: true, ticks: { precision: 0 } } } } });
        }

        // Loan insights (office): called from the server with the balance per category and the amounts per month
        function lnDraw(d) {
            if (!window.Chart || !d) return;
            var rs = function (v) { return 'Rs. ' + Number(v).toLocaleString('en-US'); };
            var num = function (v) { return Number(v).toLocaleString('en-US'); };
            ['lnCats', 'lnMonths'].forEach(function (id) { var c = Chart.getChart(id); if (c) c.destroy(); });
            var el = function (id) { return document.getElementById(id); };
            var legend = { position: 'bottom', labels: { boxWidth: 12, font: { size: 11 } } };

            if (el('lnCats') && d.cats.values.length)
                new Chart(el('lnCats'), { type: 'doughnut',
                    data: { labels: d.cats.labels, datasets: [{ data: d.cats.values, backgroundColor: ['#2c7be5', '#1b9e5a', '#f2a900', '#8e44ad', '#6c757d'], borderWidth: 2, borderColor: '#fff' }] },
                    options: { maintainAspectRatio: false, cutout: '58%', plugins: { legend: legend, tooltip: { callbacks: { label: function (c) {
                        var sum = c.dataset.data.reduce(function (a, b) { return a + b; }, 0);
                        return c.label + ': ' + rs(c.parsed) + ' (' + (sum ? Math.round(c.parsed * 100 / sum) : 0) + '%)'; } } } } } });

            if (el('lnMonths'))
                new Chart(el('lnMonths'), { type: 'bar',
                    data: { labels: d.months.labels, datasets: [
                        { label: 'Paid out', data: d.months.paid, backgroundColor: '#f2a900', borderRadius: 3 },
                        { label: 'Recovered', data: d.months.received, backgroundColor: '#1b9e5a', borderRadius: 3 }] },
                    options: { maintainAspectRatio: false, plugins: { legend: legend, tooltip: { callbacks: { label: function (c) { return c.dataset.label + ': ' + rs(c.parsed.y); } } } },
                        scales: { x: { grid: { display: false } }, y: { beginAtZero: true, ticks: { callback: num } } } } });
        }

        // Donation insights (office): called from the server with the data of the fiscal year
        function dbDraw(d) {
            if (!window.Chart || !d) return;
            var rs = function (v) { return 'Rs. ' + Number(v).toLocaleString('en-US'); };
            var num = function (v) { return Number(v).toLocaleString('en-US'); };
            var pal = ['#2c7be5', '#1b9e5a', '#f2a900', '#8e44ad', '#e5533d', '#17a2b8', '#6c757d', '#d63384', '#795548', '#00897b'];
            ['dbNature', 'dbMonths', 'dbDonors', 'dbDues'].forEach(function (id) { var c = Chart.getChart(id); if (c) c.destroy(); });
            var el = function (id) { return document.getElementById(id); };
            var legend = { position: 'bottom', labels: { boxWidth: 12, font: { size: 11 } } };

            if (el('dbNature') && d.nature.values.length)
                new Chart(el('dbNature'), { type: 'doughnut',
                    data: { labels: d.nature.labels, datasets: [{ data: d.nature.values, backgroundColor: pal.slice(0, d.nature.values.length), borderWidth: 2, borderColor: '#fff' }] },
                    options: { maintainAspectRatio: false, cutout: '58%', plugins: { legend: legend, tooltip: { callbacks: { label: function (c) {
                        var sum = c.dataset.data.reduce(function (a, b) { return a + b; }, 0);
                        return c.label + ': ' + rs(c.parsed) + ' (' + (sum ? Math.round(c.parsed * 100 / sum) : 0) + '%)'; } } } } } });

            if (el('dbMonths'))
                new Chart(el('dbMonths'), { type: 'bar',
                    data: { labels: d.months.labels, datasets: [
                        { label: 'Monthly fee', data: d.months.fee, backgroundColor: '#1b9e5a', borderRadius: 3 },
                        { label: 'Other donations', data: d.months.other, backgroundColor: '#2c7be5', borderRadius: 3 }] },
                    options: { maintainAspectRatio: false, plugins: { legend: legend, tooltip: { callbacks: { label: function (c) { return c.dataset.label + ': ' + rs(c.parsed.y); } } } },
                        scales: { x: { stacked: true, grid: { display: false } }, y: { stacked: true, beginAtZero: true, ticks: { callback: num } } } } });

            // horizontal bars of members: a click opens that member's Donation History
            function memberBars(id, block, color, label) {
                if (!el(id) || !block.values.length) return;
                new Chart(el(id), { type: 'bar',
                    data: { labels: block.labels, datasets: [{ label: label, data: block.values, backgroundColor: color, borderRadius: 3 }] },
                    options: { indexAxis: 'y', maintainAspectRatio: false,
                        onClick: function (e, items) { if (items.length) window.location.href = 'MemberFeeReceipt?id=' + block.ids[items[0].index]; },
                        onHover: function (e, items) { e.native.target.style.cursor = items.length ? 'pointer' : 'default'; },
                        plugins: { legend: { display: false }, tooltip: { callbacks: { label: function (c) { return rs(c.parsed.x); } } } },
                        scales: { x: { beginAtZero: true, ticks: { callback: num } }, y: { ticks: { font: { size: 11 } } } } } });
            }
            memberBars('dbDonors', d.donors, '#1b9e5a', 'Donated');
            memberBars('dbDues', d.dues, '#e5533d', 'Dues');
        }
    </script>

</asp:Content>
