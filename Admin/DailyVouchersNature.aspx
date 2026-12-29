<%@ Page Title="Daily Vouchers - Nature Wise" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="DailyVouchersNature.aspx.cs" Inherits="Admin_DailyVouchersNature" %>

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

        .rk-section {
            font-size: 13px;
            font-weight: 700;
            color: #2c3e50;
        }

        @media print {
            @page {
                size: A4 landscape;
                margin: 10mm 10mm 14mm 10mm;

                @bottom-right {
                    content: "Page " counter(page) " of " counter(pages);
                    font-family: Arial, sans-serif;
                    font-size: 9pt;
                    color: #555;
                }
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
            <h5 class="mb-3">Daily Vouchers - Nature Wise</h5>

            <div class="rk-filters">
                <div class="row g-2">
                    <div class="col-6 col-md-2">
                        <label>Date From</label>
                        <asp:TextBox ID="txtFrom" runat="server" CssClass="form-control calendar" AutoComplete="off" MaxLength="10" />
                    </div>
                    <div class="col-6 col-md-2">
                        <label>Date To</label>
                        <asp:TextBox ID="txtTo" runat="server" CssClass="form-control calendar" AutoComplete="off" MaxLength="10" />
                    </div>
                    <div class="col-6 col-md-2">
                        <label>Nature</label>
                        <asp:DropDownList ID="ddlNature" runat="server" CssClass="form-select chzn-select">
                            <asp:ListItem Value="" Text="All natures" />
                            <asp:ListItem Value="A" Text="Asset" />
                            <asp:ListItem Value="L" Text="Liability" />
                            <asp:ListItem Value="C" Text="Capital" />
                            <asp:ListItem Value="R" Text="Revenue" />
                            <asp:ListItem Value="E" Text="Expense" />
                        </asp:DropDownList>
                    </div>
                    <div class="col-6 col-md-2">
                        <label>Vouchers</label>
                        <asp:DropDownList ID="ddlStatus" runat="server" CssClass="form-select chzn-select">
                            <asp:ListItem Value="1" Text="Posted only" />
                            <asp:ListItem Value="0" Text="Posted and not posted" />
                        </asp:DropDownList>
                    </div>
                </div>
                <div class="rk-actions mt-2">
                    <asp:LinkButton ID="btnShow" runat="server" CssClass="btn btn-primary btn-sm" OnClick="btnShow_Click">
                        <i class="fa-solid fa-table-list me-1"></i> Proceed</asp:LinkButton>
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
