<%@ Page Title="Email History" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="EmailHistory.aspx.cs" Inherits="Admin_EmailHistory" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        .eh-box { border-radius: 0.75rem; border: 1px solid #eef0f2; padding: 14px; margin-bottom: 1rem; box-shadow: 0 4px 6px -1px rgba(0,0,0,.08), 0 2px 4px -1px rgba(0,0,0,.05); }
        .eh-box label { font-size: 12px; font-weight: 600; color: #52667d; margin-bottom: 2px; }
        .eh-chips { display: flex; flex-wrap: wrap; gap: 6px; margin-bottom: 1rem; }
        .eh-chip { display: inline-flex; align-items: center; gap: 6px; padding: 4px 12px; border-radius: 999px; background: #eef2fb; color: #26407a !important; border: 1px solid #d5def2; font-size: 12px; text-decoration: none !important; cursor: pointer; }
        .eh-chip:hover { background: #dfe8fb; }
        .eh-chip.on { background: #2c3e50; color: #fff !important; border-color: #2c3e50; }
        .eh-chip b { font-weight: 700; }
        .eh-chip .bad { color: #b3261e; font-weight: 700; }
        .eh-chip.on .bad { color: #ffb4ab; }
        #gvEmails th { white-space: nowrap; font-size: .8rem; text-transform: uppercase; letter-spacing: .03em; color: #6c757d; border-bottom: 2px solid #eef0f2; }
        #gvEmails td { vertical-align: middle; font-size: 13px; }
        .eh-tag { font-size: 11px; padding: 2px 9px; border-radius: 10px; font-weight: 600; background: #e8f0fb; color: #1e4f86; white-space: nowrap; }
        .eh-st { font-size: 11px; padding: 2px 9px; border-radius: 10px; font-weight: 600; white-space: nowrap; }
        .eh-ok { background: #e1f5e8; color: #1b7a3d; } .eh-bad { background: #fbe0dd; color: #b3261e; } .eh-test { background: #fdeccd; color: #a8610a; }
        .eh-sub { max-width: 340px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
        #ehBodyFrame { width: 100%; height: 520px; border: 1px solid #e3e8ef; border-radius: 8px; background: #fff; }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-2">

        <div class="d-flex justify-content-between align-items-center mb-3">
            <div>
                <h4 class="mb-0">Email History</h4>
                <small class="text-muted">Every email the website sent to members: what kind (tag), to whom, which user caused it, and whether it was sent</small>
            </div>
            <asp:HyperLink ID="hlBackToDashboard" runat="server" NavigateUrl="~/Admin/Dashboard.aspx" CssClass="btn btn-outline-secondary btn-sm" ToolTip="Back to Dashboard">
                <i class="fa-solid fa-arrow-left"></i> Dashboard
            </asp:HyperLink>
        </div>

        <asp:Literal ID="litMsg" runat="server" EnableViewState="false"></asp:Literal>

        <asp:UpdatePanel ID="upEmails" runat="server">
            <ContentTemplate>

                <div class="eh-box">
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
                            <label>Tag (kind of email)</label>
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
                        <asp:ListItem Text="Not sent" Value="Not sent" />
                            </asp:DropDownList>
                        </div>
                        <div class="col-6 col-md-2">
                            <label>Search</label>
                            <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control form-control-sm" placeholder="email, subject, member" AutoComplete="off" />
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
                    <HeaderTemplate><div class="eh-chips"></HeaderTemplate>
                    <ItemTemplate>
                        <asp:LinkButton runat="server" CommandName="Tag" CommandArgument='<%# Eval("Tag") %>' CausesValidation="false"
                            CssClass='<%# "eh-chip" + (Convert.ToString(Eval("Tag")) == ddlTag.SelectedValue ? " on" : "") %>'>
                            <%# HttpUtility.HtmlEncode(Convert.ToString(Eval("Tag"))) %> <b><%# Eval("Emails") %></b>
                            <%# Convert.ToInt32(Eval("Failed")) > 0 ? "<span class='bad'>(" + Eval("Failed") + " failed)</span>" : "" %>
                        </asp:LinkButton>
                    </ItemTemplate>
                    <FooterTemplate></div></FooterTemplate>
                </asp:Repeater>

                <div class="card">
                    <div class="card-body">
                        <div class="small text-muted mb-2"><asp:Literal ID="litCount" runat="server"></asp:Literal></div>
                        <div class="table-responsive">
                            <asp:GridView ID="gvEmails" runat="server" CssClass="table table-hover align-middle" AutoGenerateColumns="false"
                                ShowHeaderWhenEmpty="True" EmptyDataText="No email found for this filter." GridLines="None"
                                OnRowDataBound="gvEmails_RowDataBound" OnRowCommand="gvEmails_RowCommand">
                                <Columns>
                                    <asp:BoundField DataField="SentOn" HeaderText="Sent On" DataFormatString="{0:dd-MMM-yy HH:mm}" ItemStyle-Wrap="false" />
                                    <asp:TemplateField HeaderText="Tag"><ItemTemplate><asp:Literal ID="litTag" runat="server"></asp:Literal></ItemTemplate></asp:TemplateField>
                                    <asp:BoundField DataField="ToAddress" HeaderText="To" />
                                    <asp:TemplateField HeaderText="Subject"><ItemTemplate><asp:Literal ID="litSubject" runat="server"></asp:Literal></ItemTemplate></asp:TemplateField>
                                    <asp:TemplateField HeaderText="Member"><ItemTemplate><asp:Literal ID="litMember" runat="server"></asp:Literal></ItemTemplate></asp:TemplateField>
                                    <asp:BoundField DataField="SentByUser" HeaderText="Sent By" />
                                    <asp:TemplateField HeaderText="Status"><ItemTemplate><asp:Literal ID="litStatus" runat="server"></asp:Literal></ItemTemplate></asp:TemplateField>
                                    <asp:TemplateField HeaderText="">
                                        <ItemTemplate>
                                            <asp:LinkButton ID="btnView" runat="server" CssClass="btn btn-outline-primary btn-sm" CommandName="ViewBody"
                                                CommandArgument='<%# Eval("EmailId") %>' CausesValidation="false" ToolTip="Show the email as it was sent">
                                                <i class="fa-solid fa-eye"></i>
                                            </asp:LinkButton>
                                        </ItemTemplate>
                                    </asp:TemplateField>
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

        <div class="modal fade" id="ehBodyModal" tabindex="-1" aria-hidden="true">
            <div class="modal-dialog modal-lg modal-dialog-centered">
                <div class="modal-content">
                    <div class="modal-header py-2">
                        <div>
                            <h6 class="modal-title mb-0" id="ehBodyTitle">Email</h6>
                            <div class="small text-muted" id="ehBodyMeta"></div>
                        </div>
                        <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Close"></button>
                    </div>
                    <div class="modal-body">
                        <div id="ehBodyError" class="alert alert-danger py-2 small" style="display: none;"></div>
                        <iframe id="ehBodyFrame" sandbox="" title="Email body"></iframe>
                    </div>
                </div>
            </div>
        </div>

    </div>

    <script type="text/javascript">
        // called from the server after a "View" click: data = { title, meta, error, html }
        function ehShowBody(data) {
            document.getElementById('ehBodyTitle').textContent = data.title;
            document.getElementById('ehBodyMeta').textContent = data.meta;
            var err = document.getElementById('ehBodyError');
            err.style.display = data.error ? 'block' : 'none';
            err.textContent = data.error || '';
            document.getElementById('ehBodyFrame').srcdoc = data.html || '<p style="font-family:Arial;color:#777">No body was saved for this email.</p>';
            bootstrap.Modal.getOrCreateInstance(document.getElementById('ehBodyModal')).show();
        }
    </script>
</asp:Content>
