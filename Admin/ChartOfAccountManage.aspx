<%@ Page Title="Chart of Account - Account" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="ChartOfAccountManage.aspx.cs" Inherits="Admin_ChartOfAccountManage" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .coa-card { background: #fff; border: 1px solid #d9dee5; border-radius: 8px; padding: 18px; max-width: 760px; }
        .coa-info { background: #f6f8fb; border: 1px solid #e3e8ef; border-radius: 8px; padding: 10px 14px; margin-bottom: 14px; font-size: 13.5px; }
        .coa-info b { color: #2c3e50; }
        .coa-card label.lbl { font-size: 12px; font-weight: 600; color: #52667d; margin-bottom: 2px; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid">
        <div class="coa-card">
            <h5 class="mb-3"><asp:Literal ID="litTitle" runat="server" /></h5>

            <asp:Literal ID="litMsg" runat="server" />

            <div class="coa-info">
                <asp:Literal ID="litInfo" runat="server" />
            </div>

            <div class="row g-3">
                <div class="col-12">
                    <label class="lbl">Account title <span class="text-danger">*</span></label>
                    <asp:TextBox ID="txtTitle" runat="server" CssClass="form-control" MaxLength="80" />
                </div>

                <div class="col-12 col-md-6" id="divKind" runat="server">
                    <label class="lbl">Type of account</label>
                    <asp:RadioButtonList ID="rblKind" runat="server" RepeatLayout="Flow" RepeatDirection="Horizontal" CssClass="d-block">
                        <asp:ListItem Value="N" Text="&nbsp;Transaction account&nbsp;&nbsp;&nbsp;" Selected="True" />
                        <asp:ListItem Value="Y" Text="&nbsp;Group account" />
                    </asp:RadioButtonList>
                    <div class="form-text">A transaction account is posted to by vouchers; accounts can only be added under a group.</div>
                </div>

                <div class="col-12 col-md-6">
                    <label class="lbl">Status</label>
                    <div class="form-check mt-1">
                        <asp:CheckBox ID="chkActive" runat="server" Checked="true" Text="&nbsp;Active" />
                    </div>
                </div>
            </div>

            <div class="d-flex gap-2 mt-4">
                <asp:LinkButton ID="btnSave" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnSave_Click">
                    <i class="fa-solid fa-floppy-disk me-1"></i> Save</asp:LinkButton>
                <asp:HyperLink ID="lnkBack" runat="server" NavigateUrl="~/Admin/ChartOfAccount.aspx" CssClass="btn btn-outline-secondary btn-sm">
                    <i class="fa-solid fa-xmark me-1"></i> Cancel</asp:HyperLink>
            </div>
        </div>
    </div>
</asp:Content>
