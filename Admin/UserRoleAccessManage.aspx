<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="UserRoleAccessManage.aspx.cs" Inherits="UserRoleAccessManage" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">

    <style>
        .perm-group {
            border: 1px solid #eef0f2;
            border-radius: 0.75rem;
            padding: 1rem 1.25rem;
        }

        .perm-group-title {
            font-weight: 700;
            color: #344054;
            border-bottom: 1px solid #eef0f2;
            padding-bottom: 0.5rem;
            margin-bottom: 0.5rem;
        }

        .perm-table th {
            font-size: 0.8rem;
            text-transform: uppercase;
            letter-spacing: 0.03em;
            color: #6c757d;
            white-space: nowrap;
        }

        .perm-table td {
            vertical-align: middle;
        }

        .buttons-row td {
            background: #fafbfc;
        }

        .buttons-row.collapsed {
            display: none;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-3">

        <div class="d-flex justify-content-between align-items-center mb-3">
            <div>
                <h4 class="mb-1">Manage Permissions</h4>
                <small class="text-muted " style="font-size:14px!important">Role: <strong>
                    <asp:Literal ID="litRoleName" runat="server" /></strong>
                </small>
            </div>
            <asp:LinkButton ID="btnBack" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnBack_Click" CausesValidation="false">
            <i class="fa-solid fa-arrow-left me-1"></i> Back to Roles
        </asp:LinkButton>
        </div>

        <asp:UpdatePanel ID="upPerm" runat="server">
            <ContentTemplate>

                <asp:Repeater ID="rptGroups" runat="server" OnItemDataBound="rptGroups_ItemDataBound">
                    <ItemTemplate>
                        <div class="perm-group mb-3">
                            <div class="perm-group-title"><%# Eval("GroupName") %></div>

                            <div class="table-responsive">
                                <table class="table table-sm perm-table mb-0">
                                    <thead>
                                        <tr>
                                            <th>Menu</th>
                                            <th class="text-center">New</th>
                                            <th class="text-center">Update</th>
                                            <th class="text-center">Delete</th>
                                            <th class="text-center">More Options</th>
                                            <th></th>
                                        </tr>
                                    </thead>
                                    <tbody>
                                        <asp:Repeater ID="rptMenus" runat="server" OnItemDataBound="rptMenus_ItemDataBound">
                                            <ItemTemplate>
                                                <tr>
                                                    <td>
                                                        <asp:HiddenField ID="hdnRoleAccessMasterId" runat="server" Value='<%# Eval("RoleAccessMasterId") %>' />
                                                        <asp:HiddenField ID="hdnForMenu" runat="server" Value='<%# Eval("ForMenu") %>' />
                                                        <%# Eval("MenuName") %>
                                                </td>
                                                    <td class="text-center">
                                                        <asp:CheckBox ID="chkNew" runat="server" /></td>
                                                    <td class="text-center">
                                                        <asp:CheckBox ID="chkUpdate" runat="server" /></td>
                                                    <td class="text-center">
                                                        <asp:CheckBox ID="chkDelete" runat="server" /></td>
                                                    <td class="text-center">
                                                        <asp:CheckBox ID="chkMoreOptions" runat="server" /></td>
                                                    <td>
                                                        <button type="button" class="btn btn-sm btn-outline-secondary js-toggle-buttons">
                                                            <i class="fa-solid fa-chevron-down"></i>Buttons
                                                   
                                                        </button>
                                                    </td>
                                                </tr>
                                                <tr class="buttons-row collapsed">
                                                    <td colspan="6">
                                                        <div class="row">
                                                            <asp:Repeater ID="rptButtons" runat="server">
                                                                <ItemTemplate>
                                                                    <div class="col-md-4 mb-1">
                                                                        <asp:HiddenField ID="hdnRoleMoreOptionsId" runat="server" Value='<%# Eval("RoleMoreOptionsId") %>' />
                                                                        <asp:HiddenField ID="hdnButtonName" runat="server" Value='<%# Eval("ButtonName") %>' />
                                                                        <asp:HiddenField ID="hdnLinkButtonName" runat="server" Value='<%# Eval("LinkButtonName") %>' />
                                                                        <asp:HiddenField ID="hdnButtonPageName" runat="server" Value='<%# Eval("ButtonPageName") %>' />
                                                                        <div class="form-check">
                                                                            <input type="checkbox" id="chkAllow" runat="server" class="form-check-input" style="border:1px solid #ccc!important" />
                                                                            <label class="form-check-label" for="chkAllow"><%# Eval("ButtonName") %></label>
                                                                        </div>
                                                                    </div>
                                                                </ItemTemplate>
                                                            </asp:Repeater>
                                                        </div>
                                                    </td>
                                                </tr>
                                            </ItemTemplate>
                                        </asp:Repeater>
                                    </tbody>
                                </table>
                            </div>
                        </div>
                    </ItemTemplate>
                </asp:Repeater>

                <asp:Panel ID="pnlEmpty" runat="server" Visible="false" CssClass="text-center text-muted py-5">
                    No permission-managed menus were found for this role's company.
           
                </asp:Panel>

                <div class="d-flex justify-content-end mt-3 mb-4">
                    <asp:LinkButton ID="btnSave" runat="server" CssClass="btn btn-primary" OnClick="btnSave_Click"
                        OnClientClick="this.disabled=true; toastr.info('Saving permissions...');">
                    <i class="fa-solid fa-floppy-disk me-1"></i> Save Permissions
                </asp:LinkButton>
                </div>

            </ContentTemplate>
        </asp:UpdatePanel>
    </div>

    <script>
        document.addEventListener('click', function (e) {
            var btn = e.target.closest('.js-toggle-buttons');
            if (!btn) return;

            var row = btn.closest('tr');
            var next = row.nextElementSibling;
            if (next && next.classList.contains('buttons-row')) {
                next.classList.toggle('collapsed');
            }
        });
</script>

</asp:Content>
