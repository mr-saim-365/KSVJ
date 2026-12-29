<%@ Page Title="Online Payment Setup" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="OnlinePaymentSetup.aspx.cs" Inherits="Admin_OnlinePaymentSetup" %>

<asp:Content ID="Content1"
    ContentPlaceHolderID="HeadContent"
    runat="server">

    <style>
        .ops-title {
            font-weight: 700;
            font-size: 20px;
        }

        .ops-sub {
            font-size: 13px;
            color: #667085;
            margin-bottom: 20px;
        }

        .ops-panel {
            max-width: 720px;
            padding: 18px 20px;
            border: 1px solid #e4e7ec;
            border-radius: 14px;
            background: #fff;
            box-shadow: 0 1px 2px rgba(16, 24, 40, 0.05);
        }

        .ops-label {
            font-size: 13px;
            font-weight: 600;
            color: #475467;
            margin-bottom: 6px;
        }

        .ops-current {
            margin-top: 14px;
            padding: 10px 12px;
            border-radius: 8px;
            font-size: 13px;
        }

        .ops-current-ok {
            background: #d9f2e3;
            color: #146c43;
        }

        .ops-current-none {
            background: #fff4d6;
            color: #8a5a00;
        }

        .ops-how {
            margin-top: 18px;
            padding-top: 14px;
            border-top: 1px solid #eef0f2;
            font-size: 13px;
            color: #475467;
            line-height: 1.7;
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
                    <div class="ops-title">Online Payment Setup</div>
                    <asp:HyperLink ID="hlBack" runat="server" NavigateUrl="~/Admin/Dashboard.aspx"
                        CssClass="btn btn-outline-secondary btn-sm">
                        <i class="fa-solid fa-arrow-left"></i> Dashboard
                    </asp:HyperLink>
                </div>

                <div class="ops-sub">
                    The bank account the members pay into from Pay Now.
                </div>

                <div class="ops-panel">

                    <div class="ops-label">Received in (Debit Account) <span class="text-danger">*</span></div>

                    <asp:DropDownList ID="ddlDebitAccount" runat="server"
                        CssClass="form-select chzn-select" />

                    <asp:Panel ID="pnlCurrent" runat="server" CssClass="ops-current">
                        <asp:Literal ID="litCurrent" runat="server" />
                    </asp:Panel>

                    <div class="mt-3">
                        <asp:LinkButton ID="btnSave" runat="server" CssClass="btn btn-primary"
                            OnClick="btnSave_Click">
                            <i class="fa-solid fa-floppy-disk me-1"></i>Save
                        </asp:LinkButton>
                    </div>

                    <div class="ops-how">
                        <b>How it is used.</b> When the office acknowledges an online payment on
                        <i>Transaction History</i>, a receipt voucher is created and posted to the ledger:
                        it <b>debits the account chosen here</b> and <b>credits the income account of the
                        payment's &quot;Payment For&quot;</b> (the receipt nature the member picked).
                        The receipt then shows in the member's Donation History like any other receipt.
                        Choose the bank account whose details are shown to the members on Pay Now.
                    </div>

                </div>

            </div>

        </div>

    </div>

</asp:Content>
