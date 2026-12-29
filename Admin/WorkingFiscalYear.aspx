<%@ Page Title="Working Fiscal Year" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="WorkingFiscalYear.aspx.cs" Inherits="Admin_WorkingFiscalYear" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .wfy-page { background: #fff; border: 1px solid #d9dee5; border-radius: 8px; padding: 16px; max-width: 760px; }
        .wfy-current { background: #eef6ff; border: 1px solid #cfe3f8; border-radius: 8px; padding: 10px 14px; margin-bottom: 14px; }
        .wfy-current b { font-size: 18px; }
        .wfy-note { font-size: 12.5px; color: #6b7785; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid">
        <div class="wfy-page">

            <h5 class="mb-3">Working Fiscal Year</h5>

            <div class="wfy-current">
                You are working in <b><asp:Literal ID="litCurrent" runat="server" /></b>
                <div class="wfy-note"><asp:Literal ID="litCurrentNote" runat="server" /></div>
            </div>

            <div class="row g-2 align-items-end">
                <div class="col-12 col-md-7">
                    <label class="form-label small mb-1">Work in fiscal year</label>
                    <asp:DropDownList ID="ddlFiscalYear" runat="server" CssClass="chzn-select" data-chosen-width="100%" />
                </div>
                <div class="col-12 col-md-5 d-flex flex-wrap gap-2">
                    <asp:LinkButton ID="btnUse" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnUse_Click">
                        <i class="fa-solid fa-check me-1"></i> Use this year</asp:LinkButton>
                    <asp:LinkButton ID="btnActive" runat="server" CssClass="btn btn-outline-secondary btn-sm" OnClick="btnActive_Click">
                        <i class="fa-solid fa-rotate-left me-1"></i> Back to the active year</asp:LinkButton>
                </div>
            </div>

            <asp:Literal ID="litMsg" runat="server" />

            <p class="wfy-note mt-3 mb-0">
                The reports, ledgers and opening balances open on this year. The change lasts until you sign out; the next login
                starts on the active fiscal year again. The active year itself is set on the Fiscal Year screen.
            </p>

        </div>
    </div>
</asp:Content>
