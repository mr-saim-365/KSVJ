<%@ Page Title="Update Information" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberUpdateInformation.aspx.cs" Inherits="MemberUpdateInformation" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">

    <style>
        /* Husband checkbox */
        #husbandCheckbox {
            justify-content: flex-start;
        }

            #husbandCheckbox .form-check {
                display: flex;
                align-items: center;
                min-height: 32px;
            }

            #husbandCheckbox .form-check-input {
                margin-top: 0;
            }

        /* Husband dropdown section */
        .husband-field {
            align-items: center;
        }

        .husband-content {
            width: 100%;
            display: flex;
            align-items: center;
            gap: 12px;
        }

        @media (max-width: 767px) {
            .husband-content {
                flex-direction: column;
                align-items: flex-start;
                gap: 5px;
            }

                .husband-content .form-select {
                    width: 100%;
                    max-width: 280px;
                }
        }

        .father-field {
            display: flex;
            align-items: center;
        }

        .father-member-content,
        .father-name-content {
            display: flex;
            align-items: center;
            gap: 12px;
            width: 100%;
        }

        .address-remarks-grid textarea {
            width: 100%;
            resize: vertical;
        }

        .step-track {
            display: flex;
            align-items: flex-start;
            justify-content: space-between;
            margin-bottom: 20px;
            padding: 0 1rem;
        }

        .step-track-item {
            display: flex;
            flex-direction: column;
            align-items: center;
            flex: 1;
            position: relative;
        }

            .step-track-item:not(:last-child)::after {
                content: '';
                position: absolute;
                top: 20px;
                left: 55%;
                width: 90%;
                height: 2px;
                background: #e2e6ee;
                z-index: 0;
            }

            .step-track-item.active:not(:last-child)::after {
                background: #4f46e5;
            }

        .step-circle-btn {
            width: 40px;
            height: 40px;
            border-radius: 50%;
            border: 2px solid #d7dbe6;
            color: #9aa1b1;
            display: flex;
            align-items: center;
            justify-content: center;
            font-weight: 700;
            background: #fff;
            position: relative;
            z-index: 1;
            margin-bottom: .5rem;
            text-decoration: none;
            cursor: pointer;
        }

        .step-track-item.completed .step-circle-btn {
            background: #4f46e5;
            border-color: #4f46e5;
            color: #fff;
        }

        .step-track-item.completed:not(:last-child)::after {
            background: #4f46e5;
        }

        .step-track-item.active .step-circle-btn {
            background: #4f46e5;
            border-color: #4f46e5;
            color: #fff;
        }

        .step-track-item.disabled .step-circle-btn {
            pointer-events: none;
            opacity: .5;
        }

        .step-label-btn {
            font-size: .8rem;
            font-weight: 800;
            color: #9aa1b1;
            text-align: center;
            text-decoration: none;
            background: none;
            border: none;
        }

        .step-track-item.active .step-label-btn {
            color: #4f46e5;
        }

        .step-track-item.disabled .step-label-btn {
            pointer-events: none;
            opacity: .5;
        }

        .required-mark {
            color: #d33;
        }

        @media (max-width: 576px) {
            .step-track {
                overflow-x: auto;
                justify-content: flex-start;
                padding: 0 0.5rem;
                -webkit-overflow-scrolling: touch;
            }

            .step-track-item {
                flex: 0 0 auto;
                min-width: 84px;
            }

            .step-circle-btn {
                width: 32px;
                height: 32px;
                font-size: 0.85rem;
            }

            .step-label-btn {
                font-size: 0.68rem;
                white-space: nowrap;
            }

            .step-track-item:not(:last-child)::after {
                top: 16px;
                left: 60%;
                width: 60px;
            }
        }
    </style>
    <style>
        /* Phones: the step bar (1 2 3 4 5) fits the screen: the labels wrap under their circle (they used to overlap: "Educational InfoProfessional Info") */
        @media (max-width: 576px) {
            .step-track {
                overflow-x: visible;
                justify-content: space-between;
                padding: 0 2px;
            }

            .step-track-item {
                flex: 1 1 0;
                min-width: 0;
            }

            .step-label-btn {
                font-size: .6rem;
                line-height: 1.15;
                white-space: normal;
                max-width: 100%;
                text-align: center;
            }

            .step-track-item:not(:last-child)::after {
                left: calc(50% + 20px);
                width: calc(100% - 40px);
            }
        }
    </style>

</asp:Content>


