<%@ Page Title="KSVJ" Language="C#" MasterPageFile="~/Masters/Site.master" AutoEventWireup="true" CodeFile="NewsLetter.aspx.cs" Inherits="Admin_NewsLetter" %>

<asp:Content ID="Content1"
    ContentPlaceHolderID="HeadContent"
    runat="server">

    <style>
        /* =========================================================
   NEWSLETTER MAIN CONTAINER
   ========================================================= */

        :root {
            --brand-navy: #0d1f3c;
            --brand-deep: #16305c;
            --brand-gold: #c9a84c;
            --brand-red: #c0282d;
            --brand-red-dk: #a02025;
        }

        .newsletter-container {
            background: #fff;
            border: 1px solid #d9dee5;
            border-radius: 8px;
            padding: 14px;
        }

        /* Removes default ASP.NET checkbox wrapper styling */
        .newsletter-bulletin-box span {
            display: contents;
            border: none;
            outline: none;
        }


        /* =========================================================
   NEWSLETTER BULLETIN CARDS
   ========================================================= */

        .newsletter-card {
            background: linear-gradient(135deg, #edf3fa, #d5e0ee);
            border: 1px solid #d0d8e2;
            border-radius: 9px;
            padding: 12px;
            text-align: center;
            min-height: 138px;
            box-shadow: 0 2px 5px rgba(0, 0, 0, .08);
            display: flex;
            flex-direction: column;
            justify-content: center;
            align-items: center;
            gap: 12px;
        }

        .newsletter-card {
            position: relative;
        }

        /* Small ID pill in the card's top-right corner (admin only) */
        .newsletter-id-badge {
            position: absolute;
            top: 8px;
            right: 8px;
            padding: 1px 8px;
            border-radius: 10px;
            background: rgba(24, 59, 99, .1);
            color: #52667d;
            font-size: 11px;
            font-weight: 700;
            line-height: 1.6;
        }

        .newsletter-title {
            font-size: 17px;
            font-weight: 600;
            color: #183b63;
        }

        .newsletter-description {
            font-size: 13px;
            font-weight: 600;
            color: #52667d;
        }

        .newsletter-date {
            font-size: 12px;
            color: #52667d;
        }

        .newsletter-actions {
            display: flex;
            justify-content: center;
            gap: 6px;
        }

        .newsletter-action {
            width: 34px;
            height: 30px;
            flex-shrink: 0;
            border-radius: 6px;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            color: #fff;
            text-decoration: none;
            border: none;
        }

        .newsletter-view {
            background: #2868e8;
        }

            .newsletter-view:hover {
                background: #1e56c7;
                color: #fff;
            }

        .newsletter-download {
            background: #16a05d;
        }

            .newsletter-download:hover {
                background: #12844c;
                color: #fff;
            }

        .newsletter-delete {
            background: #dc3545;
        }

            .newsletter-delete:hover {
                background: #bb2d3b;
                color: #fff;
            }


        /* =========================================================
   NEWSLETTER TABLE
   ========================================================= */

        .newsletter-table {
            margin-top: 16px;
        }

            .newsletter-table th {
                background: #e5e9ef;
                color: #26384d;
                font-weight: 700;
                padding: 12px;
            }

            .newsletter-table td {
                vertical-align: middle;
                padding: 10px 12px;
            }

        .newsletter-table-actions {
            display: flex;
            justify-content: center;
            gap: 6px;
            white-space: nowrap;
        }

        .empty-newsletter {
            text-align: center;
            padding: 40px;
            color: #777;
        }


        /* =========================================================
   COMMUNITY NEWSLETTER ROW CLICK
   ========================================================= */

        .newsletter-grid tbody tr {
            cursor: pointer;
            transition: background-color .2s ease;
        }

            .newsletter-grid tbody tr:hover td {
                background: #f4f7fb;
            }

            .newsletter-grid tbody tr td {
                transition: background-color .2s ease;
            }


        /* =========================================================
   UPLOAD MAIN WRAPPER
   ========================================================= */

        .newsletter-upload-wrapper {
            width: 100%;
        }


        /* =========================================================
   UPLOAD CARD
   ========================================================= */

        .newsletter-upload-card {
            background: #fff;
            border: 1px solid #d9e0e8;
            border-radius: 12px;
            padding: 12px 16px;
            height: 100%;
            box-shadow: 0 3px 10px rgba(25, 50, 75, .06);
            display: flex;
            flex-direction: column;
        }

        .newsletter-upload-header {
            display: flex;
            align-items: center;
            gap: 12px;
            margin-bottom: 10px;
            padding-bottom: 8px;
            border-bottom: 1px solid #e8edf2;
            flex-shrink: 0;
        }

        .newsletter-upload-icon {
            width: 42px;
            height: 42px;
            border-radius: 10px;
            background: #e8f1ff;
            color: #2868e8;
            display: flex;
            align-items: center;
            justify-content: center;
            font-size: 19px;
            flex-shrink: 0;
        }

        .newsletter-upload-title {
            font-size: 16px;
            font-weight: 700;
            color: #183b63;
        }

        .newsletter-upload-subtitle {
            font-size: 12px;
            color: #7b8794;
            margin-top: 2px;
        }


        /* =========================================================
   NEWSLETTER DETAILS
   ========================================================= */

        .newsletter-details-content {
            flex: 1;
            display: flex;
            flex-direction: column;
        }

        .newsletter-details-fields {
            flex: 1;
        }

        .form-label {
            color: #26384d;
        }


        /* =========================================================
   BULLETIN CHECKBOX
   ========================================================= */

        .newsletter-bulletin-box {
            display: flex;
            align-items: center;
            gap: 12px;
            background: #f7f9fc;
            border: 1px solid #e0e6ed;
            border-radius: 9px;
            padding: 11px 13px;
        }

            .newsletter-bulletin-box .form-check-input {
                margin: 0;
                width: 18px;
                height: 18px;
                cursor: pointer;
                flex-shrink: 0;
            }

        .bulletin-content {
            line-height: 1.2;
        }

        .bulletin-title {
            font-size: 13px;
            font-weight: 700;
            color: #26384d;
            cursor: pointer;
        }

        .bulletin-description {
            font-size: 11px;
            color: #7b8794;
            margin-top: 3px;
        }


        /* =========================================================
   SINGLE FILE UPLOAD (Excel / Word / PDF / Image)
   ========================================================= */

        /* Compact upload form */
        .newsletter-upload-card {
            padding: 12px;
        }

        .newsletter-upload-card .form-label {
            font-size: 13px;
            margin-bottom: 2px !important;
        }

        .newsletter-bulletin-box {
            padding: 7px 11px;
        }

        .newsletter-upload-card .input-group .btn {
            border-radius: 0 7px 7px 0;
        }

        .newsletter-file-hint {
            font-size: 11px;
            color: #8b98a7;
            margin-top: 4px;
        }

        .selected-file-name {
            display: none;
            margin-top: 6px;
            max-width: 100%;
            padding: 5px 10px;
            border-radius: 6px;
            background: #eaf7ef;
            color: #198754;
            font-size: 11px;
            font-weight: 600;
            overflow: hidden;
            text-overflow: ellipsis;
            white-space: nowrap;
            line-height: 1.7;
        }

        .newsletter-upload-btn {
            border-radius: 7px;
            font-weight: 600;
        }


        /* =========================================================
   NEWSLETTER DETAILS MODAL
   ========================================================= */

        #newsletterModal {
            z-index: 1055 !important;
        }

            #newsletterModal .modal-dialog {
                position: relative;
                z-index: 1056;
            }

            #newsletterModal .modal-content {
                position: relative;
                z-index: 1057;
                background: #fff;
            }

        .modal-backdrop {
            z-index: 1050 !important;
        }

        .newsletter-modal {
            position: relative;
            z-index: 1056;
            border: none;
            border-radius: 18px;
            overflow: hidden;
            background: #fff;
            box-shadow: 0 25px 70px rgba(13, 31, 60, .25);
        }


        /* =========================================================
   MODAL HEADER
   ========================================================= */

        .newsletter-modal-header {
            background: linear-gradient( 135deg, var(--brand-navy), var(--brand-deep) );
            color: #fff;
            min-height: 76px;
            padding: 12px 16px;
            display: flex;
            align-items: center;
            justify-content: space-between;
            position: relative;
            overflow: hidden;
            z-index: 2;
        }

            .newsletter-modal-header::after {
                content: "";
                position: absolute;
                width: 180px;
                height: 180px;
                right: -70px;
                top: -90px;
                border-radius: 50%;
                border: 35px solid rgba(201, 168, 76, .08);
                pointer-events: none;
            }

            .newsletter-modal-header > * {
                position: relative;
                z-index: 3;
            }

        .newsletter-modal-brand {
            display: flex;
            align-items: center;
            gap: 15px;
            position: relative;
            z-index: 3;
            min-width: 0;
        }

        .newsletter-modal-icon {
            width: 52px;
            height: 52px;
            border-radius: 13px;
            display: flex;
            align-items: center;
            justify-content: center;
            background: rgba(255, 255, 255, .12);
            border: 1px solid rgba(255, 255, 255, .2);
            color: var(--brand-gold);
            font-size: 23px;
            flex-shrink: 0;
        }

        .newsletter-modal-eyebrow {
            font-size: 10px;
            font-weight: 700;
            letter-spacing: 2px;
            color: var(--brand-gold);
            margin-bottom: 3px;
        }

        .newsletter-modal-header h4 {
            margin: 0;
            font-size: 21px;
            font-weight: 700;
            color: #fff !important;
            max-width: 600px;
            overflow: hidden;
            text-overflow: ellipsis;
            white-space: nowrap;
        }

        .newsletter-modal-header .btn-close {
            position: relative;
            z-index: 5;
            width: 18px;
            height: 18px;
            opacity: 1;
            filter: brightness(0) invert(1);
            flex-shrink: 0;
            margin-left: 10px;
        }


        /* =========================================================
   MODAL BODY
   ========================================================= */

        .newsletter-modal-body {
            padding: 12px;
            background: #f7f8fc;
        }


        /* =========================================================
   MODAL FILE PREVIEW CARD
   (file preview on top + name/date caption inside the card)
   ========================================================= */

        .newsletter-modal-picture-box {
            width: 100%;
            height: 62vh;
            min-height: 360px;
            max-height: 680px;
            background: #fff;
            border: 1px solid #e5e9f0;
            border-radius: 14px;
            margin-top: 8px;
            padding: 10px;
            display: flex;
            flex-direction: column;
            overflow: hidden;
            box-shadow: 0 3px 12px rgba(13, 31, 60, .04);
        }

        /* Newsletter cards (mobile friendly list) */
        .newsletter-item {
            position: relative;
            height: 100%;
            display: flex;
            flex-direction: column;
            gap: 8px;
            padding: 14px;
            background: #fff;
            border: 1px solid #d9e0e8;
            border-radius: 12px;
            box-shadow: 0 2px 8px rgba(25, 50, 75, .06);
        }

        .newsletter-item-date {
            font-size: 12px;
            font-weight: 700;
            color: #52667d;
            padding-right: 44px; /* room for the ID badge */
        }

            .newsletter-item-date i {
                color: var(--brand-red);
                margin-right: 4px;
            }

        .newsletter-item-desc {
            flex: 1;
            font-size: 14px;
            font-weight: 600;
            color: #183b63;
            line-height: 1.5;
            word-break: break-word;
            display: -webkit-box;
            -webkit-line-clamp: 3;
            -webkit-box-orient: vertical;
            overflow: hidden;
        }

        .newsletter-item .newsletter-actions {
            justify-content: flex-start;
        }

        /* Thumbnail strip on the card */
        .newsletter-file-links {
            display: flex;
            flex-wrap: wrap;
            gap: 8px;
        }

        .newsletter-file-links:empty {
            display: none;
        }

        .newsletter-thumb {
            position: relative;
            width: 64px;
            height: 64px;
            display: flex;
            flex-direction: column;
            align-items: center;
            justify-content: center;
            gap: 2px;
            overflow: hidden;
            border: 1px solid #dce1e8;
            border-radius: 10px;
            background: #f1f4f9;
            color: #52667d;
            font-size: 9px;
            font-weight: 800;
            letter-spacing: .5px;
            text-decoration: none;
            transition: transform .15s ease, box-shadow .15s ease;
        }

            .newsletter-thumb:hover {
                transform: translateY(-2px);
                box-shadow: 0 4px 10px rgba(25, 50, 75, .18);
            }

            .newsletter-thumb img {
                position: absolute;
                inset: 0;
                width: 100%;
                height: 100%;
                object-fit: cover;
            }

            .newsletter-thumb i {
                font-size: 22px;
            }

        .newsletter-thumb-pdf i {
            color: #c0282d;
        }

        .newsletter-thumb-xls i {
            color: #16a05d;
        }

        .newsletter-thumb-doc i {
            color: #2868e8;
        }

        .newsletter-thumb-more {
            position: absolute;
            inset: 0;
            display: flex;
            align-items: center;
            justify-content: center;
            background: rgba(13, 31, 60, .62);
            color: #fff;
            font-size: 16px;
            font-style: normal;
            font-weight: 800;
        }

        /* Multiple files: chip strip above the preview */
        .newsletter-file-list {
            flex-shrink: 0;
            display: flex;
            flex-wrap: wrap;
            gap: 6px;
            margin-bottom: 8px;
            max-height: 76px;
            overflow-y: auto;
        }

        .newsletter-file-chip {
            display: inline-flex;
            align-items: center;
            gap: 6px;
            max-width: 220px;
            padding: 4px 10px;
            border: 1px solid #dce1e8;
            border-radius: 16px;
            background: #f7f9fc;
            color: #26384d;
            font-size: 12px;
            font-weight: 600;
            cursor: pointer;
        }

            .newsletter-file-chip span {
                overflow: hidden;
                text-overflow: ellipsis;
                white-space: nowrap;
            }

            .newsletter-file-chip.active {
                background: #2868e8;
                border-color: #2868e8;
                color: #fff;
            }

        .newsletter-preview-area {
            flex: 1;
            min-height: 0;
            display: flex;
            align-items: center;
            justify-content: center;
        }

        .newsletter-preview-img {
            width: 100%;
            height: 100%;
            object-fit: contain;
            border-radius: 10px;
        }

        .newsletter-preview-frame {
            width: 100%;
            height: 100%;
            border: 0;
            border-radius: 10px;
            background: #fff;
        }

        .newsletter-file-tile {
            width: 100%;
            height: 100%;
            border-radius: 10px;
            background: #eef1f5;
            display: flex;
            align-items: center;
            justify-content: center;
            font-size: 16px;
            font-weight: 800;
            letter-spacing: 3px;
            color: #52667d;
        }

        .newsletter-file-caption {
            flex-shrink: 0;
            display: flex;
            align-items: center;
            gap: 8px;
            margin-top: 10px;
            padding-top: 10px;
            border-top: 1px solid #edf0f5;
            min-width: 0;
        }

            .newsletter-file-caption i {
                color: var(--brand-red);
                flex-shrink: 0;
            }

        .file-caption-name {
            font-size: 14px;
            font-weight: 700;
            color: var(--brand-navy);
            overflow: hidden;
            text-overflow: ellipsis;
            white-space: nowrap;
            min-width: 0;
        }

        .file-caption-date {
            font-size: 12px;
            color: #8a94a6;
            white-space: nowrap;
            margin-left: auto;
            flex-shrink: 0;
        }


        /* =========================================================
   MODAL DATE CARDS
   ========================================================= */

        .newsletter-info-card {
            background: #fff;
            border: 1px solid #e5e9f0;
            border-radius: 12px;
            padding: 12px;
            display: flex;
            align-items: center;
            gap: 13px;
            box-shadow: 0 3px 12px rgba(13, 31, 60, .04);
            transition: all .2s ease;
        }

            .newsletter-info-card:hover {
                transform: translateY(-2px);
                box-shadow: 0 7px 18px rgba(13, 31, 60, .08);
            }

        .newsletter-info-icon {
            width: 42px;
            height: 42px;
            border-radius: 10px;
            display: flex;
            align-items: center;
            justify-content: center;
            background: rgba(192, 40, 45, .08);
            color: var(--brand-red);
            font-size: 17px;
            flex-shrink: 0;
        }

        .newsletter-info-label {
            font-size: 12px;
            font-weight: 800;
            letter-spacing: 1.2px;
            color: #8a94a6;
            margin-bottom: 2px;
        }

        .newsletter-info-value {
            font-size: 15px;
            font-weight: 700;
            color: var(--brand-navy);
        }


        /* =========================================================
   MODAL DESCRIPTION
   ========================================================= */

        .newsletter-description-box {
            background: #fff;
            border: 1px solid #e5e9f0;
            border-radius: 14px;
            padding: 12px;
            box-shadow: 0 3px 12px rgba(13, 31, 60, .04);
        }

        .newsletter-description-heading {
            display: flex;
            align-items: center;
            gap: 12px;
            padding-bottom: 8px;
            margin-bottom: 8px;
            border-bottom: 1px solid #edf0f5;
        }

        .newsletter-description-icon {
            width: 40px;
            height: 40px;
            border-radius: 10px;
            display: flex;
            align-items: center;
            justify-content: center;
            background: rgba(13, 31, 60, .07);
            color: var(--brand-navy);
            font-size: 16px;
            flex-shrink: 0;
        }

        .newsletter-description-title {
            font-size: 14px;
            font-weight: 700;
            color: var(--brand-navy);
        }

        .newsletter-full-description {
            color: #596579;
            font-size: 14px;
            line-height: 1.75;
            white-space: pre-line;
            max-height: 260px;
            overflow-y: auto;
            padding-right: 8px;
        }

            .newsletter-full-description::-webkit-scrollbar {
                width: 5px;
            }

            .newsletter-full-description::-webkit-scrollbar-track {
                background: #f1f3f6;
                border-radius: 10px;
            }

            .newsletter-full-description::-webkit-scrollbar-thumb {
                background: #cbd2dc;
                border-radius: 10px;
            }


        /* =========================================================
   MODAL FOOTER
   ========================================================= */

        .newsletter-modal-footer {
            background: #fff;
            border-top: 1px solid #e9edf3;
            padding: 12px 16px;
            display: flex;
            justify-content: flex-end;
            align-items: center;
            gap: 8px;
            position: relative;
            z-index: 3;
        }


        /* =========================================================
   CLOSE / VIEW BUTTON
   ========================================================= */

        .newsletter-close-btn {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            border: 1px solid #dce1e8;
            color: #fff !important;
            border-radius: 7px;
            min-height: 30px;
            width:34px;
            font-size: 13px;
            font-weight: 600;
            text-decoration: none;
            transition: all .2s ease;
        }

            .newsletter-close-btn:hover {
                       color: #fff !important;
                transform: translateY(-1px);
                box-shadow: 0 7px 18px rgba(192, 40, 45, .32);
            }


        /* =========================================================
   DOWNLOAD BUTTON
   ========================================================= */

        .newsletter-pdf-btn {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            background: var(--brand-red);
            color: #fff !important;
            border: none;
            border-radius: 7px;
            min-height: 30px;
            width:34px;
            font-size: 13px;
            font-weight: 700;
            text-decoration: none;
            box-shadow: 0 5px 14px rgba(192, 40, 45, .25);
            transition: all .2s ease;
        }

            .newsletter-pdf-btn:hover {
                background: var(--brand-red-dk);
                color: #fff !important;
                transform: translateY(-1px);
                box-shadow: 0 7px 18px rgba(192, 40, 45, .32);
            }

        .newsletter-table tbody tr {
            cursor: pointer;
            transition: background-color .2s ease, transform .15s ease;
        }

            .newsletter-table tbody tr:hover td {
                background: #f4f7fb;
            }

            .newsletter-table tbody tr td {
                transition: background-color .2s ease;
            }


        @media (max-width: 991.98px) {

            .newsletter-upload-card {
                height: auto !important;
            }
        }


        /* =========================================================
   RESPONSIVE - MOBILE
   ========================================================= */

        @media (max-width: 576px) {

            .newsletter-upload-card {
                padding: 12px;
            }

            .newsletter-upload-title {
                font-size: 15px;
            }

            .newsletter-upload-subtitle {
                font-size: 11px;
            }


            /* Modal */

            .newsletter-modal-header {
                min-height: 68px;
                padding: 12px 15px;
            }

            .newsletter-modal-brand {
                gap: 10px;
            }

            .newsletter-modal-icon {
                width: 42px;
                height: 42px;
                border-radius: 10px;
                font-size: 18px;
            }

            .newsletter-modal-eyebrow {
                font-size: 8px;
                letter-spacing: 1.5px;
            }

            .newsletter-modal-header h4 {
                font-size: 17px;
                max-width: 220px;
            }

            .newsletter-modal-body {
                padding: 12px;
            }

            .newsletter-modal-picture-box {
                height: 52vh;
                min-height: 280px;
                padding: 8px;
            }

            .newsletter-info-card {
                padding: 10px;
            }

            .newsletter-info-icon {
                width: 38px;
                height: 38px;
            }

            .newsletter-info-value {
                font-size: 13px;
            }

            .newsletter-description-box {
                padding: 10px;
            }

            .newsletter-full-description {
                font-size: 13px;
            }

            .newsletter-modal-footer {
                padding: 13px 15px;
                flex-direction: column-reverse;
            }

            .newsletter-close-btn,
            .newsletter-pdf-btn {
                width: 100%;
                text-align: center;
            }
        }

        @media (min-width: 992px) {
            .modal-lg {
                max-width: 1000px !important;
            }
        }

        /* =========================================================
   VERY SMALL MOBILE
   ========================================================= */

        @media (max-width: 400px) {

            .newsletter-modal-header h4 {
                max-width: 175px;
                font-size: 15px;
            }

            .newsletter-modal-picture-box {
                height: 48vh;
                min-height: 260px;
            }

            .newsletter-info-card {
                gap: 8px;
            }

            .newsletter-info-label {
                font-size: 10px;
            }

            .newsletter-info-value {
                font-size: 12px;
            }
        }
    </style>

