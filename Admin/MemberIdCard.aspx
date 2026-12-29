<%@ Page Title="Member ID Card" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="MemberIdCard.aspx.cs" Inherits="Admin_MemberIdCard" %>

<asp:Content ID="Content1" ContentPlaceHolderID="HeadContent" runat="server">

    <link href="https://fonts.googleapis.com/css2?family=Noto+Nastaliq+Urdu&display=swap" rel="stylesheet" />

    <style>
        .idcard-page {
            background: #fff;
            border: 1px solid #d9dee5;
            border-radius: 8px;
            padding: 14px;
        }

        .idcard-toolbar {
            display: flex;
            flex-wrap: wrap;
            align-items: center;
            gap: 8px;
            margin-bottom: 14px;
        }

        .idcard-picker {
            display: flex;
            flex-wrap: wrap;
            gap: 8px;
            margin-bottom: 14px;
        }

            .idcard-picker .form-control,
            .idcard-picker .form-select {
                max-width: 460px;
                width: 100%;
            }

        /* Screen preview is enlarged; print and PDF use the real card size */
        .idcard-preview {
            zoom: 1.6;
            padding: 6px 0;
        }

        .idcard-note {
            font-size: 12px;
            color: #7b8794;
            margin-top: 10px;
        }

        @media (max-width: 767.98px) {
            .idcard-preview {
                zoom: 1;
                overflow-x: auto;
            }
        }

        /* Print: only the cards, real size, in colour */
        @media print {
            @page {
                size: A4 portrait;
                margin: 10mm;
            }

            body * {
                visibility: hidden !important;
            }

            #idcardPrintArea,
            #idcardPrintArea * {
                visibility: visible !important;
            }

            #idcardPrintArea {
                position: absolute;
                left: 0;
                top: 0;
                zoom: 1 !important;
            }
        }
    </style>


</asp:Content>

<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">

    <div class="container-fluid">

        <div class="idcard-page">

            <div class="d-flex justify-content-between align-items-center mb-3">
                <h5 class="mb-0">Member ID Card</h5>
                <asp:HyperLink ID="hlBackToDashboard" runat="server" NavigateUrl="~/Admin/Dashboard.aspx" CssClass="btn btn-outline-secondary btn-sm" ToolTip="Back to Dashboard">
                    <i class="fa-solid fa-arrow-left"></i> Dashboard
                </asp:HyperLink>
            </div>

            <%-- Admin / staff: every member. Member login: only their own name, locked. --%>
            <asp:Panel ID="pnlPicker" runat="server" CssClass="idcard-picker">

                <div class="col-md-6">
                    <asp:DropDownList ID="ddlMembers" runat="server" CssClass="form-select chzn-select"
                        AutoPostBack="true" OnSelectedIndexChanged="ddlMembers_SelectedIndexChanged" />
                </div>


            </asp:Panel>

            <asp:Panel ID="pnlCard" runat="server" Visible="false">

                <div class="idcard-toolbar">

                    <asp:LinkButton ID="btnDownloadPdf" runat="server"
                        CssClass="btn btn-danger"
                        CausesValidation="false"
                        OnClick="btnDownloadPdf_Click">
                        <i class="fa-solid fa-file-pdf me-1"></i> Download PDF
                    </asp:LinkButton>

                    <button type="button" class="btn btn-outline-secondary" onclick="window.print();">
                        <i class="fa-solid fa-print me-1"></i>Print
                   
                    </button>

                </div>

                <div id="idcardPrintArea" class="idcard-preview">
                    <asp:Literal ID="litCard" runat="server" />
                </div>

                <div class="idcard-note">
                    <i class="fa-solid fa-circle-info me-1"></i>
                    Printed at real card size (85.6 &times; 54 mm), front and back side by side.
                    Choose colour and &quot;Actual size / 100%&quot; when printing, then cut and laminate.
               
                </div>

            </asp:Panel>

            <asp:Panel ID="pnlEmpty" runat="server" Visible="false" CssClass="text-muted py-4">
                Select a member to see the ID card.
           
            </asp:Panel>

        </div>

    </div>

</asp:Content>
