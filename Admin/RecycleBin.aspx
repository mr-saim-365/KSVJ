<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="RecycleBin.aspx.cs" Inherits="RecycleBin" %>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-3">
        <div class="mb-3">
            <h4 class="mb-0">Recycle Bin</h4>
            <small class="text-muted">Deleted setup records, vouchers, receipts and loans. Deleted members are on the Member List, "Deleted" button.</small>
        </div>

        <asp:UpdatePanel ID="upBin" runat="server">
            <ContentTemplate>
                <div class="card">
                    <div class="card-body">
                        <div class="table-responsive">
                            <table class="table table-hover align-middle mb-0">
                                <thead>
                                    <tr>
                                        <th>Type</th>
                                        <th>Name</th>
                                        <th>Deleted On</th>
                                        <th>Deleted By</th>
                                        <th class="text-end">Action</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    <asp:Repeater ID="rptBin" runat="server" OnItemCommand="rptBin_ItemCommand">
                                        <ItemTemplate>
                                            <tr>
                                                <td><%#: clsRecycleBin.TitleOf(Convert.ToString(Eval("ItemType"))) %></td>
                                                <td><%#: Eval("ItemName") %></td>
                                                <td><%#: Eval("DeletedOn", "{0:dd-MMM-yyyy HH:mm}") %></td>
                                                <td><%#: Eval("DeletedByName") %></td>
                                                <td class="text-end text-nowrap">
                                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-success" CausesValidation="false"
                                                        CommandName="Restore" CommandArgument='<%# Eval("BinId") %>'>
                                                        <i class="fa-solid fa-rotate-left"></i> Restore
                                                    </asp:LinkButton>
                                                    <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" CausesValidation="false"
                                                        CommandName="Purge" CommandArgument='<%# Eval("BinId") %>'
                                                        OnClientClick="return ShowConfirm(this,'Delete Permanently?','This CANNOT be undone.','warning','Delete permanently','#d33');">
                                                        <i class="fa-solid fa-trash"></i> Delete Permanently
                                                    </asp:LinkButton>
                                                </td>
                                            </tr>
                                        </ItemTemplate>
                                    </asp:Repeater>
                                </tbody>
                            </table>
                            <asp:Panel ID="pnlEmpty" runat="server" CssClass="text-center text-muted py-4" Visible="false">The recycle bin is empty.</asp:Panel>
                        </div>
                    </div>
                </div>
            </ContentTemplate>
        </asp:UpdatePanel>
    </div>
</asp:Content>
