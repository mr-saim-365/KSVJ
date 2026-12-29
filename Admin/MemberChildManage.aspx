<%@ Page Title="Child / Dependents" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberChildManage.aspx.cs" Inherits="MemberChildManage" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.css" />
    <script src="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.js"></script>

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
                <h4 class="mb-0">Child / Dependents</h4>
                <small class="text-muted">Making a child their own member, or linking them to an existing member, is managed separately</small>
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
                        <asp:Literal ID="litMembershipNo" runat="server" /></div>
                </div>
                <div class="col-md-3">
                    <div class="form-label">Name</div>
                    <div class="value">
                        <asp:Literal ID="litMemberName" runat="server" /></div>
                </div>
                <div class="col-md-3">
                    <div class="form-label">Father Name</div>
                    <div class="value">
                        <asp:Literal ID="litFatherName" runat="server" /></div>
                </div>
                <div class="col-md-3">
                    <div class="form-label">Family</div>
                    <div class="value">
                        <asp:Literal ID="litFamilyName" runat="server" /></div>
                </div>
            </div>
        </div>

        <asp:UpdatePanel ID="upContent" runat="server">
            <ContentTemplate>

                <div class="d-flex justify-content-between align-items-center mb-2">
                    <h6 class="mb-0">Children / Dependents</h6>
                    <asp:LinkButton ID="btnAddNew" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnAddNew_Click" CausesValidation="false">
                    <i class="fa-solid fa-plus me-1"></i> Add New
                </asp:LinkButton>
                </div>

                <div class="table-responsive mb-3">
                    <asp:GridView ID="gvChildDet" runat="server"
                        CssClass="table table-hover align-middle"
                        AutoGenerateColumns="false"
                        DataKeyNames="MemberChildID"
                        OnRowCommand="gvChildDet_RowCommand"
                        OnRowDataBound="gvChildDet_RowDataBound"
                        EmptyDataText="No children/dependents found."
                        GridLines="None">
                        <Columns>
                            <asp:BoundField DataField="ChildMemberShipNo1" HeaderText="Membership ID" />
                            <asp:BoundField DataField="ChildName" HeaderText="Child Name" />
                            <asp:BoundField DataField="MotherName" HeaderText="Mother Name" />
                            <asp:BoundField DataField="Genders" HeaderText="Gender" />
                            <asp:BoundField DataField="BFormNo" HeaderText="B-Form #" />
                            <asp:BoundField DataField="BloodGroup" HeaderText="Blood Group" />
                            <asp:BoundField DataField="DOB" HeaderText="DOB" DataFormatString="{0:dd-MMM-yyyy}" />
                            <asp:BoundField DataField="Age" HeaderText="Age" />

                            <asp:TemplateField HeaderText="Actions">
                                <ItemTemplate>
                                    <div class="btn-group btn-group-sm">
                                        <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline-primary"
                                            CommandName="EditChild" CommandArgument='<%# Eval("MemberChildID") %>' ToolTip="Edit">
                                        <i class="fa-solid fa-pen"></i>
                                    </asp:LinkButton>
                                        <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger"
                                            CommandName="DeleteChild" CommandArgument='<%# Eval("MemberChildID") %>'
                                            OnClientClick="return ShowConfirm(this,'Delete Record?','This will permanently remove this child/dependent record.','warning','Delete','#d33');" ToolTip="Delete">
                                        <i class="fa-solid fa-trash"></i>
                                    </asp:LinkButton>
                                        <asp:LinkButton ID="btnMakeMember" runat="server" CssClass="btn btn-outline-success"
                                            CommandName="MakeMember" CommandArgument='<%# Eval("MemberChildID") %>'
                                            OnClientClick="return ShowConfirm(this,'Make Member?','This will create a new, independent member record for this child.','question','Make Member','#28a745');" ToolTip="Make Member">
                                        <i class="fa-solid fa-user-plus"></i> Make Member
                                    </asp:LinkButton>
                                        <asp:LinkButton ID="btnLinkMember" runat="server" CssClass="btn btn-outline-secondary"
                                            CommandName="OpenLinkMember" CommandArgument='<%# Eval("MemberChildID") %>' ToolTip="Link to Existing Member">
                                        <i class="fa-solid fa-link"></i> Link Member
                                    </asp:LinkButton>
                                        <asp:LinkButton ID="btnEducation" runat="server" CssClass="btn btn-outline-info"
                                            CommandName="OpenEducation" CommandArgument='<%# Eval("MemberChildID") %>' ToolTip="Education Detail">
                                        <i class="fa-solid fa-graduation-cap"></i>
                                    </asp:LinkButton>
                                    </div>
                                </ItemTemplate>
                            </asp:TemplateField>
                        </Columns>
                    </asp:GridView>
                </div>


                <asp:Panel ID="pnlChildForm" runat="server" Visible="false" CssClass="mt-3">
    <h6>
        <asp:Literal ID="litFormTitle" runat="server" Text="Add Child / Dependent" /></h6>
    <asp:HiddenField ID="hdnChildId" runat="server" />

    <div class="reg-grid">
        <!-- Row 1: Mother | Child Name -->
        <div class="reg-field row align-items-center g-0">
            <div class="col-4"><label>Mother</label></div>
            <div class="col-8"><asp:DropDownList ID="ddlMotherName" runat="server" CssClass="form-select chzn-select" /></div>
        </div>
        <div class="reg-field row align-items-center g-0">
            <div class="col-4"><label>Child Name <span class="required-mark">*</span></label></div>
            <div class="col-8">
                <asp:TextBox ID="txtChildName" runat="server" CssClass="form-control" />
                <asp:RequiredFieldValidator runat="server" ControlToValidate="txtChildName"
                    CssClass="text-danger small" Display="Dynamic" ValidationGroup="ChildForm"
                    ErrorMessage="Child name is required." />
            </div>
        </div>

        <!-- Row 2: Gender | Date of Birth -->
        <div class="reg-field row align-items-center g-0">
            <div class="col-4"><label>Gender <span class="required-mark">*</span></label></div>
            <div class="col-8">
                <asp:DropDownList ID="ddlChildGender" runat="server" CssClass="form-select chzn-select"
                    AutoPostBack="true" OnSelectedIndexChanged="ddlChildGender_SelectedIndexChanged">
                    <asp:ListItem Text="Select Gender" Value="" Selected="True" />
                    <asp:ListItem Text="Male" Value="0" />
                    <asp:ListItem Text="Female" Value="1" />
                </asp:DropDownList>
                <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlChildGender"
                    CssClass="text-danger small" Display="Dynamic" ValidationGroup="ChildForm"
                    ErrorMessage="Gender is required." />
            </div>
        </div>
        <div class="reg-field row align-items-center g-0">
            <div class="col-4"><label>Date of Birth <span class="required-mark">*</span></label></div>
            <div class="col-8">
                <asp:TextBox ID="txtChildDOB" runat="server" CssClass="form-control calendar w-max-180" />
                <asp:RequiredFieldValidator runat="server" ControlToValidate="txtChildDOB"
                    CssClass="text-danger small" Display="Dynamic" ValidationGroup="ChildForm"
                    ErrorMessage="Date of birth is required." />
            </div>
        </div>

        <!-- Row 3: B-Form # | Blood Group -->
        <div class="reg-field row align-items-center g-0">
            <div class="col-4"><label>B-Form #</label></div>
            <div class="col-8"><asp:TextBox ID="txtBFormNo" runat="server" CssClass="form-control w-max-180" /></div>
        </div>
        <div class="reg-field row align-items-center g-0">
            <div class="col-4"><label>Blood Group</label></div>
            <div class="col-8"><asp:DropDownList ID="ddlChildBloodGroup" runat="server" CssClass="form-select chzn-select" data-chosen-width="180px" /></div>
        </div>

        <!-- Row 4: Marital Status | empty -->
        <div class="reg-field row align-items-center g-0">
            <div class="col-4"><label>Marital Status</label></div>
            <div class="col-8">
                <asp:DropDownList ID="ddlMaritalStatus" runat="server" CssClass="form-select chzn-select" data-chosen-width="180px">
                    <asp:ListItem Text="Single" Value="0" Selected="True" />
                    <asp:ListItem Text="Married" Value="1" />
                    <asp:ListItem Text="Divorced" Value="2" />
                    <asp:ListItem Text="Widowed" Value="3" />
                </asp:DropDownList>
            </div>
        </div>
        <div class="reg-field empty"></div>

        <!-- Row 5: Husband is a member? | Husband dropdown (conditional) -->
        <div id="husbandCheckbox" class="reg-field d-flex align-items-center" runat="server">
            <div class="form-check mb-0">
                <asp:CheckBox ID="chkHusbandIsMember" runat="server" CssClass="form-check-input"
                    AutoPostBack="true" OnCheckedChanged="chkHusbandIsMember_CheckedChanged" />
                <label class="form-check-label ms-1">Husband is a member too?</label>
            </div>
        </div>
        <div class="reg-field">
            <asp:Panel ID="pnlHusbandIsMember" runat="server" Visible="false">
                <label class="d-block mb-1">Husband (select member)</label>
                <asp:DropDownList ID="ddlHusbandDetail" runat="server" CssClass="form-select chzn-select" />
            </asp:Panel>
        </div>

        <!-- Row 6: Death On | Grave # -->
        <div class="reg-field row align-items-center g-0">
            <div class="col-4"><label>Death On</label></div>
            <div class="col-8"><asp:TextBox ID="txtChildDeathOn" runat="server" CssClass="form-control calendar w-max-180" /></div>
        </div>
        <div class="reg-field row align-items-center g-0">
            <div class="col-4"><label>Grave #</label></div>
            <div class="col-8"><asp:TextBox ID="txtGraveNumber" runat="server" CssClass="form-control w-max-180" /></div>
        </div>
    </div>

    <div class="d-flex justify-content-end gap-2 mt-3">
        <asp:LinkButton ID="btnFormCancel" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnFormCancel_Click" CausesValidation="false">
            Cancel
        </asp:LinkButton>
        <asp:LinkButton ID="btnSaveChild" runat="server" CssClass="btn btn-primary" OnClick="btnSaveChild_Click" ValidationGroup="ChildForm">
            <i class="fa-solid fa-floppy-disk me-1"></i> Save
        </asp:LinkButton>
    </div>
