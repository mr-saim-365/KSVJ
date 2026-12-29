<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="CommitteeList.aspx.cs" Inherits="CommitteeList" %>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-3">
        <%-- Add, Edit and Delete refresh only this part of the page --%>
        <asp:UpdatePanel ID="upCommittee" runat="server">
        <ContentTemplate>

        <div class="mb-3">
            <h4 class="mb-0">Committee</h4>
            <small class="text-muted">Names of committees such as Management and Education</small>
        </div>

        <div class="card mb-3">
            <div class="card-body">
                <%-- DefaultButton: Enter in the name box saves --%>
                <asp:Panel runat="server" DefaultButton="btnSave">
                    <asp:HiddenField ID="hdnCommitteeId" runat="server" />
                    <label class="form-label">Committee name</label>
                    <%-- one flex line, so the box, tick and buttons share the same middle --%>
                    <div class="d-flex flex-wrap align-items-center gap-3">
                        <asp:TextBox ID="txtName" runat="server" CssClass="form-control" MaxLength="150" style="flex: 0 1 480px;" />
                        <asp:CheckBox ID="chkActive" runat="server" Checked="true" Text="Active" CssClass="d-inline-flex align-items-center gap-2" />
                        <asp:Button ID="btnSave" runat="server" CssClass="btn btn-primary" Text="Add" OnClick="btnSave_Click" />
                        <asp:Button ID="btnCancel" runat="server" CssClass="btn btn-outline-secondary" Text="Cancel" OnClick="btnCancel_Click" Visible="false" />
                    </div>
                </asp:Panel>
            </div>
        </div>

        <div class="card">
            <div class="card-body">
                <div class="table-responsive">
                    <table class="table table-hover align-middle mb-0">
                        <thead>
                            <tr>
                                <th>Committee Name</th>
                                <th>Status</th>
                                <th class="text-end">Actions</th>
                            </tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptCommittee" runat="server" OnItemCommand="rptCommittee_ItemCommand">
                                <ItemTemplate>
                                    <tr>
                                        <td><%#: Eval("CommitteeName") %></td>
                                        <td>
                                            <span class='<%# (bool)Eval("IsActive") ? "badge bg-success" : "badge bg-secondary" %>'><%# (bool)Eval("IsActive") ? "Active" : "Inactive" %></span>
                                        </td>
                                        <td class="text-end text-nowrap">
                                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-primary" ToolTip="Edit" CausesValidation="false"
                                                CommandName="EditRow" CommandArgument='<%# Eval("CommitteeID") %>'>
                                                <i class="fa-solid fa-pen"></i>
                                            </asp:LinkButton>
                                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" ToolTip="Delete" CausesValidation="false"
                                                CommandName="DeleteRow" CommandArgument='<%# Eval("CommitteeID") %>'
                                                OnClientClick="return ShowConfirm(this,'Delete Committee?','A record that is in use cannot be deleted. Otherwise it moves to the Recycle Bin.','warning','Delete','#d33');">
                                                <i class="fa-solid fa-trash"></i>
                                            </asp:LinkButton>
                                        </td>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>
                    <asp:Panel ID="pnlEmpty" runat="server" CssClass="text-center text-muted py-4" Visible="false">No committees yet.</asp:Panel>
                </div>
            </div>
        </div>
        </ContentTemplate>
        </asp:UpdatePanel>
    </div>
</asp:Content>
