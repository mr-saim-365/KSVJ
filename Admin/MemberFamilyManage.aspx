<%@ Page Title="Family Management" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberFamilyManage.aspx.cs" Inherits="MemberFamilyManage"  %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">

    <style>
        .form-section {
            border-radius: 0.75rem;
            border: 1px solid #eef0f2;
            padding: 1.25rem;
            margin-bottom: 1rem;
        }

        .form-section h6 {
            font-weight: 700;
            margin-bottom: 1rem;
            color: #344054;
        }

        .required-mark {
            color: #d33;
        }

        #gvFamily th {
            white-space: nowrap;
            font-size: 0.85rem;
            text-transform: uppercase;
            letter-spacing: 0.03em;
            color: #6c757d;
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="container-fluid py-3">

    <div class="d-flex justify-content-between align-items-center mb-3">
        <div>
            <h4 class="mb-0">Family Management</h4>
            <small class="text-muted">Manage the family list used across Member records</small>
        </div>
    </div>

    <asp:UpdatePanel ID="upContent" runat="server">
        <ContentTemplate>

            <div class="row g-2 align-items-center mb-3">
                <div class="col-12 col-md-5">
                    <div class="input-group">
                        <span class="input-group-text bg-white"><i class="fa-solid fa-magnifying-glass"></i></span>
                        <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control" placeholder="Search families..." />
                    </div>
                </div>
                <div class="col-6 col-md-2">
                    <asp:LinkButton ID="btnSearch" runat="server" CssClass="btn btn-outline-primary w-100" OnClick="btnSearch_Click" CausesValidation="false">
                        <i class="fa-solid fa-filter me-1"></i> Search
                    </asp:LinkButton>
                </div>
                <div class="col-6 col-md-2">
                    <asp:LinkButton ID="btnAddNew" runat="server" CssClass="btn btn-primary w-100" OnClick="btnAddNew_Click" CausesValidation="false">
                        <i class="fa-solid fa-plus me-1"></i> Add New
                    </asp:LinkButton>
                </div>
            </div>

            <asp:Panel ID="pnlFamilyForm" runat="server" Visible="false" CssClass="card form-section" style="max-width:500px;">
                <h6><asp:Literal ID="litFormTitle" runat="server" Text="Add Family" /></h6>
                <asp:HiddenField ID="hdnFamilyId" runat="server" />

                <div class="row g-3">
                    <div class="col-md-6">
                        <label class="form-label">Family Code</label>
                        <asp:TextBox ID="txtFamilyCode" runat="server" CssClass="form-control" Enabled="false" />
                        <small class="text-muted d-block">Auto-generated on save.</small>
                    </div>
                    <div class="col-md-6">
                        <label class="form-label">Family Name <span class="required-mark">*</span></label>
                        <asp:TextBox ID="txtFamilyName" runat="server" CssClass="form-control" MaxLength="500" />
                        <asp:RequiredFieldValidator runat="server" ControlToValidate="txtFamilyName"
                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="FamilyForm"
                            ErrorMessage="Family name is required." />
                    </div>
                </div>

                <div class="d-flex justify-content-end gap-2 mt-3">
                    <asp:LinkButton ID="btnFormCancel" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnFormCancel_Click" CausesValidation="false">
                        Cancel
                    </asp:LinkButton>
                    <asp:LinkButton ID="btnSaveFamily" runat="server" CssClass="btn btn-primary" OnClick="btnSaveFamily_Click" ValidationGroup="FamilyForm">
                        <i class="fa-solid fa-floppy-disk me-1"></i> Save
                    </asp:LinkButton>
                </div>
            </asp:Panel>

            <div class="table-responsive mb-3">
                <asp:GridView ID="gvFamily" runat="server"
                    CssClass="table table-hover align-middle dt-grid"
                    AutoGenerateColumns="false"
                    DataKeyNames="FamilyID"
                               ShowHeaderWhenEmpty="True"
                    OnRowCommand="gvFamily_RowCommand"
                    EmptyDataText=""
                    GridLines="None">
 
                    <Columns>
                        <asp:BoundField DataField="FamilyID" HeaderText="ID" />
                        <asp:BoundField DataField="FamilyCode" HeaderText="Family Code" />
                        <asp:BoundField DataField="FamilyName" HeaderText="Family Name" />

                        <asp:TemplateField HeaderText="Actions">
                            <ItemTemplate>
                                <div class="btn-group btn-group-sm">
                                    <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline-primary"
                                        CommandName="EditFamily" CommandArgument='<%# Eval("FamilyID") %>' ToolTip="Edit">
                                        <i class="fa-solid fa-pen"></i>
                                    </asp:LinkButton>
                                    <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger"
                                        CommandName="DeleteFamily" CommandArgument='<%# Eval("FamilyID") %>'
                                        OnClientClick="return ShowConfirm(this,'Delete Family?','A record that is in use cannot be deleted. Otherwise it moves to the Recycle Bin.','warning','Delete','#d33');" ToolTip="Delete">
                                        <i class="fa-solid fa-trash"></i>
                                    </asp:LinkButton>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>


        </ContentTemplate>
    </asp:UpdatePanel>
</div>
</asp:Content>