</asp:Panel>

                <%--<asp:Panel ID="pnlChildForm" runat="server" Visible="false" CssClass="card form-section">
                    <h6>
                        <asp:Literal ID="litFormTitle" runat="server" Text="Add Child / Dependent" /></h6>
                    <asp:HiddenField ID="hdnChildId" runat="server" />

                    <div class="row g-3">
                        <div class="col-md-6">
                            <label class="form-label">Mother</label>
                            <asp:DropDownList ID="ddlMotherName" runat="server" CssClass="form-select chzn-select" />
                        </div>

                        <div class="col-md-6">
                            <label class="form-label">Child Name <span class="required-mark">*</span></label>
                            <asp:TextBox ID="txtChildName" runat="server" CssClass="form-control" />
                            <asp:RequiredFieldValidator runat="server" ControlToValidate="txtChildName"
                                CssClass="text-danger small" Display="Dynamic" ValidationGroup="ChildForm"
                                ErrorMessage="Child name is required." />
                        </div>
                        <div class="col-md-3">
                            <label class="form-label">Gender <span class="required-mark">*</span></label>
                            <asp:DropDownList ID="ddlChildGender" runat="server" CssClass="form-select chzn-select"
                                AutoPostBack="true" OnSelectedIndexChanged="ddlChildGender_SelectedIndexChanged">
                                <asp:ListItem Text="Select Gender" Value="" Selected="True" />
                                <asp:ListItem Text="Male" Value="0" />
                                <asp:ListItem Text="Female" Value="1" />
                            </asp:DropDownList>
                            <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlChildGender"
                                CssClass="text-danger small" Display="Dynamic" ValidationGroup="ChildForm"
                                ErrorMessage="Gender is required." />
                        </div>
                        <div class="col-md-3">
                            <label class="form-label">Date of Birth <span class="required-mark">*</span></label>
                            <asp:TextBox ID="txtChildDOB" runat="server" CssClass="form-control calendar" />
                            <asp:RequiredFieldValidator runat="server" ControlToValidate="txtChildDOB"
                                CssClass="text-danger small" Display="Dynamic" ValidationGroup="ChildForm"
                                ErrorMessage="Date of birth is required." />
                        </div>


                        <div class="col-md-6">
                            <label class="form-label">B-Form #</label>
                            <asp:TextBox ID="txtBFormNo" runat="server" CssClass="form-control" />
                        </div>

                        <div class="col-md-6">
                            <label class="form-label">Blood Group</label>
                            <asp:DropDownList ID="ddlChildBloodGroup" runat="server" CssClass="form-select chzn-select" />
                        </div>
                        <div class="col-md-6">
                            <label class="form-label">Marital Status</label>
                            <asp:DropDownList ID="ddlMaritalStatus" runat="server" CssClass="form-select chzn-select">
                                <asp:ListItem Text="Single" Value="0" Selected="True" />
                                <asp:ListItem Text="Married" Value="1" />
                                <asp:ListItem Text="Divorced" Value="2" />
                                <asp:ListItem Text="Widowed" Value="3" />
                            </asp:DropDownList>
                        </div>

                        <div id="husbandCheckbox" class="col-md-3 d-flex align-items-end" runat="server">
                            <div class="form-check">
                                <asp:CheckBox ID="chkHusbandIsMember" runat="server" CssClass="form-check-input"
                                    AutoPostBack="true" OnCheckedChanged="chkHusbandIsMember_CheckedChanged" />
                                <label class="form-check-label ms-1">Husband is a member too?</label>
                            </div>
                        </div>
                        <div class="col-md-9">
                            <asp:Panel ID="pnlHusbandIsMember" runat="server" Visible="false">
                                <label class="form-label">Husband (select member)</label>
                                <asp:DropDownList ID="ddlHusbandDetail" runat="server" CssClass="form-select chzn-select" />
                            </asp:Panel>
                        </div>

                        <div class="col-md-4">
                            <label class="form-label">Death On</label>
                            <asp:TextBox ID="txtChildDeathOn" runat="server" CssClass="form-control calendar" />
                        </div>
                        <div class="col-md-4">
                            <label class="form-label">Grave #</label>
                            <asp:TextBox ID="txtGraveNumber" runat="server" CssClass="form-control" />
                        </div>
                    </div>

                    <div class="d-flex justify-content-end gap-2 mt-3">
                        <asp:LinkButton ID="btnFormCancel" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnFormCancel_Click" CausesValidation="false">
                        Cancel
                    </asp:LinkButton>
                        <asp:LinkButton ID="btnSaveChild" runat="server" CssClass="btn btn-primary" OnClick="btnSaveChild_Click" ValidationGroup="ChildForm">
                        <i class="fa-solid fa-floppy-disk me-1"></i> Save
                    </asp:LinkButton>
                    </div>
                </asp:Panel>--%>

                <!-- Link Member Modal -->
                <div class="modal fade" id="linkMemberModal" tabindex="-1" aria-labelledby="linkMemberModalLabel" aria-hidden="true">
                    <div class="modal-dialog modal-dialog-centered">
                        <div class="modal-content">
                            <div class="modal-header">
                                <h5 class="modal-title" id="linkMemberModalLabel">Link to Existing Member</h5>
                                <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Close"></button>
                            </div>
                            <div class="modal-body">
                                <asp:HiddenField ID="hdnLinkChildId" runat="server" />
                                <label class="form-label">Select Member <span class="required-mark">*</span></label>
                                <asp:DropDownList ID="ddlLinkMemberNo" runat="server" CssClass="form-select" />
                            </div>
                            <div class="modal-footer">
                                <button type="button" class="btn btn-outline-secondary" data-bs-dismiss="modal">Cancel</button>
                                <asp:LinkButton ID="btnConfirmLink" runat="server" CssClass="btn btn-primary" OnClick="btnConfirmLink_Click" CausesValidation="false">
                                <i class="fa-solid fa-link me-1"></i> Link Up
                            </asp:LinkButton>
                            </div>
                        </div>
                    </div>
                </div>

            </ContentTemplate>
        </asp:UpdatePanel>
    </div>

    <script>
        function showLinkMemberModal() {
            var modalEl = document.getElementById('linkMemberModal');
            var modal = bootstrap.Modal.getOrCreateInstance(modalEl);
            modal.show();
        }
</script>
</asp:Content>
