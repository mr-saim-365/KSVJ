<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberEducationSupportDetail.aspx.cs" Inherits="Admin_MemberEducationSupportDetail" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">

    <style>
        .rk-page {
            background: #fff;
            border: 1px solid #d9dee5;
            border-radius: 8px;
            padding: 14px;
        }

        .rk-filters {
            background: #f6f8fb;
            border: 1px solid #e3e8ef;
            border-radius: 8px;
            padding: 10px 12px;
            margin-bottom: 12px;
        }

            .rk-filters label {
                font-size: 12px;
                font-weight: 600;
                color: #52667d;
                margin-bottom: 2px;
            }

        .rk-actions {
            display: flex;
            flex-wrap: wrap;
            gap: 8px;
            align-items: end;
        }

        .rk-area {
            overflow-x: auto;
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
    <div class="container-fluid">
        <div class="rk-page">

            <h5 class="mb-3">Member Education Support Detail</h5>

            <div class="rk-filters">
                <div class="row g-2">

                    <div class="col-6 col-md-3">
                        <label>Payment Account</label>
                        <asp:DropDownList ID="cboPaymentFor" runat="server" Enabled="false" CssClass="form-select chzn-select" data-chosen-width="100%" />
                    </div>

                    <div class="col-6 col-md-3">
                        <label>Family Name</label>
                        <asp:DropDownList ID="cboFamily" runat="server" CssClass="form-select chzn-select" data-chosen-width="100%" />
                    </div>

                    <div class="col-6 col-md-2">
                        <label>Daughter of Jamat</label>
                        <asp:DropDownList ID="cboDaughterOfJamat" runat="server" CssClass="form-select chzn-select" data-chosen-width="100%">
                            <asp:ListItem Text="Select" Value="" Selected="True" />
                            <asp:ListItem Text="No" Value="0" />
                            <asp:ListItem Text="Yes" Value="1" />
                        </asp:DropDownList>
                    </div>

                    <div class="col-6 col-md-2">
                        <label>Membership #</label>
                        <asp:DropDownList ID="cboMembershipNo" runat="server" CssClass="form-select chzn-select" data-chosen-width="100%" />
                    </div>

                    <div class="col-6 col-md-2">
                        <label>Gender</label>
                        <asp:DropDownList ID="cboGender" runat="server" CssClass="form-select chzn-select" data-chosen-width="100%">
                            <asp:ListItem Text="Select" Value="" Selected="True" />
                            <asp:ListItem Text="Male" Value="0" />
                            <asp:ListItem Text="Female" Value="1" />
                        </asp:DropDownList>
                    </div>

                    <div class="col-12 col-md-3">
                        <label>School Name</label>
                        <asp:DropDownList ID="cboEducationCentreName" runat="server" CssClass="form-select chzn-select" data-chosen-width="100%" />
                    </div>

                    <div class="col-6 col-md-2">
                        <label>Date From</label>
                        <asp:TextBox ID="txtDateFrom" runat="server" CssClass="form-control  calendar" AutoComplete="off" />
                    </div>

                    <div class="col-6 col-md-2">
                        <label>Date To</label>
                        <asp:TextBox ID="txtDateTo" runat="server" CssClass="form-control  calendar" AutoComplete="off" />
                    </div>

                </div>

                <div class="rk-actions mt-2">
                    <asp:LinkButton ID="btnGetReport" runat="server" CssClass="btn btn-primary btn-sm"
                        OnClick="btnGetReport_Click" CausesValidation="false">
                        <i class="fa-solid fa-table-list me-1"></i> Get Report</asp:LinkButton>

                    <%-- Shown only while a report is on screen --%>
                    <asp:LinkButton ID="lnkExcel" runat="server" CssClass="btn btn-success btn-sm"
                        OnClick="lnkExcel_Click" CausesValidation="false" Visible="false">
                        <i class="fa-solid fa-file-excel me-1"></i> Excel</asp:LinkButton>
                </div>
            </div>


            <div class="table-responsive">
                <asp:GridView ID="gvEductionSupportDetail" runat="server"
                    CssClass="table table-bordered table-hover dt-grid"
                    AutoGenerateColumns="false"
                    DataKeyNames="EducationSupportID"
                    ShowFooter="true"
                    OnRowDataBound="gvEductionSupportDetail_RowDataBound">
                    <Columns>
                        <asp:TemplateField HeaderText="#">
                            <ItemTemplate><%# Container.DataItemIndex + 1 %></ItemTemplate>
                        </asp:TemplateField>

                        <asp:BoundField DataField="EducationSupportID" HeaderText="ID" Visible="false" />
                        <asp:BoundField DataField="PaymentDate" HeaderText="Pay Date" DataFormatString="{0:dd-MMM-yy}" ItemStyle-Width="80px" />
                        <asp:BoundField DataField="MemberShipNo" HeaderText="Membership #" ItemStyle-Width="100px" />
                        <asp:BoundField DataField="DughterOfJamat" HeaderText="DOJ" />
                        <asp:BoundField DataField="MemberNames" HeaderText="Member Name" ItemStyle-Width="250px" />
                        <asp:BoundField DataField="ChildName" HeaderText="Child Name" ItemStyle-Width="150px" />
                        <asp:BoundField DataField="Gender" HeaderText="Gender" />
                        <asp:BoundField DataField="SchoolName" HeaderText="School Name" />
                        <asp:BoundField DataField="Class" HeaderText="Class" />
                        <asp:BoundField DataField="AmountPerMt" HeaderText="Amount Per Mt" ItemStyle-HorizontalAlign="Right" DataFormatString="{0:n2}" />
                        <asp:BoundField DataField="ApprovedInPercentage" HeaderText="%" ItemStyle-HorizontalAlign="Center" />
                        <asp:BoundField DataField="NoOfMonths" HeaderText="Paid Months" ItemStyle-HorizontalAlign="Right" DataFormatString="{0:n2}" />
                        <asp:BoundField DataField="SDate" HeaderText="SDate" DataFormatString="{0:dd-MMM-yy}" ItemStyle-Width="80px" />
                        <asp:BoundField DataField="EDate" HeaderText="EDate" DataFormatString="{0:dd-MMM-yy}" ItemStyle-Width="80px" />
                        <asp:BoundField DataField="PerMonth" HeaderText="Per Month" ItemStyle-HorizontalAlign="Right" DataFormatString="{0:n2}" />
                        <%-- NOTE: RowDataBound puts the footer total in this column (index 16, DebitColumn in the .cs).
                             If you add/remove columns before it, update that index. --%>
                        <asp:BoundField DataField="Debit" HeaderText="Amt Paid" ItemStyle-HorizontalAlign="Right" DataFormatString="{0:n2}" />
                    </Columns>
                </asp:GridView>


                <asp:Panel ID="pnlEmpty" runat="server" CssClass="empty-state" Visible="false">
                    <i class="fa-solid fa-receipt d-block"></i>
                    <div class="fw-semibold">No Support Details found</div>
                    <div class="small">Adjust the filters or create a new support detail to get started.</div>
                </asp:Panel>
            </div>

        </div>
    </div>
</asp:Content>