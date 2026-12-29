<%@ Page Language="C#" AutoEventWireup="true" CodeFile="MemberUpdateInformationPrint.aspx.cs" Inherits="Admin_MemberUpdateInformationPrint" %>

<!DOCTYPE html>

<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <title>Member Details</title>

    <style>
        html,
        body {
            margin: 0;
            padding: 0;
            background: #fff;
            font-family:'Segoe UI', Tahoma, Geneva, Verdana, sans-serif;
            color: #111;
        }

        .print-container {
            width: 100%;
            box-sizing: border-box;
            padding: 10mm;
        }

        .print-header {
            position: relative;
            width: 100%;
            min-height: 70px;
        }

        .print-logo {
            position: absolute;
            left: 0;
            top: 5px;
        }

        .print-logo-text {
            font-size: 22px;
            font-weight: 500;
            letter-spacing: 1px;
        }

        .print-header-center {
            text-align: center;
            width: 100%;
        }

        .print-jamat-name {
            font-size: 22px;
            font-weight: 700;
            margin-bottom: 7px;
        }

        .print-header-address {
            font-size: 12px;
            margin-bottom: 4px;
            font-weight:bold;
        }

        .print-header-contact {
            font-size: 12px;
            font-weight:bold;
        }

        .print-section-title {
            font-size: 15px;
            font-weight: 700;
            margin: 12px 0 6px;
        }


        .print-personal-grid {
            display: grid;
            grid-template-columns: repeat(3, 1fr);
            width: 100%;
            margin-bottom: 10px;
        }

        .print-field {
            border: 1px solid #999;
            padding: 4px 6px;
            font-size: 12px;
            min-height: 18px;
            box-sizing: border-box;
        }

            .print-field b {
                display: inline-block;
                min-width: 100px;
            }


        .print-table {
            width: 100%;
            border-collapse: collapse;
            margin-bottom: 10px;
        }

            .print-table th,
            .print-table td {
                border: 1px solid #999;
                padding: 4px 6px;
                font-size: 12px;
                text-align: left;
                vertical-align: middle;
            }

            .print-table th {
                background: #eee;
                font-weight: 700;
            }

        .print-empty {
            border: 1px solid #999;
            padding: 7px;
            font-size: 11px;
            color: #777;
            font-style: italic;
            margin-bottom: 10px;
        }

        .print-table tr {
            page-break-inside: avoid;
            break-inside: avoid;
        }

        .print-section-title {
            page-break-after: avoid;
            break-after: avoid;
        }


        @media print {

            html,
            body {
                margin: 0 !important;
                padding: 0 !important;
                width: 100% !important;
                background: #fff !important;
            }

            .print-container {
                width: 100% !important;
                padding: 0 !important;
                margin: 0 !important;
            }

            .no-print {
                display: none !important;
            }

            @page {
                margin: 20px;
            }
        }
    </style>
</head>

<body>

    <form id="form1" runat="server">

        <div class="print-container">


            <div class="print-header">

                <div class="print-logo">
                    <div class="print-logo-text">KSVJ</div>
                </div>

                <div class="print-header-center">

                    <div class="print-jamat-name">
                        Kathiawar Sunni Vohra Jamat
               
                    </div>

                    <div class="print-header-address">
                        Address: 553/C, Haji Suleman Haji Omer Street,
                    Adamjee Nagar, K.C.H.S. Karachi-75350
               
                    </div>

                    <div class="print-header-contact">
                        Email: ksvj_karachi@yahoo.com
                    &nbsp;&nbsp; Phone: 021-34931434
               
                    </div>

                </div>

            </div>


                <asp:Literal ID="litPrintView" runat="server" />
  


        </div>

    </form>

</body>
</html>
