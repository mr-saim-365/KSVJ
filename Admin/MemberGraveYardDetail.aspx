<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberGraveYardDetail.aspx.cs" Inherits="Admin_MemberGraveYardDetail" %>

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
            padding: 6px 12px;
            margin-bottom: 12px;
        }

        .rk-actions {
            display: flex;
            flex-wrap: wrap;
            gap: 8px;
            align-items: end;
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



            <div class="mb-2" style="display:flex;align-items:center;justify-content:space-between">
                <h5 class="fw-semibold mb-0"">Grave List</h5>
                <div>
                    <asp:LinkButton ID="lnkExcel" runat="server" CssClass="btn btn-success"
                        OnClick="lnkExcel_Click" CausesValidation="false" Visible="false">
                     <i class="fa-solid fa-file-excel me-1"></i> Excel</asp:LinkButton>
                </div>
            </div>


            <div class="table-responsive">
                <asp:GridView ID="gvDetail" runat="server"
                    CssClass="table table-bordered table-hover "
                    AutoGenerateColumns="false"
                    AllowPaging="false"
                    ShowFooter="true"
                    DataKeyNames="MemberID"
                    OnRowDataBound="gvDetail_RowDataBound">
                    <Columns>
                        <asp:BoundField DataField="CheckPoin" HeaderText="Detail" Visible="false" />
                        <asp:TemplateField HeaderText="#">
                            <ItemTemplate><%# Container.DataItemIndex + 1 %></ItemTemplate>
                            <ItemStyle Width="20px" />
                        </asp:TemplateField>
                        <asp:BoundField DataField="MemberID" HeaderText="ID" Visible="false" />
                        <asp:BoundField DataField="MemberName" HeaderText="Name" />
                        <asp:BoundField DataField="MemberFatherName" HeaderText="Father/Husband Name" />
                        <asp:BoundField DataField="FamilyName" HeaderText="Family Name" />
                        <asp:BoundField DataField="DOJ" HeaderText="DOJ" ItemStyle-HorizontalAlign="Center" />
                        <asp:BoundField DataField="MemberShipNo" HeaderText="Membership No" />
                        <asp:BoundField DataField="DOB" HeaderText="Date of Birth" DataFormatString="{0:dd-MMM-yyyy}" ItemStyle-HorizontalAlign="Center" />
                        <asp:BoundField DataField="MemberShipDt" HeaderText="Membership Dt" DataFormatString="{0:dd-MMM-yyyy}" ItemStyle-HorizontalAlign="Center" />
                        <asp:BoundField DataField="Gender" HeaderText="Gender" />
                        <asp:BoundField DataField="DeathOn" HeaderText="Death On" DataFormatString="{0:dd-MMM-yyyy}" ItemStyle-HorizontalAlign="Center" />
                        <asp:BoundField DataField="Age" HeaderText="Age" ItemStyle-HorizontalAlign="Center" />
                        <asp:BoundField DataField="GraveNumber" HeaderText="Grave #" ItemStyle-HorizontalAlign="Center" />
                        <asp:BoundField DataField="Dues" HeaderText="Dues" DataFormatString="{0:n2}"
                            HeaderStyle-HorizontalAlign="Right" ItemStyle-HorizontalAlign="Right" ItemStyle-Width="70px" />
                    </Columns>
                </asp:GridView>

                <asp:Panel ID="pnlEmpty" runat="server" CssClass="empty-state" Visible="false">
                    <i class="fa-solid fa-book-skull d-block"></i>
                    <div class="fw-semibold">No records found</div>
                    <div class="small">There are no grave records to display.</div>
                </asp:Panel>
            </div>

        </div>
    </div>
</asp:Content>
