<%@ Page Title="Education Detail" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberEducationManage.aspx.cs" Inherits="MemberEducationManage" %>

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
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
<div class="container-fluid py-3">

    <div class="d-flex justify-content-between align-items-center mb-3">
        <div>
            <h4 class="mb-0">Education Detail</h4>
            <small class="text-muted"><asp:Literal ID="litContextSubtitle" runat="server" /></small>
        </div>
        <asp:LinkButton ID="btnBack" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnBack_Click" CausesValidation="false">
            <i class="fa-solid fa-arrow-left me-1"></i> Back
        </asp:LinkButton>
    </div>

    <div class="card form-section member-context">
        <div class="row g-3">
            <div class="col-md-4">
                <div class="form-label">Membership #</div>
                <div class="value"><asp:Literal ID="litMembershipNo" runat="server" /></div>
            </div>
            <div class="col-md-4">
                <div class="form-label">Name</div>
                <div class="value"><asp:Literal ID="litContextName" runat="server" /></div>
            </div>
            <div class="col-md-4">
                <div class="form-label">Family</div>
                <div class="value"><asp:Literal ID="litFamilyName" runat="server" /></div>
            </div>
        </div>
    </div>

    <asp:UpdatePanel ID="upContent" runat="server">
        <ContentTemplate>

            <div class="d-flex justify-content-between align-items-center mb-2">
                <h6 class="mb-0">Education Records</h6>
                <asp:LinkButton ID="btnAddNew" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnAddNew_Click" CausesValidation="false">
                    <i class="fa-solid fa-plus me-1"></i> Add New
                </asp:LinkButton>
            </div>

            <div class="table-responsive mb-3">
                <asp:GridView ID="gvEducationDet" runat="server"
                    CssClass="table table-hover align-middle"
                    AutoGenerateColumns="false"
                    DataKeyNames="MemberEduID"
                    OnRowCommand="gvEducationDet_RowCommand"
                    EmptyDataText="No education records found."
                    GridLines="None">
                    <Columns>
                        <asp:BoundField DataField="AcademicYear" HeaderText="Year" />
                        <asp:BoundField DataField="HighestQualification" HeaderText="Qualification" />
                        <asp:BoundField DataField="AreaofSpecialization" HeaderText="Specialization" />
                        <asp:BoundField DataField="Institute" HeaderText="Institute" />
                        <asp:BoundField DataField="DegreeTitle" HeaderText="Degree Title" />
                        <asp:BoundField DataField="DegreeComplete" HeaderText="Status" />
                        <asp:BoundField DataField="Percentage" HeaderText="Percentage" />

                        <asp:TemplateField HeaderText="Actions">
                            <ItemTemplate>
                                <div class="btn-group btn-group-sm">
                                    <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline-primary"
                                        CommandName="EditEdu" CommandArgument='<%# Eval("MemberEduID") %>' ToolTip="Edit">
                                        <i class="fa-solid fa-pen"></i>
                                    </asp:LinkButton>
                                    <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger"
                                        CommandName="DeleteEdu" CommandArgument='<%# Eval("MemberEduID") %>'
                                        OnClientClick="return ShowConfirm(this,'Delete Record?','This will permanently remove this education record.','warning','Delete','#d33');" ToolTip="Delete">
                                        <i class="fa-solid fa-trash"></i>
                                    </asp:LinkButton>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>

            <asp:Panel ID="pnlEduForm" runat="server" Visible="false" CssClass="card form-section">
                <h6><asp:Literal ID="litFormTitle" runat="server" Text="Add Education Record" /></h6>
                <asp:HiddenField ID="hdnEduId" runat="server" />

                <div class="row g-3">
                    <div class="col-md-4">
                        <label class="form-label">Academic Year</label>
                        <asp:DropDownList ID="ddlAcademicYear" runat="server" CssClass="form-select chzn-select">
                            <asp:ListItem Text="Select" Value="0" Selected="True" />
                            <asp:ListItem Text="2020-2021" Value="2020-2021" />
                            <asp:ListItem Text="2021-2022" Value="2021-2022" />
                        </asp:DropDownList>
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Highest/Current Qualification</label>
                        <asp:DropDownList ID="ddlHighestQualification" runat="server" CssClass="form-select chzn-select" />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Area of Specialization</label>
                        <asp:DropDownList ID="ddlAreaOfSpecialization" runat="server" CssClass="form-select chzn-select" />
                    </div>

                    <div class="col-md-6">
                        <label class="form-label">Institute</label>
                        <asp:TextBox ID="txtInstitute" runat="server" CssClass="form-control" />
                    </div>
                    <div class="col-md-6">
                        <label class="form-label">Degree Title</label>
                        <asp:TextBox ID="txtDegreeTitle" runat="server" CssClass="form-control" />
                    </div>

                    <div class="col-md-4">
                        <label class="form-label">Degree Status</label>
                        <asp:DropDownList ID="ddlDegreeComplete" runat="server" CssClass="form-select chzn-select">
                            <asp:ListItem Text="Select" Value="0" Selected="True" />
                            <asp:ListItem Text="Complete" Value="Complete" />
                            <asp:ListItem Text="In Progress" Value="In Progress" />
                        </asp:DropDownList>
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Degree Completion Year</label>
                        <asp:TextBox ID="txtDegreeCompleteInYear" runat="server" CssClass="form-control" />
                    </div>
                    <div class="col-md-4">
                        <label class="form-label">Percentage / CGPA / Grade</label>
                        <asp:TextBox ID="txtPercentage" runat="server" CssClass="form-control" />
                    </div>

                    <div class="col-md-6">
                        <label class="form-label">Total Marks</label>
                        <asp:TextBox ID="txtTotalMarks" runat="server" CssClass="form-control" />
                    </div>
                    <div class="col-md-6">
                        <label class="form-label">Obtain Marks</label>
                        <asp:TextBox ID="txtObtainMarks" runat="server" CssClass="form-control" />
                    </div>

                    <div class="col-12">
                        <label class="form-label">Description</label>
                        <asp:TextBox ID="txtDescription" runat="server" CssClass="form-control" TextMode="MultiLine" Rows="2" />
                    </div>
                </div>

                <div class="d-flex justify-content-end gap-2 mt-3">
                    <asp:LinkButton ID="btnFormCancel" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnFormCancel_Click" CausesValidation="false">
                        Cancel
                    </asp:LinkButton>
                    <asp:LinkButton ID="btnSaveEdu" runat="server" CssClass="btn btn-primary" OnClick="btnSaveEdu_Click" CausesValidation="false">
                        <i class="fa-solid fa-floppy-disk me-1"></i> Save
                    </asp:LinkButton>
                </div>
            </asp:Panel>

        </ContentTemplate>
    </asp:UpdatePanel>
</div>
</asp:Content>
