<%@ Page Title="Year-End Reconciliation" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="YearReconciliation.aspx.cs" Inherits="YearReconciliationPage" %>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-3">
        <div class="mb-3">
            <h4 class="mb-0">Year-End Reconciliation</h4>
            <small class="text-muted">Closing balance of a year against the opening balance entered for the next year. Debit is positive, credit negative.</small>
        </div>

        <div class="card mb-3">
            <div class="card-body">
                <div class="d-flex flex-wrap align-items-end gap-3">
                    <div>
                        <label class="form-label">Closing year</label>
                        <asp:DropDownList ID="ddlYear" runat="server" CssClass="form-select" />
                    </div>
                    <asp:CheckBox ID="chkAll" runat="server" Text="&nbsp;Show matching accounts too" />
                    <asp:Button ID="btnRun" runat="server" CssClass="btn btn-primary" Text="Compare" OnClick="btnRun_Click" />
                </div>
            </div>
        </div>

        <asp:Literal ID="litResult" runat="server" />

        <asp:Panel ID="pnlAccounts" runat="server" CssClass="card mb-3">
            <div class="card-body">
                <h6>Assets, liabilities and capital</h6>
                <div class="table-responsive">
                    <asp:GridView ID="gvAccounts" runat="server" AutoGenerateColumns="false" CssClass="table table-hover align-middle mb-0" GridLines="None"
                        UseAccessibleHeader="true" EmptyDataText="Every account agrees.">
                        <Columns>
                            <asp:HyperLinkField HeaderText="Account" DataTextField="AccountID" DataNavigateUrlFields="AccountID" DataNavigateUrlFormatString="~/Admin/AccountsLedger.aspx?acc={0}" Target="_blank" />
                            <asp:BoundField HeaderText="Title" DataField="AccountTitle" />
                            <asp:BoundField HeaderText="Opening" DataField="Opening" DataFormatString="{0:N2}" />
                            <asp:BoundField HeaderText="Movement" DataField="Movement" DataFormatString="{0:N2}" />
                            <asp:BoundField HeaderText="Closing" DataField="Closing" DataFormatString="{0:N2}" />
                            <asp:BoundField HeaderText="Next opening" DataField="NextOpening" DataFormatString="{0:N2}" />
                            <asp:BoundField HeaderText="Difference" DataField="Difference" DataFormatString="{0:N2}" />
                        </Columns>
                    </asp:GridView>
                </div>
            </div>
        </asp:Panel>

        <asp:Panel ID="pnlFunds" runat="server" CssClass="card">
            <div class="card-body">
                <h6>Funds, income and expenses</h6>
                <p class="text-muted mb-2">Expenses are closed into the funds at year end, so only the total of this list has to agree.</p>
                <div class="table-responsive">
                    <asp:GridView ID="gvFunds" runat="server" AutoGenerateColumns="false" CssClass="table table-hover align-middle mb-0" GridLines="None"
                        UseAccessibleHeader="true">
                        <Columns>
                            <asp:HyperLinkField HeaderText="Account" DataTextField="AccountID" DataNavigateUrlFields="AccountID" DataNavigateUrlFormatString="~/Admin/AccountsLedger.aspx?acc={0}" Target="_blank" />
                            <asp:BoundField HeaderText="Title" DataField="AccountTitle" />
                            <asp:BoundField HeaderText="Opening" DataField="Opening" DataFormatString="{0:N2}" />
                            <asp:BoundField HeaderText="Movement" DataField="Movement" DataFormatString="{0:N2}" />
                            <asp:BoundField HeaderText="Closing" DataField="Closing" DataFormatString="{0:N2}" />
                            <asp:BoundField HeaderText="Next opening" DataField="NextOpening" DataFormatString="{0:N2}" />
                        </Columns>
                    </asp:GridView>
                </div>
            </div>
        </asp:Panel>
    </div>
</asp:Content>
