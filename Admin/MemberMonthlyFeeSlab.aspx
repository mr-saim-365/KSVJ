<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberMonthlyFeeSlab.aspx.cs" Inherits="Admin_MemberMonthlyFeeSlab" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">


    <style>
        .form-section {
            border-radius: 0.75rem;
            border: 1px solid #eef0f2;
            padding: 12px;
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

        #gvFeeSlab th {
            white-space: nowrap;
            font-size: 0.85rem;
            text-transform: uppercase;
            letter-spacing: 0.03em;
            color: #6c757d;
            border-bottom: 2px solid #eef0f2;
        }

        #gvFeeSlab td {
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
    <div class="container-fluid py-2">

        <div class="d-flex justify-content-between align-items-center mb-3">
            <div>
                <h4 class="mb-0">Member Monthly Fee Slab</h4>
            </div>
        </div>

        <div class="card">
            <div class="card-body">
                <asp:UpdatePanel ID="upFeeSlabs" runat="server">
                    <ContentTemplate>

                        <div class="d-flex justify-content-end mb-3">
                            <asp:LinkButton ID="btnAddNew" runat="server" CssClass="btn btn-primary" OnClick="btnAddNew_Click" CausesValidation="false">
            <i class="fa-solid fa-plus me-1"></i> Add New
                            </asp:LinkButton>
                        </div>

                        <asp:Panel ID="pnlFeeSlabForm"
                            runat="server"
                            Visible="false"
                            CssClass="card form-section"
                            Style="max-width: 900px;">

                            <div class="card-body">

                                <h6 class="mb-4">
                                    <asp:Literal
                                        ID="litFormTitle"
                                        runat="server"
                                        Text="Add Fee Slab" />
                                </h6>

                                <asp:HiddenField
                                    ID="hdnFeeSlabId"
                                    runat="server" />

                                <!-- Row 1 -->
                                <div class="row g-3">

                                    <!-- ID -->
                                    <div class="col-md-4">
                                        <label class="form-label">
                                            ID
                                        </label>

                                        <asp:TextBox
                                            ID="txtFeeSlabID"
                                            runat="server"
                                            CssClass="form-control"
                                            ReadOnly="true" />
                                    </div>

                                    <!-- Category -->
                                    <div class="col-md-4">
                                        <label class="form-label">
                                            Category
                                        </label>

                                        <asp:DropDownList
                                            ID="cboCategory"
                                            runat="server"
                                            CssClass="form-select chzn-select"
                                            data-chosen-width="100%">

                                            <asp:ListItem
                                                Text="Select Detail"
                                                Value="0"
                                                Selected="True" />

                                            <asp:ListItem
                                                Text="Member Monthly Fee"
                                                Value="21" />

                                            <asp:ListItem
                                                Text="Daughter of Jamat"
                                                Value="1" />

                                        </asp:DropDownList>
                                    </div>

                                    <!-- Amount -->
                                    <div class="col-md-4">
                                        <label class="form-label">
                                            Amount
                                        </label>

                                        <asp:TextBox
                                            ID="txtAmount"
                                            runat="server"
                                            CssClass="form-control floattext"
                                            AutoComplete="off"
                                            Style="text-align: right;" />
                                    </div>

                                </div>

                                <!-- Row 2 -->
                                <div class="row g-3 mt-1">

                                    <!-- Late Charges -->
                                    <div class="col-md-4">
                                        <label class="form-label">
                                            Late Charges
                                        </label>

                                        <asp:TextBox
                                            ID="txtLateCharges"
                                            runat="server"
                                            CssClass="form-control floattext"
                                            AutoComplete="off"
                                            Style="text-align: right;" />
                                    </div>

                                    <!-- Starting Date -->
                                    <div class="col-md-4">
                                        <label class="form-label">
                                            Starting Date
                                        </label>

                                        <asp:TextBox
                                            ID="txtStartingDate"
                                            runat="server"
                                            CssClass="form-control calendar"
                                            AutoComplete="off" />
                                    </div>

                                    <!-- Ending Date -->
                                    <div class="col-md-4">
                                        <label class="form-label">
                                            Ending Date
                                        </label>

                                        <asp:TextBox
                                            ID="txtEndingDate"
                                            runat="server"
                                            CssClass="form-control calendar"
                                            AutoComplete="off" />
                                    </div>

                                </div>

                                <!-- Buttons -->
                                <div class="d-flex justify-content-end gap-2 mt-4">

                                    <asp:LinkButton
                                        ID="btnFormCancel"
                                        runat="server"
                                        CssClass="btn btn-outline-secondary"
                                        OnClick="btnFormCancel_Click"
                                        CausesValidation="false">

        <i class="fa-solid fa-xmark me-1"></i>
        Cancel

                                    </asp:LinkButton>

                                    <asp:LinkButton
                                        ID="btnSaveFeeSlab"
                                        runat="server"
                                        CssClass="btn btn-primary"
                                        OnClick="btnSaveFeeSlab_Click">

        <i class="fa-solid fa-floppy-disk me-1"></i>
        Save

                                    </asp:LinkButton>

                                </div>

                            </div>

                        </asp:Panel>

                        <div class="table-responsive">
                            <asp:GridView ID="gvFeeSlab" runat="server"
                                CssClass="table table-hover align-middle dt-grid"
                                AutoGenerateColumns="false"
                                DataKeyNames="FeeSlabID"
                                ShowHeaderWhenEmpty="True"
                                OnRowCommand="gvFeeSlab_RowCommand"
                                EmptyDataText=""
                                GridLines="None">
                                <Columns>
                                    <asp:BoundField DataField="FeeSlabID" SortExpression="FeeSlabID" HeaderText="ID" Visible="true"></asp:BoundField>
                                    <asp:BoundField DataField="Category" SortExpression="Category" HeaderText="Category"></asp:BoundField>
                                    <asp:BoundField DataField="Amount" SortExpression="Amount" HeaderText="Amount"></asp:BoundField>
                                    <asp:BoundField DataField="LateCharges" SortExpression="LateCharges" HeaderText="Late Charges"></asp:BoundField>
                                    <asp:BoundField DataField="SDate" SortExpression="SDate" HeaderText="Starting Date" DataFormatString="{0:dd-MMM-yyyy}"></asp:BoundField>
                                    <asp:BoundField DataField="EDate" SortExpression="EDate" HeaderText="Ending Date" DataFormatString="{0:dd-MMM-yyyy}"></asp:BoundField>

                                    <asp:TemplateField HeaderText="Actions">
                                        <ItemTemplate>
                                            <div class="btn-group btn-group-sm">
                                                <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline-primary"
                                                    CommandName="EditFeeSlab" CommandArgument='<%# Eval("FeeSlabID") %>' ToolTip="Edit">
                                <i class="fa-solid fa-pen"></i>
                                                </asp:LinkButton>
                                                <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger"
                                                    CommandName="DeleteFeeSlab" CommandArgument='<%# Eval("FeeSlabID") %>'
                                                    OnClientClick="return ShowConfirm(this,'Delete Fee Slab?','A record that is in use cannot be deleted. Otherwise it moves to the Recycle Bin.','warning','Delete','#d33');" ToolTip="Delete">
                                <i class="fa-solid fa-trash"></i>
                                                </asp:LinkButton>
                                            </div>
                                        </ItemTemplate>
                                    </asp:TemplateField>
                                </Columns>
                            </asp:GridView>

                            <asp:Panel ID="pnlEmpty" runat="server" CssClass="empty-state" Visible="false">
                                <i class="fa-solid fa-tags d-block"></i>
                                <div class="fw-semibold">No Fee Slab found</div>
                                <div class="small">Add a new Fee Slab to get started.</div>
                            </asp:Panel>
                        </div>

                    </ContentTemplate>
                </asp:UpdatePanel>
            </div>

        </div>


    </div>
</asp:Content>
