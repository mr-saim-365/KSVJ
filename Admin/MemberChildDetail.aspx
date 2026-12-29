<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberChildDetail.aspx.cs" Inherits="Admin_MemberChildDetail" %>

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

        @media print {
            @page {
                size: A4 portrait;
                margin: 10mm;
            }

            body * {
                visibility: hidden !important;
            }

            #rkPrintArea, #rkPrintArea * {
                visibility: visible !important;
            }

            #rkPrintArea {
                position: absolute;
                left: 0;
                top: 0;
                width: 100%;
            }
        }
    </style>
</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid">
        <div class="rk-page">

            <h5 class="mb-3">Children Detail</h5>

            <div class="rk-filters">
                <div class="row g-2">


                    <div class="col-12 col-md-4">
                        <label>Family Name (cast) - several can be chosen</label>
                        <asp:ListBox ID="lstFamily" runat="server" SelectionMode="Multiple" CssClass="chzn-select" data-chosen-width="100%" data-placeholder="All families (type to search, pick several)" />
                    </div>

                    <div class="col-6 col-md-2">
                        <label>Marital Status</label>
                        <asp:DropDownList ID="ddlMaritalStatus" runat="server" CssClass="form-select chzn-select" data-chosen-width="100%">
                            <asp:ListItem Text="Marital Status" Value="" Selected="True" />
                            <asp:ListItem Text="Single" Value="0" />
                            <asp:ListItem Text="Married" Value="1" />
                            <asp:ListItem Text="Divorced" Value="2" />
                            <asp:ListItem Text="Widowed" Value="3" />
                        </asp:DropDownList>
                    </div>

                    <div class="col-6 col-md-1">
                        <label>Gender</label>
                        <asp:DropDownList ID="ddlGender" runat="server" CssClass="form-select chzn-select" data-chosen-width="100%">
                            <asp:ListItem Text="Select" Value="" Selected="True" />
                            <asp:ListItem Text="Male" Value="0" />
                            <asp:ListItem Text="Female" Value="1" />
                        </asp:DropDownList>
                    </div>


                    <div class="col-6 col-md-2">
                        <label>Blood Group</label>
                        <asp:DropDownList ID="ddlBlood" runat="server" CssClass="form-select chzn-select" data-chosen-width="100%" />
                    </div>

                    <div class="col-6 col-md-2">
                        <label>Active / Inactive</label>
                        <asp:DropDownList ID="ddlStatus" runat="server" CssClass="form-select chzn-select" data-chosen-width="100%">
                            <asp:ListItem Text="Active / Inactive" Value="" Selected="True" />
                            <asp:ListItem Text="Active" Value="0" />
                            <asp:ListItem Text="Inactive" Value="1" />
                        </asp:DropDownList>
                    </div>

                    <div class="col-6 col-md-1">
                        <label>Age &gt;=</label>
                        <asp:TextBox ID="txtAge" runat="server" CssClass="form-control" MaxLength="3" Style="text-align: right;" />
                    </div>

                </div>
                <div class="rk-actions mt-2">
                    <asp:LinkButton ID="btnShow" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnShow_Click">
                        <i class="fa-solid fa-table-list me-1"></i> Get Report</asp:LinkButton>
                    <button type="button" id="btnPrint" runat="server" class="btn btn-outline-secondary btn-sm" onclick="window.print();" visible="false">
                        <i class="fa-solid fa-print me-1"></i>Print</button>
                    <asp:LinkButton ID="btnPdf" runat="server" CssClass="btn btn-danger btn-sm" OnClick="btnPdf_Click">
                        <i class="fa-solid fa-file-pdf me-1"></i> PDF</asp:LinkButton>
                    <asp:LinkButton ID="btnExcel" runat="server" CssClass="btn btn-success btn-sm" OnClick="btnExcel_Click">
                        <i class="fa-solid fa-file-excel me-1"></i> Excel</asp:LinkButton>
                </div>
            </div>

            <asp:Literal ID="litMsg" runat="server" />

            <div id="rkPrintArea" class="rk-area">
                <asp:Literal ID="litReport" runat="server" />
            </div>

        </div>
    </div>
</asp:Content>