<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid py-3">

        <div class="d-flex justify-content-between align-items-center mb-3">
            <h4 id="heading" runat="server" class="mb-0">Update Information</h4>
            <div class="d-flex gap-2">
                <asp:LinkButton ID="btnClose" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnClose_Click" CausesValidation="false">
                    Close
                </asp:LinkButton>

                <%-- "+" buttons live in the shared toolbar; only the current step's one is visible --%>
                <asp:LinkButton ID="btnAddEducation" runat="server" CssClass="btn btn-outline-primary" OnClick="btnAddEducation_Click" CausesValidation="false" Visible="false">
                    <i class="fa-solid fa-plus"></i>
                </asp:LinkButton>

                <asp:LinkButton ID="btnAddProfessional" runat="server" CssClass="btn btn-outline-primary" OnClick="btnAddProfessional_Click" CausesValidation="false" Visible="false">
                    <i class="fa-solid fa-plus"></i>
                </asp:LinkButton>

                <asp:LinkButton ID="btnAddWife" runat="server" CssClass="btn btn-outline-primary" OnClick="btnAddWife_Click" CausesValidation="false" Visible="false">
                    <i class="fa-solid fa-plus"></i>
                </asp:LinkButton>

                <asp:LinkButton ID="btnAddChild" runat="server" CssClass="btn btn-outline-primary" OnClick="btnAddChild_Click" CausesValidation="false" Visible="false">
                    <i class="fa-solid fa-plus"></i>
                </asp:LinkButton>

                <asp:LinkButton
                    ID="btnDownloadMemberUpdatePdf"
                    runat="server"
                    CssClass="btn btn-outline-danger"
                    OnClick="btnDownloadMemberUpdatePdf_Click"
                    CausesValidation="false">
                    <i class="fa-solid fa-file-pdf"></i>
                </asp:LinkButton>

                <asp:LinkButton ID="btnSubmit" runat="server" CssClass="btn btn-success" OnClick="btnSubmit_Click" CausesValidation="false">
                    <i class="fa-solid fa-check me-1"></i> Submit
                </asp:LinkButton>
            </div>
        </div>

        <%-- Hidden triggers: clicked only via JS (__doPostBack) right before a photo is
             uploaded for a brand-new wife/child row, so it gets a real ID first. --%>
        <asp:LinkButton ID="btnSilentSaveWife" runat="server" OnClick="btnSilentSaveWife_Click" CausesValidation="false" Style="display: none;" />
        <asp:LinkButton ID="btnSilentSaveChild" runat="server" OnClick="btnSilentSaveChild_Click" CausesValidation="false" Style="display: none;" />

        <asp:UpdatePanel ID="upWizard" runat="server">
            <ContentTemplate>

                <asp:HiddenField ID="hdnMemberId" runat="server" />
                <asp:HiddenField ID="hdnCurrentStep" runat="server" Value="1" />
                <asp:HiddenField ID="hdnIsEditFlow" runat="server" Value="0" />
                <asp:HiddenField ID="hdnPersonalSnapshot" runat="server" />

                <asp:Panel ID="pnlPendingRequest" runat="server" Visible="false" CssClass="text-center py-5">
                    <i class="fa-solid fa-hourglass-half fa-3x text-warning mb-3 d-block"></i>
                    <h5 class="mb-2">Your update request is on process</h5>
                    <p class="text-muted mb-0">Please wait for the admin to review your request.</p>
                </asp:Panel>

                <div class="step-track" id="divStepTrack" runat="server">
                    <div class="step-track-item" id="stepItem1" runat="server">
                        <asp:LinkButton ID="btnStep1" runat="server" CssClass="step-circle-btn" CommandArgument="1" OnCommand="StepNav_Command" CausesValidation="false">1</asp:LinkButton>
                        <asp:LinkButton ID="btnStep1Label" runat="server" CssClass="step-label-btn" CommandArgument="1" OnCommand="StepNav_Command" CausesValidation="false" Text="Personal Info" />
                    </div>
                    <div class="step-track-item" id="stepItem2" runat="server">
                        <asp:LinkButton ID="btnStep2" runat="server" CssClass="step-circle-btn" CommandArgument="2" OnCommand="StepNav_Command" CausesValidation="false">2</asp:LinkButton>
                        <asp:LinkButton ID="btnStep2Label" runat="server" CssClass="step-label-btn" CommandArgument="2" OnCommand="StepNav_Command" CausesValidation="false" Text="Educational Info" />
                    </div>
                    <div class="step-track-item" id="stepItem3" runat="server">
                        <asp:LinkButton ID="btnStep3" runat="server" CssClass="step-circle-btn" CommandArgument="3" OnCommand="StepNav_Command" CausesValidation="false">3</asp:LinkButton>
                        <asp:LinkButton ID="btnStep3Label" runat="server" CssClass="step-label-btn" CommandArgument="3" OnCommand="StepNav_Command" CausesValidation="false" Text="Professional Info" />
                    </div>
                    <div class="step-track-item" id="stepItem4" runat="server">
                        <asp:LinkButton ID="btnStep4" runat="server" CssClass="step-circle-btn" CommandArgument="4" OnCommand="StepNav_Command" CausesValidation="false">4</asp:LinkButton>
                        <asp:LinkButton ID="btnStep4Label" runat="server" CssClass="step-label-btn" CommandArgument="4" OnCommand="StepNav_Command" CausesValidation="false" Text="Wife Info" />
                    </div>
                    <div class="step-track-item" id="stepItem5" runat="server">
                        <asp:LinkButton ID="btnStep5" runat="server" CssClass="step-circle-btn" CommandArgument="5" OnCommand="StepNav_Command" CausesValidation="false">5</asp:LinkButton>
                        <asp:LinkButton ID="btnStep5Label" runat="server" CssClass="step-label-btn" CommandArgument="5" OnCommand="StepNav_Command" CausesValidation="false" Text="Children Info" />
                    </div>
                </div>

                <!-- ============ STEP 1: PERSONAL INFO ============ -->

                <asp:Panel ID="pnlStep1" runat="server">

                    <div class="personal-info-grid">

                        <!-- Photo -->
                        <div class="personal-info-field personal-info-photo">
                            <div class="photo-upload-wrap">
                                <asp:Image ID="imgMemberPhoto"
                                    runat="server"
                                    ImageUrl="~/Images/avatar.jpg" />

                                <label for="<%= fuPhoto.ClientID %>" style="display: flex!important"
                                    class="photo-upload-btn">
                                    <i class="fa-solid fa-camera"></i>
                                </label>
                            </div>

                            <asp:FileUpload ID="fuPhoto"
                                runat="server"
                                Style="display: none;"
                                accept=".jpg,.jpeg,.png,.gif"
                                onchange="handleMemberPhotoChange(this)" />
                        </div>

                        <!-- QR Code -->
                        <div class="personal-info-field personal-info-QR">
                            <asp:Image ID="imgQRCode"
                                runat="server"
                                Style="max-width: 70px; max-height: 70px;" />
                        </div>

                        <!-- Member Type -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Member Type</label>
                            </div>
                            <div class="col-8">
                                <asp:DropDownList ID="ddlMemberType" runat="server" CssClass="form-select chzn-select" />
                            </div>
                        </div>

                        <!-- Membership No -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Membership #</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtMembershipNo" runat="server" CssClass="form-control w-max-180" Enabled="false" />
                            </div>
                        </div>

                        <!-- Membership Date -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Membership Date <span class="required-mark">*</span></label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtMembershipDate" runat="server" CssClass="form-control calendar w-max-180" />
                                <asp:RequiredFieldValidator runat="server" ControlToValidate="txtMembershipDate"
                                    CssClass="text-danger small" Display="Dynamic" ValidationGroup="PersonalForm"
                                    ErrorMessage="Membership date is required." />
                            </div>
                        </div>

                        <!-- Active / Inactive -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Active/Inactive</label>
                            </div>
                            <div class="col-8">
                                <asp:DropDownList ID="ddlActive" runat="server" CssClass="form-select chzn-select">
                                    <asp:ListItem Text="Active" Value="0" Selected="True" />
                                    <asp:ListItem Text="Inactive" Value="1" />
                                </asp:DropDownList>
                            </div>
                        </div>

                        <!-- Name -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Name <span class="required-mark">*</span></label>
                            </div>
                            <div class="col-8">
                                <div class="input-group">
                                    <asp:DropDownList ID="ddlTitle" runat="server" CssClass="form-select chzn-select" data-chosen-width="80px">
                                        <asp:ListItem Text="Mr." Value="Mr." Selected="True" />
                                        <asp:ListItem Text="Ms." Value="Ms." />
                                        <asp:ListItem Text="Dr." Value="Dr." />
                                        <asp:ListItem Text="Eng." Value="Eng." />
                                        <asp:ListItem Text="Adv." Value="Adv." />
                                    </asp:DropDownList>

                                    <asp:TextBox ID="txtName" runat="server" CssClass="form-control"
                                        Style="border-radius: 5px!important; padding-top: 0px!important; padding-bottom: 0px!important; line-height: 24px" />
                                </div>

                                <asp:RequiredFieldValidator runat="server" ControlToValidate="txtName"
                                    CssClass="text-danger small" Display="Dynamic" ValidationGroup="PersonalForm"
                                    ErrorMessage="Name is required." />
                            </div>
                        </div>

                        <!-- Father Name -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Father Name <span class="required-mark">*</span></label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtFatherName" runat="server" CssClass="form-control w-max-250" />
                                <asp:RequiredFieldValidator runat="server" ControlToValidate="txtFatherName"
                                    CssClass="text-danger small" Display="Dynamic" ValidationGroup="PersonalForm"
                                    ErrorMessage="Father/Husband name is required." />
                            </div>
                        </div>

                        <!-- Family -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Family <span class="required-mark">*</span></label>
                            </div>
                            <div class="col-8">
                                <asp:DropDownList ID="ddlFamily" runat="server" CssClass="form-select chzn-select" />
                                <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlFamily"
                                    CssClass="text-danger small" Display="Dynamic" ValidationGroup="PersonalForm"
                                    InitialValue="0" ErrorMessage="Family is required." />
                            </div>
                        </div>

                        <!-- Blood Group -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Blood Group</label>
                            </div>
                            <div class="col-8">
                                <asp:DropDownList ID="ddlBloodGroup" runat="server" CssClass="form-select chzn-select" />
                            </div>
                        </div>

                        <!-- CNIC -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>CNIC No</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtCNICNo" runat="server" CssClass="form-control w-max-180"
                                    placeholder="00000-0000000-0" MaxLength="15"
                                    onkeypress="return OnlyDigits(event)" onkeyup="FormatCNIC(this)" />
                            </div>
                        </div>

                        <!-- Cell -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Cell #</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtCellNo" runat="server" CssClass="form-control w-max-180"
                                    placeholder="####-#######" MaxLength="12"
                                    onkeypress="return OnlyDigits(event)" onkeyup="FormatCellNo(this)" />
                            </div>
                        </div>

                        <!-- Emergency contact (optional, shown on the ID card) -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Emergency Contact #</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtEmergencyContactNo" runat="server" CssClass="form-control w-max-180"
                                    placeholder="####-#######" MaxLength="12"
                                    onkeypress="return OnlyDigits(event)" onkeyup="FormatCellNo(this)" />
                            </div>
                        </div>

                        <!-- DOB -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Date of Birth <span class="required-mark">*</span></label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtDOB" runat="server" CssClass="form-control calendar w-max-180" />
                                <asp:RequiredFieldValidator runat="server" ControlToValidate="txtDOB"
                                    CssClass="text-danger small" Display="Dynamic" ValidationGroup="PersonalForm"
                                    ErrorMessage="Date of birth is required." />
                            </div>
                        </div>

                        <!-- Email -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Email</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtEmailID" runat="server" CssClass="form-control w-max-300" TextMode="Email" />
                            </div>
                        </div>

                        <!-- Gender -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Gender</label>
                            </div>
                            <div class="col-8">
                                <asp:DropDownList ID="ddlGender" runat="server" CssClass="form-select chzn-select">
                                    <asp:ListItem Text="Male" Value="0" Selected="True" />
                                    <asp:ListItem Text="Female" Value="1" />
                                </asp:DropDownList>
                            </div>
                        </div>

                        <!-- Marital Status -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Marital Status</label>
                            </div>
                            <div class="col-8">
                                <asp:DropDownList ID="ddlMaritalStatus" runat="server"
                                    AutoPostBack="true"
                                    OnSelectedIndexChanged="ddlMaritalStatus_SelectedIndexChanged"
                                    CssClass="form-select chzn-select">
                                    <asp:ListItem Text="Single" Value="0" />
                                    <asp:ListItem Text="Married" Value="1" Selected="True" />
                                    <asp:ListItem Text="Divorced" Value="2" />
                                    <asp:ListItem Text="Widowed" Value="3" />
                                </asp:DropDownList>
                            </div>
                        </div>

                        <!-- Country -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Current Country</label>
                            </div>
                            <div class="col-8">
                                <asp:DropDownList ID="ddlFromCountry" runat="server"
                                    CssClass="form-select chzn-select"
                                    AutoPostBack="true"
                                    OnSelectedIndexChanged="ddlFromCountry_SelectedIndexChanged" />
                            </div>
                        </div>

                        <!-- City -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Current City</label>
                            </div>
                            <div class="col-8">
                                <asp:DropDownList ID="ddlFromCity" runat="server" CssClass="form-select chzn-select" />
                            </div>
                        </div>

                        <!-- Address -->
                        <div class="personal-info-field personal-info-field-full row align-items-center g-0">
                            <div class="col-2">
                                <label>Address</label>
                            </div>
                            <div class="col-10">
                                <asp:TextBox ID="txtAddress" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" />
                            </div>
                        </div>

                    </div>

                    <div class="d-flex justify-content-end gap-2 mt-2">
                        <asp:LinkButton ID="btnPersonalNext" runat="server" CssClass="btn btn-primary"
                            OnClick="btnPersonalNext_Click" ValidationGroup="PersonalForm" CausesValidation="true">
                            Next <i class="fa-solid fa-arrow-right ms-1"></i>
                        </asp:LinkButton>
                    </div>

                </asp:Panel>


                <!-- ============ STEP 2: EDUCATIONAL INFO ============ -->
                <asp:Panel ID="pnlStep2" runat="server" Visible="false">

                    <asp:Repeater ID="rptEducation" runat="server" OnItemDataBound="rptEducation_ItemDataBound" OnItemCommand="rptEducation_ItemCommand">
                        <ItemTemplate>
                            <div class="card form-section mb-2">
                                <asp:HiddenField ID="hdnEduId" runat="server" Value='<%# Eval("MemberEduID") %>' />
                                <asp:HiddenField ID="hdnEduSnapshot" runat="server" />

                                <div class="d-flex justify-content-end align-items-center m-2">
                                    <asp:LinkButton
                                        ID="btnDeleteEducation"
                                        runat="server"
                                        CssClass="btn btn-outline-danger btn-sm"
                                        CommandName="DeleteEdu"
                                        CommandArgument='<%# Eval("MemberEduID") %>'
                                        CausesValidation="false"
                                        Visible='<%# !string.IsNullOrEmpty(Eval("MemberEduID")?.ToString()) %>'
                                        OnClientClick="return ShowConfirm(this,'Delete Record?','This will permanently remove this education record.','warning','Delete','#d33');">
                                        <i class="fa-solid fa-trash"></i>
                                    </asp:LinkButton>

                                    <asp:LinkButton
                                        ID="btnRemoveEducation"
                                        runat="server"
                                        CssClass="btn btn-outline-danger btn-sm"
                                        CommandName="RemoveEdu"
                                        CommandArgument='<%# Container.ItemIndex %>'
                                        CausesValidation="false"
                                        Visible='<%# string.IsNullOrEmpty(Eval("MemberEduID")?.ToString()) %>'>
                                        <i class="fa-solid fa-xmark"></i>
                                    </asp:LinkButton>
                                </div>

                                <div class="reg-grid">
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>ID</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtEduId" runat="server" CssClass="form-control" Text='<%# Eval("MemberEduID") %>' Enabled="false" Width="80px" />
                                        </div>
                                    </div>

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Highest Qualification <span class="required-mark">*</span></label>
                                        </div>
                                        <div class="col-8">
                                            <asp:DropDownList ID="ddlHighestQualification" runat="server"
                                                AutoPostBack="true"
                                                OnSelectedIndexChanged="ddlHighestQualification_SelectedIndexChanged"
                                                CssClass="form-select chzn-select" data-chosen-width="250px" />
                                        </div>
                                        <asp:RequiredFieldValidator ID="rfvEduQualification" runat="server" ControlToValidate="ddlHighestQualification"
                                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="EduForm"
                                            InitialValue="0" ErrorMessage="Highest Qualification is required." />
                                    </div>

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Area Of Specialization</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:DropDownList ID="ddlAreaOfSpecialization" runat="server" CssClass="form-select chzn-select" data-chosen-width="250px" />
                                        </div>
                                    </div>

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Degree Title</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtDegreeTitle" runat="server" CssClass="form-control w-max-180" Text='<%# Eval("DegreeTitle") %>' />
                                        </div>
                                    </div>

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Completion Year</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtCompletionYear" runat="server" CssClass="form-control w-max-180" Text='<%# Eval("DegreeCompleteInYear") %>' />
                                        </div>
                                    </div>

                                    <div class="reg-field row align-items-center g-0" style="grid-column: 1 / -1;">
                                        <div class="col-2">
                                            <label>Description / Notes</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtEduDescription" runat="server" CssClass="form-control w-max-500" TextMode="MultiLine" Rows="2" Text='<%# Eval("Description") %>' />
                                        </div>
                                    </div>
                                </div>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>

                    <div class="d-flex justify-content-between mt-3 mb-3">
                        <div class="d-flex gap-2">
                            <asp:LinkButton ID="btnEduBack" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnEduBack_Click" CausesValidation="false">
                                <i class="fa-solid fa-arrow-left me-1"></i> Back
                            </asp:LinkButton>
                        </div>
                        <div class="d-flex gap-2">
                            <asp:LinkButton ID="btnEduNext" runat="server" CssClass="btn btn-primary" OnClick="btnEduNext_Click" CausesValidation="false">
                                Next <i class="fa-solid fa-arrow-right ms-1"></i>
                            </asp:LinkButton>
                        </div>
                    </div>
                </asp:Panel>


                <!-- ============ STEP 3: PROFESSIONAL INFO ============ -->
                <asp:Panel ID="pnlStep3" runat="server" Visible="false">

                    <asp:Repeater ID="rptProfessional" runat="server" OnItemDataBound="rptProfessional_ItemDataBound" OnItemCommand="rptProfessional_ItemCommand">
                        <ItemTemplate>
                            <div class="card form-section mb-2">
                                <asp:HiddenField ID="hdnProId" runat="server" Value='<%# Eval("MemberProID") %>' />
                                <asp:HiddenField ID="hdnProSnapshot" runat="server" />

                                <div class="d-flex justify-content-end align-items-center m-2">
                                    <asp:LinkButton
                                        ID="btnDeleteProfessional"
                                        runat="server"
                                        CssClass="btn btn-outline-danger btn-sm"
                                        CommandName="DeletePro"
                                        CommandArgument='<%# Eval("MemberProID") %>'
                                        CausesValidation="false"
                                        Visible='<%# !string.IsNullOrEmpty(Eval("MemberProID")?.ToString()) %>'
                                        OnClientClick="return ShowConfirm(this,'Delete Record?','This will permanently remove this professional record.','warning','Delete','#d33');">
                                        <i class="fa-solid fa-trash"></i>
                                    </asp:LinkButton>

                                    <asp:LinkButton
                                        ID="btnRemoveProfessional"
                                        runat="server"
                                        CssClass="btn btn-outline-danger btn-sm"
                                        CommandName="RemovePro"
                                        CommandArgument='<%# Container.ItemIndex %>'
                                        CausesValidation="false"
                                        Visible='<%# string.IsNullOrEmpty(Eval("MemberProID")?.ToString()) %>'>
                                        <i class="fa-solid fa-xmark"></i>
                                    </asp:LinkButton>
                                </div>

                                <div class="reg-grid">
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>ID</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtProId" runat="server" CssClass="form-control" Text='<%# Eval("MemberProID") %>' Enabled="false" Width="80px" />
                                        </div>
                                    </div>

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Profession <span class="required-mark">*</span></label>
                                        </div>
                                        <div class="col-8">
                                            <asp:DropDownList ID="ddlProfession" runat="server" CssClass="form-select chzn-select" data-chosen-width="180px">
                                                <asp:ListItem Text="Select" Value="" />
                                                <asp:ListItem Text="Salaried Person" Value="Salaried Person" />
                                                <asp:ListItem Text="Business Owner" Value="Business Owner" />
                                                <asp:ListItem Text="Self-Employed" Value="Self-Employed" />
                                                <asp:ListItem Text="House-Wife" Value="House-Wife" />
                                                <asp:ListItem Text="Student" Value="Student" />
                                            </asp:DropDownList>
                                        </div>
                                        <asp:RequiredFieldValidator ID="rfvProProfession" runat="server" ControlToValidate="ddlProfession"
                                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="ProForm"
                                            ErrorMessage="Profession is required." />
                                    </div>

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Company Name</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtCompanyName" runat="server" CssClass="form-control w-max-180" Text='<%# Eval("CompanyName") %>' />
                                        </div>
                                    </div>

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Current Position</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtCurrentPosition" runat="server" CssClass="form-control w-max-180" Text='<%# Eval("CurrentPosition") %>' />
                                        </div>
                                    </div>

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Professional Experience</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:DropDownList ID="ddlProfessionalExp" runat="server" CssClass="form-select chzn-select" data-chosen-width="180px">
                                                <asp:ListItem Text="Select" Value="" />
                                                <asp:ListItem Text="1-2 Years" Value="1-2 Years" />
                                                <asp:ListItem Text="3-5 Years" Value="3-5 Years" />
                                                <asp:ListItem Text="More than 5 Years" Value="More than 5 Years" />
                                            </asp:DropDownList>
                                        </div>
                                    </div>

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Employee Status <span class="required-mark">*</span></label>
                                        </div>
                                        <div class="col-8">
                                            <asp:DropDownList ID="ddlEmployeeStatus" runat="server" CssClass="form-select chzn-select" data-chosen-width="180px">
                                                <asp:ListItem Text="Select" Value="" />
                                                <asp:ListItem Text="Employed" Value="1" />
                                                <asp:ListItem Text="Unemployed" Value="0" />
                                            </asp:DropDownList>
                                        </div>
                                        <asp:RequiredFieldValidator ID="rfvProEmployeeStatus" runat="server" ControlToValidate="ddlEmployeeStatus"
                                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="ProForm"
                                            ErrorMessage="Employee Status is required." />
                                    </div>
                                </div>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>

                    <div class="d-flex justify-content-between mt-3 mb-3">
                        <div class="d-flex gap-2">
                            <asp:LinkButton ID="btnProBack" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnProBack_Click" CausesValidation="false">
                                <i class="fa-solid fa-arrow-left me-1"></i> Back
                            </asp:LinkButton>
                        </div>
                        <div class="d-flex gap-2">
                            <asp:LinkButton ID="btnProNext" runat="server" CssClass="btn btn-primary" OnClick="btnProNext_Click" CausesValidation="false">
                                Next <i class="fa-solid fa-arrow-right ms-1"></i>
                            </asp:LinkButton>
                        </div>
                    </div>
                </asp:Panel>


                <!-- ============ STEP 4: WIFE INFO ============ -->
                <asp:Panel ID="pnlStep4" runat="server" Visible="false">

                    <asp:Repeater ID="rptWife" runat="server" OnItemDataBound="rptWife_ItemDataBound" OnItemCommand="rptWife_ItemCommand">
                        <ItemTemplate>
                            <div class="card form-section mb-2">
                                <asp:HiddenField ID="hdnWifeId" runat="server" Value='<%# Eval("memberwifeId") %>' />
                                <asp:HiddenField ID="hdnWifeSnapshot" runat="server" />

                                <div class="d-flex justify-content-end align-items-center m-2">
                                    <asp:LinkButton
                                        ID="btnDeleteWife"
                                        runat="server"
                                        CssClass="btn btn-outline-danger btn-sm"
                                        CommandName="DeleteWife"
                                        CommandArgument='<%# Eval("memberwifeId") %>'
                                        CausesValidation="false"
                                        Visible='<%# !string.IsNullOrEmpty(Eval("memberwifeId")?.ToString()) %>'
                                        OnClientClick="return ShowConfirm(this,'Delete Wife Record?','This will permanently remove this wife record.','warning','Delete','#d33');">
                                        <i class="fa-solid fa-trash"></i>
                                    </asp:LinkButton>

                                    <asp:LinkButton
                                        ID="btnRemoveWife"
                                        runat="server"
                                        CssClass="btn btn-outline-danger btn-sm"
                                        CommandName="RemoveWife"
                                        CommandArgument='<%# Container.ItemIndex %>'
                                        CausesValidation="false"
                                        Visible='<%# string.IsNullOrEmpty(Eval("memberwifeId")?.ToString()) %>'>
                                        <i class="fa-solid fa-xmark"></i>
                                    </asp:LinkButton>
                                </div>

                                <div class="reg-grid">

                                    <!-- Photo -->
                                    <div class="reg-field align-items-center g-0 wife-info-photo">
                                        <div class="photo-upload-wrap">
                                            <asp:Image ID="imgMemberWifePhoto"
                                                runat="server"
                                                ImageUrl='<%# GetFamilyPhotoUrl(Eval("PicPath")) %>'
                                                CssClass="child-photo-preview" />

                                            <label for="<%# ((FileUpload)Container.FindControl("fuWifePhoto")).ClientID %>"
                                                style="display: flex!important"
                                                class="photo-upload-btn">
                                                <i class="fa-solid fa-camera"></i>
                                            </label>
                                        </div>

                                        <asp:FileUpload ID="fuWifePhoto"
                                            runat="server"
                                            Style="display: none;"
                                            accept=".jpg,.jpeg,.png,.gif"
                                            onchange="handleFamilyPhotoChange(this, 'wife')" />
                                    </div>

                                    <!-- Row 1 -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>ID</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtWifeIdDisplay" runat="server"
                                                CssClass="form-control"
                                                Text='<%# Eval("memberwifeId") %>'
                                                Enabled="false"
                                                Width="80px" />
                                        </div>
                                    </div>

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Wife Name <span class="required-mark">*</span></label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtWifeName" runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("WifeName") %>' />
                                        </div>

                                        <asp:RequiredFieldValidator ID="rfvWifeName" runat="server"
                                            ControlToValidate="txtWifeName"
                                            CssClass="text-danger small"
                                            Display="Dynamic"
                                            ValidationGroup="WifeForm"
                                            ErrorMessage="Wife name is required." />
                                    </div>

                                    <!-- Row 2 -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Family <span class="required-mark">*</span></label>
                                        </div>
                                        <div class="col-8">
                                            <asp:DropDownList ID="ddlWifeFamily" runat="server"
                                                CssClass="form-select chzn-select"
                                                data-chosen-width="250px" />
                                        </div>

                                        <asp:RequiredFieldValidator ID="rfvWifeFamily" runat="server"
                                            ControlToValidate="ddlWifeFamily"
                                            CssClass="text-danger small"
                                            Display="Dynamic"
                                            ValidationGroup="WifeForm"
                                            InitialValue="0"
                                            ErrorMessage="Family is required." />
                                    </div>

                                    <div class="reg-field d-flex align-items-center">
                                        <div class="form-check mb-0">
                                            <asp:CheckBox ID="chkFatherIsMember" runat="server"
                                                CssClass="form-check-input"
                                                AutoPostBack="true"
                                                OnCheckedChanged="chkWifeFatherIsMember_CheckedChanged" />

                                            <label class="form-check-label ms-1">
                                                Father is a member too?
                                            </label>
                                        </div>
                                    </div>

                                    <!-- Row 3 -->
                                    <div class="reg-field father-field">

                                        <asp:Panel ID="pnlFatherIsMember" runat="server" Visible="false">
                                            <div class="father-member-content">
                                                <label>
                                                    Father (select member)
                                                    <span class="required-mark">*</span>
                                                </label>

                                                <asp:DropDownList ID="ddlFatherDetail" runat="server"
                                                    CssClass="form-select chzn-select"
                                                    data-chosen-width="400px" />
                                            </div>

                                            <asp:RequiredFieldValidator runat="server"
                                                ControlToValidate="ddlFatherDetail"
                                                CssClass="text-danger small"
                                                Display="Dynamic"
                                                ValidationGroup="WifeForm"
                                                InitialValue="0"
                                                ErrorMessage="Father name is required." />
                                        </asp:Panel>

                                        <asp:Panel ID="pnlFatherNotMember" runat="server" Visible="true">
                                            <div class="father-name-content">
                                                <label>
                                                    Father's Name (non-member)
                                                    <span class="required-mark">*</span>
                                                </label>

                                                <asp:TextBox ID="txtWifeFatherName" runat="server"
                                                    CssClass="form-control"
                                                    Width="250px" />
                                            </div>

                                            <asp:RequiredFieldValidator runat="server"
                                                ControlToValidate="txtWifeFatherName"
                                                CssClass="text-danger small"
                                                Display="Dynamic"
                                                ValidationGroup="WifeForm"
                                                ErrorMessage="Father name is required." />
                                        </asp:Panel>

                                    </div>

                                    <!-- Row 4 -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Marital Status</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:DropDownList ID="ddlWifeMaritalStatus" runat="server"
                                                CssClass="form-select chzn-select"
                                                data-chosen-width="180px">
                                                <asp:ListItem Text="Under-Marriage" Value="0" />
                                                <asp:ListItem Text="Divorced" Value="1" />
                                            </asp:DropDownList>
                                        </div>
                                    </div>

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Date of Birth</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtWifeDOB" runat="server"
                                                CssClass="form-control calendar w-max-180"
                                                Text='<%# ToHtmlDateValue(Eval("DOB").ToString()) %>' />
                                        </div>
                                    </div>

                                    <!-- Row 5 -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>CNIC No</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtWifeCNIC" runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("CNICNo") %>'
                                                placeholder="00000-0000000-0"
                                                MaxLength="15"
                                                onkeypress="return OnlyDigits(event)"
                                                onkeyup="FormatCNIC(this)" />
                                        </div>
                                    </div>

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Cell #</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtWifeCell" runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("CellNo") %>'
                                                placeholder="####-#######"
                                                MaxLength="12"
                                                onkeypress="return OnlyDigits(event)"
                                                onkeyup="FormatCellNo(this)" />
                                        </div>
                                    </div>

                                    <!-- Row 6 -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Email</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtWifeEmail" runat="server"
                                                CssClass="form-control w-max-250"
                                                TextMode="Email"
                                                Text='<%# Eval("EmailID") %>' />
                                        </div>
                                    </div>

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Blood Group</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:DropDownList ID="ddlWifeBloodGroup" runat="server"
                                                CssClass="form-select chzn-select"
                                                data-chosen-width="180px" />
                                        </div>
                                    </div>

                                    <!-- Row 7 -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Marriage Date</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtMarriageDate" runat="server"
                                                CssClass="form-control calendar w-max-180"
                                                Text='<%# ToHtmlDateValue(Eval("MarriageDt").ToString()) %>' />
                                        </div>
                                    </div>

                                </div>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>

                    <div class="d-flex justify-content-between mt-3 mb-3">
                        <div class="d-flex gap-2">
                            <asp:LinkButton ID="btnWifeBack" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnWifeBack_Click" CausesValidation="false">
                                <i class="fa-solid fa-arrow-left me-1"></i> Back
                            </asp:LinkButton>
                        </div>
                        <div class="d-flex gap-2">
                            <asp:LinkButton ID="btnWifeNext" runat="server" CssClass="btn btn-primary" OnClick="btnWifeNext_Click" CausesValidation="false">
                                Next <i class="fa-solid fa-arrow-right ms-1"></i>
                            </asp:LinkButton>
                        </div>
                    </div>
                </asp:Panel>


                <!-- ============ STEP 5: CHILDREN INFO ============ -->
                <asp:Panel ID="pnlStep5" runat="server" Visible="false">

                    <asp:Repeater ID="rptChild" runat="server" OnItemDataBound="rptChild_ItemDataBound" OnItemCommand="rptChild_ItemCommand">
                        <ItemTemplate>
                            <div class="card form-section mb-2">
                                <asp:HiddenField ID="hdnChildId" runat="server" Value='<%# Eval("memberChildId") %>' />
                                <asp:HiddenField ID="hdnChildSnapshot" runat="server" />

                                <div class="d-flex justify-content-end align-items-center gap-2 m-2">
                                    <asp:LinkButton
                                        ID="btnDeleteChild"
                                        runat="server"
                                        CssClass="btn btn-outline-danger btn-sm"
                                        CommandName="DeleteChild"
                                        CommandArgument='<%# Eval("memberChildId") %>'
                                        CausesValidation="false"
                                        Visible='<%# !string.IsNullOrEmpty(Eval("memberChildId")?.ToString()) %>'
                                        OnClientClick="return ShowConfirm(this,'Delete Record?','This will permanently remove this child/dependent record.','warning','Delete','#d33');">
                                        <i class="fa-solid fa-trash"></i>
                                    </asp:LinkButton>

                                    <asp:LinkButton
                                        ID="btnRemoveChild"
                                        runat="server"
                                        CssClass="btn btn-outline-danger btn-sm"
                                        CommandName="RemoveChild"
                                        CommandArgument='<%# Container.ItemIndex %>'
                                        CausesValidation="false"
                                        Visible='<%# string.IsNullOrEmpty(Eval("memberChildId")?.ToString()) %>'>
                                        <i class="fa-solid fa-xmark"></i>
                                    </asp:LinkButton>
                                </div>

                                <div class="reg-grid">

                                    <div class="reg-field align-items-center g-0 child-info-photo">
                                        <div class="photo-upload-wrap">
                                            <asp:Image ID="imgMemberChildPhoto"
                                                runat="server"
                                                ImageUrl="~/Images/avatar.jpg"
                                                CssClass="child-photo-preview" />

                                            <label for="<%# ((FileUpload)Container.FindControl("fuChildPhoto")).ClientID %>"
                                                style="display: flex!important"
                                                class="photo-upload-btn">
                                                <i class="fa-solid fa-camera"></i>
                                            </label>
                                        </div>

                                        <asp:FileUpload ID="fuChildPhoto"
                                            runat="server"
                                            Style="display: none;"
                                            accept=".jpg,.jpeg,.png,.gif"
                                            onchange="handleFamilyPhotoChange(this, 'child')" />
                                    </div>

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>ID</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtChildIdDisplay" runat="server" CssClass="form-control" Text='<%# Eval("memberChildId") %>' Enabled="false" Width="80px" />
                                        </div>
                                    </div>

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Membership ID</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtChildMembershipNo" runat="server" CssClass="form-control" Text='<%# Eval("ChildMemberShipNo") %>' Enabled="false" Width="140px" />
                                        </div>
                                    </div>

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Child Name <span class="required-mark">*</span></label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtChildName" runat="server" CssClass="form-control" Text='<%# Eval("ChildName") %>' Width="180px" />
                                        </div>
                                        <asp:RequiredFieldValidator ID="rfvChildName" runat="server" ControlToValidate="txtChildName"
                                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="ChildForm" ErrorMessage="Child name is required." />
                                    </div>

                                    <asp:UpdatePanel ID="upGender" runat="server"
                                        UpdateMode="Conditional" Style="display: contents">
                                        <ContentTemplate>
                                            <div class="reg-field row align-items-center g-0">
                                                <div class="col-4">
                                                    <label>Gender <span class="required-mark">*</span></label>
                                                </div>
                                                <div class="col-8">
                                                    <asp:DropDownList ID="ddlChildGender" runat="server" CssClass="form-select chzn-select" data-chosen-width="180px"
                                                        AutoPostBack="true" OnSelectedIndexChanged="ddlChildGender_SelectedIndexChanged">
                                                        <asp:ListItem Text="Select Gender" Value="" />
                                                        <asp:ListItem Text="Male" Value="0" />
                                                        <asp:ListItem Text="Female" Value="1" />
                                                    </asp:DropDownList>
                                                </div>
                                                <asp:RequiredFieldValidator ID="rfvChildGender" runat="server" ControlToValidate="ddlChildGender"
                                                    CssClass="text-danger small" Display="Dynamic" ValidationGroup="ChildForm" ErrorMessage="Gender is required." />
                                            </div>
                                        </ContentTemplate>

                                        <Triggers>
                                            <asp:AsyncPostBackTrigger ControlID="ddlChildGender" EventName="SelectedIndexChanged" />
                                        </Triggers>
                                    </asp:UpdatePanel>

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Date of Birth <span class="required-mark">*</span></label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtChildDOB" runat="server" CssClass="form-control calendar w-max-180" Text='<%# ToHtmlDateValue(Eval("DOB").ToString()) %>' />
                                        </div>
                                        <asp:RequiredFieldValidator ID="rfvChildDOB" runat="server" ControlToValidate="txtChildDOB"
                                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="ChildForm" ErrorMessage="Date of birth is required." />
                                    </div>

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>B-Form #</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtBFormNo" runat="server" CssClass="form-control w-max-180" Text='<%# Eval("BFormNo") %>' />
                                        </div>
                                    </div>

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Blood Group</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:DropDownList ID="ddlChildBloodGroup" runat="server" CssClass="form-select chzn-select" data-chosen-width="180px" />
                                        </div>
                                    </div>

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Marital Status</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:DropDownList ID="ddlChildMaritalStatus" runat="server" CssClass="form-select chzn-select" data-chosen-width="180px">
                                                <asp:ListItem Text="Single" Value="0" />
                                                <asp:ListItem Text="Married" Value="1" />
                                                <asp:ListItem Text="Divorced" Value="2" />
                                                <asp:ListItem Text="Widowed" Value="3" />
                                            </asp:DropDownList>
                                        </div>
                                    </div>

                                    <div id="husbandCheckbox" class="reg-field d-flex align-items-center" runat="server" visible="false">
                                        <div class="form-check mb-0">
                                            <asp:CheckBox ID="chkHusbandIsMember" runat="server"
                                                CssClass="form-check-input"
                                                AutoPostBack="true"
                                                OnCheckedChanged="chkChildHusbandIsMember_CheckedChanged" />

                                            <label class="form-check-label ms-1">
                                                Husband is a member too?
                                            </label>
                                        </div>
                                    </div>

                                    <div class="reg-field husband-field">
                                        <asp:Panel ID="pnlHusbandIsMember" runat="server" Visible="false">
                                            <div class="husband-content">
                                                <label>Husband (select member)</label>

                                                <asp:DropDownList ID="ddlHusbandDetail" runat="server"
                                                    CssClass="form-select chzn-select"
                                                    data-chosen-width="280px" />
                                            </div>
                                        </asp:Panel>
                                    </div>

                                </div>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>

                    <div class="d-flex justify-content-between mt-3 mb-3">
                        <div class="d-flex gap-2">
                            <asp:LinkButton ID="btnChildBack" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnChildBack_Click" CausesValidation="false">
                                <i class="fa-solid fa-arrow-left me-1"></i> Back
                            </asp:LinkButton>
                        </div>
                        <div class="d-flex gap-2">
                            <asp:LinkButton ID="btnFinish" runat="server" CssClass="btn btn-success" OnClick="btnFinish_Click" CausesValidation="false">
                                <i class="fa-solid fa-check me-1"></i> Finish
                            </asp:LinkButton>
                        </div>
                    </div>
                </asp:Panel>

            </ContentTemplate>

            <Triggers>
                <asp:PostBackTrigger ControlID="btnPersonalNext" />
                <asp:PostBackTrigger ControlID="btnFinish" />
                <asp:AsyncPostBackTrigger ControlID="btnAddEducation" EventName="Click" />
                <asp:AsyncPostBackTrigger ControlID="btnAddProfessional" EventName="Click" />
                <asp:AsyncPostBackTrigger ControlID="btnAddWife" EventName="Click" />
                <asp:AsyncPostBackTrigger ControlID="btnAddChild" EventName="Click" />
                <asp:AsyncPostBackTrigger ControlID="btnSilentSaveWife" EventName="Click" />
                <asp:AsyncPostBackTrigger ControlID="btnSilentSaveChild" EventName="Click" />
            </Triggers>
        </asp:UpdatePanel>

    </div>


    <script>

        function openPrintDetails(memberId) {

            if (!memberId) {
                toastr.error("Member ID is missing.");
                return false;
            }

            var url = '<%= ResolveUrl("~/Admin/MemberUpdateInformationPrint.aspx") %>'
                + '?memberId=' + encodeURIComponent(memberId);

            window.open(
                url,
                'PrintDetails',
                'width=1000,height=800,scrollbars=yes,resizable=yes'
            );

            return false;
        }

        // ------------------------------------------------------------
        // Photo helpers (member / wife / child)
        // ------------------------------------------------------------

        var savedMemberPhotoUrl = null;

        function validatePhotoFile(file, input) {
            var ext = file.name.split('.').pop().toLowerCase();
            if (['jpg', 'jpeg', 'png', 'gif'].indexOf(ext) === -1) {
                toastr.error('Photo must be a JPG, PNG, or GIF image.');
                input.value = '';
                return false;
            }
            if (file.size > 2 * 1024 * 1024) {
                toastr.error('Photo is too large (max 2MB).');
                input.value = '';
                return false;
            }
            return true;
        }

        function uploadPhoto(type, id, file) {
            var fd = new FormData();
            fd.append('type', type);
            fd.append('id', id);
            fd.append('photo', file);
            return fetch('<%= ResolveUrl("~/Admin/MemberUpdatePhotoUpload.ashx") %>', { method: 'POST', body: fd })
                .then(function (r) { return r.json(); });
        }

        // ---- Member photo: instant preview + auto-save ----
        function handleMemberPhotoChange(input) {
            if (!input.files || !input.files[0]) return;
            var file = input.files[0];
            if (!validatePhotoFile(file, input)) return;

            var img = document.getElementById('<%= imgMemberPhoto.ClientID %>');
            var memberId = document.getElementById('<%= hdnMemberId.ClientID %>').value.trim();
            if (!memberId) { toastr.error('Member record not found.'); input.value = ''; return; }

            var oldSrc = img.src;
            var localUrl = URL.createObjectURL(file);
            img.src = localUrl;      // instant preview
            input.value = '';        // already uploading, so Next must not re-send it

            uploadPhoto('member', memberId, file)
                .then(function (result) {
                    if (result.success) {
                        // cache-buster: the filename is the same every time
                        savedMemberPhotoUrl = result.picUrl + '?v=' + Date.now();
                        img.src = savedMemberPhotoUrl;
                        toastr.success('Photo saved.');
                    } else {
                        img.src = oldSrc;
                        toastr.error(result.message || 'Failed to save photo.');
                    }
                })
                .catch(function () { img.src = oldSrc; toastr.error('Failed to save photo.'); })
                .then(function () { URL.revokeObjectURL(localUrl); });
        }

        // After an UpdatePanel refresh the <img> is re-rendered from stale ViewState; put the saved photo back.
        window.addEventListener('load', function () {
            Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () {
                if (!savedMemberPhotoUrl) return;
                var img = document.getElementById('<%= imgMemberPhoto.ClientID %>');
                if (img) img.src = savedMemberPhotoUrl;
            });
        });

        // ---- Wife / child photo: auto-save (new rows are saved first so they get an ID) ----
        function handleFamilyPhotoChange(input, type) {
            if (!input.files || !input.files[0]) return;
            var file = input.files[0];
            if (!validatePhotoFile(file, input)) return;

            var row = input.closest('.card.form-section');
            if (!row) { toastr.error('Could not locate this record on the page.'); return; }

            var hiddenSuffix = type === 'wife' ? '_hdnWifeId' : '_hdnChildId';
            var inputId = input.id;
            input.value = '';   // never re-send via a later full postback

            function getId(r) {
                var h = r.querySelector('input[type="hidden"][id$="' + hiddenSuffix + '"]');
                return h ? h.value.trim() : '';
            }

            function uploadTo(id, rowEl) {
                var img = rowEl.querySelector('.child-photo-preview');
                var oldSrc = img ? img.src : '';
                var localUrl = URL.createObjectURL(file);
                if (img) img.src = localUrl;

                uploadPhoto(type, id, file)
                    .then(function (result) {
                        if (result.success) {
                            if (img) img.src = result.picUrl + '?v=' + Date.now();
                            toastr.success('Photo saved.');
                        } else {
                            if (img) img.src = oldSrc;
                            toastr.error(result.message || 'Failed to save photo.');
                        }
                    })
                    .catch(function () { if (img) img.src = oldSrc; toastr.error('Failed to save photo.'); })
                    .then(function () { URL.revokeObjectURL(localUrl); });
            }

            var currentId = getId(row);
            if (currentId) { uploadTo(currentId, row); return; }

            // New record: save the row silently, then upload against the new ID.
            var onSaved = function () {
                Sys.WebForms.PageRequestManager.getInstance().remove_endRequest(onSaved);
                var refreshedInput = document.getElementById(inputId);
                var refreshedRow = refreshedInput ? refreshedInput.closest('.card.form-section') : null;
                var newId = refreshedRow ? getId(refreshedRow) : '';
                if (!newId) {
                    toastr.error('Please fill in the required fields for this record before adding a photo.');
                    return;
                }
                uploadTo(newId, refreshedRow);   // the refreshed row, not the stale one
            };
            Sys.WebForms.PageRequestManager.getInstance().add_endRequest(onSaved);

            var trigger = type === 'wife'
                ? '<%= btnSilentSaveWife.UniqueID %>'
                : '<%= btnSilentSaveChild.UniqueID %>';
            __doPostBack(trigger, '');
        }

    </script>

</asp:Content>