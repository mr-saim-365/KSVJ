<%@ Page Language="C#" AutoEventWireup="true" CodeFile="Default.aspx.cs" Inherits="Default" %>

<!DOCTYPE html>
<html xmlns="http://www.w3.org/1999/xhtml">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1.0" />
    <title>KSVJ &ndash; Kathiawar Sunni Vohra Jamat</title>
    <meta name="description" content="Official portal of the Kathiawar Sunni Vohra Jamat (KSVJ): newsletters, bulletins and secure sign-in for members." />
    <link rel="icon" type="image/jpeg" href="Images/Jamaat-Logo.jpeg" />

    <link rel="stylesheet" href="~/lib/bootstrap/bootstrap.min.css" runat="server" />
    <link rel="stylesheet" href="~/lib/fontawesome/css/all.min.css" runat="server" />

    <script src="lib/bootstrap/bootstrap.bundle.min.js"></script>
    <script src="js/no-autocomplete.js"></script>

    <style>
        :root {
            --brand-navy: #0d1f3c;
            --brand-deep: #162847;
            --brand-red: #c0282d;
            --brand-red-dk: #96141a;
            --brand-gold: #c9a84c;
            --surface: #f7f8fc;
            --card-bg: #ffffff;
            --text-main: #1a1f2e;
            --text-muted: #6b7280;
            --border: #e5e9f0;
        }

        * {
            box-sizing: border-box;
        }

        html,
        body {
            margin: 0;
            padding: 0;
        }

        body {
            font-family: "Segoe UI", Arial, Helvetica, sans-serif;
            color: var(--text-main);
            background: var(--surface);
            line-height: 1.6;
        }

        a {
            text-decoration: none;
        }


        /* =========================================================
       TOP BAR
       ========================================================= */

        .topbar {
            position: absolute;
            top: 0;
            left: 0;
            right: 0;
            z-index: 5;
            display: flex;
            align-items: center;
            justify-content: space-between;
            padding: 18px 40px;
        }

        .topbar-brand {
            display: flex;
            align-items: center;
            gap: 12px;
            color: #fff;
        }

            .topbar-brand img {
                width: 44px;
                height: 44px;
                border-radius: 50%;
                object-fit: cover;
                border: 2px solid var(--brand-gold);
                background: #fff;
            }

            .topbar-brand span {
                font-size: 20px;
                font-weight: 700;
                letter-spacing: 1px;
            }

        .topbar .btn-login-sm {
            padding: 10px 22px;
            border-radius: 6px;
            background: var(--brand-red);
            color: #fff;
            font-weight: 600;
            font-size: 14px;
            transition: background .2s ease;
        }

            .topbar .btn-login-sm:hover {
                background: var(--brand-red-dk);
            }


        /* =========================================================
       HERO
       ========================================================= */

        .hero {
            position: relative;
            display: flex;
            align-items: center;
            justify-content: center;
            text-align: center;
            padding: 80px 20px 40px;
            color: #fff;
            background: linear-gradient( 135deg, var(--brand-navy) 0%, var(--brand-deep) 55%, #0a1830 100% );
            overflow: hidden;
        }

            .hero::before {
                content: "";
                position: absolute;
                inset: 0;
                background-image: repeating-linear-gradient( 45deg, rgba(201,168,76,.05) 0px, rgba(201,168,76,.05) 1px, transparent 1px, transparent 42px ), repeating-linear-gradient( -45deg, rgba(201,168,76,.05) 0px, rgba(201,168,76,.05) 1px, transparent 1px, transparent 42px );
                pointer-events: none;
            }

        .hero-inner {
            position: relative;
            z-index: 2;
            max-width: 760px;
        }

        .hero-logo {
            width: 110px;
            height: 110px;
            border-radius: 50%;
            object-fit: cover;
            border: 4px solid var(--brand-gold);
            background: #fff;
            box-shadow: 0 10px 30px rgba(0,0,0,.35);
            margin-bottom: 12px;
        }

        .hero h1 {
            margin: 0 0 6px;
            font-size: 52px;
            font-weight: 800;
            letter-spacing: 2px;
        }

        .hero .subtitle {
            margin: 0 0 22px;
            font-size: 19px;
            font-weight: 500;
            color: var(--brand-gold);
        }

        .hero-divider {
            width: 70px;
            height: 3px;
            background: var(--brand-gold);
            border: none;
            margin: 0 auto 16px;
            border-radius: 2px;
        }

        .hero p.lead {
            margin: 0 auto 38px;
            max-width: 620px;
            font-size: 17px;
            color: rgba(255,255,255,.85);
        }

        .btn-login {
            display: inline-block;
            padding: 15px 46px;
            border-radius: 8px;
            background: var(--brand-red);
            color: #fff;
            font-size: 17px;
            font-weight: 700;
            letter-spacing: .5px;
            box-shadow: 0 8px 22px rgba(192,40,45,.4);
            transition: transform .18s ease, background .2s ease, box-shadow .2s ease;
        }

            .btn-login:hover {
                background: var(--brand-red-dk);
                transform: translateY(-2px);
                box-shadow: 0 12px 28px rgba(192,40,45,.5);
            }

        .hero .scroll-hint {
            position: absolute;
            bottom: 26px;
            left: 50%;
            transform: translateX(-50%);
            color: rgba(255,255,255,.6);
            font-size: 13px;
            z-index: 2;
        }


        /* =========================================================
       FEATURES
       ========================================================= */

        .features {
            max-width: 1080px;
            margin: 0 auto;
            padding: 60px 20px;
            display: grid;
            grid-template-columns: repeat(3, 1fr);
            gap: 28px;
        }

        .feature-card {
            background: var(--card-bg);
            border: 1px solid var(--border);
            border-radius: 12px;
            padding: 32px 26px;
            text-align: center;
            box-shadow: 0 4px 14px rgba(13,31,60,.05);
            transition: transform .18s ease, box-shadow .2s ease;
        }

            .feature-card:hover {
                transform: translateY(-4px);
                box-shadow: 0 10px 26px rgba(13,31,60,.12);
            }

        .feature-icon {
            width: 58px;
            height: 58px;
            margin: 0 auto 18px;
            border-radius: 50%;
            display: flex;
            align-items: center;
            justify-content: center;
            font-size: 26px;
            color: #fff;
            background: var(--brand-navy);
        }

        .feature-card h3 {
            margin: 0 0 10px;
            font-size: 19px;
            color: var(--brand-navy);
        }

        .feature-card p {
            margin: 0;
            font-size: 15px;
            color: var(--text-muted);
        }


        /* =========================================================
       NEWSLETTER SECTION
       ========================================================= */

        .newsletter-section {
            margin: 0 auto;
            padding: 60px 40px 0;
        }

        .newsletter-heading {
            text-align: center;
            margin-bottom: 15px;
        }

            .newsletter-heading .eyebrow {
                display: inline-block;
                color: var(--brand-red);
                font-size: 13px;
                font-weight: 700;
                text-transform: uppercase;
                letter-spacing: 2px;
                margin-bottom: 6px;
            }

            .newsletter-heading h2 {
                margin: 0 0 8px;
                color: var(--brand-navy);
                font-size: 34px;
                font-weight: 800;
            }

            .newsletter-heading p {
                margin: 0;
                color: var(--text-muted);
                font-size: 15px;
            }


        .bulletin-row {
            margin-bottom: 55px;
        }

            .bulletin-row > .row {
                row-gap: 18px;
            }

        .newsletter-table-wrapper {
            background: #fff;
            border: 1px solid var(--border);
            border-radius: 14px;
            overflow: hidden;
            box-shadow: 0 6px 20px rgba(13,31,60,.07);
        }

        .newsletter-grid {
            width: 100%;
            border-collapse: collapse;
            table-layout: fixed;
        }

            .newsletter-grid th {
                background: var(--brand-navy);
                color: #fff;
                padding: 6px 8px;
                font-size: 13px;
                font-weight: 700;
                text-align: left;
                border: none;
                white-space: nowrap;
            }

            .newsletter-grid td {
                padding: 3px;
                border-bottom: 1px solid var(--border);
                color: var(--text-main);
                font-size: 14px;
                vertical-align: middle;
            }

            .newsletter-grid tr:last-child td {
                border-bottom: none;
            }

            .newsletter-grid tr:hover td {
                background: #fafbfe;
            }


            /* GridView column widths */

            .newsletter-grid th:nth-child(1),
            .newsletter-grid td:nth-child(1) {
                width: 7%;
                text-align: center;
            }

            .newsletter-grid th:nth-child(2),
            .newsletter-grid td:nth-child(2) {
                width: 8%;
            }

            .newsletter-grid th:nth-child(3),
            .newsletter-grid td:nth-child(3) {
                width: 50%;
            }

            .newsletter-grid th:nth-child(4),
            .newsletter-grid td:nth-child(4) {
                width: 10%;
                text-align: center;
            }



        /* Newsletter title & description */

        .newsletter-title {
            font-weight: 700;
            color: var(--brand-navy);
        }

        .newsletter-description {
            color: var(--text-muted);
            line-height: 1.5;
        }


        /* PDF button */

        .btn-view-pdf {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            gap: 6px;
            padding: 8px 14px;
            border-radius: 6px;
            background: var(--brand-red);
            color: #fff !important;
            font-size: 13px;
            font-weight: 700;
            transition: all .2s ease;
            white-space: nowrap;
        }

            .btn-view-pdf:hover {
                background: var(--brand-red-dk);
                transform: translateY(-1px);
            }



        .newsletter-subheading {
            margin-top: 10px;
            margin-bottom: 20px;
        }


        .newsletter-empty {
            text-align: center;
            padding: 40px 20px;
            color: var(--text-muted);
        }


        .site-footer {
            background: var(--brand-navy);
            color: rgba(255,255,255,.75);
            text-align: center;
            padding: 26px 20px;
            font-size: 14px;
        }

            .site-footer a {
                color: var(--brand-gold);
            }


        @media (max-width: 900px) {

            .bulletin-row {
                grid-template-columns: repeat(2, 1fr);
            }

            .features {
                grid-template-columns: 1fr;
            }
        }


        @media (max-width: 768px) {

            .newsletter-section {
                padding: 55px 15px 0;
            }

            .newsletter-heading h2 {
                font-size: 28px;
            }

            .newsletter-table-wrapper {
                overflow-x: auto;
            }

            .newsletter-grid {
                min-width: 850px;
            }
        }


        @media (max-width: 600px) {

            .bulletin-row {
                grid-template-columns: 1fr;
            }

            .bulletin-card-header {
                padding: 12px 15px;
            }

            .bulletin-card-body {
                padding: 20px 15px;
            }

            .bulletin-card-footer {
                padding: 0 15px 15px;
            }

            .content-section-heading h3 {
                font-size: 19px;
            }
        }


        @media (max-width: 560px) {

            .topbar {
                padding: 14px 18px;
            }

            .topbar-brand span {
                font-size: 17px;
            }

            .hero h1 {
                font-size: 38px;
            }

            .hero .subtitle {
                font-size: 16px;
            }
        }


        .newsletter-card {
            background: linear-gradient(135deg, #edf3fa, #d5e0ee);
            border: 1px solid #d0d8e2;
            border-radius: 9px;
            padding: 15px;
            text-align: center;
            height: 100%;
            box-shadow: 0 2px 5px rgba(0,0,0,.08);
            display: flex;
            align-items: center;
            gap: 12px;
            flex-direction: column;
            transition: transform 0.25s ease, box-shadow 0.25s ease, border-color 0.25s ease, background 0.25s ease;
        }

            /* Hover Effect */
            .newsletter-card:hover {
                transform: translateY(-7px);
                background: linear-gradient(135deg, #f4f8fd, #dce8f6);
                box-shadow: 0 12px 28px rgba(24, 59, 99, 0.18), 0 0 0 3px rgba(40, 104, 232, 0.06);
            }

        .newsletter-title {
            font-size: 20px;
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
            margin-top: 5px;
            display: flex;
            justify-content: center;
            gap: 6px;
        }

        .newsletter-action {
            width: 34px;
            height: 30px;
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

        /* Page links under the newsletter cards */
        .newsletter-pager {
            display: flex;
            justify-content: center;
            align-items: center;
            flex-wrap: wrap;
            gap: 12px;
            margin: 22px 0 6px;
        }

        .pg-btn {
            padding: 7px 16px;
            border: 1px solid #d9e0e8;
            border-radius: 8px;
            background: #fff;
            color: #0d1f3c;
            font-size: 14px;
            font-weight: 600;
        }

        a.pg-btn:hover {
            background: #0d1f3c;
            color: #fff;
        }

        .pg-off {
            opacity: .45;
        }

        .pg-info {
            font-size: 13px;
            color: #6b7280;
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
            cursor: pointer;
            transition: box-shadow .2s ease, transform .15s ease;
        }

            .newsletter-item:hover {
                box-shadow: 0 6px 18px rgba(25, 50, 75, .12);
                transform: translateY(-2px);
            }

        .newsletter-item-date {
            font-size: 12px;
            font-weight: 700;
            color: #52667d;
        }

            .newsletter-item-date i {
                color: var(--brand-red, #c0282d);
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
            display: inline-flex !important;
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
            display: inline-flex !important;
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

        /* Mobile */

        @media (max-width: 576px) {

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
</head>
<body>

    <form id="form1" runat="server" autocomplete="off">
        <header class="topbar">
            <div class="topbar-brand">
                <img src="Images/Jamaat-Logo.jpeg" alt="KSVJ Logo" />
                <span>KSVJ</span>
            </div>

            <div>
                            <a class="btn btn-danger" href="Login">Login</a>

            <a href="PublicDonation.aspx" class="btn btn-danger">
    Donate Now
</a>
            </div>

        </header>

        <section class="hero">
            <div class="hero-inner">
                <img src="Images/Jamaat-Logo.jpeg" alt="KSVJ Logo" class="hero-logo" />
                <h1>KSVJ</h1>
                <p class="subtitle">Kathiawar Sunni Vohra Jamat</p>
                <hr class="hero-divider" />
                <p class="lead">
                    Welcome to the official portal of the Kathiawar Sunni Vohra Jamat &mdash;
               serving our community with unity, care, and dedication. Manage your
               membership, contributions, and community services all in one secure place.
          
                </p>

            </div>
        </section>

        <section class="newsletter-section">

            <!-- Section Heading -->
            <div class="newsletter-heading">
                <span class="eyebrow">Stay Updated</span>

                <h2>Newsletters &amp; Bulletins</h2>

                <p>
                    View the latest announcements, newsletters and community updates from KSVJ.
                </p>
            </div>


            <asp:Panel ID="pnlBulletins" runat="server">

                <div class="newsletter-heading">
                    <span class="eyebrow">Bullet News</span>
                    <h2>Latest Bulletins</h2>
                </div>

                <div class="bulletin-row">

                    <div class="row justify-content-center">

                        <asp:Repeater ID="rptBulletins" runat="server">

                            <ItemTemplate>

                                <div class="col-lg-3 col-md-4 col-sm-6">

                                    <div class="newsletter-card">

                                        <div class="newsletter-title">
                                            <%# GetNewsletterTitle(Eval("DocTitle")) %>
                                        </div>


                                        <div class="newsletter-date">
                                            Brodcast Date:
                            <%# Eval("UploadDate") == DBNull.Value
                                ? ""
                                : Convert.ToDateTime(Eval("UploadDate"))
                                    .ToString("dd-MMM-yyyy, HH:mm:ss") %>
                                        </div>

                                        <div class="newsletter-actions">

                                            <a href="#"
                                                class="newsletter-action newsletter-view"
                                                title="View Document"
                                                onclick='<%# Server.HtmlEncode(BuildModalJs(Eval("DocTitle"), Eval("UploadDate"), Eval("Description"), Eval("Id"), Eval("DocPath"))) %> return false;'>
                                                <i class="fa-solid fa-eye"></i>
                                            </a>

                                            <a href='<%# GetDownloadUrl(Eval("Id")) %>'
                                                class='newsletter-action newsletter-download <%# HasAnyDoc(Eval("Id"), Eval("DocPath")) ? "" : "d-none" %>'
                                                title="Download (zip if several files)">
                                                <i class="fa-solid fa-cloud-arrow-down"></i>
                                            </a>

                                        </div>

                                    </div>

                                </div>

                            </ItemTemplate>

                        </asp:Repeater>

                    </div>

                </div>

            </asp:Panel>


            <asp:Panel ID="pnlNewsletters" runat="server">

                <div class="newsletter-heading newsletter-subheading">
                    <span class="eyebrow">Newsletters</span>
                    <h2>Community Newsletters</h2>
                </div>

                <asp:Repeater ID="rptNewsletters" runat="server">

                    <HeaderTemplate>
                        <div class="row g-3">
                    </HeaderTemplate>

                    <ItemTemplate>

                        <div class="col-12 col-md-6 col-lg-4">

                            <div class="newsletter-item" role="button" tabindex="0" onkeydown="if(event.target===this&amp;&amp;(event.key==='Enter'||event.key===' ')){event.preventDefault();this.click();}"
                                onclick='<%# Server.HtmlEncode(BuildModalJs(Eval("DocTitle"), Eval("UploadDate"), Eval("Description"), Eval("Id"), Eval("DocPath"))) %>'>

                                <div class="newsletter-item-date">
                                    <i class="fa-solid fa-calendar-days"></i>
                                    <%# Eval("UploadDate") == DBNull.Value
                                        ? ""
                                        : Convert.ToDateTime(Eval("UploadDate")).ToString("dd-MMM-yyyy") %>
                                </div>

                                <div class="newsletter-item-desc">
                                    <%# GetNewsletterDescription(Eval("Description")) %>
                                </div>

                                <div class="newsletter-file-links">
                                    <%# GetFileLinksHtml(Eval("Id"), Eval("DocPath")) %>
                                </div>

                                <div class="newsletter-actions" onclick="event.stopPropagation();">

                                    <a href="#"
                                        class="newsletter-action newsletter-view"
                                        title="View Document"
                                        onclick='<%# Server.HtmlEncode(BuildModalJs(Eval("DocTitle"), Eval("UploadDate"), Eval("Description"), Eval("Id"), Eval("DocPath"))) %> return false;'>
                                        <i class="fa-solid fa-eye"></i>
                                    </a>

                                    <a href='<%# GetDownloadUrl(Eval("Id")) %>'
                                        class='newsletter-action newsletter-download <%# HasAnyDoc(Eval("Id"), Eval("DocPath")) ? "" : "d-none" %>'
                                        title="Download (zip if several files)">
                                        <i class="fa-solid fa-cloud-arrow-down"></i>
                                    </a>

                                </div>

                            </div>

                        </div>

                    </ItemTemplate>

                    <FooterTemplate>
                        </div>
                    </FooterTemplate>

                </asp:Repeater>
<asp:Literal ID="litNewsPager" runat="server" />

            </asp:Panel>


            <!-- No Data -->

            <asp:Panel
                ID="pnlNoNewsletters"
                runat="server"
                CssClass="newsletter-empty"
                Visible="false">
                No newsletters or bulletins are available at the moment.

            </asp:Panel>

        </section>

        <section class="features">
            <div class="feature-card">
                <div class="feature-icon">&#128101;</div>
                <h3>Community &amp; Members</h3>
                <p>A connected platform bringing the Jamaat together and keeping member records organised and up to date.</p>
            </div>
            <div class="feature-card">
                <div class="feature-icon">&#128179;</div>
                <h3>Contributions</h3>
                <p>Track memberships, donations, and contributions with a clear and transparent record for every member.</p>
            </div>
            <div class="feature-card">
                <div class="feature-icon">&#128274;</div>
                <h3>Secure Access</h3>
                <p>Dedicated, role-based sign-in for members and administrators keeps your information safe and private.</p>
            </div>
        </section>



        <footer class="site-footer">
            &copy; <%= DateTime.Now.Year %> Kathiawar Sunni Vohra Jamat (KSVJ). All rights reserved.
       &nbsp;&middot;&nbsp; Need help? <a href="tel:02134931434">021-34931434</a>
        </footer>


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
    </form>



<script src="<%= ResolveUrl("~/js/newsletter-modal.js") %>"></script>

</body>




</html>
