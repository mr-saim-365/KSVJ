<%@ Page Title="WhatsApp History" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="WhatsAppHistory.aspx.cs" Inherits="Admin_WhatsAppHistory" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .wh-box { border-radius: 0.75rem; border: 1px solid #eef0f2; padding: 14px; margin-bottom: 1rem; box-shadow: 0 4px 6px -1px rgba(0,0,0,.08), 0 2px 4px -1px rgba(0,0,0,.05); }
        .wh-box label { font-size: 12px; font-weight: 600; color: #52667d; margin-bottom: 2px; }
        .wh-box h6 { font-weight: 700; color: #344054; margin-bottom: .75rem; }
        .wh-chips { display: flex; flex-wrap: wrap; gap: 6px; margin-bottom: 1rem; }
        .wh-chip { display: inline-flex; align-items: center; gap: 6px; padding: 4px 12px; border-radius: 999px; background: #e8f7ee; color: #1b6b3a !important; border: 1px solid #c8e8d4; font-size: 12px; text-decoration: none !important; cursor: pointer; }
        .wh-chip:hover { background: #d6f0e0; }
        .wh-chip.on { background: #1b7a3d; color: #fff !important; border-color: #1b7a3d; }
        .wh-chip b { font-weight: 700; }
        .wh-chip .bad { color: #b3261e; font-weight: 700; }
        .wh-chip.on .bad { color: #ffd0cb; }
        #gvWa th { white-space: nowrap; font-size: .8rem; text-transform: uppercase; letter-spacing: .03em; color: #6c757d; border-bottom: 2px solid #eef0f2; }
        #gvWa td { vertical-align: middle; font-size: 13px; }
        .wh-tag { font-size: 11px; padding: 2px 9px; border-radius: 10px; font-weight: 600; background: #e8f7ee; color: #1b6b3a; white-space: nowrap; }
        .wh-st { font-size: 11px; padding: 2px 9px; border-radius: 10px; font-weight: 600; white-space: nowrap; }
        .wh-ok { background: #e1f5e8; color: #1b7a3d; } .wh-bad { background: #fbe0dd; color: #b3261e; } .wh-test { background: #fdeccd; color: #a8610a; }
        .wh-msg { max-width: 360px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-2">

        <div class="d-flex justify-content-between align-items-center mb-3">
            <div>
                <h4 class="mb-0">WhatsApp History</h4>
                <small class="text-muted">Every WhatsApp message sent through the WhatsApp Business Cloud API: what kind (tag), to which number, which user caused it, and whether it was accepted</small>
            </div>
            <asp:HyperLink ID="hlBackToDashboard" runat="server" NavigateUrl="~/Admin/Dashboard.aspx" CssClass="btn btn-outline-secondary btn-sm" ToolTip="Back to Dashboard">
                <i class="fa-solid fa-arrow-left"></i> Dashboard
            </asp:HyperLink>
        </div>

        <asp:Literal ID="litSetup" runat="server"></asp:Literal>
        <asp:Literal ID="litMsg" runat="server" EnableViewState="false"></asp:Literal>

        <asp:UpdatePanel ID="upWa" runat="server">
            <ContentTemplate>

                <div class="wh-box">
                    <h6><i class="fa-brands fa-whatsapp text-success me-1"></i> Send a test message</h6>
                    <div class="row g-2">
                        <div class="col-md-3">
                            <label>Phone number</label>
                            <asp:TextBox ID="txtPhone" runat="server" CssClass="form-control form-control-sm" placeholder="0333-1234567 or +92 333 1234567" AutoComplete="off" />
                        </div>
                        <div class="col-md-3">
                            <label>Template name (leave empty to send plain text)</label>
                            <asp:TextBox ID="txtTemplate" runat="server" CssClass="form-control form-control-sm" placeholder="e.g. hello_world" AutoComplete="off" />
                        </div>
                        <div class="col-md-2">
                            <label>Template language</label>
                            <asp:TextBox ID="txtLang" runat="server" CssClass="form-control form-control-sm" Text="en_US" AutoComplete="off" />
                        </div>
                        <div class="col-md-4">
                            <label>Template parameters {{1}}, {{2}} ... (one per line) / or the plain text</label>
                            <asp:TextBox ID="txtBody" runat="server" CssClass="form-control form-control-sm" TextMode="MultiLine" Rows="2" />
                        </div>
                    </div>
                    <div class="d-flex align-items-center gap-3 mt-2">
                        <asp:LinkButton ID="btnSend" runat="server" CssClass="btn btn-success btn-sm" OnClick="btnSend_Click" CausesValidation="false"
                            OnClientClick="return ShowConfirm(this,'Send this WhatsApp message?','The message is sent to the number you typed.','question','Send','#198754');">
                            <i class="fa-solid fa-paper-plane me-1"></i> Send
                        </asp:LinkButton>
                        <span class="small text-muted">A plain text reaches the person only if he wrote to the business number in the last 24 hours; otherwise use an approved template.</span>
                    </div>
                </div>

                <div class="wh-box">
                    <div class="row g-2 align-items-end">
                        <div class="col-6 col-md-2">
                            <label>From</label>
                            <asp:TextBox ID="txtFrom" runat="server" CssClass="form-control form-control-sm calendar" AutoComplete="off" />
                        </div>
                        <div class="col-6 col-md-2">
                            <label>To</label>
                            <asp:TextBox ID="txtTo" runat="server" CssClass="form-control form-control-sm calendar" AutoComplete="off" />
                        </div>
                        <div class="col-6 col-md-2">
                            <label>Tag</label>
                            <asp:DropDownList ID="ddlTag" runat="server" CssClass="form-select form-select-sm chzn-select" data-chosen-width="100%" />
                        </div>
                        <div class="col-6 col-md-2">
                            <label>Sent by (user)</label>
                            <asp:DropDownList ID="ddlUser" runat="server" CssClass="form-select form-select-sm chzn-select" data-chosen-width="100%" />
                        </div>
                        <div class="col-6 col-md-2">
                            <label>Status</label>
                            <asp:DropDownList ID="ddlStatus" runat="server" CssClass="form-select form-select-sm">
                                <asp:ListItem Text="All" Value="" Selected="True" />
                                <asp:ListItem Text="Sent" Value="Sent" />
                                <asp:ListItem Text="Failed" Value="Failed" />
                                <asp:ListItem Text="Test mode" Value="Test mode" />
                            </asp:DropDownList>
                        </div>
                        <div class="col-6 col-md-2">
                            <label>Search</label>
                            <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control form-control-sm" placeholder="phone, text, member" AutoComplete="off" />
                        </div>
                    </div>
                    <div class="d-flex gap-2 mt-3">
                        <asp:LinkButton ID="btnSearch" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnSearch_Click" CausesValidation="false">
                            <i class="fa-solid fa-magnifying-glass me-1"></i> Search
                        </asp:LinkButton>
                        <asp:LinkButton ID="btnClear" runat="server" CssClass="btn btn-outline-secondary btn-sm" OnClick="btnClear_Click" CausesValidation="false">
                            Clear
                        </asp:LinkButton>
                        <asp:LinkButton ID="btnExcel" runat="server" CssClass="btn btn-outline-success btn-sm ms-auto" OnClick="btnExcel_Click" CausesValidation="false">
                            <i class="fa-solid fa-file-excel me-1"></i> Excel
                        </asp:LinkButton>
                    </div>
                </div>

                <asp:Repeater ID="rptTags" runat="server" OnItemCommand="rptTags_ItemCommand">
                    <HeaderTemplate><div class="wh-chips"></HeaderTemplate>
                    <ItemTemplate>
                        <asp:LinkButton runat="server" CommandName="Tag" CommandArgument='<%# Eval("Tag") %>' CausesValidation="false"
                            CssClass='<%# "wh-chip" + (Convert.ToString(Eval("Tag")) == ddlTag.SelectedValue ? " on" : "") %>'>
                            <%# HttpUtility.HtmlEncode(Convert.ToString(Eval("Tag"))) %> <b><%# Eval("Messages") %></b>
                            <%# Convert.ToInt32(Eval("Failed")) > 0 ? "<span class='bad'>(" + Eval("Failed") + " failed)</span>" : "" %>
                        </asp:LinkButton>
                    </ItemTemplate>
                    <FooterTemplate></div></FooterTemplate>
                </asp:Repeater>

                <div class="card">
                    <div class="card-body">
                        <div class="small text-muted mb-2"><asp:Literal ID="litCount" runat="server"></asp:Literal></div>
                        <div class="table-responsive">
                            <asp:GridView ID="gvWa" runat="server" CssClass="table table-hover align-middle" AutoGenerateColumns="false"
                                ShowHeaderWhenEmpty="True" EmptyDataText="No WhatsApp message found for this filter." GridLines="None"
                                OnRowDataBound="gvWa_RowDataBound">
                                <Columns>
                                    <asp:BoundField DataField="SentOn" HeaderText="Sent On" DataFormatString="{0:dd-MMM-yy HH:mm}" ItemStyle-Wrap="false" />
                                    <asp:TemplateField HeaderText="Tag"><ItemTemplate><asp:Literal ID="litTag" runat="server"></asp:Literal></ItemTemplate></asp:TemplateField>
                                    <asp:BoundField DataField="ToPhone" HeaderText="Phone" />
                                    <asp:TemplateField HeaderText="Message"><ItemTemplate><asp:Literal ID="litMessage" runat="server"></asp:Literal></ItemTemplate></asp:TemplateField>
                                    <asp:TemplateField HeaderText="Member"><ItemTemplate><asp:Literal ID="litMember" runat="server"></asp:Literal></ItemTemplate></asp:TemplateField>
                                    <asp:BoundField DataField="SentByUser" HeaderText="Sent By" />
                                    <asp:TemplateField HeaderText="Status"><ItemTemplate><asp:Literal ID="litStatus" runat="server"></asp:Literal></ItemTemplate></asp:TemplateField>
                                </Columns>
                            </asp:GridView>
                        </div>
                    </div>
                </div>

            </ContentTemplate>
            <Triggers>
                <asp:PostBackTrigger ControlID="btnExcel" />
            </Triggers>
        </asp:UpdatePanel>

    </div>
</asp:Content>
