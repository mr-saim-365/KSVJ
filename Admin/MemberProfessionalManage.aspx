<%@ Page Title="Professional Detail" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberProfessionalManage.aspx.cs" Inherits="MemberProfessionalManage" %>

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
            <h4 class="mb-0">Professional Detail</h4>
            <small class="text-muted">The member's own professional/employment history</small>
        </div>
        <asp:LinkButton ID="btnBack" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnBack_Click" CausesValidation="false">
            <i class="fa-solid fa-arrow-left me-1"></i> Back to Member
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
                <div class="value"><asp:Literal ID="litMemberName" runat="server" /></div>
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
                <h6 class="mb-0">Professional Records</h6>
                <asp:LinkButton ID="btnAddNew" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnAddNew_Click" CausesValidation="false">
                    <i class="fa-solid fa-plus me-1"></i> Add New
                </asp:LinkButton>
            </div>

            <div class="table-responsive mb-3">
                <asp:GridView ID="gvProfessionalDet" runat="server"
                    CssClass="table table-hover align-middle"
                    AutoGenerateColumns="false"
                    DataKeyNames="MemberProID"
                    OnRowCommand="gvProfessionalDet_RowCommand"
                    EmptyDataText="No professional records found."
                    GridLines="None">
                    <Columns>
                        <asp:BoundField DataField="CurrentProfession" HeaderText="Profession" />
                        <asp:BoundField DataField="CompanyName" HeaderText="Company Name" />
                        <asp:BoundField DataField="CurrentPosition" HeaderText="Position" />
                        <asp:BoundField DataField="ProfessionalExperience" HeaderText="Experience" />
                        <asp:BoundField DataField="EmployeeUnEmployeed" HeaderText="Employment Status" />

                        <asp:TemplateField HeaderText="Actions">
                            <ItemTemplate>
                                <div class="btn-group btn-group-sm">
                                    <asp:LinkButton ID="btnEdit" runat="server" CssClass="btn btn-outline-primary"
                                        CommandName="EditPro" CommandArgument='<%# Eval("MemberProID") %>' ToolTip="Edit">
                                        <i class="fa-solid fa-pen"></i>
                                    </asp:LinkButton>
                                    <asp:LinkButton ID="btnDelete" runat="server" CssClass="btn btn-outline-danger"
                                        CommandName="DeletePro" CommandArgument='<%# Eval("MemberProID") %>'
                                        OnClientClick="return ShowConfirm(this,'Delete Record?','This will permanently remove this professional record.','warning','Delete','#d33');" ToolTip="Delete">
                                        <i class="fa-solid fa-trash"></i>
                                    </asp:LinkButton>
                                </div>
                            </ItemTemplate>
                        </asp:TemplateField>
                    </Columns>
                </asp:GridView>
            </div>

            <asp:Panel ID="pnlProForm" runat="server" Visible="false" CssClass="card form-section">
                <h6><asp:Literal ID="litFormTitle" runat="server" Text="Add Professional Record" /></h6>
                <asp:HiddenField ID="hdnProId" runat="server" />

                <div class="row g-3">
                    <div class="col-md-6">
                        <label class="form-label">Profession</label>
                        <asp:DropDownList ID="ddlProfession" runat="server" CssClass="form-select chzn-select">
                            <asp:ListItem Text="Select" Value="0" Selected="True" />
                            <asp:ListItem Text="Salaried Person" Value="Salaried Person" />
                            <asp:ListItem Text="Business Owner" Value="Business Owner" />
                            <asp:ListItem Text="Self-Employed" Value="Self-Employed" />
                            <asp:ListItem Text="House-Wife" Value="House-Wife" />
                            <asp:ListItem Text="Student" Value="Student" />
                        </asp:DropDownList>
                    </div>
                    <div class="col-md-6">
                        <label class="form-label">Company Name</label>
                        <asp:TextBox ID="txtCompanyName" runat="server" CssClass="form-control" />
                    </div>

                    <div class="col-md-6">
                        <label class="form-label">Current Position</label>
                        <asp:TextBox ID="txtCurrentPosition" runat="server" CssClass="form-control" />
                    </div>
                    <div class="col-md-3">
                        <label class="form-label">Professional Experience</label>
                        <asp:DropDownList ID="ddlProfessionalExp" runat="server" CssClass="form-select chzn-select">
                            <asp:ListItem Text="Select" Value="0" Selected="True" />
                            <asp:ListItem Text="1-2 Years" Value="1-2 Years" />
                            <asp:ListItem Text="3-5 Years" Value="3-5 Years" />
                            <asp:ListItem Text="More than 5 Years" Value="More than 5 Years" />
                        </asp:DropDownList>
                    </div>
                    <div class="col-md-3">
                        <label class="form-label">Employment Status</label>
                        <asp:DropDownList ID="ddlEmploymentStatus" runat="server" CssClass="form-select chzn-select">
                            <asp:ListItem Text="Select" Value="0" Selected="True" />
                            <asp:ListItem Text="Under-Employment" Value="Under-Employment" />
                            <asp:ListItem Text="Resigned" Value="Resigned" />
                        </asp:DropDownList>
                    </div>
                </div>

                <div class="d-flex justify-content-end gap-2 mt-3">
                    <asp:LinkButton ID="btnFormCancel" runat="server" CssClass="btn btn-outline-secondary" OnClick="btnFormCancel_Click" CausesValidation="false">
                        Cancel
                    </asp:LinkButton>
                    <asp:LinkButton ID="btnSavePro" runat="server" CssClass="btn btn-primary" OnClick="btnSavePro_Click" CausesValidation="false">
                        <i class="fa-solid fa-floppy-disk me-1"></i> Save
                    </asp:LinkButton>
                </div>
            </asp:Panel>

        </ContentTemplate>
    </asp:UpdatePanel>
</div>
</asp:Content>
