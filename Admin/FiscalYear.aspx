<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="FiscalYear.aspx.cs" Inherits="Admin_FiscalYear" %>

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

        #gvFiscalYear th {
            white-space: nowrap;
            font-size: 0.85rem;
            text-transform: uppercase;
            letter-spacing: 0.03em;
            color: #6c757d;
            border-bottom: 2px solid #eef0f2;
        }

        #gvFiscalYear td {
            vertical-align: middle;
        }

        table.dt-grid td,
        table.dt-grid th {
            height: 36px;
            padding: 0.25rem 0.75rem;
            vertical-align: middle;
            font-size: 0.85rem;
        }

        table.dt-grid td .btn {
            padding: 0.1rem 0.5rem;
            font-size: 0.78rem;
            line-height: 1.3;
        }

        table.dt-grid td .btn i {
            font-size: 0.75rem;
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

        <div class="d-flex justify-content-between align-items-center mb-2">
            <div>
                <h4 class="mb-0">Fiscal Year &amp; Opening Balance</h4>
            </div>


        </div>


        <div class="card">
            <div class="card-body">


                <asp:UpdatePanel ID="upFiscalYear" runat="server">
                    <ContentTemplate>

                        <div class="row g-2 align-items-center mb-2">

                            <!-- Search -->
                            <div class="col-12 col-md-5">

                                <div class="input-group">
                                    <span class="input-group-text bg-white">
                                        <i class="fa-solid fa-magnifying-glass"></i>
                                    </span>

                                    <asp:TextBox
                                        ID="txtSearch"
                                        runat="server"
                                        CssClass="form-control live-search"
                                        placeholder="Search Fiscal Year..." />
                                </div>

                            </div>

                            <!-- Add New -->
                            <div class="col-12 col-md-7 d-flex justify-content-end">

                                <asp:LinkButton
                                    ID="btnAddNew"
                                    runat="server"
                                    CssClass="btn btn-primary"
                                    OnClick="btnAddNew_Click"
                                    CausesValidation="false">

<i class="fa-solid fa-plus me-1"></i>
Add New

                                </asp:LinkButton>

                            </div>

                        </div>


                        <asp:Panel ID="pnlFiscalYearForm"
                            runat="server"
                            Visible="false"
                            CssClass="card form-section"
                            Style="max-width: 1100px;">

                            <div class="card-body">

                                <h6 class="mb-4">
                                    <asp:Literal
                                        ID="litFormTitle"
                                        runat="server"
                                        Text="Add Fiscal Year" />
                                </h6>

                                <asp:HiddenField
                                    ID="hdnFiscalYearId"
                                    runat="server" />

                                <div class="row g-3">

                                    <!-- Year Name -->
                                    <div class="col-lg-3 col-md-6">

                                        <label class="form-label">
                                            Year Name<span class="required-mark">*</span>
                                        </label>

                                        <asp:TextBox
                                            ID="txtYearName"
                                            runat="server"
                                            CssClass="form-control"
                                            AutoComplete="off" />

                                        <asp:RequiredFieldValidator
                                            runat="server"
                                            ControlToValidate="txtYearName"
                                            Display="Dynamic"
                                            ErrorMessage="Year Name is required"
                                            CssClass="text-danger small"
                                            ValidationGroup="btnSubmit">
                                        </asp:RequiredFieldValidator>

                                    </div>

                                    <!-- Start Date -->
                                    <div class="col-lg-3 col-md-6">

                                        <label class="form-label">
                                            Start Date<span class="required-mark">*</span>
                                        </label>

                                        <asp:TextBox
                                            ID="txtStartDate"
                                            runat="server"
                                            CssClass="form-control calendar"
                                            AutoComplete="off" />

                                        <asp:RequiredFieldValidator
                                            runat="server"
                                            ControlToValidate="txtStartDate"
                                            Display="Dynamic"
                                            ErrorMessage="Start Date is required"
                                            CssClass="text-danger small"
                                            ValidationGroup="btnSubmit">
                                        </asp:RequiredFieldValidator>

                                    </div>

                                    <!-- End Date -->
                                    <div class="col-lg-3 col-md-6">

                                        <label class="form-label">
                                            End Date<span class="required-mark">*</span>
                                        </label>

                                        <asp:TextBox
                                            ID="txtEndDate"
                                            runat="server"
                                            CssClass="form-control calendar"
                                            AutoComplete="off" />

                                        <asp:RequiredFieldValidator
                                            runat="server"
                                            ControlToValidate="txtEndDate"
                                            Display="Dynamic"
                                            ErrorMessage="End Date is required"
                                            CssClass="text-danger small"
                                            ValidationGroup="btnSubmit">
                                        </asp:RequiredFieldValidator>

                                    </div>

                                    <!-- Status -->
                                    <div class="col-lg-3 col-md-6">

                                        <label class="form-label">
                                            Status<span class="required-mark">*</span>
                                        </label>

                                        <asp:DropDownList
                                            ID="rdStatus"
                                            runat="server"
                                            CssClass="form-select chzn-select"
                                            data-chosen-width="100%">

                                            <asp:ListItem
                                                Text="Active"
                                                Value="1"
                                                Selected="True" />

                                            <asp:ListItem
                                                Text="Inactive"
                                                Value="0" />

                                        </asp:DropDownList>

                                        <asp:RequiredFieldValidator
                                            runat="server"
                                            ControlToValidate="rdStatus"
                                            Display="Dynamic"
                                            ErrorMessage="Status is required"
                                            CssClass="text-danger small"
                                            ValidationGroup="btnSubmit">
                                        </asp:RequiredFieldValidator>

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
                                        ID="btnSaveFiscalYear"
                                        runat="server"
                                        CssClass="btn btn-primary"
                                        OnClick="btnSaveFiscalYear_Click"
                                        ValidationGroup="btnSubmit">

                <i class="fa-solid fa-floppy-disk me-1"></i>
                Save

                                    </asp:LinkButton>

                                </div>

                            </div>

                        </asp:Panel>

                        <div class="table-responsive">
                            <asp:HiddenField
                                ID="ActiveYear"
                                runat="server" />

                            <asp:GridView ID="gvFiscal" runat="server"
                                CssClass="table table-hover align-middle dt-grid"
                                ShowHeaderWhenEmpty="True"
                                AutoGenerateColumns="false"
                                EmptyDataText=""
                                GridLines="None"
                                DataKeyNames="FiscalYearId"
                                OnRowDataBound="gvFiscal_RowDataBound">

                                <Columns>
                                    <asp:BoundField DataField="YearName" SortExpression="YearName" HeaderText="Year Name"></asp:BoundField>
                                    <asp:BoundField DataField="StartDate" SortExpression="StartDate" DataFormatString="{0:dd-MM-yyyy}" HeaderText="Start Date">
                                        <%--<ItemStyle Width="80px" />--%>
                                    </asp:BoundField>
                                    <asp:BoundField DataField="EndDate" SortExpression="EndDate" DataFormatString="{0:dd-MM-yyyy}" HeaderText="End Date">
                                        <%--<ItemStyle Width="80px" />--%>
                                    </asp:BoundField>
                                    <asp:BoundField DataField="Active" SortExpression="Active" HeaderText="Status"></asp:BoundField>
                                    <asp:TemplateField HeaderText="Actions">
                                        <ItemTemplate>
                                            <asp:LinkButton ID="lnkEdit" runat="server" CssClass="btn btn-outline-primary" ToolTip="Edit" CommandArgument='<%#Eval("FiscalYearId")%>' OnClick="lnkEdit_Click">
                                         <i class="fa-solid fa-pen"></i>
                                            </asp:LinkButton>
                                            <asp:LinkButton
                                                ID="lnkUpdateOB"
                                                runat="server"
                                                Visible="false"
                                                CssClass="btn btn-outline-secondary"
                                                CommandArgument='<%# Eval("FiscalYearId") %>'
                                                OnClick="lnkUpdateOpeningBalances_Click"
                                                ToolTip="Update Opening Balances">

    <i class="fa-solid fa-pen-to-square me-1"></i>
    Update Opening Balances
</asp:LinkButton>
                                        </ItemTemplate>
                                        <ItemStyle />
                                    </asp:TemplateField>
                                </Columns>

                            </asp:GridView>

                            <asp:Panel
                                ID="pnlEmpty"
                                runat="server"
                                CssClass="empty-state"
                                Visible="false">

                                <i class="fa-solid fa-tags d-block"></i>

                                <div class="fw-semibold">
                                    No Fiscal Year found
                                </div>

                                <div class="small">
                                    No opening balance records found.
                                </div>

                            </asp:Panel>

                        </div>

                    </ContentTemplate>
                </asp:UpdatePanel>
            </div>

        </div>

    </div>
</asp:Content>

