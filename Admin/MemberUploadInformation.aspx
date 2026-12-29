<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberUploadInformation.aspx.cs" Inherits="Admin_MemberUploadInformation" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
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

        .step-track-item.active .step-circle-btn {
            background: #4f46e5;
            border-color: #4f46e5;
            color: #fff;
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

        .form-control[disabled], .form-select[disabled] {
            background: #f4f5fb;
            opacity: 1;
        }

        .table-empty-msg {
            padding: 1rem;
            text-align: center;
            color: #6c757d;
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
    <div class="container-fluid py-2">

        <div class="d-flex justify-content-between align-items-center mb-3">
            <h4 class="mb-0">Upload Information</h4>
            <div class="d-flex gap-2">
                <asp:LinkButton ID="btnDownloadMemberPdf" runat="server" CssClass="btn btn-outline-danger" OnClick="btnDownloadMemberPdf_Click" CausesValidation="false">
    <i class="fa-solid fa-file-pdf"></i>
                </asp:LinkButton>

                <asp:LinkButton ID="btnUpload" runat="server" CssClass="btn btn-success" OnClick="btnUpload_Click" CausesValidation="false" ToolTip="Upload">
                    <i class="fa-solid fa-upload"></i>
                </asp:LinkButton>

            </div>
        </div>

        <asp:UpdatePanel ID="upWizard" runat="server">
            <ContentTemplate>

                <asp:HiddenField ID="hdnCurrentStep" runat="server" Value="1" />

                <div class="step-track">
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

                        <div class="personal-info-field personal-info-photo">
                            <asp:Image ID="imgMemberPhoto"
                                runat="server"
                                ImageUrl="~/Images/avatar.jpg" />
                        </div>

                        <div class="personal-info-field personal-info-empty"></div>


                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Member Type</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtMemberType"
                                    runat="server"
                                    CssClass="form-control w-max-180"
                                    Enabled="false" />
                            </div>
                        </div>


                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Name</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtName"
                                    runat="server"
                                    CssClass="form-control w-max-350"
                                    Enabled="false" />
                            </div>
                        </div>


                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Father/Husband Name</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtFatherName"
                                    runat="server"
                                    CssClass="form-control w-max-350"
                                    Enabled="false" />
                            </div>
                        </div>


                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Family Name</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtFamilyName"
                                    runat="server"
                                    CssClass="form-control w-max-350"
                                    Enabled="false" />
                            </div>
                        </div>


                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>DOB</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtDOB"
                                    runat="server"
                                    CssClass="form-control w-max-180"
                                    Enabled="false" />
                            </div>
                        </div>


                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Gender</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtGender"
                                    runat="server"
                                    CssClass="form-control w-max-180"
                                    Enabled="false" />
                            </div>
                        </div>


                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>CNIC NO</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtCNICNo"
                                    runat="server"
                                    CssClass="form-control w-max-180"
                                    Enabled="false" />
                            </div>
                        </div>


                        <!-- Cell -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Cell #</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtCellNo"
                                    runat="server"
                                    CssClass="form-control w-max-250"
                                    Enabled="false" />
                            </div>
                        </div>


                        <!-- Email -->
                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>E-mail ID</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtEmailID"
                                    runat="server"
                                    CssClass="form-control w-max-250"
                                    Enabled="false" />
                            </div>
                        </div>


                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Marital Status</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtMaritalStatus"
                                    runat="server"
                                    CssClass="form-control w-max-180"
                                    Enabled="false" />
                            </div>
                        </div>


                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Current Country</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtFromCountry"
                                    runat="server"
                                    CssClass="form-control w-max-180"
                                    Enabled="false" />
                            </div>
                        </div>


                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Current City</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtFromCity"
                                    runat="server"
                                    CssClass="form-control w-max-180"
                                    Enabled="false" />
                            </div>
                        </div>

                        <div class="personal-info-field row align-items-center g-0">
                            <div class="col-4">
                                <label>Blood Group</label>
                            </div>
                            <div class="col-8">
                                <asp:TextBox ID="txtBloodGroup"
                                    runat="server"
                                    CssClass="form-control w-max-180"
                                    Enabled="false" />
                            </div>
                        </div>


                        <div class="personal-info-field personal-info-field-full row align-items-center g-0">
                            <div class="col-2">
                                <label>Current Address</label>
                            </div>
                            <div class="col-10">
                                <asp:TextBox ID="txtAddress"
                                    runat="server"
                                    CssClass="form-control"
                                    TextMode="MultiLine"
                                    Rows="2"
                                    Enabled="false" />
                            </div>
                        </div>

                    </div>

                    <div class="d-flex justify-content-between mt-3">
                        <asp:LinkButton ID="btnBackToList" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnBackToList_Click" CausesValidation="false">
                        <i class="fa-solid fa-arrow-left me-1"></i> Back
                        </asp:LinkButton>

                        <asp:LinkButton ID="btnStep1Next"
                            runat="server"
                            CssClass="btn btn-primary"
                            OnClick="btnStep1Next_Click"
                            CausesValidation="false">
            Next <i class="fa-solid fa-arrow-right ms-1"></i>
                        </asp:LinkButton>
                    </div>

                </asp:Panel>

                <!-- ============ STEP 2: EDUCATIONAL INFO ============ -->

                <asp:Panel ID="pnlStep2" runat="server" Visible="false">

                    <asp:Repeater ID="rptEducation" runat="server">

                        <ItemTemplate>

                            <div class="card form-section mb-2">

                                <div class="reg-grid">

                                    <!-- ID -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>ID</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:TextBox ID="txtEduId"
                                                runat="server"
                                                CssClass="form-control"
                                                Text='<%# Eval("MemberEduID") %>'
                                                Enabled="false"
                                                Width="80px" />
                                        </div>
                                    </div>


                                    <!-- Highest Qualification -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Highest Qualification</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:TextBox ID="txtHighestQualification"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("HighestQualification") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>


                                    <!-- Area Of Specialization -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Area Of Specialization</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:TextBox ID="txtAreaOfSpecialization"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("AreaOfSpecialization") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>


                                    <!-- Institute -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Institute</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:TextBox ID="txtInstitute"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("Institute") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>


                                    <!-- Degree Title -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Degree Title</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:TextBox ID="txtDegreeTitle"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("DegreeTitle") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>


                                    <!-- Completion Year -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Completion Year</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:TextBox ID="txtCompletionYear"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("DegreeCompleteInYear") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>


                                    <!-- Description -->
                                    <div class="reg-field row align-items-center g-0"
                                        style="grid-column: 1 / -1;">

                                        <div class="col-2">
                                            <label>Description / Notes</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:TextBox ID="txtEduDescription"
                                                runat="server"
                                                CssClass="form-control w-max-500"
                                                TextMode="MultiLine"
                                                Rows="2"
                                                Text='<%# Eval("Description") %>'
                                                Enabled="false" />
                                        </div>

                                    </div>

                                </div>

                            </div>

                        </ItemTemplate>

                    </asp:Repeater>


                    <div class="d-flex justify-content-between mt-3">

                        <asp:LinkButton ID="btnStep2Back"
                            runat="server"
                            CssClass="btn btn-outline-secondary"
                            OnClick="btnStep2Back_Click"
                            CausesValidation="false">

            <i class="fa-solid fa-arrow-left me-1"></i> Back

                        </asp:LinkButton>


                        <asp:LinkButton ID="btnStep2Next"
                            runat="server"
                            CssClass="btn btn-primary"
                            OnClick="btnStep2Next_Click"
                            CausesValidation="false">

            Next <i class="fa-solid fa-arrow-right ms-1"></i>

                        </asp:LinkButton>

                    </div>

                </asp:Panel>

                <!-- ============ STEP 3: PROFESSIONAL INFO ============ -->
                <asp:Panel ID="pnlStep3" runat="server" Visible="false">
                    <asp:Repeater ID="rptProfessional" runat="server">

                        <ItemTemplate>

                            <div class="card form-section mb-2">

                                <div class="reg-grid">

                                    <!-- ID -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>ID</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:TextBox ID="txtProId"
                                                runat="server"
                                                CssClass="form-control"
                                                Text='<%# Eval("MemberProID") %>'
                                                Enabled="false"
                                                Width="80px" />
                                        </div>
                                    </div>


                                    <!-- Profession -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Profession</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:TextBox ID="txtProfession"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("CurrentProfession") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>


                                    <!-- Company Name -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Company Name</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:TextBox ID="txtCompanyName"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("CompanyName") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>


                                    <!-- Current Position -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Current Position</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:TextBox ID="txtCurrentPosition"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("CurrentPosition") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>


                                    <!-- Professional Experience -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Professional Experience</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:TextBox ID="txtProfessionalExp"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("ProfessionalExperience") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>


                                    <!-- Employee Status -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Employee Status</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:TextBox ID="txtEmployeeStatus"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("EmployeeUnEmployeed") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>

                                </div>

                            </div>

                        </ItemTemplate>

                    </asp:Repeater>
                    <div class="d-flex justify-content-between mt-3">
                        <asp:LinkButton ID="btnStep3Back" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnStep3Back_Click" CausesValidation="false">
        <i class="fa-solid fa-arrow-left me-1"></i> Back
                        </asp:LinkButton>
                        <asp:LinkButton ID="btnStep3Next" runat="server" CssClass="btn btn-primary" OnClick="btnStep3Next_Click" CausesValidation="false">
        Next <i class="fa-solid fa-arrow-right ms-1"></i>
                        </asp:LinkButton>
                    </div>
                </asp:Panel>

                <!-- ============ STEP 4: WIFE INFO ============ -->
                <asp:Panel ID="pnlStep4" runat="server" Visible="false">
                    <asp:Repeater ID="rptWife" runat="server"
                        OnItemDataBound="rptWife_ItemDataBound">

                        <ItemTemplate>

                            <div class="card form-section mb-2">

                                <div class="reg-grid">

                                    <!-- Photo -->
                                    <div class="reg-field align-items-center g-0 wife-info-photo">
                                        <div class="photo-upload-wrap">
                                            <asp:Image ID="imgWifePhoto"
                                                runat="server"
                                                ImageUrl='<%# GetFamilyPhotoUrl(Container.DataItem) %>'
                                                CssClass="child-photo-preview" />
                                        </div>
                                    </div>

                                    <!-- ID -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>ID</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:TextBox ID="txtWifeIdDisplay"
                                                runat="server"
                                                CssClass="form-control"
                                                Text='<%# Eval("MemberWifeID") %>'
                                                Enabled="false"
                                                Width="80px" />
                                        </div>
                                    </div>


                                    <!-- Wife Name -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Wife Name</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:TextBox ID="txtWifeName"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("WifeName") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>



                                    <!-- Family -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Family</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtWifeFamily"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("MemberFamilyName") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>



                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Father is a member?</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:CheckBox ID="chkFatherIsMember" Style="border: none!important"
                                                runat="server"
                                                CssClass="form-check-input"
                                                Enabled="false"
                                                Checked='<%# Eval("IsFatherMember").ToString() == "1" %>' />
                                        </div>
                                    </div>



                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Father</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:TextBox ID="txtWifeFather"
                                                runat="server"
                                                CssClass="form-control w-max-350"
                                                Text='<%# Eval("FatherName") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>


                                    <!-- Marital Status -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Marital Status</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtWifeMaritalStatus"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("MaritalStatus1") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>


                                    <!-- Date of Birth -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Date of Birth</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:TextBox ID="txtWifeDOB"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# ToHtmlDateValue(Eval("DOB").ToString()) %>'
                                                Enabled="false" />
                                        </div>
                                    </div>


                                    <!-- CNIC -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>CNIC No</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:TextBox ID="txtWifeCNIC"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("CNICNo") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>


                                    <!-- Cell -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Cell #</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:TextBox ID="txtWifeCell"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("CellNo") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>


                                    <!-- Email -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Email</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:TextBox ID="txtWifeEmail"
                                                runat="server"
                                                CssClass="form-control w-max-250"
                                                TextMode="Email"
                                                Text='<%# Eval("EmailID") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>



                                    <!-- Blood Group -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Blood Group</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtWifeBloodGroup"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("BloodGroup") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>

                                    <!-- Marriage Date -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Marriage Date</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:TextBox ID="txtMarriageDate"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# ToHtmlDateValue(Eval("MarriageDt").ToString()) %>'
                                                Enabled="false" />
                                        </div>
                                    </div>

                                </div>

                            </div>

                        </ItemTemplate>

                    </asp:Repeater>
                    <div class="d-flex justify-content-between mt-3">
                        <asp:LinkButton ID="btnStep4Back" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnStep4Back_Click" CausesValidation="false">
        <i class="fa-solid fa-arrow-left me-1"></i> Back
                        </asp:LinkButton>
                        <asp:LinkButton ID="btnStep4Next" runat="server" CssClass="btn btn-primary" OnClick="btnStep4Next_Click" CausesValidation="false">
        Next <i class="fa-solid fa-arrow-right ms-1"></i>
                        </asp:LinkButton>
                    </div>
                </asp:Panel>

                <!-- ============ STEP 5: CHILDREN INFO ============ -->
                <asp:Panel ID="pnlStep5" runat="server" Visible="false">

                    <asp:Repeater ID="rptChild" runat="server">

                        <ItemTemplate>

                            <div class="card form-section mb-2">

                                <div class="reg-grid">

                                    <!-- Photo -->
                                    <div class="reg-field align-items-center g-0 wife-info-photo">
                                        <div class="photo-upload-wrap">
                                            <asp:Image ID="imgChildPhoto"
                                                runat="server"
                                                ImageUrl='<%# GetFamilyPhotoUrl(Container.DataItem) %>'
                                                CssClass="child-photo-preview" />
                                        </div>
                                    </div>

                                    <!-- ID -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>ID</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtChildIdDisplay"
                                                runat="server"
                                                CssClass="form-control w-max-90"
                                                Text='<%# Eval("MemberChildID") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>

                                    <!-- Membership ID -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Membership ID</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtChildMembershipNo"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("ChildMemberShipNo1") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>

                                    <!-- Child Name -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Child Name</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtChildName"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("ChildName") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>

                                    <!-- Gender -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Gender</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtChildGender"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("Genders") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>

                                    <!-- Date of Birth -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Date of Birth</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtChildDOB"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# ToHtmlDateValue(Eval("DOB").ToString()) %>'
                                                Enabled="false" />
                                        </div>
                                    </div>

                                    <!-- B-Form -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>B-Form #</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtBFormNo"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("BFormNo") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>

                                    <!-- Blood Group -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Blood Group</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtChildBloodGroup"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("BloodGroup") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>

                                    <!-- Marital Status -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Marital Status</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtChildMaritalStatus"
                                                runat="server"
                                                CssClass="form-control w-max-180"
                                                Text='<%# Eval("MaritalStatus1") %>'
                                                Enabled="false" />
                                        </div>
                                    </div>

                                    <!-- Husband Member -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Husband is a member?</label>
                                        </div>

                                        <div class="col-8">
                                            <asp:CheckBox ID="chkHusbandIsMember" Style="border: none!important"
                                                runat="server"
                                                CssClass="form-check-input"
                                                Enabled="false"
                                                Checked='<%# Eval("IsHusbandMember").ToString() == "1" %>' />
                                        </div>
                                    </div>

                                    <!-- Husband -->
                                    <div class="reg-field row align-items-center g-0">
                                        <div class="col-4">
                                            <label>Husband</label>
                                        </div>
                                        <div class="col-8">
                                            <asp:TextBox ID="txtHusbandDetail"
                                                runat="server"
                                                CssClass="form-control w-max-250"
                                                Enabled="false"
                                                Text='<%# Eval("HusbandName") %>' />
                                        </div>
                                    </div>

                                </div>

                            </div>

                        </ItemTemplate>

                    </asp:Repeater>
                    <div class="d-flex justify-content-start mt-3">
                        <asp:LinkButton ID="btnStep5Back" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnStep5Back_Click" CausesValidation="false">
        <i class="fa-solid fa-arrow-left me-1"></i> Back
                        </asp:LinkButton>
                    </div>
                </asp:Panel>

            </ContentTemplate>
        </asp:UpdatePanel>

    </div>

</asp:Content>

