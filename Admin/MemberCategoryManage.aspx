<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberCategoryManage.aspx.cs" Inherits="MemberCategoryManage" %>
<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">


    <style>
        .form-section {
            border-radius: 0.75rem;
            border: 1px solid #eef0f2;
            padding: 1.25rem;
            margin-bottom: 1rem;
                        box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.1), 0 2px 4px -1px rgba(0, 0, 0, 0.06);
        }

        .form-section h6 {
            font-weight: 700;
            margin-bottom: 1rem;
            color: #344054;
        }

        .required-mark {
            color: #d33;
        }

        #gvCategory th {
            white-space: nowrap;
            font-size: 0.85rem;
            text-transform: uppercase;
            letter-spacing: 0.03em;
            color: #6c757d;
            border-bottom: 2px solid #eef0f2;
        }

        #gvCategory td {
            vertical-align: middle;
        }

        .empty-state {
            padding: 3rem 1rem;
            text-align: center;
            color: #6c757d;
        }

        .empty-state i {
            font-size: 2.5rem;
            opacity: 0.4;
            margin-bottom: 0.75rem;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="container-fluid py-3">

    <div class="d-flex justify-content-between align-items-center mb-3">
        <div>
            <h4 class="mb-0">Member Category</h4>
            <small class="text-muted">Manage the "Member Type" options used on the Member form</small>
        </div>
    </div>

    <asp:UpdatePanel ID="upCategory" runat="server">
        <ContentTemplate>

            <div class="d-flex justify-content-end mb-3">
                <asp:LinkButton ID="btnAddNew" runat="server" CssClass="btn btn-primary" OnClick="btnAddNew_Click" CausesValidation="false">
                    <i class="fa-solid fa-plus me-1"></i> Add Category
                </asp:LinkButton>
            </div>

            <asp:Panel ID="pnlCategoryForm" runat="server" Visible="false" CssClass="card form-section" style="max-width:500px;">
                <h6><asp:Literal ID="litFormTitle" runat="server" Text="Add Category" /></h6>
                <asp:HiddenField ID="hdnCategoryId" runat="server" />

                <div class="mb-3">
                    <label class="form-label">Category Name <span class="required-mark">*</span></label>
                    <asp:TextBox ID="txtCategory" runat="server" CssClass="form-control" MaxLength="100" />
                    <asp:RequiredFieldValidator runat="server" ControlToValidate="txtCategory"
                        CssClass="text-danger small" Display="Dynamic" ValidationGroup="CategoryForm"
                        ErrorMessage="Category name is required." />
                </div>

                <div class="mb-3">
                    <div class="form-check">
                        <asp:CheckBox ID="chkIsFeeStructure" runat="server" CssClass="form-check-input" />
                        <label class="form-check-label ms-1">Uses Fee Structure</label>
                    </div>
                    <small class="text-muted d-block">Not used yet - reserved for the upcoming Member Fee page.</small>
                </div>

                <div class="d-flex justify-content-end gap-2 mt-3">
                    <asp:LinkButton ID="btnFormCancel" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnFormCancel_Click" CausesValidation="false">
                        Cancel
                    </asp:LinkButton>
                    <asp:LinkButton ID="btnSaveCategory" runat="server" CssClass="btn btn-primary" OnClick="btnSaveCategory_Click" ValidationGroup="CategoryForm">
                        <i class="fa-solid fa-floppy-disk me-1"></i> Save
                    </asp:LinkButton>
                </div>
            </asp:Panel>

            <div class="table-responsive">
                <asp:GridView ID="gvCategory" runat="server"
                    CssClass="table table-hover align-middle dt-grid"
                    AutoGenerateColumns="false"
                    DataKeyNames="CategoryID"
                    ShowHeaderWhenEmpty="True"
                    OnRowCommand="gvCategory_RowCommand"
                    EmptyDataText=""
                    GridLines="None">
                    <Columns>
                        <asp:BoundField DataField="CategoryID" HeaderText="ID" />
                        <asp:BoundField DataField="Category" HeaderText="Category" />
                        <asp:TemplateField HeaderText="Fee Structure">
                            <ItemTemplate>
                                <%# (Eval("IsFeeStructure").ToString() == "True" || Eval("IsFeeStructure").ToString() == "1") ? "Donation Applied" : "Donation Not Applied" %>
                            </ItemTemplate>
                        </asp:TemplateField>

                        <asp:TemplateField HeaderText="Actions">
                            <ItemTemplate>
                                <div class="btn-group btn-group-sm">
                                    <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline-primary"
                                        CommandName="EditCategory" CommandArgument='<%# Eval("CategoryID") %>' ToolTip="Edit">
                                        <i class="fa-solid fa-pen"></i>
                                    </asp:LinkButton>
                                    <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger"
                                        CommandName="DeleteCategory" CommandArgument='<%# Eval("CategoryID") %>'
                                        OnClientClick="return ShowConfirm(this,'Delete Category?','A record that is in use cannot be deleted. Otherwise it moves to the Recycle Bin.','warning','Delete','#d33');" ToolTip="Delete">
                                        <i class="fa-solid fa-trash"></i>
                                    </asp:LinkButton>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>

                <asp:Panel ID="pnlEmpty" runat="server" CssClass="empty-state" Visible="false">
                    <i class="fa-solid fa-tags d-block"></i>
                    <div class="fw-semibold">No categories found</div>
                    <div class="small">Add a new category to get started.</div>
                </asp:Panel>
            </div>

        </ContentTemplate>
    </asp:UpdatePanel>
</div>
</asp:Content>
