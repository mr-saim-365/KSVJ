<%@ Page Title="Register Member" Language="C#" AutoEventWireup="true" CodeFile="RegisterMember.aspx.cs" Inherits="RegisterMember" %>

<!DOCTYPE html>
<html>
<head runat="server">
    <title>Register Member</title>
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <link href="~/lib/bootstrap/bootstrap.min.css" rel="stylesheet" runat="server" />
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/font-awesome/6.4.0/css/all.min.css" />
    <link href="https://fonts.googleapis.com/css2?family=Inter:wght@400;500;600;700&display=swap" rel="stylesheet" />
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/chosen/1.8.7/chosen.min.css" />
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/jqueryui/1.13.3/themes/base/jquery-ui.min.css" />
    <link rel="stylesheet" href="~/lib/sweetalert2/sweetalert2.min.css" runat="server" />
    <link href="~/Css/adminLTE.css" rel="stylesheet" runat="server" />
    <link href="~/Styles/site.css" rel="stylesheet" runat="server" />
    <link href="~/Css/datepicker.css" rel="stylesheet" runat="server" />

    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.css" />



    <script src="https://cdnjs.cloudflare.com/ajax/libs/jquery/3.7.1/jquery.min.js"></script>
    <script src="https://cdnjs.cloudflare.com/ajax/libs/toastr.js/latest/toastr.min.js"></script>
    <script src="lib/bootstrap/bootstrap.bundle.min.js"></script>
    <script src="js/no-autocomplete.js"></script>
    <script src="https://cdnjs.cloudflare.com/ajax/libs/jqueryui/1.13.3/jquery-ui.min.js"></script>
    <script src="lib/sweetalert2/sweetalert2.min.js"></script>
    <script src="https://cdnjs.cloudflare.com/ajax/libs/chosen/1.8.7/chosen.jquery.min.js"></script>
    <script src="<%= ResolveUrl("~/js/input-formatters.js") %>"></script>

    <style>
        body {
            font-family: 'Inter', sans-serif;
            background: #f4f5fb;
        }

        /* ---- step track (matches current MemberManage.aspx exactly) ---- */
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

            .step-track-item.active:not(:last-child)::after,
            .step-track-item.completed:not(:last-child)::after {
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
        }

        .step-track-item.completed .step-circle-btn,
        .step-track-item.active .step-circle-btn {
            background: #4f46e5;
            border-color: #4f46e5;
            color: #fff;
        }

        .step-label-btn {
            font-size: .8rem;
            font-weight: 800;
            color: #9aa1b1;
            text-align: center;
        }

        .step-track-item.active .step-label-btn {
            color: #4f46e5;
        }

        .required-mark {
            color: #d33;
        }


        /* ---- father / husband conditional field patterns ---- */
        .father-field, .husband-field {
            display: flex;
            align-items: center;
        }

        .father-member-content, .father-name-content, .husband-content {
            display: flex;
            align-items: center;
            gap: 12px;
            width: 100%;
        }

        @media (max-width: 767px) {
            .father-member-content, .father-name-content, .husband-content {
                flex-direction: column;
                align-items: flex-start;
                gap: 5px;
            }
        }

        .form-section {
            border: 2px solid #ccc;
            border-radius: .5rem;
            padding: 6px 8px;
        }

        .step-panel {
            display: none;
        }

            .step-panel.visible {
                display: block;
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
</head>
<body>
    <% if (!IsPostBack)
        { %>
    <script>
        sessionStorage.removeItem('registerWizardStep');
    </script>
    <% } %>

    <form id="form1" runat="server" autocomplete="off">
        <asp:ScriptManager ID="ScriptManager1" runat="server" />

        <div class="container py-4">
            <div class="bg-white rounded shadow-sm p-4" style="padding: 8px 16px !important">

                <div class="d-flex justify-content-end">
                    <a href="Login.aspx" class="btn btn-outline-secondary btn-sm">Close</a>
                </div>

                <div class="step-track">
                    <div class="step-track-item active" id="trackItem1">
                        <div class="step-circle-btn">1</div>
                        <div class="step-label-btn">Personal Info</div>
                    </div>
                    <div class="step-track-item" id="trackItem2">
                        <div class="step-circle-btn">2</div>
                        <div class="step-label-btn">Educational Info</div>
                    </div>
                    <div class="step-track-item" id="trackItem3">
                        <div class="step-circle-btn">3</div>
                        <div class="step-label-btn">Professional Info</div>
                    </div>
                    <div class="step-track-item" id="trackItem4" runat="server">
                        <div class="step-circle-btn">4</div>
                        <div class="step-label-btn">Wife Info</div>
                    </div>
                    <div class="step-track-item" id="trackItem5" runat="server">
                        <div class="step-circle-btn">5</div>
                        <div class="step-label-btn">Children Info</div>
                    </div>
                </div>

                <!-- ============ STEP 1: PERSONAL INFO ============ -->

                <div class="step-panel visible" id="stepPanel1">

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
                                onchange="previewPhoto(this)" />
                        </div>


                        <!-- Member Type -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>
                                    Member Type
                               
                                </label>
                            </div>

                            <div class="col-8">
                                <asp:DropDownList
                                    ID="ddlMemberType"
                                    runat="server"
                                    CssClass="form-select chzn-select"
                                    Enabled="false" />

                                <asp:RequiredFieldValidator
                                    runat="server"
                                    ControlToValidate="ddlMemberType"
                                    CssClass="text-danger small"
                                    Display="Dynamic"
                                    ValidationGroup="RegForm"
                                    ErrorMessage="Member Type is required." />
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

                                    <asp:DropDownList
                                        ID="ddlTitle"
                                        runat="server"
                                        CssClass="form-select chzn-select"
                                        data-chosen-width="80px">

                                        <asp:ListItem Text="Mr." Value="Mr." Selected="True" />
                                        <asp:ListItem Text="Ms." Value="Ms." />

                                    </asp:DropDownList>

                                    <asp:TextBox
                                        ID="txtName" Style="border-radius: 5px!important; padding-top: 0px!important; padding-bottom: 0px!important; line-height: 24px"
                                        runat="server"
                                        CssClass="form-control" />

                                </div>

                                <asp:RequiredFieldValidator
                                    runat="server"
                                    ControlToValidate="txtName"
                                    CssClass="text-danger small"
                                    Display="Dynamic"
                                    ValidationGroup="RegForm"
                                    ErrorMessage="Name is required." />
                            </div>
                        </div>


                        <!-- Father / Husband Name -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>
                                    Father / Husband Name
                   
                                    <span class="required-mark">*</span>
                                </label>
                            </div>

                            <div class="col-8">

                                <asp:TextBox
                                    ID="txtFatherName"
                                    runat="server"
                                    CssClass="form-control" />

                                <asp:RequiredFieldValidator
                                    runat="server"
                                    ControlToValidate="txtFatherName"
                                    CssClass="text-danger small"
                                    Display="Dynamic"
                                    ValidationGroup="RegForm"
                                    ErrorMessage="Father/Husband name is required." />

                            </div>
                        </div>


                        <!-- Family Name -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>
                                    Family Name
                   
                                    <span class="required-mark">*</span>
                                </label>
                            </div>

                            <div class="col-8">

                                <asp:DropDownList
                                    ID="ddlFamily"
                                    runat="server"
                                    CssClass="form-select chzn-select" />

                                <asp:RequiredFieldValidator
                                    runat="server"
                                    ControlToValidate="ddlFamily"
                                    CssClass="text-danger small"
                                    Display="Dynamic"
                                    ValidationGroup="RegForm"
                                    InitialValue="0"
                                    ErrorMessage="Family Name is required." />

                            </div>
                        </div>


                        <!-- Email -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>
                                    Email
                   
                                    <span class="required-mark">*</span>
                                </label>
                            </div>

                            <div class="col-8">

                                <asp:TextBox
                                    ID="txtEmailID"
                                    runat="server"
                                    CssClass="form-control w-max-300"
                                    TextMode="Email" />

                                <asp:RequiredFieldValidator
                                    runat="server"
                                    ControlToValidate="txtEmailID"
                                    CssClass="text-danger small"
                                    Display="Dynamic"
                                    ValidationGroup="RegForm"
                                    ErrorMessage="Email ID is required." />

                            </div>
                        </div>

                        <!-- Gender -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>
                                    Gender
                               
                                </label>
                            </div>

                            <div class="col-8">
                                <asp:DropDownList
                                    ID="ddlGender"
                                    runat="server"
                                    CssClass="form-select chzn-select"
                                    Enabled="false">

                                    <asp:ListItem Text="Male" Value="0" />
                                    <asp:ListItem Text="Female" Value="1" />

                                </asp:DropDownList>

                                <asp:RequiredFieldValidator
                                    runat="server"
                                    ControlToValidate="ddlGender"
                                    CssClass="text-danger small"
                                    Display="Dynamic"
                                    ValidationGroup="RegForm"
                                    ErrorMessage="Gender is required." />
                            </div>
                        </div>

                        <!-- CNIC -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>
                                    CNIC No
                   
                                    <span class="required-mark">*</span>
                                </label>
                            </div>

                            <div class="col-8">

                                <asp:TextBox
                                    ID="txtCNICNo"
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
                                    ValidationGroup="RegForm"
                                    ErrorMessage="CNIC No is required." />

                            </div>
                        </div>


                        <!-- Cell -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>
                                    Cell #
                   
                                    <span class="required-mark">*</span>
                                </label>
                            </div>

                            <div class="col-8">

                                <asp:TextBox
                                    ID="txtCellNo"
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
                                    ValidationGroup="RegForm"
                                    ErrorMessage="Cell # is required." />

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

                        <!-- Date of Birth -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>
                                    Date of Birth
                   
                                    <span class="required-mark">*</span>
                                </label>
                            </div>

                            <div class="col-8">

                                <asp:TextBox
                                    ID="txtDOB"
                                    runat="server"
                                    CssClass="form-control calendar w-max-180" />

                                <asp:RequiredFieldValidator
                                    runat="server"
                                    ControlToValidate="txtDOB"
                                    CssClass="text-danger small"
                                    Display="Dynamic"
                                    ValidationGroup="RegForm"
                                    ErrorMessage="Date of birth is required." />

                            </div>
                        </div>


                        <!-- Marital Status -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>
                                    Marital Status
                   
                                    <span class="required-mark">*</span>
                                </label>
                            </div>

                            <div class="col-8">

                                <asp:DropDownList
                                    ID="ddlMaritalStatus"
                                    runat="server"
                                    CssClass="form-select chzn-select"
                                    AutoPostBack="true"
                                    OnSelectedIndexChanged="ddlMaritalStatus_SelectedIndexChanged">

                                    <asp:ListItem Text="Single" Value="0" />
                                    <asp:ListItem Text="Married" Value="1" Selected="True" />

                                </asp:DropDownList>

                                <asp:RequiredFieldValidator
                                    runat="server"
                                    ControlToValidate="ddlMaritalStatus"
                                    CssClass="text-danger small"
                                    Display="Dynamic"
                                    ValidationGroup="RegForm"
                                    ErrorMessage="Marital Status is required." />

                            </div>
                        </div>


                        <!-- Current Country -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>
                                    Current Country
                   
                                    <span class="required-mark">*</span>
                                </label>
                            </div>

                            <div class="col-8">

                                <asp:DropDownList
                                    ID="ddlFromCountry"
                                    runat="server"
                                    CssClass="form-select chzn-select"
                                    AutoPostBack="true"
                                    OnSelectedIndexChanged="ddlFromCountry_SelectedIndexChanged" />

                                <asp:RequiredFieldValidator
                                    runat="server"
                                    ControlToValidate="ddlFromCountry"
                                    CssClass="text-danger small"
                                    Display="Dynamic"
                                    ValidationGroup="RegForm"
                                    ErrorMessage="Country is required." />

                            </div>
                        </div>


                        <!-- Current City -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Current City</label>
                            </div>

                            <div class="col-8">

                                <asp:DropDownList
                                    ID="ddlFromCity"
                                    runat="server"
                                    CssClass="form-select chzn-select" />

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


                        <!-- Reference -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>
                                    Reference
                   
                                    <span class="required-mark">*</span>
                                </label>
                            </div>

                            <div class="col-8">

                                <asp:DropDownList
                                    ID="ddlReference"
                                    runat="server"
                                    CssClass="form-select chzn-select" />

                                <asp:RequiredFieldValidator
                                    runat="server"
                                    ControlToValidate="ddlReference"
                                    CssClass="text-danger small"
                                    Display="Dynamic"
                                    ValidationGroup="RegForm"
                                    InitialValue="0"
                                    ErrorMessage="Reference is required." />

                            </div>
                        </div>


                        <!-- Reference Person Number -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-6">
                                <label>
                                    Reference Person #
                   
                                    <span class="required-mark">*</span>
                                </label>
                            </div>

                            <div class="col-6">

                                <asp:TextBox
                                    ID="txtReferenceNum"
                                    runat="server"
                                    CssClass="form-control w-max-180"
                                    placeholder="####-#######"
                                    MaxLength="12"
                                    onkeypress="return OnlyDigits(event)"
                                    onkeyup="FormatCellNo(this)" />

                                <asp:RequiredFieldValidator
                                    runat="server"
                                    ControlToValidate="txtReferenceNum"
                                    CssClass="text-danger small"
                                    Display="Dynamic"
                                    ValidationGroup="RegForm"
                                    ErrorMessage="Reference No is required." />

                            </div>
                        </div>

                        <!-- Current Address -->
                        <div class="personal-info-field personal-info-field-full row align-items-center g-0">

                            <div class="col-2">
                                <label>Current Address</label>
                            </div>

                            <div class="col-10">

                                <asp:TextBox
                                    ID="txtAddress"
                                    runat="server"
                                    CssClass="form-control w-max-500"
                                    TextMode="MultiLine"
                                    Rows="2" />

                            </div>

                        </div>



                    </div>


                    <!-- Next Button -->
                    <asp:UpdatePanel
                        ID="upNextPersonal"
                        runat="server"
                        UpdateMode="Conditional">

                        <ContentTemplate>

                            <div class="d-flex justify-content-end mt-3">

                                <asp:LinkButton
                                    ID="btnNextPersonal"
                                    runat="server"
                                    CssClass="btn btn-primary"
                                    ValidationGroup="RegForm"
                                    OnClick="btnNextPersonal_Click">

                    Next
                    <i class="fa-solid fa-arrow-right ms-1"></i>

                                </asp:LinkButton>

                            </div>

                        </ContentTemplate>

                        <Triggers>

                            <asp:AsyncPostBackTrigger
                                ControlID="btnNextPersonal"
                                EventName="Click" />

                        </Triggers>

                    </asp:UpdatePanel>

                </div>


                <!-- ============ STEP 2: EDUCATIONAL INFO ============ -->
                <div class="step-panel" id="stepPanel2">

                    <asp:UpdatePanel ID="upEducation" runat="server" UpdateMode="Conditional" ChildrenAsTriggers="true">
                        <ContentTemplate>
                            <asp:Repeater ID="rptEducation" runat="server" OnItemCommand="rptEducation_ItemCommand">
                                <ItemTemplate>
                                    <div class="card form-section mb-2">
                                        <div class="d-flex justify-content-end mb-2">
                                            <asp:LinkButton runat="server" CssClass="btn btn-outline-danger btn-sm" CommandName="DeleteEdu" CommandArgument='<%# Container.ItemIndex %>'
                                                CausesValidation="false">
                                                <i class="fa-solid fa-trash"></i>
                                            </asp:LinkButton>
                                        </div>
                                        <div class="reg-grid">
                                            <div class="reg-field row align-items-center g-0">
                                                <div class="col-4">
                                                    <label>Highest Qualification</label>
                                                </div>
                                                <div class="col-8">
                                                    <div>
                                                        <asp:DropDownList ID="ddlHighestQualification" runat="server" CssClass="form-select chzn-select"
                                                            data-chosen-width="250px" AutoPostBack="true"
                                                            OnSelectedIndexChanged="ddlHighestQualification_SelectedIndexChanged" />
                                                    </div>

                                                    <asp:RequiredFieldValidator runat="server" InitialValue="0" ControlToValidate="ddlHighestQualification"
                                                        CssClass="text-danger small" Display="Dynamic" ValidationGroup="EduForm"
                                                        ErrorMessage="Qualification is required." />

                                                </div>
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
                            <div class="d-flex justify-content-end mb-3">
                                <asp:LinkButton ID="btnAddEducation" runat="server" CssClass="btn btn-outline-primary btn-sm" CausesValidation="false" OnClick="btnAddEducation_Click">
                                    <i class="fa-solid fa-plus"></i> 
                                </asp:LinkButton>
                            </div>
                        </ContentTemplate>
                    </asp:UpdatePanel>

                    <div class="d-flex justify-content-between mt-3">
                        <button type="button" class="btn btn-outline-secondary" onclick="goToStep(1)"><i class="fa-solid fa-arrow-left me-1"></i>Previous</button>
                        <button type="button" class="btn btn-primary" onclick="tryGoToStep(3, 'EduForm')">Next <i class="fa-solid fa-arrow-right ms-1"></i></button>
                    </div>
                </div>

                <!-- ============ STEP 3: PROFESSIONAL INFO ============ -->
                <div class="step-panel" id="stepPanel3">

                    <asp:UpdatePanel ID="upProfessional" runat="server" UpdateMode="Conditional">
                        <ContentTemplate>
                            <asp:Repeater ID="rptProfessional" runat="server" OnItemCommand="rptProfessional_ItemCommand">
                                <ItemTemplate>
                                    <div class="card form-section mb-2">
                                        <div class="d-flex justify-content-end mb-2">
                                            <asp:LinkButton runat="server" CssClass="btn btn-outline-danger btn-sm" CommandName="DeletePro" CausesValidation="false" CommandArgument='<%# Container.ItemIndex %>'>
                                                <i class="fa-solid fa-trash"></i>
                                            </asp:LinkButton>
                                        </div>
                                        <div class="reg-grid">
                                            <div class="reg-field row align-items-center g-0">
                                                <div class="col-4">
                                                    <label>Profession</label>
                                                </div>
                                                <div class="col-8">
                                                    <div>
                                                        <asp:DropDownList ID="ddlProfession" runat="server"
                                                            CssClass="form-select chzn-select" data-chosen-width="180px" SelectedValue='<%# Eval("Profession") %>'>
                                                            <asp:ListItem Text="Select" Value="" />
                                                            <asp:ListItem Text="Salaried Person" Value="Salaried Person" />
                                                            <asp:ListItem Text="Business Owner" Value="Business Owner" />
                                                            <asp:ListItem Text="Self-Employed" Value="Self-Employed" />
                                                            <asp:ListItem Text="House-Wife" Value="House-Wife" />
                                                            <asp:ListItem Text="Student" Value="Student" />
                                                        </asp:DropDownList>
                                                    </div>


                                                    <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlProfession"
                                                        CssClass="text-danger small" Display="Dynamic" ValidationGroup="ProForm"
                                                        ErrorMessage="Profession is required." />
                                                </div>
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
                                                    <label>Professional Experience</label>
                                                </div>
                                                <div class="col-8">
                                                    <asp:DropDownList ID="ddlProfessionalExp" runat="server" CssClass="form-select chzn-select" data-chosen-width="180px"
                                                        SelectedValue='<%# Eval("ProfessionalExperience") %>'>
                                                        <asp:ListItem Text="Select" Value="" />
                                                        <asp:ListItem Text="1-2 Years" Value="1-2 Years" />
                                                        <asp:ListItem Text="3-5 Years" Value="3-5 Years" />
                                                        <asp:ListItem Text="More than 5 Years" Value="More than 5 Years" />
                                                    </asp:DropDownList>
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
                                                    <label>Employee Status</label>
                                                </div>
                                                <div class="col-8">
                                                    <div>
                                                        <asp:DropDownList ID="ddlEmployeeStatus" runat="server"
                                                            CssClass="form-select chzn-select" data-chosen-width="180px" SelectedValue='<%# Eval("EmployeeStatus") %>'>
                                                            <asp:ListItem Text="Select" Value="" />
                                                            <asp:ListItem Text="Employed" Value="1" />
                                                            <asp:ListItem Text="Unemployed" Value="0" />
                                                        </asp:DropDownList>
                                                    </div>



                                                    <asp:RequiredFieldValidator runat="server" ControlToValidate="ddlEmployeeStatus"
                                                        CssClass="text-danger small" Display="Dynamic" ValidationGroup="ProForm"
                                                        ErrorMessage="Employee Status is required." />
                                                </div>
                                            </div>
                                        </div>
                                    </div>
                                </ItemTemplate>
                            </asp:Repeater>
                            <div class="d-flex justify-content-end mb-3">
                                <asp:LinkButton ID="btnAddProfessional" runat="server" CssClass="btn btn-outline-primary btn-sm" CausesValidation="false" OnClick="btnAddProfessional_Click">
                                    <i class="fa-solid fa-plus"></i> 
                                </asp:LinkButton>
                            </div>
                        </ContentTemplate>
                    </asp:UpdatePanel>

                    <div class="d-flex justify-content-between mt-3" id="ProDiv" runat="server">
                        <button type="button" class="btn btn-outline-secondary" onclick="goToStep(2)"><i class="fa-solid fa-arrow-left me-1"></i>Previous</button>
                        <button type="button" class="btn btn-primary" onclick="tryGoToStep(4, 'ProForm')">Next <i class="fa-solid fa-arrow-right ms-1"></i></button>
                    </div>

                    <div class="d-flex justify-content-between mt-3" id="submission" runat="server" visible="false">
                        <button type="button" class="btn btn-outline-secondary" onclick="goToStep(2)"><i class="fa-solid fa-arrow-left me-1"></i>Previous</button>
                        <asp:LinkButton ID="btnSubmit3Steps" runat="server" CssClass="btn btn-success" OnClick="btnSubmit3Steps_Click" ValidationGroup="ProForm">
                            <i class="fa-solid fa-check"></i> Submit Registration
                        </asp:LinkButton>
                    </div>
                </div>

                <!-- ============ STEP 4: WIFE INFO ============ -->
                <div class="step-panel" id="stepPanel4">
                    <asp:UpdatePanel ID="upWife" runat="server" UpdateMode="Conditional">
                        <ContentTemplate>
                            <asp:Repeater ID="rptWife" runat="server" OnItemCommand="rptWife_ItemCommand">
                                <ItemTemplate>
                                    <div class="card form-section mb-2">
                                        <div class="d-flex justify-content-end mb-2">
                                            <asp:LinkButton runat="server" CssClass="btn btn-outline-danger btn-sm" CommandName="DeleteWife" CausesValidation="false" CommandArgument='<%# Container.ItemIndex %>'>
                                                <i class="fa-solid fa-trash"></i>
                                            </asp:LinkButton>
                                        </div>
                                        <div class="reg-grid">
                                            <div class="reg-field row align-items-center g-0">
                                                <div class="col-4">
                                                    <label>Wife Name <span class="required-mark">*</span></label>
                                                </div>
                                                <div class="col-8">
                                                    <asp:TextBox ID="txtWifeName" runat="server" CssClass="form-control w-max-250" Text='<%# Eval("WifeName") %>' />
                                                    <asp:RequiredFieldValidator runat="server"
                                                        ControlToValidate="txtWifeName"
                                                        CssClass="text-danger small"
                                                        Display="Dynamic"
                                                        ValidationGroup="WifeForm"
                                                        ErrorMessage="Wife name is required." />
                                                </div>
                                            </div>
                                            <div class="reg-field row align-items-center g-0">
                                                <div class="col-4">
                                                    <label>Family Name <span class="required-mark">*</span></label>
                                                </div>
                                                <div class="col-8">
                                                    <div>
                                                        <asp:DropDownList ID="ddlWifeFamily" runat="server" CssClass="form-select chzn-select" data-chosen-width="250px" />
                                                    </div>

                                                    <asp:RequiredFieldValidator runat="server"
                                                        ControlToValidate="ddlWifeFamily"
                                                        CssClass="text-danger small"
                                                        Display="Dynamic"
                                                        ValidationGroup="WifeForm"
                                                        InitialValue="0"
                                                        ErrorMessage="Family name is required." />
                                                </div>
                                            </div>

                                            <div class="reg-field d-flex align-items-center">
                                                <div class="form-check mb-0">
                                                    <asp:CheckBox ID="chkFatherIsMember" runat="server" CssClass="form-check-input"
                                                        AutoPostBack="true" OnCheckedChanged="chkWifeFatherIsMember_CheckedChanged" />
                                                    <label class="form-check-label ms-1">Father is a member too?</label>
                                                </div>
                                            </div>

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

                                                        <asp:TextBox ID="txtWifeFatherName" runat="server" Text='<%# Eval("WifeFatherName") %>'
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


                                            <div class="reg-field row align-items-center g-0">
                                                <div class="col-4">
                                                    <label>Date of Birth</label>
                                                </div>
                                                <div class="col-8">
                                                    <asp:TextBox ID="txtWifeDOB" runat="server" CssClass="form-control calendar w-max-180" Text='<%# Eval("DOB") %>' />
                                                </div>
                                            </div>
                                            <div class="reg-field row align-items-center g-0">
                                                <div class="col-4">
                                                    <label>CNIC No</label>
                                                </div>
                                                <div class="col-8">
                                                    <asp:TextBox ID="txtWifeCNIC" runat="server" CssClass="form-control w-max-180" Text='<%# Eval("CNICNo") %>'
                                                        placeholder="00000-0000000-0" MaxLength="15" onkeypress="return OnlyDigits(event)" onkeyup="FormatCNIC(this)" />
                                                </div>
                                            </div>
                                            <div class="reg-field row align-items-center g-0">
                                                <div class="col-4">
                                                    <label>Cell #</label>
                                                </div>
                                                <div class="col-8">
                                                    <asp:TextBox ID="txtWifeCell" runat="server" CssClass="form-control w-max-180" Text='<%# Eval("CellNo") %>'
                                                        placeholder="####-#######" MaxLength="12" onkeypress="return OnlyDigits(event)" onkeyup="FormatCellNo(this)" />
                                                </div>
                                            </div>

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
                                                    <label>Marriage Date</label>
                                                </div>
                                                <div class="col-8">
                                                    <asp:TextBox ID="txtMarriageDate" runat="server" CssClass="form-control calendar w-max-180" Text='<%# Eval("MarriageDt") %>' />
                                                </div>
                                            </div>
                                            <div class="reg-field row align-items-center g-0">
                                                <div class="col-4">
                                                    <label>Blood Group</label>
                                                </div>
                                                <div class="col-8">

                                                    <asp:DropDownList ID="ddlWifeBloodGroup" runat="server" CssClass="form-select chzn-select" data-chosen-width="180px" />

                                                </div>
                                            </div>
                                            <div class="reg-field row align-items-center g-0"></div>
                                        </div>
                                    </div>
                                </ItemTemplate>
                            </asp:Repeater>
                            <div class="d-flex justify-content-end mb-3">
                                <asp:LinkButton ID="btnAddWife" runat="server" CssClass="btn btn-outline-primary btn-sm" CausesValidation="false" OnClick="btnAddWife_Click">
                                    <i class="fa-solid fa-plus"></i> 
                                </asp:LinkButton>
                            </div>
                        </ContentTemplate>
                    </asp:UpdatePanel>

                    <div class="d-flex justify-content-between mt-3">
                        <button type="button" class="btn btn-outline-secondary" onclick="goToStep(3)"><i class="fa-solid fa-arrow-left me-1"></i>Previous</button>
                        <button type="button" class="btn btn-primary" onclick="tryGoToStep(5, 'WifeForm')">Next <i class="fa-solid fa-arrow-right ms-1"></i></button>
                    </div>
                </div>

                <!-- ============ STEP 5: CHILDREN INFO ============ -->
                <div class="step-panel" id="stepPanel5">

                    <asp:UpdatePanel ID="upChild" runat="server" UpdateMode="Conditional">
                        <ContentTemplate>
                            <asp:Repeater ID="rptChild" runat="server" OnItemCommand="rptChild_ItemCommand">
                                <ItemTemplate>
                                    <div class="card form-section mb-2">
                                        <div class="d-flex justify-content-end mb-2">
                                            <asp:LinkButton runat="server" CssClass="btn btn-outline-danger btn-sm" CommandName="DeleteChild" CausesValidation="false" CommandArgument='<%# Container.ItemIndex %>'>
                                                <i class="fa-solid fa-trash"></i>
                                            </asp:LinkButton>
                                        </div>
                                        <div class="reg-grid">
                                            <div class="reg-field row align-items-center g-0">
                                                <div class="col-4">
                                                    <label>Child Name</label>
                                                </div>
                                                <div class="col-8">
                                                    <asp:TextBox ID="txtChildName" runat="server" CssClass="form-control w-max-250" Text='<%# Eval("ChildName") %>' />
                                                    <asp:RequiredFieldValidator runat="server"
                                                        ControlToValidate="txtChildName"
                                                        CssClass="text-danger small"
                                                        Display="Dynamic"
                                                        ValidationGroup="ChildForm"
                                                        ErrorMessage="Child name is required." />
                                                </div>
                                            </div>
                                            <div class="reg-field row align-items-center g-0">
                                                <div class="col-4">
                                                    <label>Gender <span class="required-mark">*</span></label>
                                                </div>
                                                <div class="col-8">

                                                    <div>
                                                        <asp:DropDownList ID="ddlChildGender" runat="server" CssClass="form-select chzn-select" data-chosen-width="180px">
                                                            <asp:ListItem Text="Male" Value="0" />
                                                            <asp:ListItem Text="Female" Value="1" />
                                                        </asp:DropDownList>
                                                    </div>

                                                    <asp:RequiredFieldValidator runat="server"
                                                        ControlToValidate="ddlChildGender"
                                                        CssClass="text-danger small"
                                                        Display="Dynamic"
                                                        ValidationGroup="ChildForm"
                                                        ErrorMessage="Gender is required." />
                                                </div>
                                            </div>

                                            <div class="reg-field row align-items-center g-0">
                                                <div class="col-4">
                                                    <label>B-Form #</label>
                                                </div>
                                                <div class="col-8">
                                                    <asp:TextBox ID="txtChildBFormNo" runat="server" CssClass="form-control w-max-180" Text='<%# Eval("BFormNo") %>'
                                                        placeholder="00000-0000000-0" MaxLength="15" onkeypress="return OnlyDigits(event)" onkeyup="FormatCNIC(this)" />
                                                </div>
                                            </div>

                                            <div class="reg-field row align-items-center g-0">
                                                <div class="col-4">
                                                    <label>Date of Birth <span class="required-mark">*</span></label>
                                                </div>
                                                <div class="col-8">
                                                    <asp:TextBox ID="txtChildDOB" runat="server" CssClass="form-control calendar w-max-180" Text='<%# Eval("DOB") %>' />

                                                    <asp:RequiredFieldValidator runat="server"
                                                        ControlToValidate="txtChildDOB"
                                                        CssClass="text-danger small"
                                                        Display="Dynamic"
                                                        ValidationGroup="ChildForm"
                                                        ErrorMessage="DOB  is required." />
                                                </div>
                                            </div>

                                            <div class="reg-field row align-items-center g-0">
                                                <div class="col-4">
                                                    <label>Blood Group</label>
                                                </div>
                                                <div class="col-8">
                                                    <div>
                                                        <asp:DropDownList ID="ddlChildBloodGroup" runat="server" CssClass="form-select chzn-select" data-chosen-width="180px" />
                                                    </div>

                                                    <asp:RequiredFieldValidator runat="server"
                                                        ControlToValidate="ddlChildBloodGroup"
                                                        CssClass="text-danger small"
                                                        Display="Dynamic"
                                                        ValidationGroup="ChildForm"
                                                        ErrorMessage="Blood Group  is required." />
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


                                            <div class="reg-field row align-items-center g-0"></div>

                                        </div>
                                    </div>
                                </ItemTemplate>
                            </asp:Repeater>
                            <div class="d-flex justify-content-end mb-3">
                                <asp:LinkButton ID="btnAddChild" runat="server" CssClass="btn btn-outline-primary btn-sm" CausesValidation="false" OnClick="btnAddChild_Click">
                                    <i class="fa-solid fa-plus"></i> 
                                </asp:LinkButton>
                            </div>
                        </ContentTemplate>
                    </asp:UpdatePanel>

                    <div class="d-flex justify-content-between mt-3">
                        <button type="button" class="btn btn-outline-secondary" onclick="goToStep(4)"><i class="fa-solid fa-arrow-left me-1"></i>Previous</button>
                        <asp:LinkButton ID="btnSubmit" runat="server" CssClass="btn btn-success" OnClick="btnSubmit_Click" ValidationGroup="ChildForm">
                            <i class="fa-solid fa-check me-1"></i> Submit Registration
                        </asp:LinkButton>
                    </div>
                </div>

            </div>
        </div>
    </form>





    <script>
        function initChosen($scope) {
            var isMobile = window.innerWidth < 768;

            $scope.find('.chzn-select').each(function () {
                var $el = $(this);
                var w = isMobile ? '100%' : ($el.data('chosen-width') || '100%');
                if ($el.data('chosen')) $el.chosen('destroy');
                $el.chosen({ width: w });
            });
            $scope.find('.chzn-select-deselect').each(function () {
                var $el = $(this);
                var w = isMobile ? '100%' : ($el.data('chosen-width') || '100%');
                if ($el.data('chosen')) $el.chosen('destroy');
                $el.chosen({ width: w, allow_single_deselect: true });
            });
        }


        $(function () {
            initChosen($(document));

            var prm = Sys.WebForms.PageRequestManager.getInstance();
            prm.add_endRequest(function () {
                initChosen($(document));
            });
        });
    </script>

    <script>

        function ShowConfirm(btn, title, message, icon, confirmText, confirmColor) {

            Swal.fire({
                title: title,
                text: message,
                icon: icon,
                showCancelButton: true,
                confirmButtonText: confirmText,
                cancelButtonText: 'Cancel',
                confirmButtonColor: confirmColor,
                reverseButtons: true
            }).then(function (result) {

                if (result.isConfirmed) {

                    // Prevent infinite loop
                    btn.onclick = null;

                    // Trigger the original ASP.NET click
                    btn.click();
                }

            });

            return false;
        }
    </script>

    <script type="text/javascript">
        $(function () {
            $(".calendar").datepicker({
                showWeek: true,
                firstDay: 1,
                changeMonth: true,
                changeYear: true,
                dateFormat: "dd-mm-yy",
                showOtherMonths: true,
                selectOtherMonths: true,
                changeMonth: true,
                changeYear: true,
                yearRange: "1900:c"
            });

            var prmcalendar = Sys.WebForms.PageRequestManager.getInstance();

            prmcalendar.add_endRequest(function () {
                $(".calendar").datepicker({
                    showWeek: true,
                    firstDay: 1,
                    changeMonth: true,
                    changeYear: true,
                    dateFormat: "dd-mm-yy",
                    showOtherMonths: true,
                    selectOtherMonths: true,
                    changeMonth: true,
                    changeYear: true,
                    yearRange: "1900:c"
                });
            });

        });


    </script>


    <script>


        // Client-side preview only, matching every other field on this page -
        // no postback, nothing saved anywhere yet. The actual file only gets
        // uploaded to the server when Submit runs.
        function previewPhoto(input) {
            if (input.files && input.files[0]) {
                var reader = new FileReader();
                reader.onload = function (e) {
                    document.getElementById('<%= imgMemberPhoto.ClientID %>').src = e.target.result;
                    toastr.success('Image uploaded successfully');
                };
                reader.readAsDataURL(input.files[0]);
            }
        }


        // Disables validators inside blank/untouched repeater rows before checking a
        // group, so an unused optional row never blocks Next - re-enables them if the
        // row has since been filled in, since a prior blank check shouldn't stick
        // permanently once the person actually starts using that row.



        function updateRowValidatorsForStep(cardSelector, blankFieldIdSuffixes, validationGroup) {
            document.querySelectorAll(cardSelector).forEach(function (card) {
                var isBlank = blankFieldIdSuffixes.every(function (suffix) {
                    var el = card.querySelector('[id$="' + suffix + '"]');
                    return !el || el.value.trim() === '';
                });
                var validators = card.querySelectorAll('[validationgroup="' + validationGroup + '"]');
                validators.forEach(function (v) {
                    if (typeof ValidatorEnable === 'function') {
                        ValidatorEnable(v, !isBlank);
                    }
                });
            });
        }

        function tryGoToStep(step, validationGroup) {

            if (validationGroup === 'EduForm') {
                updateRowValidatorsForStep(
                    '#stepPanel2 .form-section',
                    ['ddlHighestQualification'],
                    'EduForm'
                );
            }
            else if (validationGroup === 'ProForm') {
                updateRowValidatorsForStep(
                    '#stepPanel3 .form-section',
                    ['txtCompanyName', 'txtCurrentPosition', 'ddlProfession', 'ddlEmployeeStatus'],
                    'ProForm'
                );
            }
            else if (validationGroup === 'WifeForm') {
                updateRowValidatorsForStep(
                    '#stepPanel4 .form-section',
                    ['txtWifeName'],
                    'WifeForm'
                );
            }
            else if (validationGroup === 'ChildForm') {
                updateRowValidatorsForStep(
                    '#stepPanel5 .form-section',
                    ['txtChildName'],
                    'ChildForm'
                );
            }

            if (validationGroup && typeof Page_ClientValidate === 'function') {

                if (!Page_ClientValidate(validationGroup)) {

                    // IMPORTANT:
                    // Page_ClientValidate() sets Page_BlockSubmit = true
                    // when validation fails. Reset it so that other
                    // LinkButtons can still post back normally.
                    Page_BlockSubmit = false;

                    return;
                }
            }

            goToStep(step);
        }

        function goToStep(step) {
            document.querySelectorAll('.step-panel').forEach(function (p) { p.classList.remove('visible'); });
            document.getElementById('stepPanel' + step).classList.add('visible');

            document.querySelectorAll('.step-track-item').forEach(function (item, idx) {
                item.classList.remove('active', 'completed');
                var itemStep = idx + 1;
                if (itemStep < step) item.classList.add('completed');
                else if (itemStep === step) item.classList.add('active');
            });

            sessionStorage.setItem('registerWizardStep', step);
            window.scrollTo(0, 0);
        }

        $(function () {
            initChosen($(document));
            var prm = Sys.WebForms.PageRequestManager.getInstance();
            prm.add_endRequest(function () { initChosen($(document)); });

            var savedStep = sessionStorage.getItem('registerWizardStep');
            if (savedStep) goToStep(parseInt(savedStep, 10));
        });
    </script>
</body>
</html>
