<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberManage.aspx.cs" Inherits="MemberManage" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.css" />
    <script src="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.js"></script>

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
            font-weight: 600;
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

            .d-flex.justify-content-between.mt-3.mb-3,
            .d-flex.justify-content-end.gap-2.mt-2,
            .d-flex.justify-content-between.align-items-center.mb-2.gap-2 {
                flex-wrap: wrap;
                gap: 8px;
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
    <div class="container-fluid ">

        <div class="d-flex justify-content-end align-items-center mb-2 gap-2">
            <asp:HyperLink ID="hlBackToDashboard" runat="server" NavigateUrl="~/Admin/Dashboard.aspx" CssClass="btn btn-outline-secondary" ToolTip="Back to Dashboard">
                <i class="fa-solid fa-arrow-left"></i> Dashboard
            </asp:HyperLink>

            <asp:LinkButton
                ID="btnDownloadMemberPdf"
                runat="server"
                CssClass="btn btn-outline-danger"
                OnClick="btnDownloadMemberPdf_Click"
                CausesValidation="false">
    <i class="fa-solid fa-file-pdf "></i>
            </asp:LinkButton>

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
        </div>

        <%-- Hidden triggers: clicked only via JS (__doPostBack) right before a
             photo is uploaded for a brand-new wife/child row, so it gets a
             real database ID first. Never shown to the user. --%>
        <asp:LinkButton ID="btnSilentSaveWife" runat="server" OnClick="btnSilentSaveWife_Click" CausesValidation="false" Style="display: none;" />
        <asp:LinkButton ID="btnSilentSaveChild" runat="server" OnClick="btnSilentSaveChild_Click" CausesValidation="false" Style="display: none;" />


        <asp:UpdatePanel ID="upWizard" runat="server">
            <ContentTemplate>

                <asp:HiddenField ID="hdnMemberId" runat="server" />
                <asp:HiddenField ID="hdnCurrentStep" runat="server" Value="1" />
                <asp:HiddenField ID="hdnIsEditFlow" runat="server" Value="0" />
                <asp:HiddenField ID="hdnPersonalSnapshot" runat="server" />

                <div class="step-track">
                    <div class="step-track-item" id="stepItem1" runat="server">
                        <asp:LinkButton ID="btnStep1" runat="server" CssClass="step-circle-btn" CommandArgument="1" OnCommand="StepNav_Command" CausesValidation="false">1</asp:LinkButton>
                        <asp:LinkButton ID="btnStep1Label" runat="server" CssClass="step-label-btn" CommandArgument="1" OnCommand="StepNav_Command" CausesValidation="false" Text="Personal Info" />
                    </div>
                    <div class="step-track-item disabled" id="stepItem2" runat="server">
                        <asp:LinkButton ID="btnStep2" runat="server" CssClass="step-circle-btn" CommandArgument="2" OnCommand="StepNav_Command" CausesValidation="false">2</asp:LinkButton>
                        <asp:LinkButton ID="btnStep2Label" runat="server" CssClass="step-label-btn" CommandArgument="2" OnCommand="StepNav_Command" CausesValidation="false" Text="Educational Info" />
                    </div>
                    <div class="step-track-item disabled" id="stepItem3" runat="server">
                        <asp:LinkButton ID="btnStep3" runat="server" CssClass="step-circle-btn" CommandArgument="3" OnCommand="StepNav_Command" CausesValidation="false">3</asp:LinkButton>
                        <asp:LinkButton ID="btnStep3Label" runat="server" CssClass="step-label-btn" CommandArgument="3" OnCommand="StepNav_Command" CausesValidation="false" Text="Professional Info" />
                    </div>
                    <div class="step-track-item disabled" id="stepItem4" runat="server">
                        <asp:LinkButton ID="btnStep4" runat="server" CssClass="step-circle-btn" CommandArgument="4" OnCommand="StepNav_Command" CausesValidation="false">4</asp:LinkButton>
                        <asp:LinkButton ID="btnStep4Label" runat="server" CssClass="step-label-btn" CommandArgument="4" OnCommand="StepNav_Command" CausesValidation="false" Text="Wife Info" />
                    </div>
                    <div class="step-track-item disabled" id="stepItem5" runat="server">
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
                                Style="max-width: 90px;" />

                        </div>


                        <!-- Member Type -->
                        <div class="personal-info-field row align-items-center g-0">

                            <div class="col-4">
                                <label>Member Type<span class="required-mark">*</span></label>
                            </div>

                            <div class="col-8">
                                <asp:DropDownList ID="ddlMemberType"
                                    runat="server"
                                    CssClass="form-select chzn-select" />


                                <asp:RequiredFieldValidator
                                    runat="server"
                                    ControlToValidate="ddlMemberType"
                                    CssClass="text-danger small"
                                    Display="Dynamic"
                                    ValidationGroup="PersonalForm"
                                    ErrorMessage="Member Type is required." />
                            </div>

                        </div>


                        <!-- Status -->
                        <div class="personal-info-field row align-items-center g-0">

                            <div class="col-4">
                                <label>Status</label>
                            </div>

                            <div class="col-8">

                                <asp:DropDownList ID="ddlActive"
                                    runat="server"
                                    CssClass="form-select chzn-select">

                                    <asp:ListItem Text="Active"
                                        Value="0"
                                        Selected="True" />

                                    <asp:ListItem Text="Inactive"
                                        Value="1" />

                                </asp:DropDownList>

                            </div>

                        </div>


                        <!-- Membership # -->
                        <div class="personal-info-field row align-items-center g-0">

                            <div class="col-4">
                                <label>Membership #</label>
                            </div>

                            <div class="col-8">

                                <asp:TextBox ID="txtMembershipNo"
                                    runat="server"
                                    CssClass="form-control w-max-180"
                                    Enabled="false" />

                            </div>

                        </div>


                        <!-- Membership Date -->
                        <div class="personal-info-field row align-items-center g-0">

                            <div class="col-4">
                                <label>
                                    Membership Date
                    <span class="required-mark">*</span>
                                </label>
                            </div>

                            <div class="col-8">

                                <asp:TextBox ID="txtMembershipDate"
                                    runat="server"
                                    CssClass="form-control calendar w-max-180" />

                                <asp:RequiredFieldValidator
                                    runat="server"
                                    ControlToValidate="txtMembershipDate"
                                    CssClass="text-danger small"
                                    Display="Dynamic"
                                    ValidationGroup="PersonalForm"
                                    ErrorMessage="Membership date is required." />

                            </div>

                        </div>


                        <!-- Name -->
                        <div class="personal-info-field row align-items-center g-0">

                            <div class="col-4">
                                <label>
                                    Name
                    <span class="required-mark">*</span>
                                </label>
                            </div>

                            <div class="col-8">

                                <div class="input-group">

                                    <asp:DropDownList ID="ddlTitle"
                                        runat="server"
                                        CssClass="form-select chzn-select" data-chosen-width="80px">

                                        <asp:ListItem Text="Mr."
                                            Value="Mr."
                                            Selected="True" />

                                        <asp:ListItem Text="Ms."
                                            Value="Ms." />

                                        <asp:ListItem Text="Dr."
                                            Value="Dr." />

                                        <asp:ListItem Text="Eng."
                                            Value="Eng." />

                                        <asp:ListItem Text="Adv."
                                            Value="Adv." />

                                    </asp:DropDownList>

                                    <asp:TextBox ID="txtName" Style="border-radius: 5px!important; padding-top: 0px!important; padding-bottom: 0px!important; line-height: 24px"
                                        runat="server"
                                        CssClass="form-control" />

                                </div>

                                <asp:RequiredFieldValidator
                                    runat="server"
                                    ControlToValidate="txtName"
                                    CssClass="text-danger small"
                                    Display="Dynamic"
                                    ValidationGroup="PersonalForm"
                                    ErrorMessage="Name is required." />

                            </div>

                        </div>


                        <!-- Gender -->
                        <div class="personal-info-field row align-items-center g-0">

                            <div class="col-4">
                                <label>Gender <span class="required-mark">*</span></label>
                            </div>

                            <div class="col-8">

                                <asp:DropDownList ID="ddlGender"
                                    runat="server"
                                    CssClass="form-select chzn-select">

                                    <asp:ListItem Text="Male"
                                        Value="0"
                                        Selected="True" />

                                    <asp:ListItem Text="Female"
                                        Value="1" />

                                </asp:DropDownList>


                                <asp:RequiredFieldValidator
                                    runat="server"
                                    ControlToValidate="ddlGender"
                                    CssClass="text-danger small"
                                    Display="Dynamic"
                                    ValidationGroup="PersonalForm"
                                    ErrorMessage="Gender is required." />

                            </div>

                        </div>


                        <!-- Father / Husband Name -->
                        <div class="personal-info-field row align-items-center g-0">

                            <div class="col-4">
                                <label>
                                    Father Name
                    <span class="required-mark">*</span>
                                </label>
                            </div>

                            <div class="col-8">

                                <asp:TextBox ID="txtFatherName"
                                    runat="server"
                                    CssClass="form-control" />

                                <asp:RequiredFieldValidator
                                    runat="server"
                                    ControlToValidate="txtFatherName"
                                    CssClass="text-danger small"
                                    Display="Dynamic"
                                    ValidationGroup="PersonalForm"
                                    ErrorMessage="Father/Husband name is required." />

                            </div>

                        </div>


                        <!-- Father Member ID -->
                        <div class="personal-info-field row align-items-center g-0">

                            <div class="col-4">
                                <label>Father Member ID</label>
                            </div>

                            <div class="col-8">

                                <asp:DropDownList ID="ddlFamilyMemberId"
                                    runat="server"
                                    CssClass="form-select chzn-select" />

                            </div>

                        </div>


                        <!-- Family -->
                        <div class="personal-info-field row align-items-center g-0">

                            <div class="col-4">
                                <label>
                                    Family
                    <span class="required-mark">*</span>
                                </label>
                            </div>

                            <div class="col-8">

                                <asp:DropDownList ID="ddlFamily"
                                    runat="server"
                                    CssClass="form-select chzn-select" />

                                <asp:RequiredFieldValidator
                                    runat="server"
                                    ControlToValidate="ddlFamily"
                                    CssClass="text-danger small"
                                    Display="Dynamic"
                                    ValidationGroup="PersonalForm"
                                    InitialValue="0"
                                    ErrorMessage="Family is required." />

                            </div>

                        </div>


                        <!-- Marital Status -->
                        <div class="personal-info-field row align-items-center g-0">

                            <div class="col-4">
                                <label>Marital Status <span class="required-mark">*</span></label>
                            </div>

                            <div class="col-8">

                                <asp:DropDownList ID="ddlMaritalStatus"
                                    runat="server"
                                    CssClass="form-select chzn-select">

                                    <asp:ListItem Text="Single"
                                        Value="0"
                                        Selected="True" />

                                    <asp:ListItem Text="Married"
                                        Value="1" />

                                    <asp:ListItem Text="Divorced"
                                        Value="2" />

                                    <asp:ListItem Text="Widowed"
                                        Value="3" />

                                </asp:DropDownList>



                            </div>

                        </div>


                        <!-- DOB -->
                        <div class="personal-info-field row align-items-center g-0">

                            <div class="col-4">
                                <label>
                                    Date of Birth
                    <span class="required-mark">*</span>
                                </label>
                            </div>

                            <div class="col-8">

                                <asp:TextBox ID="txtDOB"
                                    runat="server"
                                    CssClass="form-control calendar w-max-180" />

                                <asp:RequiredFieldValidator
                                    runat="server"
                                    ControlToValidate="txtDOB"
                                    CssClass="text-danger small"
                                    Display="Dynamic"
                                    ValidationGroup="PersonalForm"
                                    ErrorMessage="Date of birth is required." />

                            </div>

                        </div>


                        <!-- CNIC -->
                        <div class="personal-info-field row align-items-center g-0">

                            <div class="col-4">
                                <label>CNIC No <span class="required-mark">*</span></label>
                            </div>

                            <div class="col-8">

                                <asp:TextBox ID="txtCNICNo"
                                    runat="server"
                                    CssClass="form-control w-max-180"
                                    placeholder="00000-0000000-0"
                                    MaxLength="15"
                                    onkeypress="return OnlyDigits(event)"
                                    onkeyup="FormatCNIC(this)" />


                                <asp:RequiredFieldValidator
                                    runat="server"
                                    ControlToValidate="txtCNICNo"
                                    CssClass="text-danger small"
                                    Display="Dynamic"
                                    ValidationGroup="PersonalForm"
                                    ErrorMessage="CNIC No is required." />

                            </div>

                        </div>


                        <!-- Cell -->
                        <div class="personal-info-field row align-items-center g-0">

                            <div class="col-4">
                                <label>Cell # <span class="required-mark">*</span></label>
                            </div>

                            <div class="col-8">

                                <asp:TextBox ID="txtCellNo"
                                    runat="server"
                                    CssClass="form-control w-max-180"
                                    placeholder="####-#######"
                                    MaxLength="12"
                                    onkeypress="return OnlyDigits(event)"
                                    onkeyup="FormatCellNo(this)" />

                                <asp:RequiredFieldValidator
                                    runat="server"
                                    ControlToValidate="txtCellNo"
                                    CssClass="text-danger small"
                                    Display="Dynamic"
                                    ValidationGroup="PersonalForm"
                                    ErrorMessage="Cell # is required." />

                            </div>

                        </div>


                        <!-- Emergency contact (shown on the ID card) -->
                        <div class="personal-info-field row align-items-center g-0">

                            <div class="col-4">
                                <label>Emergency Contact #</label>
                            </div>

                            <div class="col-8">

                                <asp:TextBox ID="txtEmergencyContactNo"
                                    runat="server"
                                    CssClass="form-control w-max-180"
                                    placeholder="####-#######"
                                    MaxLength="12"
                                    onkeypress="return OnlyDigits(event)"
                                    onkeyup="FormatCellNo(this)" />

                            </div>

                        </div>


                        <!-- Email -->
                        <div class="personal-info-field row align-items-center g-0">

                            <div class="col-4">
                                <label>Email </label>
                            </div>

                            <div class="col-8">

                                <asp:TextBox ID="txtEmailID"
                                    runat="server"
                                    CssClass="form-control w-max-300"
                                    TextMode="Email" />

                                <%--<asp:RequiredFieldValidator
                       runat="server"
                       ControlToValidate="txtEmailID"
                       CssClass="text-danger small"
                       Display="Dynamic"
                       ValidationGroup="PersonalForm"
                       ErrorMessage="Email ID is required." />--%>
                            </div>

                        </div>


                        <!-- Blood Group -->
                        <div class="personal-info-field row align-items-center g-0">

                            <div class="col-4">
                                <label>Blood Group</label>
                            </div>

                            <div class="col-8">

                                <asp:DropDownList ID="ddlBloodGroup"
                                    runat="server"
                                    CssClass="form-select chzn-select" />

                            </div>

                        </div>


                        <!-- From Country -->
                        <div class="personal-info-field row align-items-center g-0">

                            <div class="col-4">
                                <label>From Country <span class="required-mark">*</span></label>
                            </div>

                            <div class="col-8">

                                <asp:DropDownList ID="ddlFromCountry"
                                    runat="server"
                                    CssClass="form-select chzn-select"
                                    AutoPostBack="true"
                                    OnSelectedIndexChanged="ddlFromCountry_SelectedIndexChanged" />

                                <asp:RequiredFieldValidator
                                    runat="server"
                                    ControlToValidate="ddlFromCountry"
                                    CssClass="text-danger small"
                                    Display="Dynamic"
                                    ValidationGroup="PersonalForm"
                                    ErrorMessage="Country is required." />

                            </div>

                        </div>


                        <!-- From City -->
                        <div class="personal-info-field row align-items-center g-0">

                            <div class="col-4">
                                <label>From City</label>
                            </div>

                            <div class="col-8">

                                <asp:DropDownList ID="ddlFromCity"
                                    runat="server"
                                    CssClass="form-select chzn-select" />


                            </div>

                        </div>


                        <!-- Death On -->
                        <div class="personal-info-field row align-items-center g-0">

                            <div class="col-4">
                                <label>Death On</label>
                            </div>

                            <div class="col-8">

                                <asp:TextBox ID="txtDeathOn"
                                    runat="server"
                                    CssClass="form-control calendar w-max-180" />

                            </div>

                        </div>


                        <!-- Grave Number -->
                        <div class="personal-info-field row align-items-center g-0">

                            <div class="col-4">
                                <label>Grave #</label>
                            </div>

                            <div class="col-8">

                                <asp:TextBox ID="txtGraveNumber"
                                    runat="server"
                                    CssClass="form-control w-max-180" />

                            </div>

                        </div>

                        <div class="personal-info-field-full personal-info-field row align-items-center g-0">

                            <div class="col-12 col-md-6 d-flex align-items-center gap-2">
                                <div class=" w-max-120">
                                    <label>Address</label>
                                </div>
                                <div class="col-8">
                                    <asp:TextBox ID="txtAddress"
                                        runat="server"
                                        CssClass="form-control"
                                        TextMode="MultiLine"
                                        Rows="2" />
                                </div>
                            </div>

                            <div class="col-12 col-md-6 d-flex align-items-center gap-2">
                                <div class="w-max-120">
                                    <label>Remarks</label>
                                </div>
                                <div class="col-8">
                                    <asp:TextBox ID="txtRemarks"
                                        runat="server"
                                        CssClass="form-control"
                                        TextMode="MultiLine"
                                        Rows="2" />
                                </div>
                            </div>

                        </div>

                    </div>


                    <!-- Buttons -->
                    <div class="d-flex justify-content-between gap-2 mt-2">

                        <asp:LinkButton ID="btnBackToList" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnBackToList_Click" CausesValidation="false">
                        <i class="fa-solid fa-arrow-left me-1"></i> Back
                        </asp:LinkButton>

                        <asp:LinkButton ID="btnPersonalNext"
                            runat="server"
                            CssClass="btn btn-primary"
                            OnClick="btnPersonalNext_Click"
                            ValidationGroup="PersonalForm"
                            CausesValidation="true">

            Next
            <i class="fa-solid fa-arrow-right ms-1"></i>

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
                                            <asp:DropDownList ID="ddlHighestQualification" runat="server" CssClass="form-select chzn-select" data-chosen-width="250px" />
                                        </div>
                                        <asp:RequiredFieldValidator ID="rfvEduQualification" runat="server" ControlToValidate="ddlHighestQualification"
                                            CssClass="text-danger small" Display="Dynamic" ValidationGroup="EduForm"
                                            InitialValue="0" ErrorMessage="Highest Qualification is required." />
                                    </div>

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Institute</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtInstitute" runat="server" CssClass="form-control w-max-180" Text='<%# Eval("Institute") %>' />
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
                                            <label>Academic Year</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtAcademicYear" runat="server" CssClass="form-control w-max-180" Text='<%# Eval("AcademicYear") %>' />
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

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Total Marks</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtTotalMarks" runat="server" CssClass="form-control w-max-180" Text='<%# Eval("TotalMarks") %>' />
                                        </div>
                                    </div>
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Obtain Marks</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtObtainMarks" runat="server" CssClass="form-control w-max-180" Text='<%# Eval("ObtainMarks") %>' />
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
                                        OnClientClick="return ShowConfirm(this,'Delete Wife Record?','This record will be deactivated.','warning','Delete','#d33');">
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
                                                CssClass="form-control w-max-250"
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


                                    <!-- Row 3 -->
                                    <div class="reg-field d-flex align-items-center">

                                        <div class="form-check col-4 mb-0">
                                            <asp:CheckBox ID="chkFatherIsMember" runat="server"
                                                CssClass="form-check-input"
                                                AutoPostBack="true"
                                                OnCheckedChanged="chkWifeFatherIsMember_CheckedChanged" />

                                            <label class="form-check-label ms-1">
                                                Father is a member too?
                                            </label>
                                        </div>


                                        <div class="col-8">

                                            <!-- Father is NOT a member -->
                                            <asp:Panel ID="pnlFatherNotMember" runat="server" Visible="true">

                                                <div class="father-name-content">
                                                    <asp:TextBox ID="txtWifeFatherName"
                                                        runat="server"
                                                        CssClass="form-control"
                                                        Width="250px" />
                                                </div>

                                                <asp:RequiredFieldValidator
                                                    runat="server"
                                                    ControlToValidate="txtWifeFatherName"
                                                    CssClass="text-danger small"
                                                    Display="Dynamic"
                                                    ValidationGroup="WifeForm"
                                                    ErrorMessage="Father name is required." />

                                            </asp:Panel>


                                            <!-- Father IS a member -->
                                            <asp:Panel ID="pnlFatherIsMember"
                                                runat="server"
                                                Visible="false">

                                                <div class="father-member-content">

                                                    <asp:DropDownList
                                                        ID="ddlFatherDetail"
                                                        runat="server"
                                                        CssClass="form-select chzn-select"
                                                        data-chosen-width="400px" />

                                                </div>

                                                <asp:RequiredFieldValidator
                                                    runat="server"
                                                    ControlToValidate="ddlFatherDetail"
                                                    CssClass="text-danger small"
                                                    Display="Dynamic"
                                                    ValidationGroup="WifeForm"
                                                    InitialValue="0"
                                                    ErrorMessage="Father name is required." />

                                            </asp:Panel>

                                        </div>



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

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Death On</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtWifeDeathOn" runat="server"
                                                CssClass="form-control calendar w-max-180"
                                                Text='<%# Eval("DeathOn") %>' />
                                        </div>
                                    </div>


                                    <!-- Row 8 -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Grave #</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtWifeGraveNumber" runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("GraveNumber") %>' />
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
                                        ID="btnMakeMember"
                                        runat="server"
                                        CssClass="btn btn-outline-success btn-sm"
                                        CommandName="MakeMember"
                                        CommandArgument='<%# Eval("memberChildId") %>'
                                        OnClientClick="return ShowConfirm(this,'Make Member?','This will create a new, independent member record for this child.','question','Make Member','#28a745');">
        <i class="fa-solid fa-user-plus"></i> Make Member
                                    </asp:LinkButton>

                                    <asp:LinkButton
                                        ID="btnLinkMember"
                                        runat="server"
                                        CssClass="btn btn-outline-secondary btn-sm"
                                        CommandName="OpenLinkMember"
                                        CommandArgument='<%# Eval("memberChildId") %>'>
        <i class="fa-solid fa-link"></i> Link Member
                                    </asp:LinkButton>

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
                                                ImageUrl='<%# GetFamilyPhotoUrl(Eval("PicPath")) %>'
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
                                            <label>Mother</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:DropDownList ID="ddlMotherName" runat="server" CssClass="form-select chzn-select" data-chosen-width="180px" />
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
                                        UpdateMode="Conditional" style="display: contents">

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
                                            <asp:AsyncPostBackTrigger
                                                ControlID="ddlChildGender"
                                                EventName="SelectedIndexChanged" />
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
                                        <div class="form-check col-4 mb-0">
                                            <asp:CheckBox ID="chkHusbandIsMember" runat="server"
                                                CssClass="form-check-input"
                                                AutoPostBack="true"
                                                OnCheckedChanged="chkChildHusbandIsMember_CheckedChanged" />

                                            <label class="form-check-label ms-1">
                                                Husband is a member too?
                                            </label>
                                        </div>

                                        <div class="col-8 husband-field">
                                            <asp:Panel ID="pnlHusbandIsMember" runat="server" Visible="false">
                                                <div class="husband-content">

                                                    <asp:DropDownList ID="ddlHusbandDetail" runat="server"
                                                        CssClass="form-select chzn-select"
                                                        data-chosen-width="350px" />
                                                </div>
                                            </asp:Panel>
                                        </div>
                                    </div>


                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Death On</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtChildDeathOn" runat="server" CssClass="form-control calendar w-max-180" />
                                        </div>
                                    </div>

                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Grave #</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtChildGraveNumber" runat="server" CssClass="form-control w-max-180" />
                                        </div>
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
        function handleFamilyPhotoChange(input, type) {
            if (!input.files || !input.files[0]) return;

            var file = input.files[0];

            var row = input.closest('.card.form-section');

            if (!row) {
                toastr.error('Could not locate this record on the page.');
                return;
            }

            var hiddenId = null;

            if (type === 'wife') {
                hiddenId = row.querySelector(
                    'input[type="hidden"][id$="_hdnWifeId"],' +
                    'input[type="hidden"][name$="$hdnWifeId"]'
                );
            } else {
                hiddenId = row.querySelector(
                    'input[type="hidden"][id$="_hdnChildId"],' +
                    'input[type="hidden"][name$="$hdnChildId"]'
                );
            }

            var currentId =
                hiddenId
                    ? hiddenId.value.trim()
                    : '';

            console.log(
                'Photo type:',
                type,
                'Hidden field:',
                hiddenId,
                'ID:',
                currentId
            );

            function uploadTo(id) {

                var img =
                    row.querySelector('.child-photo-preview');

                var formData = new FormData();

                formData.append('type', type);
                formData.append('id', id);
                formData.append('photo', file);

                fetch(
            '<%= ResolveUrl("~/Admin/FamilyPhotoUpload.ashx") %>',
                    {
                        method: 'POST',
                        body: formData
                    }
                )
                    .then(function (r) {
                        return r.json();
                    })
                    .then(function (result) {

                        if (result.success) {

                            if (img) {
                                img.src = result.picUrl;
                            }

                            toastr.success('Photo saved.');

                        } else {

                            toastr.error(
                                result.message ||
                                'Failed to save photo.'
                            );
                        }
                    })
                    .catch(function () {
                        toastr.error('Failed to save photo.');
                    });
            }


            // =====================================================
            // EXISTING WIFE / CHILD
            // =====================================================

            if (currentId) {
                uploadTo(currentId);
                return;
            }


            // =====================================================
            // NEW WIFE / CHILD
            // =====================================================

            var triggerId =
                type === 'wife'
                    ? '<%= btnSilentSaveWife.UniqueID %>'
                    : '<%= btnSilentSaveChild.UniqueID %>';

            var onSaved = function () {

                Sys.WebForms.PageRequestManager
                    .getInstance()
                    .remove_endRequest(onSaved);

                // Find the same row again after UpdatePanel refresh.
                var rows =
                    document.querySelectorAll(
                        '.card.form-section'
                    );

                var refreshedRow = null;

                // Find the row by matching the photo input's
                // rendered ID/name where possible.
                var inputs =
                    document.querySelectorAll(
                        'input[type="file"]'
                    );

                for (var i = 0; i < inputs.length; i++) {

                    if (inputs[i].id === input.id ||
                        inputs[i].name === input.name) {

                        refreshedRow =
                            inputs[i].closest(
                                '.card.form-section'
                            );

                        break;
                    }
                }

                if (!refreshedRow) {
                    toastr.error(
                        'Could not locate the record after saving.'
                    );
                    return;
                }

                var refreshedHiddenId =
                    type === 'wife'
                        ? refreshedRow.querySelector(
                            'input[type="hidden"][id$="_hdnWifeId"],' +
                            'input[type="hidden"][name$="$hdnWifeId"]'
                        )
                        : refreshedRow.querySelector(
                            'input[type="hidden"][id$="_hdnChildId"],' +
                            'input[type="hidden"][name$="$hdnChildId"]'
                        );

                var newId =
                    refreshedHiddenId
                        ? refreshedHiddenId.value.trim()
                        : '';

                if (!newId) {

                    toastr.error(
                        'Please fill in the required fields for this record before adding a photo.'
                    );

                    return;
                }

                uploadTo(newId);
            };


            Sys.WebForms.PageRequestManager
                .getInstance()
                .add_endRequest(onSaved);

            __doPostBack(triggerId, '');
        }
    </script>

    <script>
        // Holds the photo chosen for a NEW (not yet saved) member
        var pendingMemberPhoto = null;
        var pendingMemberPhotoUrl = null;

        function handleMemberPhotoChange(input) {
            if (!input.files || !input.files[0]) return;

            var file = input.files[0];
            var img = document.getElementById('<%= imgMemberPhoto.ClientID %>');
            var hdnMemberId = document.getElementById('<%= hdnMemberId.ClientID %>');
            var memberId = hdnMemberId ? hdnMemberId.value.trim() : '';

            var ext = file.name.split('.').pop().toLowerCase();
            if (['jpg', 'jpeg', 'png', 'gif'].indexOf(ext) === -1) {
                toastr.error('Photo must be a JPG, PNG, or GIF image.');
                input.value = '';
                return;
            }
            if (file.size > 2 * 1024 * 1024) {
                toastr.error('Photo is too large (max 2MB).');
                input.value = '';
                return;
            }

            var oldSrc = img ? img.src : '';

            // Instant preview
            if (pendingMemberPhotoUrl) URL.revokeObjectURL(pendingMemberPhotoUrl);
            var previewUrl = URL.createObjectURL(file);
            if (img) img.src = previewUrl;

            // ---- NEW member: remember the file so we can restore it after async postbacks ----
            if (!memberId) {
                pendingMemberPhoto = file;
                pendingMemberPhotoUrl = previewUrl;
                return;
            }

            // ---- EXISTING member: upload immediately ----
            pendingMemberPhoto = null;

            var formData = new FormData();
            formData.append('type', 'member');
            formData.append('id', memberId);
            formData.append('photo', file);

            fetch('<%= ResolveUrl("~/Admin/FamilyPhotoUpload.ashx") %>', {
                method: 'POST',
                body: formData
            })
                .then(function (r) { return r.json(); })
                .then(function (result) {
                    if (result.success) {
                        if (img) img.src = result.picUrl + '?v=' + Date.now();
                        input.value = '';
                        toastr.success('Photo saved.');
                    } else {
                        if (img) img.src = oldSrc;
                        input.value = '';
                        toastr.error(result.message || 'Failed to save photo.');
                    }
                })
                .catch(function () {
                    if (img) img.src = oldSrc;
                    input.value = '';
                    toastr.error('Failed to save photo.');
                });
        }

        // After every UpdatePanel refresh, put the pending photo back
        window.addEventListener('load', function () {
            Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () {
                if (!pendingMemberPhoto) return;

                var input = document.getElementById('<%= fuPhoto.ClientID %>');
        var img = document.getElementById('<%= imgMemberPhoto.ClientID %>');

        // Restore the file into the freshly rendered input
        if (input && (!input.files || input.files.length === 0)) {
            try {
                var dt = new DataTransfer();
                dt.items.add(pendingMemberPhoto);
                input.files = dt.files;
            } catch (e) { /* very old browser: preview still restored below */ }
        }

        // Restore the preview
        if (img && pendingMemberPhotoUrl) img.src = pendingMemberPhotoUrl;
    });
});
    </script>

</asp:Content>
