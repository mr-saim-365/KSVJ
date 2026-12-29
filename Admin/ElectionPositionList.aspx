<%@ Page Title="Position List" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="ElectionPositionList.aspx.cs" Inherits="ElectionPositionList" %>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-3">
        <asp:UpdatePanel ID="upList" runat="server">
        <ContentTemplate>

        <div class="mb-3">
            <h4 class="mb-0">Position List</h4>
            <small class="text-muted">The position names to choose from in every election year. A changed name or order also updates the open year.</small>
        </div>

        <div class="card mb-3">
            <div class="card-body">
                <asp:Panel runat="server" DefaultButton="btnSave">
                    <asp:HiddenField ID="hdnId" runat="server" />
                    <div class="row g-2 align-items-end">
                        <div class="col-12 col-md-5">
                            <label class="form-label">Position name</label>
                            <asp:TextBox ID="txtName" runat="server" CssClass="form-control" MaxLength="150" />
                        </div>
                        <div class="col-6 col-md-2">
                            <label class="form-label">Order</label>
                            <asp:TextBox ID="txtOrder" runat="server" CssClass="form-control" MaxLength="3" inputmode="numeric" />
                        </div>
                        <div class="col-6 col-md-2">
                            <label class="form-label">Usual no. of seats</label>
                            <asp:TextBox ID="txtSits" runat="server" CssClass="form-control" MaxLength="3" inputmode="numeric" />
                        </div>
                        <div class="col-12 col-md-3">
                            <asp:Button ID="btnSave" runat="server" CssClass="btn btn-primary" Text="Add" OnClick="btnSave_Click" />
                            <asp:Button ID="btnCancel" runat="server" CssClass="btn btn-outline-secondary" Text="Cancel" OnClick="btnCancel_Click" Visible="false" />
                        </div>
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
                                <th>Order</th>
                                <th>Position Name</th>
                                <th>No. of Seats</th>
                                <th class="text-end">Actions</th>
                            </tr>
                        </thead>
                        <tbody>
                            <asp:Repeater ID="rptList" runat="server" OnItemCommand="rptList_ItemCommand">
                                <ItemTemplate>
                                    <tr>
                                        <td><%# Eval("OrderID") %></td>
                                        <td><%#: Eval("PositionName") %></td>
                                        <td><%# Eval("Sits") %></td>
                                        <td class="text-end text-nowrap">
                                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-primary" ToolTip="Edit" CausesValidation="false"
                                                CommandName="EditRow" CommandArgument='<%# Eval("PositionListID") %>'>
                                                <i class="fa-solid fa-pen"></i>
                                            </asp:LinkButton>
                                            <asp:LinkButton runat="server" CssClass="btn btn-sm btn-outline-danger" ToolTip="Delete" CausesValidation="false"
                                                CommandName="DeleteRow" CommandArgument='<%# Eval("PositionListID") %>'
                                                OnClientClick="return ShowConfirm(this,'Delete this position name?','Election years already set up keep it. It moves to the Recycle Bin.','warning','Delete','#d33');">
                                                <i class="fa-solid fa-trash"></i>
                                            </asp:LinkButton>
                                        </td>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                        </tbody>
                    </table>
                    <asp:Panel ID="pnlEmpty" runat="server" CssClass="text-center text-muted py-4" Visible="false">No positions yet.</asp:Panel>
                </div>
            </div>
        </div>
        </ContentTemplate>
        </asp:UpdatePanel>
    </div>
</asp:Content>
