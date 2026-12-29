<%@ Page Title="Month Update" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberMonthDetail.aspx.cs" Inherits="Admin_MemberMonthDetail" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .mu-box { border-radius: 0.75rem; border: 1px solid #eef0f2; padding: 14px; margin-bottom: 1rem; box-shadow: 0 4px 6px -1px rgba(0,0,0,.08), 0 2px 4px -1px rgba(0,0,0,.05); }
        .mu-box h6 { font-weight: 700; margin-bottom: .75rem; color: #344054; }
        #gvMonths th, #gvLog th { white-space: nowrap; font-size: .85rem; text-transform: uppercase; letter-spacing: .03em; color: #6c757d; border-bottom: 2px solid #eef0f2; }
        .mu-tag { font-size: 11px; padding: 2px 9px; border-radius: 10px; font-weight: 600; }
        .mu-ok { background: #e1f5e8; color: #1b7a3d; } .mu-no { background: #fdeccd; color: #a8610a; } .mu-soon { background: #eef0f2; color: #52667d; }
        .mu-bad { background: #fbe0dd; color: #b3261e; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-2">

        <div class="d-flex justify-content-between align-items-center mb-3">
            <div>
                <h4 class="mb-0">Month Update</h4>
                <small class="text-muted">Months of the monthly member fee. A new month is added and its fee is created by itself on the 1st; use this page to do it by hand and to see the log.</small>
            </div>
        </div>

        <asp:Literal ID="litMsg" runat="server" EnableViewState="false"></asp:Literal>

        <div class="mu-box">
            <h6>Update now</h6>
            <div class="row g-3 align-items-end">
                <div class="col-md-3">
                    <label class="form-label">Add months up to</label>
                    <asp:TextBox ID="txtUpTo" runat="server" CssClass="form-control calendar" AutoComplete="off" />
                </div>
                <div class="col-md-3">
                    <asp:LinkButton ID="btnAddMonths" runat="server" CssClass="btn btn-primary" OnClick="btnAddMonths_Click" CausesValidation="false">
                        <i class="fa-solid fa-calendar-plus me-1"></i> Add missing months
                    </asp:LinkButton>
                </div>
                <div class="col-md-6 text-md-end">
                    <asp:LinkButton ID="btnRunFee" runat="server" CssClass="btn btn-success" OnClick="btnRunFee_Click" CausesValidation="false"
                        OnClientClick="return ShowConfirm(this,'Create the monthly fee now?','Creates the fee of every month that has started and is not generated yet, for active Member-type members only. Nobody is charged twice.','question','Create fee','#198754');">
                        <i class="fa-solid fa-money-bill-wave me-1"></i> Create monthly fee now
                    </asp:LinkButton>
                </div>
            </div>
        </div>

        <div class="card mb-3">
            <div class="card-body">
                <div class="d-flex justify-content-between align-items-center mb-2">
                    <h6 class="mb-0">Months</h6>
                    <asp:DropDownList ID="ddlShow" runat="server" CssClass="form-select form-select-sm" AutoPostBack="true" OnSelectedIndexChanged="ddlShow_SelectedIndexChanged" Style="width: 170px;">
                        <asp:ListItem Text="Last 36 months" Value="36" Selected="True" />
                        <asp:ListItem Text="Last 12 months" Value="12" />
                        <asp:ListItem Text="All months" Value="0" />
                    </asp:DropDownList>
                </div>
                <div class="table-responsive">
                    <asp:GridView ID="gvMonths" runat="server" CssClass="table table-hover align-middle dt-grid" AutoGenerateColumns="false"
                        ShowHeaderWhenEmpty="True" EmptyDataText="No months found." GridLines="None" OnRowDataBound="gvMonths_RowDataBound">
                        <Columns>
                            <asp:BoundField DataField="MonthID" HeaderText="ID" />
                            <asp:BoundField DataField="MonthName" HeaderText="Month" />
                            <asp:BoundField DataField="StartingDate" HeaderText="Starting Date" DataFormatString="{0:dd-MMM-yyyy}" />
                            <asp:BoundField DataField="EndingDate" HeaderText="Ending Date" DataFormatString="{0:dd-MMM-yyyy}" />
                            <asp:BoundField DataField="MembersCharged" HeaderText="Members Charged" DataFormatString="{0:N0}" ItemStyle-CssClass="text-end" HeaderStyle-CssClass="text-end" />
                            <asp:BoundField DataField="TotalCharged" HeaderText="Total Charged" DataFormatString="{0:N0}" ItemStyle-CssClass="text-end" HeaderStyle-CssClass="text-end" />
                            <asp:TemplateField HeaderText="Fee">
                                <ItemTemplate>
                                    <asp:Literal ID="litStatus" runat="server"></asp:Literal>
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>
            </div>
        </div>

        <div class="card">
            <div class="card-body">
                <h6 class="mb-2">Generation log (last 50)</h6>
                <div class="table-responsive">
                    <asp:GridView ID="gvLog" runat="server" CssClass="table table-sm align-middle" AutoGenerateColumns="false"
                        ShowHeaderWhenEmpty="True" EmptyDataText="Nothing logged yet." GridLines="None" OnRowDataBound="gvLog_RowDataBound">
                        <Columns>
                            <asp:BoundField DataField="RunOn" HeaderText="Run On" DataFormatString="{0:dd-MMM-yyyy HH:mm}" />
                            <asp:BoundField DataField="Source" HeaderText="By" />
                            <asp:BoundField DataField="MonthStart" HeaderText="Month" DataFormatString="{0:MMM-yyyy}" />
                            <asp:BoundField DataField="MembersCharged" HeaderText="Members" DataFormatString="{0:N0}" ItemStyle-CssClass="text-end" HeaderStyle-CssClass="text-end" />
                            <asp:BoundField DataField="TotalAmount" HeaderText="Amount" DataFormatString="{0:N0}" ItemStyle-CssClass="text-end" HeaderStyle-CssClass="text-end" />
                            <asp:TemplateField HeaderText="Status">
                                <ItemTemplate>
                                    <asp:Literal ID="litLogStatus" runat="server"></asp:Literal>
                                </ItemTemplate>
                            </asp:TemplateField>
                            <asp:BoundField DataField="Message" HeaderText="Message" />
                        </Columns>
                    </asp:GridView>
                </div>
            </div>
        </div>

    </div>
</asp:Content>
