<%@ Page Title="Wife Detail" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberWifeManage.aspx.cs" Inherits="MemberWifeManage" %>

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

        .member-context .form-label {
            font-size: 0.8rem;
            color: #6c757d;
            margin-bottom: 0;
        }

        .member-context .value {
            font-weight: 600;
        }

        .reg-grid {
            display: grid;
            grid-template-columns: 1fr 1fr;
        }

        .reg-field {
            border: 1px solid #dee2e6;
            margin: -1px 0 0 -1px; /* collapse shared borders between adjacent cells */
            padding: .75rem 1rem;
        }

            .reg-field label {
                font-size: .85rem;
                font-weight: 600;
                margin-bottom: 0;
            }

            .reg-field.stacked label {
                display: block;
                margin-bottom: .35rem;
            }

            .reg-field.empty {
                border-color: transparent;
            }

        @media (max-width: 767px) {
            .reg-grid {
                grid-template-columns: 1fr;
            }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-3">

        <div class="d-flex justify-content-between align-items-center mb-3">
            <div>
                <h4 class="mb-0">Wife Detail</h4>
                <small class="text-muted">Up to 4 wife records per member</small>
            </div>
            <asp:LinkButton ID="btnBack" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnBack_Click" CausesValidation="false">
            <i class="fa-solid fa-arrow-left me-1"></i> Back to Member
        </asp:LinkButton>
        </div>

        <div class="card form-section member-context">
            <div class="row g-3">
                <div class="col-md-3">
                    <div class="form-label">Membership #</div>
                    <div class="value">
                        <asp:Literal ID="litMembershipNo" runat="server" />
                    </div>
                </div>
                <div class="col-md-3">
                    <div class="form-label">Name</div>
                    <div class="value">
                        <asp:Literal ID="litMemberName" runat="server" />
                    </div>
                </div>
                <div class="col-md-3">
                    <div class="form-label">Father Name</div>
                    <div class="value">
                        <asp:Literal ID="litFatherName" runat="server" />
                    </div>
                </div>
                <div class="col-md-3">
                    <div class="form-label">Family</div>
                    <div class="value">
                        <asp:Literal ID="litFamilyName" runat="server" />
                    </div>
                </div>
            </div>
        </div>

        <asp:UpdatePanel ID="upContent" runat="server">
            <ContentTemplate>

                <div class="d-flex justify-content-between align-items-center mb-2">
                    <h6 class="mb-0">Wife Records</h6>
                    <asp:LinkButton ID="btnAddNew" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnAddNew_Click" CausesValidation="false">
                    <i class="fa-solid fa-plus me-1"></i> Add New
                </asp:LinkButton>
                </div>

                <div class="table-responsive mb-3">
                    <asp:GridView ID="gvWifeDet" runat="server"
                        CssClass="table table-hover align-middle"
                        AutoGenerateColumns="false"
                        DataKeyNames="MemberWifeID"
                        OnRowCommand="gvWifeDet_RowCommand"
                        OnRowDataBound="gvWifeDet_RowDataBound"
                        EmptyDataText="No wife records found."
                        GridLines="None">
                        <Columns>
                            <asp:BoundField DataField="WifeName" HeaderText="Wife Name" />
                            <asp:BoundField DataField="WifeFatherName" HeaderText="Father Name" />
                            <asp:BoundField DataField="MemberFamilyName" HeaderText="Family" />
                            <asp:BoundField DataField="DOB" HeaderText="DOB" DataFormatString="{0:dd-MMM-yyyy}" />
                            <asp:BoundField DataField="CNICNo" HeaderText="CNIC" />
                            <asp:BoundField DataField="MarriageDt" HeaderText="Marriage Date" DataFormatString="{0:dd-MMM-yyyy}" />
                            <asp:BoundField DataField="BloodGroup" HeaderText="Blood Group" />
                            <asp:BoundField DataField="DeathOn" HeaderText="Death On" DataFormatString="{0:dd-MMM-yyyy}" />

                            <asp:TemplateField HeaderText="Actions">
                                <ItemTemplate>
                                    <div class="btn-group btn-group-sm">
                                        <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline-primary"
                                            CommandName="EditWife" CommandArgument='<%# Eval("MemberWifeID") %>' ToolTip="Edit">
                                        <i class="fa-solid fa-pen"></i>
                                    </asp:LinkButton>
                                        <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger"
                                            CommandName="DeleteWife" CommandArgument='<%# Eval("MemberWifeID") %>'
                                            OnClientClick="return ShowConfirm(this,'Delete Wife Record?','This record will be deactivated.','warning','Delete','#d33');" ToolTip="Delete">
                                        <i class="fa-solid fa-trash"></i>
                                    </asp:LinkButton>
                                    </div>
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>

                <asp:Panel ID="pnlWifeForm" runat="server" Visible="false" CssClass="mt-3">
                    <h6>
                        <asp:Literal ID="litFormTitle" runat="server" Text="Add Wife" /></h6>
                    <asp:HiddenField ID="hdnWifeId" runat="server" />

                    <div class="reg-grid">
                        <!-- Row 1: Wife Name | Family -->
                        <div class="reg-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Wife Name <span class="required-mark">*</span></label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtWifeName" runat="server" CssClass="form-control w-max-250" />
                                <asp:RequiredFieldValidator runat="server" ControlToValidate="txtWifeName"
                                    CssClass="text-danger small" Display="Dynamic" ValidationGroup="WifeForm"
                                    ErrorMessage="Wife name is required." />
                            </div>
                        </div>
                        <div class="reg-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Family <span class="required-mark">*</span></label>
                            </div>
                            <div class="col-8">
                                <asp:DropDownList ID="ddlWifeFamily" runat="server" CssClass="form-select chzn-select" data-chosen-width="250px" />
                                <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlWifeFamily"
                                    CssClass="text-danger small" Display="Dynamic" ValidationGroup="WifeForm"
                                    InitialValue="0" ErrorMessage="Family is required." />
                            </div>
                        </div>

                        <!-- Row 2: Father is a member? | Father Name/Father dropdown -->
                        <div class="reg-field d-flex align-items-center">
                            <div class="form-check mb-0">
                                <asp:CheckBox ID="chkFatherIsMember" runat="server" CssClass="form-check-input"
                                    AutoPostBack="true" OnCheckedChanged="chkFatherIsMember_CheckedChanged" />
                                <label class="form-check-label ms-1">Father is a member too?</label>
                            </div>
                        </div>
                        <div class="reg-field">
                            <asp:Panel ID="pnlFatherIsMember" runat="server" Visible="false">
                                <label class="d-block mb-1">Father (select member) <span class="required-mark">*</span></label>
                                <asp:DropDownList ID="ddlFatherDetail" runat="server" CssClass="form-select chzn-select" />
                            </asp:Panel>
                            <asp:Panel ID="pnlFatherNotMember" runat="server" Visible="true">
                                <label class="d-block mb-1">Father's Name <span class="required-mark">*</span></label>
                                <asp:TextBox ID="txtWifeFatherName" runat="server" CssClass="form-control" />
                            </asp:Panel>
                        </div>

                        <!-- Row 3: Gender | Marital Status -->
                        <div class="reg-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Gender</label>
                            </div>
                            <div class="col-8">
                                <asp:DropDownList ID="ddlWifeGender" runat="server" CssClass="form-select chzn-select" data-chosen-width="180px">
                                    <asp:ListItem Text="Female" Value="1" Selected="True" />
                                </asp:DropDownList>
                            </div>
                        </div>
                        <div class="reg-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Marital Status</label>
                            </div>
                            <div class="col-8">
                                <asp:DropDownList ID="ddlMaritalStatus" runat="server" CssClass="form-select chzn-select" data-chosen-width="180px">
                                    <asp:ListItem Text="Under-Marriage" Value="0" Selected="True" />
                                    <asp:ListItem Text="Divorced" Value="1" />
                                </asp:DropDownList>
                            </div>
                        </div>

                        <!-- Row 4: Date of Birth | CNIC No -->
                        <div class="reg-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Date of Birth</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtWifeDOB" runat="server" CssClass="form-control calendar w-max-180" />
                            </div>
                        </div>
                        <div class="reg-field row align-items-center g-0">
                            <div class="col-4">
                                <label>CNIC No</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtWifeCNIC" runat="server" CssClass="form-control w-max-180"
                                    placeholder="00000-0000000-0" MaxLength="15"
                                    onkeypress="return OnlyDigits(event)" onkeyup="FormatCNIC(this)" />
                            </div>
                        </div>

                        <!-- Row 5: Cell # | Email -->
                        <div class="reg-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Cell #</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtWifeCell" runat="server" CssClass="form-control w-max-180"
                                    placeholder="####-#######" MaxLength="12"
                                    onkeypress="return OnlyDigits(event)" onkeyup="FormatCellNo(this)" />
                            </div>
                        </div>
                        <div class="reg-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Email</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtWifeEmail" runat="server" CssClass="form-control w-max-250" TextMode="Email" />
                            </div>
                        </div>

                        <!-- Row 6: Blood Group | Marriage Date -->
                        <div class="reg-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Blood Group</label>
                            </div>
                            <div class="col-8">
                                <asp:DropDownList ID="ddlWifeBloodGroup" runat="server" CssClass="form-select chzn-select" data-chosen-width="180px" />
                            </div>
                        </div>
                        <div class="reg-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Marriage Date</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtMarriageDate" runat="server" CssClass="form-control calendar w-max-180" />
                            </div>
                        </div>

                        <!-- Row 7: Death On | Grave # -->
                        <div class="reg-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Death On</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtWifeDeathOn" runat="server" CssClass="form-control calendar w-max-180" />
                            </div>
                        </div>
                        <div class="reg-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Grave #</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtGraveNumber" runat="server" CssClass="form-control w-max-180" />
                            </div>
                        </div>
                    </div>

                    <div class="d-flex justify-content-end gap-2 mt-3">
                        <asp:LinkButton ID="btnFormCancel" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnFormCancel_Click" CausesValidation="false">
            Cancel
                        </asp:LinkButton>
                        <asp:LinkButton ID="btnSaveWife" runat="server" CssClass="btn btn-primary" OnClick="btnSaveWife_Click" ValidationGroup="WifeForm">
            <i class="fa-solid fa-floppy-disk me-1"></i> Save
                        </asp:LinkButton>
                    </div>
                </asp:Panel>

            </ContentTemplate>
        </asp:UpdatePanel>
    </div>
</asp:Content>
