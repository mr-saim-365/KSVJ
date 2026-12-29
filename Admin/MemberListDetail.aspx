<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberListDetail.aspx.cs" Inherits="Admin_MemberListDetail" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">
    <style>
        /* ===== Multi-select Chosen styled like single-select Chosen ===== */
        .chosen-container-multi .chosen-choices {
            position: relative;
            height: auto;
            min-height: 25px;
            padding: 0 0 0 8px;
            border: 2px solid #aaa;
            color: #444;
            border-radius: 5px;
            line-height: 24px;
            background: #fff linear-gradient(#fff 20%, #f6f6f6 50%, #eee 52%, #f4f4f4 100%);
            box-shadow: 0 0 3px #fff inset, 0 1px 1px rgba(0,0,0,.1);
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            cursor: pointer;
        }

            /* same sprite arrow as .chosen-single div b */
            .chosen-container-multi .chosen-choices::after {
                content: "";
                position: absolute;
                top: 0;
                right: 0;
                width: 18px;
                height: 100%;
                background: url("chosen-sprite.png") no-repeat 0 2px; /* fix path to match your chosen.css */
                pointer-events: none;
            }

        .chosen-container-multi.chosen-with-drop .chosen-choices::after {
            background-position: -18px 2px;
        }

        /* input only shows the placeholder */
        .chosen-container-multi .chosen-choices li.search-field {
            flex: 1 1 60px;
            margin: 0;
            padding: 0;
        }

            .chosen-container-multi .chosen-choices li.search-field input[type="text"] {
                width: 100% !important; /* overrides the inline width */
                height: 23px !important;
                margin: 0;
                padding: 0;
                border: 0 !important;
                box-shadow: none !important;
                background: transparent !important;
                line-height: 23px;
                color: #444;
            }

            .chosen-container-multi .chosen-choices li.search-field input.default {
                color: #444; /* placeholder same color as single's text */
            }

        /* chips */
        .chosen-container-multi .chosen-choices li.search-choice {
            margin: 2px 4px 2px 0;
            line-height: 12px !important;
            border: 2px solid #aaa !important;
        }

        /* open/focus state */
        .chosen-container-multi.chosen-with-drop .chosen-choices,
        .chosen-container-multi.chosen-container-active .chosen-choices {
            border-color: #5897fb;
            box-shadow: 0 0 5px rgba(0,0,0,.2);
            border-bottom-left-radius: 0px !important;
            border-bottom-right-radius: 0px !important;
        }

        .chosen-container-multi.chosen-with-drop .chosen-drop {
            border: 1px solid #aaa;
            border-top: 0;
            border-bottom-left-radius: 5px !important;
            border-bottom-right-radius: 5px !important;
        }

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

        /* the list has many columns: a horizontal scroll bar (always shown) under the table, the header stays readable */
        .rk-area {
            overflow-x: scroll;
            padding-bottom: 4px;
        }

            .rk-area .rk-table {
                min-width: 2400px;
            }

        /* phone: the rows are cards (Styles/site.css, mc-cards): no wide table, no sideways scroll */
        @media screen and (max-width: 575px) {
            .rk-area { overflow-x: visible; }
            .rk-area .rk-table { min-width: 0; }
        }

        @media print {
            .rk-area { overflow: visible !important; }
            .rk-area .rk-table { min-width: 0 !important; font-size: 7px !important; }

            @page {
                size: A4 landscape;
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

            <h5 class="mb-3">Members List Detail</h5>

            <div class="rk-filters">
                <div class="row g-2">


                    <div class="col-6 col-md-4">
                        <label>Member Type</label>
                        <asp:ListBox ID="lstMemberType" runat="server" SelectionMode="Multiple" data-placeholder="Select Member Types" CssClass="form-select chzn-select" data-chosen-width="100%"></asp:ListBox>
                    </div>
                    <div class="col-12 col-md-4">
                        <label>Member Name</label>
                        <asp:TextBox ID="txtMemberName" runat="server" CssClass="form-control"
                            placeholder="Type Member Name" />
                    </div>


                    <div class="col-12 col-md-4">
                        <label>Family Name (cast) - several can be chosen</label>
                        <asp:ListBox ID="lstFamily" runat="server" SelectionMode="Multiple" CssClass="form-select chzn-select" data-chosen-width="100%" data-placeholder="All families (type to search, pick several)" />
                    </div>

                    <div class="col-6 col-md-2">
                        <label>Active / Inactive</label>
                        <asp:DropDownList ID="ddlStatus" runat="server" CssClass="form-select chzn-select" data-chosen-width="100%">
                            <asp:ListItem Text="Active / Inactive" Value="" Selected="True" />
                            <asp:ListItem Text="Active" Value="0" />
                            <asp:ListItem Text="Inactive" Value="1" />
                        </asp:DropDownList>
                    </div>

                    <div class="col-6 col-md-2">
                        <label>Marital Status</label>
                        <asp:DropDownList ID="ddlMaritalStatus" runat="server" CssClass="form-select chzn-select" data-chosen-width="100%">
                            <asp:ListItem Text="All" Value="" Selected="True" />
                            <asp:ListItem Text="Single" Value="0" />
                            <asp:ListItem Text="Married" Value="1" />
                            <asp:ListItem Text="Divorced" Value="2" />
                            <asp:ListItem Text="Widowed" Value="3" />
                        </asp:DropDownList>
                    </div>

                    <div class="col-6 col-md-2">
                        <label>Blood Group</label>
                        <asp:DropDownList ID="ddlBlood" runat="server" CssClass="form-select chzn-select" data-chosen-width="100%" />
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
                    <asp:LinkButton ID="btnBackup" runat="server" CssClass="btn btn-dark btn-sm" OnClick="btnBackup_Click"
                        ToolTip="Every member with wives, children, education, profession, living history and documents: one Excel file, one sheet for each">
                        <i class="fa-solid fa-database me-1"></i> Backup (all data)</asp:LinkButton>
                </div>
            </div>

            <asp:Literal ID="litMsg" runat="server" />

            <div id="rkPrintArea" class="rk-area">
                <asp:Literal ID="litReport" runat="server" />
            </div>

        </div>
    </div>
</asp:Content>