</asp:Content>


<asp:Content ID="Content2"
    ContentPlaceHolderID="MainContent"
    runat="server">

    <div class="container-fluid">

        <div class="newsletter-container">

            <div class="d-flex justify-content-between align-items-center mb-2">
                <h5 class="mb-0">News Letter
                </h5>
                <asp:HyperLink ID="hlBackToDashboard" runat="server" NavigateUrl="~/Admin/Dashboard.aspx" CssClass="btn btn-outline-secondary btn-sm" ToolTip="Back to Dashboard">
                    <i class="fa-solid fa-arrow-left"></i> Dashboard
                </asp:HyperLink>
            </div>


            <asp:Panel ID="pnlAdminUpload"
                runat="server"
                Visible="false"
                CssClass="newsletter-upload-wrapper mb-3">

                <div class="row g-3">

                    <!-- ================================================= -->
                    <!-- NEWSLETTER DETAILS + FILE UPLOAD -->
                    <!-- ================================================= -->

                    <div class="col-lg-6">

                        <div class="newsletter-upload-card h-100">


                            <div class="newsletter-details-content">

                                <div class="newsletter-details-fields">

                                    <div class="row g-2">

                                        <!-- BULLETIN NEWS -->
                                        <div class="col-12">

                                            <div class="newsletter-bulletin-box">

                                                <asp:CheckBox
                                                    ID="chkBulletInNews"
                                                    runat="server"
                                                    InputAttributes="class=form-check-input" />

                                                <div class="bulletin-content">

                                                    <label
                                                        class="bulletin-title"
                                                        for="<%= chkBulletInNews.ClientID %>">

                                                        <i class="fa-solid fa-bullhorn me-1"></i>
                                                        Bulletin News
                                                    </label>

                                                    <div class="bulletin-description">
                                                        Show this newsletter as a bulletin card (needs a title, no description)
                                                    </div>

                                                </div>

                                            </div>

                                        </div>


                                        <!-- DATE (server time, read-only) -->
                                        <div class="col-md-3">

                                            <label class="form-label fw-semibold mb-1">
                                                Date
                                            </label>

                                            <asp:TextBox
                                                ID="txtDate"
                                                runat="server"
                                                CssClass="form-control"
                                                Enabled="false">
                                            </asp:TextBox>

                                        </div>


                                        <!-- TITLE (bulletin only) -->
                                        <div class="col-md-9">

                                            <label class="form-label fw-semibold mb-1">
                                                Title
                                            </label>

                                            <asp:TextBox
                                                ID="txtNewsLetterTitle"
                                                runat="server"
                                                CssClass="form-control"
                                                Enabled="false"
                                                placeholder="Enter newsletter title">
                                            </asp:TextBox>

                                        </div>


                                        <!-- DESCRIPTION -->
                                        <div class="col-12">

                                            <label class="form-label fw-semibold mb-1">
                                                Description
                                            </label>

                                            <asp:TextBox
                                                ID="txtNewsLetterDescription"
                                                runat="server"
                                                CssClass="form-control"
                                                placeholder="Enter description"
                                                MaxLength="4000"
                                                TextMode="MultiLine"
                                                Rows="2">
                                            </asp:TextBox>

                                        </div>


                                        <!-- FILES + UPLOAD BUTTON (one line) -->
                                        <div class="col-12">

                                            <label class="form-label fw-semibold mb-1">
                                                Attachments
                                                <span class="text-muted fw-normal small">(optional)</span>
                                            </label>

                                            <div class="input-group">

                                                <asp:FileUpload
                                                    ID="fuNewsLetterFile"
                                                    runat="server"
                                                    AllowMultiple="true"
                                                    CssClass="form-control"
                                                    accept=".pdf,.doc,.docx,.xls,.xlsx,image/*" />

                                                <asp:Button
                                                    ID="btnUploadNewsLetter"
                                                    runat="server"
                                                    Text="Upload"
                                                    CssClass="btn btn-primary newsletter-upload-btn px-4"
                                                    OnClick="btnUploadNewsLetter_Click" />

                                            </div>

                                            <div class="newsletter-file-hint">
                                                <i class="fa-solid fa-paperclip me-1"></i>
                                                Several files allowed &middot; Excel, Word, PDF, image &middot; 5 MB each, 25 MB total
                                            </div>

                                            <div id="selectedFileName"
                                                class="selected-file-name">
                                            </div>

                                        </div>


                                    </div>

                                </div>

                            </div>

                        </div>

                    </div>

                </div>

            </asp:Panel>


            <div class="row">

                <asp:Repeater ID="rptBulletNews"
                    runat="server"
                    OnItemDataBound="rptBulletNews_ItemDataBound">

                    <ItemTemplate>

                        <div class="col-lg-3 col-md-4 col-sm-6 mb-3">

                            <div class="newsletter-card">


                                <div class="newsletter-title">
                                    <%# Eval("DocTitle") %>
                                </div>

                                <% if (IsAdmin) { %>
                                <span class="newsletter-id-badge" title="Folder: Admin/Documents/News/<%# Eval("Id") %>">#<%# Eval("Id") %></span>
                                <% } %>


                                <div class="newsletter-date">
                                    Uploaded On:

                                   

                                    <%# Convert.ToDateTime(Eval("UploadDate"))
        .ToString("dd-MMM-yyyy, HH:mm:ss") %>
                                </div>

                                <div class="newsletter-actions">

                                    <a id="btnViewBullet"
                                        runat="server"
                                        class="newsletter-action newsletter-view"
                                        title="View Document">
                                        <i class="fa-solid fa-eye"></i>
                                    </a>

                                    <asp:LinkButton
                                        ID="btnDownloadBullet"
                                        runat="server"
                                        CssClass="newsletter-action newsletter-download"
                                        CommandName="Download"
                                        CommandArgument='<%# Eval("Id") %>'
                                        OnCommand="DownloadNewsLetter">

                                        <i class="fa-solid fa-cloud-arrow-down"></i>

                                    </asp:LinkButton>

                                    <asp:LinkButton
                                        ID="btnDeleteBullet"
                                        runat="server"
                                        Visible="false"
                                        CssClass="newsletter-action newsletter-delete"
                                        CommandName="Delete"
                                        CommandArgument='<%# Eval("Id") %>'
                                        OnCommand="DeleteNewsLetter"
                                        OnClientClick="return ShowConfirm(this,'Delete Record?','A record that is in use cannot be deleted. Otherwise it moves to the Recycle Bin.','warning','Delete','#d33');">

                                         <i class="fa-solid fa-trash"></i>

                                    </asp:LinkButton>

                                </div>

                            </div>

                        </div>

                    </ItemTemplate>

                </asp:Repeater>

            </div>

                <asp:Repeater ID="rptNewsLetter"
                    runat="server" OnItemDataBound="rptNewsLetter_ItemDataBound">

                    <HeaderTemplate>
                        <div class="row g-3">
                    </HeaderTemplate>

                    <ItemTemplate>

                        <div class="col-12 col-md-6 col-xl-4">

                            <div class="newsletter-item">

                                <% if (IsAdmin) { %>
                                <span class="newsletter-id-badge" title="Folder: Admin/Documents/News/<%# Eval("Id") %>">#<%# Eval("Id") %></span>
                                <% } %>

                                <div class="newsletter-item-date">
                                    <i class="fa-solid fa-calendar-days"></i>
                                    <%# Convert.ToDateTime(Eval("UploadDate")).ToString("dd-MMM-yyyy, HH:mm") %>
                                </div>

                                <div class="newsletter-item-desc">
                                    <%# Eval("Description") %>
                                </div>

                                <div class="newsletter-file-links">
                                    <%# NewsletterFiles.LinksHtml(this, Eval("Id"), Eval("DocPath")) %>
                                </div>

                                <div class="newsletter-actions">

                                    <a id="btnView"
                                        runat="server"
                                        class="newsletter-action newsletter-view"
                                        title="View Document">
                                        <i class="fa-solid fa-eye"></i>
                                    </a>

                                    <asp:LinkButton
                                        ID="btnDownload"
                                        runat="server"
                                        CssClass="newsletter-action newsletter-download"
                                        CommandName="Download"
                                        CommandArgument='<%# Eval("Id") %>'
                                        OnCommand="DownloadNewsLetter">
                                        <i class="fa-solid fa-cloud-arrow-down"></i>
                                    </asp:LinkButton>

                                    <asp:LinkButton
                                        ID="btnDelete"
                                        runat="server"
                                        Visible="false"
                                        CssClass="newsletter-action newsletter-delete"
                                        CommandName="Delete"
                                        CommandArgument='<%# Eval("Id") %>'
                                        OnCommand="DeleteNewsLetter"
                                        OnClientClick="return ShowConfirm(this,'Delete Record?','A record that is in use cannot be deleted. Otherwise it moves to the Recycle Bin.','warning','Delete','#d33');">
                                        <i class="fa-solid fa-trash"></i>
                                    </asp:LinkButton>

                                </div>

                            </div>

                        </div>

                    </ItemTemplate>

                    <FooterTemplate>
                        </div>
                    </FooterTemplate>

                </asp:Repeater>

            </div>



            <asp:Panel ID="pnlPager"
                runat="server"
                Visible="false"
                CssClass="d-flex justify-content-between align-items-center mt-3">

                <asp:Label ID="lblPageInfo" runat="server" CssClass="text-muted small" />

                <div>
                    <asp:LinkButton ID="btnPrevPage" runat="server"
                        CssClass="btn btn-sm btn-outline-secondary me-1"
                        CausesValidation="false"
                        OnClick="btnPrevPage_Click">
                        <i class="fa-solid fa-chevron-left"></i> Previous
                    </asp:LinkButton>

                    <asp:LinkButton ID="btnNextPage" runat="server"
                        CssClass="btn btn-sm btn-outline-secondary"
                        CausesValidation="false"
                        OnClick="btnNextPage_Click">
                        Next <i class="fa-solid fa-chevron-right"></i>
                    </asp:LinkButton>
                </div>

            </asp:Panel>


            <asp:Panel ID="pnlNoNewsLetter"
                runat="server"
                Visible="false"
                CssClass="empty-newsletter">

                <i class="fa-regular fa-file-pdf fa-2x mb-2"></i>

                <h5>No News Letter Found</h5>

                <p>
                    No news letters are available at the moment.
               
                </p>

            </asp:Panel>



        </div>

    </div>


    <div class="modal fade"
        id="newsletterModal"
        tabindex="-1"
        aria-hidden="true">

        <div class="modal-dialog modal-dialog-centered modal-xl modal-dialog-scrollable">

            <div class="modal-content newsletter-modal">

                <div class="newsletter-modal-header">

                    <div class="newsletter-modal-brand">

                        <div class="newsletter-modal-icon">
                            <i class="fa-solid fa-newspaper"></i>
                        </div>

                        <div>

                            <div class="newsletter-modal-eyebrow">
                                KSVJ COMMUNITY
                           
                            </div>

                            <h4 id="newsletterModalTitle">KSVJ Newsletter
                            </h4>

                        </div>

                    </div>


                    <div class="newsletter-modal-date">
                        <div class="newsletter-modal-eyebrow">BROADCAST DATE</div>
                        <div id="newsletterModalUploadDate" class="newsletter-modal-date-value">-</div>
                    </div>

                    <button type="button"
                        class="btn-close btn-close-white"
                        data-bs-dismiss="modal"
                        aria-label="Close">
                    </button>

                </div>

                <div class="modal-body newsletter-modal-body">



                    <div class="row g-3">
                        <div class="col-lg-8">
                    <div class="newsletter-modal-picture-box">

                        <div id="newsletterModalFiles" class="newsletter-file-list" style="display: none"></div>

                        <div id="newsletterModalPreview" class="newsletter-preview-area"></div>

                        <div class="newsletter-file-caption">
                            <i id="newsletterModalFileIcon" class="fa-regular fa-file"></i>
                            <span id="newsletterModalFileName" class="file-caption-name">-</span>
                            <span id="newsletterModalFileDate" class="file-caption-date"></span>
                        </div>

                    </div>
                        </div>
                        <div class="col-lg-4 d-flex flex-column gap-3 order-lg-2">

                    <div class="newsletter-description-box">

                        <div class="newsletter-description-heading">

                            <div class="newsletter-description-icon">

                                <i class="fa-solid fa-align-left"></i>

                            </div>

                            <div>

                                <div class="newsletter-info-label">
                                    DESCRIPTION
                               
                                </div>

                                <div class="newsletter-description-title">
                                    Community Announcement
                               
                                </div>

                            </div>

                        </div>


                        <div id="newsletterModalDescription"
                            class="newsletter-full-description">
                        </div>

                    </div>
                        </div>
                    </div>

                </div>

                <div class="newsletter-modal-footer">
                    <a id="newsletterModalView" href="#" target="_blank" class="newsletter-close-btn newsletter-view d-none">
                        <i class="fa-solid fa-eye "></i>
    </a>
                    <a id="newsletterModalDownload" href="#" download class="newsletter-pdf-btn">
                        <i class="fa-solid fa-cloud-arrow-down"></i>
    </a>
                </div>

            </div>

        </div>

    </div>

    <script>

        document.addEventListener("DOMContentLoaded", function () {



            const allowedExtensions = [
                ".pdf",
                ".doc", ".docx",
                ".xls", ".xlsx",
                ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".tif", ".tiff"
            ];

            // keep in sync with code-behind
            const maxFileSize = 5 * 1024 * 1024;    // per file
            const maxTotalSize = 25 * 1024 * 1024;  // per upload
            const maxFiles = 10;

            const fileInput =
                document.getElementById("<%= fuNewsLetterFile.ClientID %>");

            const fileName =
                document.getElementById("selectedFileName");

            function escapeHtml(text) {

                const div =
                    document.createElement("div");

                div.textContent = text;

                return div.innerHTML;

            }

            if (fileInput) {

                fileInput.addEventListener("change", function () {

                    fileName.style.display = "none";

                    if (!this.files || this.files.length === 0)
                        return;

                    if (this.files.length > maxFiles) {

                        toastr.error("You can upload at most " + maxFiles + " files at a time.");

                        this.value = "";

                        return;
                    }

                    let total = 0;

                    for (const file of this.files) {

                        const dot = file.name.lastIndexOf(".");

                        const ext =
                            dot >= 0
                                ? file.name.substring(dot).toLowerCase()
                                : "";

                        if (!allowedExtensions.includes(ext)) {

                            toastr.error("Only Excel, Word, PDF and image files are allowed.");

                            this.value = "";

                            return;
                        }

                        if (file.size > maxFileSize) {

                            toastr.error(file.name + " exceeds 5 MB.");

                            this.value = "";

                            return;
                        }

                        total += file.size;
                    }

                    if (total > maxTotalSize) {

                        toastr.error("Total size must not exceed 25 MB.");

                        this.value = "";

                        return;
                    }

                    fileName.style.display = "block";

                    fileName.innerHTML = Array.from(this.files).map(function (f) {
                        return '<i class="fa-solid fa-circle-check me-1"></i> ' + escapeHtml(f.name);
                    }).join("<br />");

                });

            }

            const bulletinCheckBox =
                document.getElementById("<%= chkBulletInNews.ClientID %>");

            const titleInput =
                document.getElementById("<%= txtNewsLetterTitle.ClientID %>");

            const descriptionInput =
                document.getElementById("<%= txtNewsLetterDescription.ClientID %>");

            function toggleBulletFields() {

                if (bulletinCheckBox.checked) {

                    // Bulletin: title required, description not allowed
                    titleInput.disabled = false;
                    titleInput.placeholder = "Enter news letter title";

                    descriptionInput.disabled = true;
                    descriptionInput.value = "";
                    descriptionInput.placeholder = "Not allowed for bulletin news";

                } else {

                    // Normal: description allowed, title not needed
                    titleInput.disabled = true;
                    titleInput.value = "";
                    titleInput.placeholder = "Only required for bulletin news";

                    descriptionInput.disabled = false;
                    descriptionInput.placeholder = "Enter description";

                }
            }

            if (bulletinCheckBox && titleInput && descriptionInput) {

                bulletinCheckBox.addEventListener("change", toggleBulletFields);

                // Set initial state
                toggleBulletFields();

            }

        });

    </script>

    <script src="<%= ResolveUrl("~/js/newsletter-modal.js") %>"></script>



 
</asp:Content>
