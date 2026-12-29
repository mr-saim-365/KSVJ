<%@ Page Title="Ask Your Data" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="AskData.aspx.cs" Inherits="Admin_AskData" EnableEventValidation="false" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style type="text/css">
        .aq-page { --navy: #2c3e50; --ink: #1f2a44; --muted: #5b6477; --line: #dde2ec; --accent: #1d4ed8; --warn-s: #fdeccd; --bad-s: #fbe0dd; }
        .aq-page * { box-sizing: border-box; }
        .aq-card { background: #fff; border: 1px solid var(--line); border-radius: 12px; padding: 16px 18px; margin: 0 0 14px; box-shadow: 0 1px 3px rgba(0,0,0,.05); }
        .aq-card h3 { margin: 0 0 2px; font-size: 16px; font-weight: 800; color: var(--navy); }
        .aq-sub { font-size: 12.5px; color: var(--muted); }
        .aq-ask { display: flex; gap: 10px; align-items: stretch; margin-top: 10px; }
        .aq-ask textarea { flex: 1 1 auto; min-height: 60px; resize: vertical; border: 1px solid #c9d0de; border-radius: 10px; padding: 10px 12px; font-size: 14px; line-height: 1.4; }
        .aq-ask textarea:focus { outline: 2px solid rgba(29,78,216,.3); border-color: var(--accent); }
        .aq-btn { display: inline-flex; align-items: center; justify-content: center; gap: 6px; padding: 8px 18px; font-size: 13px; font-weight: 700; border-radius: 10px; border: 1px solid #d3d1c7; background: #fff; color: var(--ink) !important; cursor: pointer; text-decoration: none !important; }
        .aq-btn.primary { background: var(--navy); color: #fff !important; border-color: var(--navy); min-width: 110px; }
        .aq-btn.small { padding: 5px 12px; font-size: 12px; border-radius: 8px; }
        .aq-chips { display: flex; flex-wrap: wrap; gap: 8px; margin-top: 10px; }
        .aq-chip { padding: 4px 12px; border-radius: 999px; background: #eef2fb; color: #26407a !important; border: 1px solid #d5def2; font-size: 12px; cursor: pointer; text-decoration: none !important; }
        .aq-chip:hover { background: #dfe8fb; }
        .aq-row { display: flex; flex-wrap: wrap; align-items: center; gap: 8px 16px; margin-top: 10px; font-size: 12.5px; color: var(--muted); }
        .aq-row label { margin: 0 0 0 4px; font-weight: 600; color: var(--ink); cursor: pointer; }
        .aq-note { padding: 10px 14px; border-radius: 10px; font-size: 13px; margin: 0 0 14px; }
        .aq-note.warn { background: var(--warn-s); color: #6d4208; border: 1px solid #f0dca0; }
        .aq-note.bad { background: var(--bad-s); color: #8f1d12; border: 1px solid #f4bdb7; }
        .aq-note.info { background: #e8f0fb; color: #1e4f86; border: 1px solid #c6d9f2; }
        .aq-meta { font-size: 12px; color: var(--muted); margin: 6px 0 10px; }
        .aq-scroll { overflow: auto; max-height: 70vh; border: 1px solid var(--line); border-radius: 10px; }
        table.aq-tbl { width: 100%; border-collapse: separate; border-spacing: 0; font-size: 12.5px; }
        table.aq-tbl th { position: sticky; top: 0; z-index: 2; background: var(--navy); color: #fff; padding: 8px 10px; text-align: left; font-size: 11.5px; font-weight: 700; white-space: nowrap; }
        table.aq-tbl td { padding: 6px 10px; border-bottom: 1px solid #eef1f6; white-space: nowrap; }
        table.aq-tbl tr:nth-child(even) td { background: #fafbfd; }
        table.aq-tbl th.n, table.aq-tbl td.n { text-align: right; font-variant-numeric: tabular-nums; }
        table.aq-tbl tr:hover td { background: #f1f0fc; }
        .aq-actions { display: flex; flex-wrap: wrap; gap: 8px; margin: 12px 0 0; }
        pre.aq-sql { background: #0f172a; color: #e2e8f0; padding: 12px 14px; border-radius: 10px; font-size: 12px; line-height: 1.5; overflow: auto; margin: 10px 0 0; white-space: pre-wrap; }
        .aq-sum { margin: 12px 0 0; padding: 12px 16px; background: #f4f8ff; border: 1px solid #d5e2fb; border-radius: 10px; font-size: 13px; }
        .aq-sum ul { margin: 6px 0 0; padding-left: 18px; } .aq-sum li { margin: 3px 0; }
        .aq-assume { font-size: 12.5px; color: #6d4208; background: var(--warn-s); border-radius: 8px; padding: 6px 10px; margin: 8px 0 0; }
        @media (max-width: 700px) { .aq-ask { flex-direction: column; } }
        @media print { body * { visibility: hidden; } .aq-result, .aq-result * { visibility: visible; } .aq-result { position: absolute; left: 0; top: 0; width: 100%; } .aq-noprint { display: none !important; } .aq-scroll { max-height: none; overflow: visible; } }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="aq-page">
        <h4 class="mb-3">Ask Your Data</h4>

        <asp:Literal ID="litSetup" runat="server" EnableViewState="false"></asp:Literal>

        <div class="aq-card aq-noprint">
            <h3>What do you want to know?</h3>
            <div class="aq-sub">Type a question in English, Urdu or Roman Urdu. The assistant looks at members, member fees, vouchers and accounts. It only reads; it never changes anything.</div>
            <div class="aq-ask">
                <asp:TextBox ID="txtQ" runat="server" TextMode="MultiLine" Rows="2" MaxLength="800" placeholder="For example: members with the highest unpaid fees"></asp:TextBox>
                <asp:Button ID="btnAsk" runat="server" CssClass="aq-btn primary" Text="Ask" OnClick="btnAsk_Click" />
            </div>
            <div class="aq-chips">
                <a href="#" class="aq-chip" data-q="Top 20 members with the highest unpaid monthly fees">Highest unpaid fees</a>
                <a href="#" class="aq-chip" data-q="How many active members do we have, by gender?">Active members by gender</a>
                <a href="#" class="aq-chip" data-q="Total receipts and payments by month for this year">Receipts and payments by month</a>
                <a href="#" class="aq-chip" data-q="Vouchers not yet posted, oldest first">Unposted vouchers</a>
                <a href="#" class="aq-chip" data-q="Top 10 expense accounts this year">Top expense accounts</a>
                <a href="#" class="aq-chip" data-q="Members whose mobile number is missing">Members without mobile number</a>
            </div>
            <div class="aq-row">
                <asp:CheckBox ID="chkFollow" runat="server" Checked="true" Text="Treat my next question as a follow-up (it can say &quot;same for last month&quot;)" />
                <asp:LinkButton ID="lnkNew" runat="server" CssClass="aq-btn small" Text="Start a new topic" OnClick="lnkNew_Click"></asp:LinkButton>
                <asp:Literal ID="litUsage" runat="server" EnableViewState="false"></asp:Literal>
            </div>
        </div>

        <asp:HiddenField ID="hfPrevQ" runat="server" />
        <asp:HiddenField ID="hfPrevSql" runat="server" />
        <asp:Literal ID="litMsg" runat="server" EnableViewState="false"></asp:Literal>

        <asp:Panel ID="pnlResult" runat="server" Visible="false" CssClass="aq-result">
            <div class="aq-card">
                <h3><asp:Literal ID="litTitle" runat="server" EnableViewState="false"></asp:Literal></h3>
                <div class="aq-sub"><asp:Literal ID="litExplain" runat="server" EnableViewState="false"></asp:Literal></div>
                <asp:Literal ID="litAssume" runat="server" EnableViewState="false"></asp:Literal>
                <div class="aq-meta"><asp:Literal ID="litMeta" runat="server" EnableViewState="false"></asp:Literal></div>
                <asp:Literal ID="litTable" runat="server" EnableViewState="false"></asp:Literal>
                <div class="aq-actions aq-noprint">
                    <asp:LinkButton ID="lnkExcel" runat="server" CssClass="aq-btn small" Text="&#11015; Excel" OnClick="lnkExcel_Click"></asp:LinkButton>
                    <a href="#" class="aq-btn small" onclick="window.print(); return false;">&#128424; Print</a>
                    <asp:Button ID="btnSummarise" runat="server" CssClass="aq-btn small" Text="Summarise these rows" OnClick="btnSummarise_Click" ToolTip="Sends up to 40 of these rows to the AI service so it can write a short summary" />
                    <a href="#" class="aq-btn small" onclick="var p=document.getElementById('aqSql'); p.style.display = (p.style.display==='none' ? 'block' : 'none'); return false;">Show the query</a>
                </div>
                <pre class="aq-sql" id="aqSql" style="display:none"><asp:Literal ID="litSql" runat="server" EnableViewState="false"></asp:Literal></pre>
                <asp:Literal ID="litSummary" runat="server" EnableViewState="false"></asp:Literal>
                <div class="aq-sub aq-noprint" style="margin-top:10px">Your question and the list of data fields go to the AI service to write the query. The rows themselves stay on your server unless you press "Summarise these rows". Check important figures against the normal reports before you rely on them. Drag a column heading out of the table to hide that column (Excel follows).</div>
            </div>
        </asp:Panel>
    </div>

    <script type="text/javascript">
        (function () {
            var q = document.getElementById('<%= txtQ.ClientID %>'), go = document.getElementById('<%= btnAsk.ClientID %>');
            document.addEventListener('click', function (e) {
                var c = e.target.closest ? e.target.closest('.aq-chip') : null;
                if (!c) return;
                e.preventDefault(); q.value = c.getAttribute('data-q'); go.click();
            });
            q.addEventListener('keydown', function (e) { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); go.click(); } });
        })();
    </script>
</asp:Content>
