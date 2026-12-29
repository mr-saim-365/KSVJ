<%@ Page Title="Election Result" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="ElectionResult.aspx.cs" Inherits="Admin_ElectionResult" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .er-page { background: #fff; border: 1px solid #d9dee5; border-radius: 8px; padding: 14px; }
        .er-filters { background: #f6f8fb; border: 1px solid #e3e8ef; border-radius: 8px; padding: 10px 12px; margin-bottom: 12px; }
        .er-filters label { font-size: 12px; font-weight: 600; color: #52667d; margin-bottom: 2px; }
        .er-kpis { display: grid; grid-template-columns: repeat(auto-fit, minmax(170px, 1fr)); gap: 10px; margin-bottom: 14px; }
        .er-kpi { border: 1px solid #d5dbe5; border-radius: 12px; padding: 10px 14px; background: #fff; box-shadow: 0 4px 14px rgba(31,42,68,.10); }
        .er-kpi .l { font-size: 11px; font-weight: 700; letter-spacing: .04em; text-transform: uppercase; color: #6b7a90; }
        .er-kpi .v { font-size: 24px; font-weight: 800; color: #1f2a44; line-height: 1.2; }
        .er-kpi .s { font-size: 12px; color: #6b7a90; }
        .er-pos { border: 1px solid #d5dbe5; border-radius: 10px; margin-bottom: 14px; overflow: hidden; }
        .er-pos-h { background: #0d1f3c; color: #fff; padding: 8px 14px; display: flex; justify-content: space-between; flex-wrap: wrap; gap: 6px; }
        .er-table { width: 100%; border-collapse: collapse; }
        .er-table th { background: #eef1f6; font-size: 12px; text-align: left; padding: 6px 10px; border-bottom: 1px solid #d5dbe5; }
        .er-table td { padding: 6px 10px; border-bottom: 1px solid #edf0f5; vertical-align: middle; }
        .er-table tr.lead td { background: #effaf3; }
        .er-table tr.out td { color: #8a94a3; text-decoration: line-through; }
        .er-bar { height: 8px; border-radius: 4px; background: #1b9e5a; min-width: 2px; }
        .er-n { text-align: right; white-space: nowrap; }
        .er-badge { font-size: 11px; font-weight: 700; padding: 1px 8px; border-radius: 10px; background: #e3ecfb; color: #1c4fa0; }
        .er-badge.g { background: #d9f2e3; color: #14683a; } .er-badge.r { background: #fde3e1; color: #b3261e; }
        .er-steps { display: flex; flex-wrap: wrap; gap: 8px; margin-bottom: 12px; }
        .er-steps span { border: 1px solid #d5dbe5; border-radius: 20px; padding: 4px 14px; font-size: 12px; font-weight: 700; color: #6b7a90; }
        .er-steps span.done { background: #d9f2e3; border-color: #b7e4c9; color: #14683a; }
        .er-win { display: grid; grid-template-columns: repeat(auto-fill, minmax(230px, 1fr)); gap: 10px; padding: 12px; }
        .er-win .w { display: flex; gap: 10px; align-items: center; border: 1px solid #d5dbe5; border-radius: 10px; padding: 8px; }
        .er-win img { width: 56px; height: 56px; border-radius: 50%; object-fit: cover; }
        .er-win .p { font-size: 11px; font-weight: 700; text-transform: uppercase; color: #14683a; }
        .er-win .n { font-weight: 700; color: #1f2a44; }
        .er-win .s { font-size: 12px; color: #6b7a90; }
        .er-sign { display: none; }
        @media print {
            .er-sign { display: flex; justify-content: space-between; margin-top: 60px; }
            .er-sign span { border-top: 1px solid #000; padding-top: 4px; width: 28%; text-align: center; font-size: 12px; }
            .er-steps { display: none; }
            @page { size: A4 portrait; margin: 10mm; }
            body * { visibility: hidden !important; }
            #erPrintArea, #erPrintArea * { visibility: visible !important; }
            #erPrintArea { position: absolute; left: 0; top: 0; width: 100%; }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid">
        <div class="er-page">

            <div class="d-flex justify-content-between align-items-center flex-wrap gap-2 mb-2">
                <h5 class="mb-0"><i class="fa-solid fa-chart-column me-1"></i> Election Result</h5>
                <asp:HyperLink ID="hlVoting" runat="server" NavigateUrl="~/Admin/ElectionVoting.aspx" CssClass="btn btn-outline-secondary btn-sm"><i class="fa-solid fa-check-to-slot me-1"></i> Election Voting</asp:HyperLink>
            </div>

            <div class="er-filters">
                <div class="row g-2 align-items-end">
                    <div class="col-12 col-md-3">
                        <label>Election Year</label>
                        <asp:DropDownList ID="ddlElectionYear" runat="server" CssClass="chzn-select" data-chosen-width="100%" />
                    </div>
                    <div class="col-12 col-md-9 d-flex flex-wrap gap-2">
                        <asp:LinkButton ID="btnShow" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnShow_Click"><i class="fa-solid fa-table-list me-1"></i> Show</asp:LinkButton>
                        <button type="button" id="btnPrint" runat="server" class="btn btn-outline-secondary btn-sm" onclick="window.print();" visible="false"><i class="fa-solid fa-print me-1"></i> Print</button>
                        <asp:LinkButton ID="btnExcel" runat="server" CssClass="btn btn-success btn-sm" OnClick="btnExcel_Click"><i class="fa-solid fa-file-excel me-1"></i> Excel</asp:LinkButton>
                        <asp:LinkButton ID="btnPaper" runat="server" CssClass="btn btn-outline-primary btn-sm" OnClick="btnPaper_Click" Visible="false"><i class="fa-solid fa-keyboard me-1"></i> Paper votes / winners</asp:LinkButton>
                        <asp:LinkButton ID="btnDeclare" runat="server" CssClass="btn btn-warning btn-sm" OnClick="btnDeclare_Click" Visible="false"
                            OnClientClick="return ShowConfirm(this,'Declare the result?','The winners are marked from the votes entered so far, replacing any marked before. You can declare again while the year is open.','question','Declare','#0d6efd');"><i class="fa-solid fa-trophy me-1"></i> Declare Result</asp:LinkButton>
                        <asp:LinkButton ID="btnClose" runat="server" CssClass="btn btn-danger btn-sm" OnClick="btnClose_Click" Visible="false"
                            OnClientClick="return ShowConfirm(this,'Close this election year?','Check the Elected members first. A closed year cannot be opened again: no more votes, candidates or changes.','warning','Close the year','#d33');"><i class="fa-solid fa-lock me-1"></i> Close Election Year</asp:LinkButton>
                    </div>
                </div>
            </div>

            <asp:Literal ID="litMsg" runat="server" />

            <asp:Panel ID="pnlEntry" runat="server" Visible="false" CssClass="er-pos">
                <div class="er-pos-h"><span><b>Paper votes and winners</b></span><span>Type the hand-counted total of each candidate</span></div>
                <table class="er-table">
                    <thead>
                        <tr><th>Position</th><th>Candidate</th><th class="er-n">Computer</th><th style="width:130px;">Paper</th><th class="er-n">Total</th><th style="width:190px;">Winner</th></tr>
                    </thead>
                    <tbody>
                        <asp:Repeater ID="rptEntry" runat="server" OnItemCommand="rptEntry_ItemCommand">
                            <ItemTemplate>
                                <tr>
                                    <td><%#: Eval("Position") %></td>
                                    <td><%#: Eval("Candidate") %></td>
                                    <td class="er-n"><%# Eval("Computer") %></td>
                                    <td>
                                        <asp:HiddenField ID="hdnId" runat="server" Value='<%# Eval("Id") %>' />
                                        <asp:HiddenField ID="hdnPaper" runat="server" Value='<%# Eval("Paper") %>' />
                                        <asp:TextBox ID="txtPaper" runat="server" CssClass="form-control form-control-sm" MaxLength="6" inputmode="numeric"
                                            Text='<%# Eval("Paper") %>' Visible='<%# (bool)Eval("OnBallot") %>' />
                                        <span class="text-muted" runat="server" visible='<%# !(bool)Eval("OnBallot") %>'>unopposed</span>
                                    </td>
                                    <td class="er-n"><b><%# Eval("Total") %></b></td>
                                    <td>
                                        <span class="er-badge g" runat="server" visible='<%# (bool)Eval("Elected") %>'>Elected</span>
                                        <asp:LinkButton runat="server" CssClass="btn btn-link btn-sm py-0" CommandName='<%# (bool)Eval("Elected") ? "Remove" : "Elect" %>'
                                            CommandArgument='<%# Eval("Id") %>' Text='<%# (bool)Eval("Elected") ? "Remove" : "Mark elected" %>' />
                                    </td>
                                </tr>
                            </ItemTemplate>
                        </asp:Repeater>
                    </tbody>
                </table>
                <div class="p-2 text-end">
                    <asp:LinkButton ID="btnSavePaper" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnSavePaper_Click"><i class="fa-solid fa-floppy-disk me-1"></i> Save paper votes</asp:LinkButton>
                </div>
            </asp:Panel>

            <div id="erPrintArea">
                <asp:Literal ID="litResult" runat="server" />
            </div>

        </div>
    </div>
</asp:Content>
