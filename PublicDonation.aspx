<%@ Page Language="C#" AutoEventWireup="true" CodeFile="PublicDonation.aspx.cs" Inherits="PublicDonation" %>

<!DOCTYPE html>
<html lang="en">
<head runat="server">
    <meta charset="utf-8" />
    <title>Donate | Kathiawar Sunni Vohra Jamat</title>
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <meta name="description" content="Make a secure donation to Kathiawar Sunni Vohra Jamat (KSVJ)." />
    <meta name="theme-color" content="#0f1d33" />
    <link rel="icon" type="image/jpeg" href="~/Images/Jamaat-Logo.jpeg" runat="server" />

    <link href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.3/dist/css/bootstrap.min.css" rel="stylesheet" />
    <link rel="stylesheet" href="~/lib/fontawesome/css/all.min.css" runat="server" />
    <link rel="preconnect" href="https://fonts.googleapis.com" />
    <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin="anonymous" />
    <link href="https://fonts.googleapis.com/css2?family=Inter:wght@400;500;600;700&family=Poppins:wght@500;600;700&display=swap" rel="stylesheet" />
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/chosen/1.8.7/chosen.min.css" />
    <link rel="stylesheet" href="https://cdnjs.cloudflare.com/ajax/libs/jqueryui/1.13.3/themes/base/jquery-ui.min.css" />

    <style>
        :root {
            --navy: #0f1d33;
            --navy-2: #1c3258;
            --brand: #b32132;
            --brand-dark: #8f1a28;
            --brand-soft: #fbeef0;
            --ink: #1c2738;
            --muted: #6b778c;
            --line: #e4e9f1;
            --bg: #f4f6fb;
            --success: #1f8a4c;
            --success-soft: #e9f7ef;
            --warn: #b7791f;
            --warn-soft: #fff7e6;
            --radius: 16px;
            --shadow: 0 10px 40px rgba(15, 29, 51, .08);
            --shadow-sm: 0 2px 10px rgba(15, 29, 51, .06);
        }

        * { box-sizing: border-box; }
        html { scroll-behavior: smooth; }
        body {
            background: var(--bg);
            color: var(--ink);
            font-family: Inter, system-ui, -apple-system, "Segoe UI", Arial, sans-serif;
            font-size: 15px;
            -webkit-font-smoothing: antialiased;
            min-height: 100vh;
            display: flex;
            flex-direction: column;
        }
        #form1 { flex: 1; display: flex; flex-direction: column; }
        h1, h2, h3, h4, h5 { font-family: Poppins, Inter, sans-serif; color: var(--navy); }

        /* ---------- Header + hero ---------- */
        .site-header {
            background: var(--navy);
            position: relative;
            z-index: 2;
        }
        .site-header .inner {
            display: flex; align-items: center; justify-content: space-between;
            padding: 8px 0;
        }
        .brand { display: flex; align-items: center; gap: 12px; color: #fff; text-decoration: none; }
        .brand img { width: 42px; height: 42px; border-radius: 10px; object-fit: cover; background: #fff; }
        .brand-name { font-family: Poppins, sans-serif; font-weight: 700; font-size: 18px; line-height: 1.1; }
        .brand-sub { font-size: 12px; color: rgba(255,255,255,.65); letter-spacing: .3px; }
        .btn-ghost-light {
            color: #fff; border: 1px solid rgba(255,255,255,.25); border-radius: 999px;
            padding: 7px 16px; font-size: 13px; font-weight: 600; text-decoration: none;
            transition: background .2s;
        }
        .btn-ghost-light:hover { background: rgba(255,255,255,.1); color: #fff; }

        .hero {
            background:
                radial-gradient(1200px 400px at 85% -10%, rgba(179,33,50,.45), transparent 60%),
                linear-gradient(160deg, var(--navy) 0%, var(--navy-2) 100%);
            color: #fff;
            padding: 4px 0 52px;
            text-align: center;
        }
        .hero .eyebrow {
            display: inline-flex; align-items: center; gap: 8px;
            background: rgba(255,255,255,.1); border: 1px solid rgba(255,255,255,.15);
            padding: 6px 14px; border-radius: 999px; font-size: 12.5px; font-weight: 600;
            letter-spacing: .4px; text-transform: uppercase;
        }
        .hero h1 { color: #fff; font-size: clamp(20px, 3vw, 26px); font-weight: 700; margin: 0; }
        .hero p { color: rgba(255,255,255,.75); max-width: 620px; margin: 4px auto 0; font-size: 13.5px; }

        .page-body { margin-top: -30px; position: relative; z-index: 1; padding-bottom: 50px; flex: 1; }

        /* ---------- Stepper ---------- */
        .stepper {
            display: flex; justify-content: center; gap: 0;
            background: #fff; border-radius: 999px; box-shadow: var(--shadow);
            padding: 6px 12px; max-width: 560px; margin: 0 auto 16px;
        }
        .step { display: flex; align-items: center; gap: 10px; flex: 1; justify-content: center; color: var(--muted); font-weight: 600; font-size: 13.5px; position: relative; }
        .step + .step::before {
            content: ""; position: absolute; left: -18%; width: 36%; top: 50%;
            height: 2px; background: var(--line);
        }
        .step + .step.active::before, .step + .step.done::before { background: var(--brand); }
        .step .dot {
            width: 26px; height: 26px; border-radius: 50%; display: grid; place-items: center;
            background: var(--bg); border: 2px solid var(--line); font-size: 13px; flex-shrink: 0;
            transition: all .2s;
        }
        .step.active { color: var(--navy); }
        .step.active .dot { background: var(--brand); border-color: var(--brand); color: #fff; box-shadow: 0 0 0 5px rgba(179,33,50,.12); }
        .step.done .dot { background: var(--success); border-color: var(--success); color: #fff; }
        .step.done .num { display: none; }
        .step:not(.done) .chk { display: none; }
        @media (max-width: 575px) {
            .step .label { display: none; }
            .stepper { max-width: 240px; }
            .step + .step::before { left: -25%; width: 50%; }
        }

        /* ---------- Cards ---------- */
        .card-x {
            background: #fff; border-radius: var(--radius); box-shadow: var(--shadow);
            border: 1px solid rgba(15,29,51,.04);
        }
        .card-x .card-x-body { padding: 28px; }
        @media (min-width: 768px) { .card-x .card-x-body { padding: 36px; } }
        .narrow { max-width: 540px; margin: 0 auto; }

        .icon-badge {
            width: 56px; height: 56px; border-radius: 16px; display: grid; place-items: center;
            background: var(--brand-soft); color: var(--brand); font-size: 22px; margin-bottom: 18px;
        }
        .card-title-x { font-size: 22px; font-weight: 700; margin-bottom: 6px; }
        .card-sub { color: var(--muted); margin-bottom: 24px; }

        .section-head {
            display: flex; align-items: center; gap: 10px;
            font-family: Poppins, sans-serif; font-weight: 600; color: var(--navy);
            font-size: 16px; margin: 30px 0 16px;
        }
        .section-head:first-child { margin-top: 0; }
        .section-head .n {
            width: 26px; height: 26px; border-radius: 8px; background: var(--navy); color: #fff;
            display: grid; place-items: center; font-size: 12px;
        }
        .section-head::after { content: ""; flex: 1; height: 1px; background: var(--line); }

        /* ---------- Form controls ---------- */
        .form-label { font-weight: 600; color: #34445b; font-size: 13.5px; margin-bottom: 6px; }
        .form-label .req { color: var(--brand); }
        .form-label .opt { color: var(--muted); font-weight: 400; font-size: 12px; }
        .form-control, .form-select {
            border: 1.5px solid var(--line); border-radius: 10px; min-height: 46px;
            padding: 10px 14px; font-size: 15px; color: var(--ink); background-color: #fff;
            transition: border-color .15s, box-shadow .15s;
        }
        textarea.form-control { min-height: auto; resize: vertical; }
        .form-control:focus, .form-select:focus {
            border-color: var(--brand); box-shadow: 0 0 0 4px rgba(179,33,50,.1);
        }
        .form-control[readonly] { background: #f7f9fc; color: var(--muted); }
        .form-control::placeholder { color: #a5aebd; }

        /* ---------- Compact sizing ---------- */
        body { font-size: 14px; }
        .card-x .card-x-body { padding: 20px 22px !important; }
        .card-title-x { font-size: 20px !important; margin-bottom: 2px !important; }
        .card-sub { font-size: 13px !important; margin-bottom: 12px !important; }
        .section-head { font-size: 14.5px; margin: 16px 0 10px; }
        .section-head .n { width: 24px; height: 24px; font-size: 12px; }
        .form-label { font-size: 12.5px; margin-bottom: 3px; }
        .form-control, .form-select { padding: 6px 11px; font-size: 14px; border-radius: 8px; }
        .input-prefix { border-radius: 8px; }
        .input-prefix .form-control { font-size: 14px; min-width: 0; }
        .input-prefix .pre { padding: 0 11px; font-size: 12px; }
        .row.g-3 { --bs-gutter-y: .6rem; --bs-gutter-x: .8rem; }
        .pay-options { padding-top: 2px; gap: 4px 18px; }
        .pay-options label { font-size: 13.5px; }
        .receipt-box .rb-left { padding: 12px 14px; }
        .btn-ksvj { padding: 9px 20px; font-size: 14px; }
        .declaration { padding: 10px 12px; font-size: 13px; }
        .welcome { padding: 10px 16px !important; }
        .welcome .hello { font-size: 15px; }
        .bank-card, .side-card { font-size: 13px; }

        .input-icon { position: relative; }
        .input-icon > i {
            position: absolute; left: 14px; top: 50%; transform: translateY(-50%);
            color: #9aa5b5; pointer-events: none; font-size: 14px;
        }
        .input-icon > .form-control { padding-left: 40px; }
        .input-icon.textarea > i { top: 16px; transform: none; }

        .input-prefix { display: flex; border: 1.5px solid var(--line); border-radius: 10px; overflow: hidden; transition: border-color .15s, box-shadow .15s; background: #fff; }
        .input-prefix:focus-within { border-color: var(--brand); box-shadow: 0 0 0 4px rgba(179,33,50,.1); }
        .input-prefix .pre { background: #f3f5f9; color: var(--muted); font-weight: 700; font-size: 13px; padding: 0 14px; display: grid; place-items: center; border-right: 1.5px solid var(--line); }
        .input-prefix .form-control { border: 0; box-shadow: none !important; border-radius: 0; font-weight: 600; font-size: 17px; }

        .num-input, .num-int { text-align: right; }

        .field-msg { display: none; color: var(--brand); font-size: 12.5px; margin-top: 6px; font-weight: 500; }
        .field.has-error .field-msg { display: block; }
        .field.has-error .form-control,
        .field.has-error .input-prefix,
        .field.has-error .chosen-container .chosen-single,
        .field.has-error .receipt-box { border-color: var(--brand) !important; background-color: #fffafa; }

        .hint { color: var(--muted); font-size: 12.5px; margin-top: 6px; }

        /* OTP */
        .otp-input {
            text-align: center; font-size: 28px !important; letter-spacing: 14px; font-weight: 700;
            font-family: "Courier New", monospace; min-height: 64px !important; padding-left: 28px !important;
        }

        /* Payment-for options */
        .pay-options { display: flex; flex-wrap: wrap; align-items: center; gap: 6px 22px; padding-top: 6px; }
        .pay-options span { display: inline-flex; align-items: center; gap: 7px; }
        .pay-options input[type=radio] { width: 16px; height: 16px; margin: 0; accent-color: var(--brand); cursor: pointer; }
        .pay-options label { margin: 0; cursor: pointer; font-size: 14px; font-weight: 500; color: var(--ink); }

        /* Quick amounts */
        .chips { display: flex; flex-wrap: wrap; gap: 8px; margin-top: 10px; }
        .chip {
            border: 1.5px solid var(--line); background: #fff; color: var(--ink);
            border-radius: 999px; padding: 6px 14px; font-size: 13px; font-weight: 600;
            cursor: pointer; transition: all .15s;
        }
        .chip:hover { border-color: var(--brand); color: var(--brand); }
        .chip.active { background: var(--brand); border-color: var(--brand); color: #fff; }

        /* Receipt upload */
        .receipt-box {
            display: flex; align-items: stretch; border: 1.5px dashed #cfd7e3; border-radius: 12px;
            background: #f8fafc; min-height: 130px; transition: border-color .2s, background .2s;
        }
        .receipt-box.drag { border-color: #3b8ec2; background: #eef6fc; }
        .receipt-box.has-file { border-style: solid; border-color: #bfdcef; background: #fff; }
        .rb-left {
            flex: 0 0 46%; padding: 14px 16px; display: flex; flex-direction: column;
            justify-content: center; gap: 8px; border-right: 1px solid var(--line);
        }
        .rb-input { position: absolute; width: 1px; height: 1px; opacity: 0; overflow: hidden; }
        .btn-attach {
            display: inline-flex; align-items: center; justify-content: center; gap: 8px; align-self: flex-start;
            background: #b32132; color: #fff; border-radius: 8px; padding: 9px 18px; font-weight: 600; font-size: 14px;
            cursor: pointer; margin: 0; transition: background .2s, transform .1s; user-select: none;
        }
        .btn-attach:active { transform: translateY(1px); }
        .rb-input:focus-visible + .btn-attach { box-shadow: 0 0 0 4px rgba(59,142,194,.25); }
        .rb-status { font-size: 13px; color: var(--muted); word-break: break-all; }
        .rb-status .nm { color: var(--navy); font-weight: 600; }
        .rb-remove {
            background: none; border: 0; padding: 0; color: var(--brand); font-size: 12.5px;
            font-weight: 600; cursor: pointer; align-self: flex-start; display: none;
        }
        .receipt-box.has-file .rb-remove { display: inline-block; }
        .rb-right {
            flex: 1; display: flex; align-items: center; justify-content: center; padding: 12px;
            text-align: center; color: #9aa5b5; font-size: 13px; min-width: 0;
        }
        .rb-empty i { font-size: 22px; display: block; margin-bottom: 8px; color: #8f9aab; }
        .rb-preview { display: none; max-width: 100%; }
        .receipt-box.has-file .rb-empty { display: none; }
        .receipt-box.has-file .rb-preview { display: block; }
        .rb-preview img {
            max-width: 100%; max-height: 110px; border-radius: 8px; border: 1px solid var(--line);
            box-shadow: var(--shadow-sm); cursor: zoom-in; display: block; margin: 0 auto;
        }
        .rb-pdf { display: flex; flex-direction: column; align-items: center; gap: 6px; color: var(--navy); font-weight: 600; }
        .rb-pdf i { font-size: 34px; color: var(--brand); }
        .rb-help { font-size: 12.5px; color: var(--muted); margin-top: 8px; }
        @media (max-width: 575px) {
            .receipt-box { flex-direction: column; }
            .rb-left { flex: none; border-right: 0; border-bottom: 1px solid var(--line); }
            .rb-right { min-height: 110px; }
        }

        /* Declaration */
        .declaration {
            display: flex; gap: 12px; align-items: flex-start; background: #f7f9fc;
            border: 1.5px solid var(--line); border-radius: 12px; padding: 14px 16px; cursor: pointer;
        }
        .declaration input[type=checkbox] {
            width: 20px; height: 20px; margin-top: 1px; accent-color: var(--brand); cursor: pointer; flex-shrink: 0;
        }
        .declaration label { cursor: pointer; margin: 0; color: #34445b; }
        .field.has-error .declaration { border-color: var(--brand); background: #fffafa; }

        /* Buttons */
        .btn-ksvj {
            background: var(--brand); color: #fff; border: 0; border-radius: 10px;
            padding: 13px 26px; font-weight: 600; font-size: 15px; letter-spacing: .2px;
            box-shadow: 0 6px 18px rgba(179,33,50,.25); transition: all .2s; position: relative;
        }
        .btn-ksvj:hover, .btn-ksvj:focus { background: var(--brand-dark); color: #fff; transform: translateY(-1px); }
        .btn-ksvj:active { transform: translateY(0); }
        .btn-soft {
            background: #fff; color: var(--navy); border: 1.5px solid var(--line); border-radius: 10px;
            padding: 12px 20px; font-weight: 600; font-size: 14px; transition: all .2s;
        }
        .btn-soft:hover { border-color: var(--navy); color: var(--navy); background: #fff; }
        .btn-soft:disabled { opacity: .55; cursor: not-allowed; }
        .btn-block { width: 100%; }

        .is-loading { pointer-events: none; color: transparent !important; }
        .is-loading::after {
            content: ""; position: absolute; left: 50%; top: 50%; width: 20px; height: 20px;
            margin: -10px 0 0 -10px; border: 2.5px solid rgba(255,255,255,.4); border-top-color: #fff;
            border-radius: 50%; animation: spin .7s linear infinite;
        }
        @keyframes spin { to { transform: rotate(360deg); } }

        /* Alerts (set from code-behind) */
        .ksvj-alert {
            display: flex !important; align-items: flex-start; gap: 12px; border-radius: 12px;
            padding: 14px 18px; margin: 0 auto 22px; font-weight: 500; box-shadow: var(--shadow-sm);
            max-width: 1100px; animation: slideIn .3s ease;
        }
        .ksvj-alert::before { font-family: "Font Awesome 6 Free", "Font Awesome 5 Free"; font-weight: 900; font-size: 18px; line-height: 1.2; }
        .ksvj-alert-error { background: #fdecee; color: #8f1a28; border: 1px solid #f5c2c8; }
        .ksvj-alert-error::before { content: "\f06a"; }
        .ksvj-alert-success { background: var(--success-soft); color: #17673a; border: 1px solid #bfe5cd; }
        .ksvj-alert-success::before { content: "\f058"; }
        @keyframes slideIn { from { opacity: 0; transform: translateY(-6px); } to { opacity: 1; transform: none; } }

        .trust-row { display: flex; justify-content: center; flex-wrap: wrap; gap: 22px; margin-top: 22px; color: var(--muted); font-size: 13px; }
        .trust-row i { color: var(--success); margin-right: 6px; }

        /* ---------- Dashboard ---------- */
        .welcome {
            display: flex; align-items: center; gap: 16px; padding: 18px 22px; margin-bottom: 24px;
        }
        .avatar {
            width: 52px; height: 52px; border-radius: 50%; display: grid; place-items: center;
            background: linear-gradient(135deg, var(--brand), #d9475a); color: #fff;
            font-family: Poppins, sans-serif; font-weight: 700; font-size: 18px; flex-shrink: 0;
        }
        .welcome .who { flex: 1; min-width: 0; }
        .welcome .hello { font-family: Poppins, sans-serif; font-weight: 600; font-size: 17px; color: var(--navy); }
        .welcome .mail { color: var(--muted); font-size: 13px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
        .verified-tag {
            display: inline-flex; align-items: center; gap: 5px; background: var(--success-soft);
            color: var(--success); font-size: 11.5px; font-weight: 700; padding: 3px 9px; border-radius: 999px;
            margin-left: 6px; vertical-align: middle;
        }
        .link-signout { color: var(--muted); font-size: 13px; font-weight: 600; text-decoration: none; white-space: nowrap; }
        .link-signout:hover { color: var(--brand); }

        .sticky-side { position: sticky; top: 20px; }

        .bank-card {
            background: linear-gradient(150deg, var(--navy) 0%, var(--navy-2) 100%);
            color: #fff; border-radius: var(--radius); padding: 24px; box-shadow: var(--shadow);
            position: relative; overflow: hidden;
        }
        .bank-card::after {
            content: ""; position: absolute; right: -60px; top: -60px; width: 180px; height: 180px;
            border-radius: 50%; background: rgba(179,33,50,.35); filter: blur(10px);
        }
        .bank-card > * { position: relative; z-index: 1; }
        .bank-card .bk-title { font-family: Poppins, sans-serif; font-weight: 600; font-size: 15px; margin-bottom: 4px; color: #fff; }
        .bank-card .bk-sub { font-size: 12.5px; color: rgba(255,255,255,.65); margin-bottom: 18px; }
        .bk-row { padding: 11px 0; border-top: 1px solid rgba(255,255,255,.1); }
        .bk-label { font-size: 11.5px; text-transform: uppercase; letter-spacing: .6px; color: rgba(255,255,255,.55); }
        .bk-val-wrap { display: flex; align-items: center; justify-content: space-between; gap: 10px; }
        .bk-val { font-weight: 600; font-size: 14.5px; overflow-wrap: anywhere; }
        .bk-val.mono { font-family: "Courier New", monospace; font-size: 15.5px; letter-spacing: .5px; }
        .copy-btn {
            border: 1px solid rgba(255,255,255,.2); background: rgba(255,255,255,.08); color: #fff;
            border-radius: 8px; font-size: 12px; padding: 5px 10px; white-space: nowrap; cursor: pointer;
            transition: all .15s; flex-shrink: 0;
        }
        .copy-btn:hover { background: rgba(255,255,255,.18); }
        .copy-btn.copied { background: var(--success); border-color: var(--success); }

        .how-card { padding: 22px 24px; margin-top: 18px; }
        .how-card h6 { font-family: Poppins, sans-serif; font-weight: 600; color: var(--navy); margin-bottom: 14px; }
        .how-list { list-style: none; padding: 0; margin: 0; counter-reset: how; }
        .how-list li { position: relative; padding-left: 38px; margin-bottom: 14px; font-size: 13.5px; color: #4a5568; }
        .how-list li:last-child { margin-bottom: 0; }
        .how-list li::before {
            counter-increment: how; content: counter(how); position: absolute; left: 0; top: -2px;
            width: 26px; height: 26px; border-radius: 50%; background: var(--brand-soft); color: var(--brand);
            font-weight: 700; font-size: 12px; display: grid; place-items: center;
        }
        .how-list strong { color: var(--navy); display: block; font-size: 13.5px; }

        /* History */
        .history-head { display: flex; align-items: center; justify-content: space-between; gap: 10px; margin-bottom: 16px; }
        .history-head h4 { margin: 0; font-size: 18px; font-weight: 600; }
        .count-pill { background: var(--bg); color: var(--muted); border-radius: 999px; padding: 4px 12px; font-size: 12.5px; font-weight: 600; }
        .history-table { margin: 0; border-collapse: separate; border-spacing: 0; width: 100%; }
        .history-table thead th, .history-table th {
            background: #f7f9fc; color: var(--muted); font-size: 11.5px; text-transform: uppercase;
            letter-spacing: .6px; font-weight: 700; padding: 12px 16px; border: 0; border-bottom: 1px solid var(--line);
            white-space: nowrap;
        }
        .history-table td { padding: 14px 16px; border: 0; border-bottom: 1px solid var(--line); vertical-align: middle; white-space: nowrap; font-size: 14px; }
        .history-table tr:last-child td { border-bottom: 0; }
        .history-table tbody tr { transition: background .15s; }
        .history-table tbody tr:hover { background: #fafbfd; }
        .history-table td:first-child { font-weight: 700; color: var(--navy); font-family: "Courier New", monospace; }
        .history-table .amt { text-align: right; font-weight: 600; }
        .history-table th.amt { text-align: right; }
        .table-wrap { border: 1px solid var(--line); border-radius: 12px; overflow-x: auto; }

        .status-pill { display: inline-flex; align-items: center; gap: 6px; padding: 4px 11px; border-radius: 999px; font-size: 12px; font-weight: 700; }
        .status-pill::before { content: ""; width: 7px; height: 7px; border-radius: 50%; background: currentColor; }
        .status-pending { background: var(--warn-soft); color: var(--warn); }
        .status-verified { background: var(--success-soft); color: var(--success); }
        .status-rejected { background: #fdecee; color: var(--brand); }

        .btn-view {
            display: inline-flex; align-items: center; gap: 6px; color: var(--navy); background: var(--bg);
            border-radius: 8px; padding: 6px 12px; font-size: 13px; font-weight: 600; text-decoration: none;
        }
        .btn-view:hover { background: var(--navy); color: #fff; }

        .empty-state { text-align: center; padding: 34px 20px; }
        .empty-state .ic { width: 64px; height: 64px; border-radius: 50%; background: var(--bg); display: grid; place-items: center; margin: 0 auto 14px; color: #9aa5b5; font-size: 24px; }
        .empty-state h6 { color: var(--navy); font-weight: 600; }
        .empty-state p { color: var(--muted); margin: 0; font-size: 14px; }

        /* Success + slip */
        .success-hero { text-align: center; padding: 10px 0 24px; }
        .success-check {
            width: 72px; height: 72px; border-radius: 50%; background: var(--success-soft); color: var(--success);
            display: grid; place-items: center; font-size: 32px; margin: 0 auto 16px;
            animation: pop .4s cubic-bezier(.2, 1.6, .5, 1);
        }
        @keyframes pop { from { transform: scale(.4); opacity: 0; } to { transform: scale(1); opacity: 1; } }
        .success-hero h3 { font-weight: 700; font-size: 22px; }
        .success-hero p { color: var(--muted); max-width: 440px; margin: 0 auto; }
        .ref-box {
            display: inline-flex; align-items: center; gap: 10px; margin-top: 16px; background: var(--bg);
            border: 1.5px dashed #cfd7e3; padding: 10px 18px; border-radius: 12px;
        }
        .ref-box .lbl { font-size: 12px; color: var(--muted); text-transform: uppercase; letter-spacing: .5px; }
        .ref-box .val { font-family: "Courier New", monospace; font-weight: 700; font-size: 17px; color: var(--navy); }

        .slip { border: 1px solid var(--line); border-radius: 14px; padding: 26px; background: #fff; }
        .slip-heading { text-align: center; padding-bottom: 16px; margin-bottom: 18px; border-bottom: 2px solid var(--brand); }
        .slip-heading h5 { font-weight: 700; margin-bottom: 2px; letter-spacing: .4px; }
        .slip-heading div { color: var(--muted); font-size: 13px; }
        .slip-note {
            background: var(--warn-soft); color: #7a5414; border: 1px solid #f3dca8; border-radius: 10px;
            padding: 10px 14px; font-size: 13px; text-align: center; margin-bottom: 16px;
        }
        .slip-table { width: 100%; }
        .slip-table td { padding: 11px 4px; border-bottom: 1px solid var(--line); font-size: 14px; }
        .slip-table tr:last-child td { border-bottom: 0; }
        .slip-table td:first-child { color: var(--muted); width: 42%; }
        .slip-table td:last-child { font-weight: 600; color: var(--navy); text-align: right; }
        .slip-foot { font-size: 12px; color: var(--muted); margin: 16px 0 0; text-align: center; }

        /* Footer */
        .site-footer { text-align: center; color: var(--muted); font-size: 12.5px; padding: 22px 0 28px; }

        /* ---------- Chosen ---------- */
        .chosen-container { font-size: 15px; }
        .chosen-container-single .chosen-single {
            height: 46px; line-height: 43px; border: 1.5px solid var(--line); border-radius: 10px;
            background: #fff; box-shadow: none; padding: 0 0 0 14px; color: var(--ink);
        }
        .chosen-container-single .chosen-single span { margin-right: 32px; }
        .chosen-container-single .chosen-default { color: #a5aebd; }
        .chosen-container-single .chosen-single div { width: 38px; top: 0; right: 0; height: 100%; }
        .chosen-container-single .chosen-single div b { background: none !important; position: relative; }
        .chosen-container-single .chosen-single div b::after {
            content: ""; position: absolute; left: 50%; top: 50%; width: 8px; height: 8px;
            border-right: 2px solid #8a94a6; border-bottom: 2px solid #8a94a6;
            transform: translate(-50%, -70%) rotate(45deg); transition: transform .2s;
        }
        .chosen-container-active.chosen-with-drop .chosen-single div b::after {
            border-color: var(--brand); transform: translate(-50%, -20%) rotate(-135deg);
        }
        .chosen-container-single .chosen-single abbr { top: 15px; right: 34px; }
        .chosen-container-active .chosen-single,
        .chosen-container-active.chosen-with-drop .chosen-single {
            border-color: var(--brand); box-shadow: 0 0 0 4px rgba(179,33,50,.1); background: #fff;
        }
        .chosen-container-active.chosen-with-drop .chosen-single { border-radius: 10px 10px 0 0; }
        .chosen-container .chosen-drop { border: 1.5px solid var(--brand); border-top: 0; border-radius: 0 0 10px 10px; box-shadow: var(--shadow); }
        .chosen-container .chosen-search { padding: 8px; }
        .chosen-container .chosen-search input[type=text] {
            border: 1.5px solid var(--line); border-radius: 8px; padding: 8px 12px; height: auto;
            background: #fff !important; font-size: 14px; outline: none;
        }
        .chosen-container .chosen-search input[type=text]:focus { border-color: var(--brand); }
        .chosen-container .chosen-results { margin: 0 6px 6px; padding: 0; max-height: 260px; }
        .chosen-container .chosen-results li { border-radius: 6px; }
        .chosen-container .chosen-results li { padding: 9px 12px; }
        .chosen-container .chosen-results li.highlighted { background: var(--brand); }

        /* ---------- jQuery UI datepicker ---------- */
        .ui-datepicker {
            width: 310px; border: 0 !important; border-radius: 14px; box-shadow: 0 14px 40px rgba(15,29,51,.18);
            padding: 10px; font-family: Inter, sans-serif; font-size: 13.5px; z-index: 20 !important; background: #fff;
        }
        .ui-datepicker .ui-datepicker-header {
            background: var(--navy); border: 0; border-radius: 10px; color: #fff; padding: 8px 0; position: relative;
        }
        .ui-datepicker .ui-datepicker-title {
            margin: 0 44px; display: flex; gap: 6px; justify-content: center; line-height: 1;
        }
        .ui-datepicker select.ui-datepicker-month,
        .ui-datepicker select.ui-datepicker-year {
            flex: 1; width: auto; margin: 0; height: 32px; padding: 0 6px; border: 0; border-radius: 7px;
            background: #fff; color: var(--navy); font-weight: 600; font-size: 13.5px; cursor: pointer; outline: none;
        }
        /* prev / next: hide jQuery UI's dark sprite, draw white chevrons */
        .ui-datepicker .ui-datepicker-prev,
        .ui-datepicker .ui-datepicker-next,
        .ui-datepicker .ui-datepicker-prev-hover,
        .ui-datepicker .ui-datepicker-next-hover {
            top: 50% !important; transform: translateY(-50%); width: 32px; height: 32px;
            border: 0 !important; border-radius: 8px; background: rgba(255,255,255,.12) !important; cursor: pointer;
        }
        .ui-datepicker .ui-datepicker-prev, .ui-datepicker .ui-datepicker-prev-hover { left: 6px !important; }
        .ui-datepicker .ui-datepicker-next, .ui-datepicker .ui-datepicker-next-hover { right: 6px !important; }
        .ui-datepicker .ui-datepicker-prev-hover, .ui-datepicker .ui-datepicker-next-hover { background: rgba(255,255,255,.28) !important; }
        .ui-datepicker .ui-datepicker-prev .ui-icon,
        .ui-datepicker .ui-datepicker-next .ui-icon { display: none; }
        .ui-datepicker .ui-datepicker-prev::after,
        .ui-datepicker .ui-datepicker-next::after {
            content: ""; position: absolute; left: 50%; top: 50%; width: 8px; height: 8px;
            border-left: 2px solid #fff; border-bottom: 2px solid #fff;
        }
        .ui-datepicker .ui-datepicker-prev::after { transform: translate(-30%, -50%) rotate(45deg); }
        .ui-datepicker .ui-datepicker-next::after { transform: translate(-70%, -50%) rotate(-135deg); }
        .ui-datepicker .ui-state-disabled.ui-datepicker-prev,
        .ui-datepicker .ui-state-disabled.ui-datepicker-next { opacity: .3; cursor: default; }

        .ui-datepicker table { margin: 8px 0 0; font-size: 13.5px; }
        .ui-datepicker th { color: var(--muted); font-weight: 600; font-size: 12px; padding: 6px 0; }
        .ui-datepicker td { padding: 2px; }
        .ui-datepicker td a, .ui-datepicker td span { padding: 6px 0 !important; }
        .ui-datepicker .ui-state-default { border: 0 !important; background: transparent !important; text-align: center; border-radius: 8px; color: var(--ink); }
        .ui-datepicker .ui-state-hover { background: var(--brand-soft) !important; color: var(--brand) !important; }
        .ui-datepicker .ui-state-highlight { background: var(--bg) !important; color: var(--navy); font-weight: 700; }
        .ui-datepicker .ui-state-active { background: var(--brand) !important; color: #fff !important; font-weight: 700; }
        .ui-datepicker .ui-datepicker-other-month .ui-state-default { color: #b8c0cc; }
        .ui-datepicker .ui-state-disabled { opacity: .35; }
        .ui-datepicker .ui-datepicker-week-col { color: #aab3c0; font-size: 11px; }

        /* ---------- Print: only the slip ---------- */
        .slip-logo { width: 54px; height: 54px; border-radius: 12px; object-fit: cover; margin-bottom: 8px; }

        /* ---------- Print: only the slip, in normal flow ---------- */
        @page { size: A4 portrait; margin: 14mm; }
        @media print {
            * { -webkit-print-color-adjust: exact; print-color-adjust: exact; }
            html, body { background: #fff !important; }
            body { display: block; min-height: 0; font-size: 13px; }
            #form1 { display: block; }

            /* everything except the slip is removed from layout (not just made invisible) */
            .no-print, .ksvj-alert, .ui-datepicker, .chosen-drop { display: none !important; }

            /* undo the screen layout tricks: negative margin over the hero, columns, cards */
            .page-body { margin: 0 !important; padding: 0 !important; }
            .container { max-width: none !important; width: 100% !important; padding: 0 !important; }
            .row { display: block !important; margin: 0 !important; }
            .row > * { width: 100% !important; max-width: none !important; padding: 0 !important; flex: none !important; }
            .card-x { box-shadow: none !important; border: 0 !important; border-radius: 0 !important; background: none !important; }
            .card-x .card-x-body { padding: 0 !important; }

            .slip { border: 0; padding: 0; border-radius: 0; max-width: 680px; margin: 0 auto; page-break-inside: avoid; }
            .slip-heading { padding-top: 0; }
            .slip-table td { padding: 10px 4px; }
        }

        /* ---------- Compact sizing (part 2: loaded after the base rules) ---------- */
        .receipt-box { min-height: 84px; border-radius: 10px; }
        .rb-left { padding: 10px 14px; gap: 5px; }
        .rb-empty i { font-size: 18px; margin-bottom: 4px; }
        .rb-help { font-size: 12px; margin-top: 4px; }
        .declaration { padding: 9px 12px; border-radius: 10px; gap: 10px; }
        .btn-ksvj { padding: 9px 20px; }
        .bank-card { padding: 16px 18px; }
        .bank-card .bk-sub { margin-bottom: 8px; }
        .bk-row { padding: 7px 0; }
        .bk-val { font-size: 13.5px; }
        .bk-val.mono { font-size: 14px; }
        .how-card { padding: 14px 18px; margin-top: 12px; }
        .how-card h6 { margin-bottom: 8px; }
        .how-list li { margin-bottom: 8px; font-size: 12.5px; }
        .how-list strong { font-size: 13px; }
        .history-head { margin-bottom: 8px; }
        .history-head h4 { font-size: 16px; }
        .history-table td { padding: 8px 12px; font-size: 13px; }
        .history-table th { padding: 8px 12px; font-size: 11.5px; }
        .btn-view { padding: 5px 11px !important; font-size: 12.5px !important; }
        .page-body { padding-bottom: 24px; }
        .site-footer { padding: 12px 0 !important; font-size: 12.5px; }
    </style>
</head>
<body>
<form id="form1" runat="server" novalidate="novalidate">

    <!-- ================= HEADER ================= -->
    <header class="site-header no-print">
        <div class="container inner">
            <a href="Default.aspx" class="brand">
                <img src="<%= ResolveUrl("~/Images/Jamaat-Logo.jpeg") %>" alt="KSVJ logo" />
                <div>
                    <div class="brand-name">KSVJ</div>
                    <div class="brand-sub">Kathiawar Sunni Vohra Jamat</div>
                </div>
            </a>
            <a href="Default.aspx" class="btn-ghost-light"><i class="fa-solid fa-house me-1"></i><span class="d-none d-sm-inline">Home</span></a>
        </div>
    </header>

    <section class="hero no-print">
        <div class="container">
            <h1>Support your community</h1>
        </div>
    </section>

    <main class="page-body">
        <div class="container" style="max-width:1140px;">

            <!-- Stepper -->
            <div class="stepper no-print" aria-label="Progress">
                <div class="step <%= StepClass(1) %>">
                    <span class="dot"><span class="num">1</span><i class="fa-solid fa-check chk"></i></span>
                    <span class="label">Your details</span>
                </div>
                <div class="step <%= StepClass(2) %>">
                    <span class="dot"><span class="num">2</span><i class="fa-solid fa-check chk"></i></span>
                    <span class="label">Verify email</span>
                </div>
                <div class="step <%= StepClass(3) %>">
                    <span class="dot"><span class="num">3</span><i class="fa-solid fa-check chk"></i></span>
                    <span class="label">Donate</span>
                </div>
            </div>

            <asp:Label ID="lblMessage" runat="server" EnableViewState="false" />

            <!-- ================= STEP 1: IDENTITY ================= -->
            <asp:Panel ID="pnlIdentity" runat="server" CssClass="narrow">
                <div class="card-x">
                    <div class="card-x-body">
                        <div class="icon-badge"><i class="fa-solid fa-user-shield"></i></div>
                        <h2 class="card-title-x">Let's get started</h2>
                        <p class="card-sub">
                            Enter your name and email. We'll send a one-time code to confirm it's you,
                            then show your donation history and the donation form.
                        </p>

                        <div class="field mb-3">
                            <label class="form-label" for="<%= txtIdentityName.ClientID %>">Full name <span class="req">*</span></label>
                            <div class="input-icon">
                                <i class="fa-regular fa-user"></i>
                                <asp:TextBox ID="txtIdentityName" runat="server" CssClass="form-control"
                                    MaxLength="150" placeholder="e.g. Muhammad Ali" autocomplete="name" />
                            </div>
                            <div class="field-msg"></div>
                        </div>

                        <div class="field mb-4">
                            <label class="form-label" for="<%= txtIdentityEmail.ClientID %>">Email address <span class="req">*</span></label>
                            <div class="input-icon">
                                <i class="fa-regular fa-envelope"></i>
                                <asp:TextBox ID="txtIdentityEmail" runat="server" CssClass="form-control"
                                    TextMode="Email" MaxLength="200" placeholder="you@example.com" autocomplete="email" />
                            </div>
                            <div class="field-msg"></div>
                        </div>

                        <asp:Button ID="btnSendOtp" runat="server"
                            Text="Send verification code"
                            CssClass="btn btn-ksvj btn-block"
                            data-validate="identity" data-loading="1"
                            OnClick="btnSendOtp_Click" />
                    </div>
                </div>

                <div class="trust-row">
                    <span><i class="fa-solid fa-lock"></i>Secure verification</span>
                    <span><i class="fa-solid fa-building-columns"></i>Official Jamat account</span>
                    <span><i class="fa-solid fa-receipt"></i>Instant submission slip</span>
                </div>
            </asp:Panel>

            <!-- ================= STEP 2: OTP ================= -->
            <asp:Panel ID="pnlOtp" runat="server" Visible="false" CssClass="narrow">
                <div class="card-x">
                    <div class="card-x-body text-center">
                        <div class="icon-badge mx-auto"><i class="fa-solid fa-envelope-open-text"></i></div>
                        <h2 class="card-title-x">Check your inbox</h2>
                        <p class="card-sub">
                            We sent a 6-digit code to<br />
                            <asp:Label ID="lblOtpEmail" runat="server" CssClass="fw-semibold text-dark" />
                        </p>

                        <div class="field mb-4 text-start">
                            <label class="form-label visually-hidden" for="<%= txtOtp.ClientID %>">Verification code</label>
                            <asp:TextBox ID="txtOtp" runat="server"
                                CssClass="form-control otp-input" MaxLength="6"
                                inputmode="numeric" autocomplete="one-time-code" placeholder="&#8226;&#8226;&#8226;&#8226;&#8226;&#8226;" />
                            <div class="field-msg text-center"></div>
                            <div class="hint text-center"><i class="fa-regular fa-clock me-1"></i>The code expires in 5 minutes.</div>
                        </div>

                        <asp:Button ID="btnVerifyOtp" runat="server"
                            Text="Verify and continue"
                            CssClass="btn btn-ksvj btn-block"
                            data-validate="otp" data-loading="1"
                            OnClick="btnVerifyOtp_Click" />

                        <div class="d-flex gap-2 mt-3">
                            <asp:Button ID="btnResendOtp" runat="server"
                                Text="Resend code"
                                CssClass="btn btn-soft flex-fill"
                                CausesValidation="false"
                                OnClick="btnResendOtp_Click" />
                            <asp:Button ID="btnChangeEmail" runat="server"
                                Text="Change email"
                                CssClass="btn btn-soft flex-fill"
                                CausesValidation="false"
                                OnClick="btnChangeEmail_Click" />
                        </div>
                        <p class="hint mt-3 mb-0">Can't find it? Check your spam or junk folder.</p>
                    </div>
                </div>
            </asp:Panel>

            <!-- ================= STEP 3: DASHBOARD ================= -->
            <asp:Panel ID="pnlDonorDashboard" runat="server" Visible="false">

                <!-- Welcome bar -->
                <div class="card-x welcome no-print">
                    <div class="avatar" id="avatarInitials">K</div>
                    <div class="who">
                        <div class="hello">
                            Assalam-o-Alaikum, <asp:Label ID="lblVerifiedName" runat="server" />
                            <span class="verified-tag"><i class="fa-solid fa-circle-check"></i>Verified</span>
                        </div>
                        <div class="mail"><asp:Label ID="lblVerifiedEmail" runat="server" /></div>
                    </div>
                    <asp:LinkButton ID="btnSignOut" runat="server" CssClass="link-signout"
                        CausesValidation="false" OnClick="btnSignOut_Click">
                        <i class="fa-solid fa-arrow-right-from-bracket me-1"></i><span class="d-none d-sm-inline">Not you? Sign out</span>
                    </asp:LinkButton>
                </div>

                <div class="row g-4">

                    <!-- LEFT: form or slip -->
                    <div class="col-lg-8">

                        <!-- DONATION FORM -->
                        <asp:Panel ID="pnlDonationForm" runat="server" CssClass="card-x">
                            <div class="card-x-body">
                                <h2 class="card-title-x">Make a donation</h2>
                                <p class="card-sub">
                                    Transfer to the official account, then share the payment details below.
                                </p>

                                <!-- Donation details -->
                                <div class="section-head"><span class="n">1</span>Donation details</div>
                                <div class="row g-3">
                                    <div class="col-12 field">
                                        <label class="form-label">Payment for <span class="req">*</span></label>
                                        <asp:RadioButtonList ID="rblPaymentFor" runat="server"
                                            RepeatLayout="Flow" RepeatDirection="Horizontal" CssClass="pay-options" />
                                        <div class="field-msg"></div>
                                    </div>
                                    <div class="col-md-4 field">
                                        <label class="form-label" for="<%= txtPaymentDate.ClientID %>">Payment date <span class="req">*</span></label>
                                        <div class="input-icon">
                                            <i class="fa-regular fa-calendar"></i>
                                            <asp:TextBox ID="txtPaymentDate" runat="server"
                                                CssClass="form-control calendar" placeholder="dd-mm-yyyy" autocomplete="off" />
                                        </div>
                                        <div class="field-msg"></div>
                                    </div>
                                    <div class="col-md-4 field">
                                        <label class="form-label" for="<%= txtAmount.ClientID %>">Amount <span class="req">*</span></label>
                                        <div class="input-prefix">
                                            <span class="pre">PKR</span>
                                            <asp:TextBox ID="txtAmount" runat="server"
                                                CssClass="form-control num-input" placeholder="0.00" />
                                        </div>
                                        <div class="field-msg"></div>
                                    </div>
                                    <div class="col-md-4 field">
                                        <label class="form-label" for="<%= txtMobile.ClientID %>">Mobile number <span class="opt">(optional, with country code)</span></label>
                                        <asp:TextBox ID="txtMobile" runat="server" CssClass="form-control" MaxLength="30"
                                            placeholder="+92 3XX XXXXXXX" inputmode="tel" autocomplete="tel" />
                                        <div class="field-msg"></div>
                                    </div>
                                    <div class="col-12">
                                        <label class="form-label" for="<%= txtRemarks.ClientID %>">Any Note <span class="opt">(optional)</span></label>
                                        <asp:TextBox ID="txtRemarks" runat="server" CssClass="form-control"
                                            TextMode="MultiLine" Rows="2" MaxLength="1000"
                                            placeholder="Anything we should know, e.g. donating on behalf of a family member" />
                                    </div>
                                </div>

                                <!-- Receipt -->
                                <div class="section-head"><span class="n">2</span>Payment Detail</div>
                                <div class="field">
                                    <label class="form-label">Payment receipt <span class="req">*</span></label>
                                    <div class="receipt-box" id="receiptBox">
                                        <div class="rb-left">
                                            <asp:FileUpload ID="fuReceipt" runat="server" CssClass="rb-input" accept=".jpg,.jpeg,.png,.pdf" />
                                            <label class="btn-attach" for="<%= fuReceipt.ClientID %>">
                                                <i class="fa-solid fa-paperclip"></i>Attach Payment Receipt
                                            </label>
                                            <div class="rb-status" id="rbStatus">No file chosen</div>
                                            <button type="button" class="rb-remove" id="rbRemove"><i class="fa-solid fa-xmark me-1"></i>Remove</button>
                                        </div>
                                        <div class="rb-right">
                                            <div class="rb-empty">
                                                <i class="fa-regular fa-image"></i>
                                                Attached receipt will show here
                                            </div>
                                            <div class="rb-preview" id="rbPreview"></div>
                                        </div>
                                    </div>
                                    <div class="rb-help">Bank transaction receipt or payment confirmation. JPG, PNG or PDF, up to 5 MB.</div>
                                    <div class="field-msg"></div>
                                </div>

                                <div class="field mt-4">
                                    <div class="declaration" onclick="if(event.target.tagName!=='INPUT'&&event.target.tagName!=='LABEL'){var c=document.getElementById('<%= chkDeclaration.ClientID %>');c.checked=!c.checked;c.dispatchEvent(new Event('change',{bubbles:true}));}">
                                        <asp:CheckBox ID="chkDeclaration" runat="server" />
                                        <label for="<%= chkDeclaration.ClientID %>">
                                            I confirm the payment details above are correct and the transfer has been made
                                            to the official KSVJ account.
                                        </label>
                                    </div>
                                    <div class="field-msg"></div>
                                </div>

                                <asp:Button ID="btnSubmit" runat="server"
                                    Text="Submit donation"
                                    CssClass="btn btn-ksvj btn-block mt-4"
                                    data-validate="donation" data-loading="1"
                                    OnClick="btnSubmit_Click" />
                            </div>
                        </asp:Panel>
                    </div>

                    <!-- RIGHT: bank + how it works -->
                    <div class="col-lg-4 no-print">
                        <div class="sticky-side">
                            <div class="bank-card">
                                <div class="bk-title"><i class="fa-solid fa-building-columns me-2"></i>Official donation account</div>
                                <div class="bk-sub">Please transfer only to this account.</div>

                                <div class="bk-row">
                                    <div class="bk-label">Account title</div>
                                    <div class="bk-val">Kathiawar Sunni Vohra Jamat (General Fund)</div>
                                </div>
                                <div class="bk-row">
                                    <div class="bk-label">Bank</div>
                                    <div class="bk-val">Meezan Bank Ltd. &ndash; Dhoraji Branch, Karachi</div>
                                </div>
                                <div class="bk-row">
                                    <div class="bk-label">Account number</div>
                                    <div class="bk-val-wrap">
                                        <div class="bk-val mono">0122-0100004301</div>
                                        <button type="button" class="copy-btn" data-copy="01220100004301"><i class="fa-regular fa-copy me-1"></i>Copy</button>
                                    </div>
                                </div>
                                <div class="bk-row">
                                    <div class="bk-label">IBAN</div>
                                    <div class="bk-val-wrap">
                                        <div class="bk-val mono">PK78 MEZN 0001 2201 0000 4301</div>
                                        <button type="button" class="copy-btn" data-copy="PK78MEZN0001220100004301"><i class="fa-regular fa-copy me-1"></i>Copy</button>
                                    </div>
                                </div>
                            </div>

                            <div class="card-x how-card">
                                <h6>How it works</h6>
                                <ol class="how-list">
                                    <li><strong>Transfer</strong>Send your donation to the account above via app, ATM or branch.</li>
                                    <li><strong>Submit</strong>Fill in the form and attach the receipt or screenshot.</li>
                                    <li><strong>Verification</strong>KSVJ verifies the payment and updates the status in your history.</li>
                                </ol>
                            </div>
                        </div>
                    </div>
                </div>

                <!-- HISTORY -->
                <div class="card-x mt-4 no-print">
                    <div class="card-x-body">
                        <div class="history-head">
                            <h4><i class="fa-solid fa-clock-rotate-left me-2 text-muted"></i>Your donation history</h4>
                            <asp:Label ID="lblHistoryCount" runat="server" CssClass="count-pill" />
                        </div>

                        <asp:Panel ID="pnlNoDonationHistory" runat="server" Visible="false">
                            <div class="empty-state">
                                <div class="ic"><i class="fa-solid fa-hand-holding-heart"></i></div>
                                <h6>No donations yet</h6>
                                <p>Your submitted donations will appear here.</p>
                            </div>
                        </asp:Panel>

                        <asp:Panel ID="pnlDonationHistory" runat="server" Visible="false">
                            <div class="table-wrap">
                                <asp:GridView ID="gvDonationHistory" runat="server"
                                    AutoGenerateColumns="false"
                                    CssClass="history-table"
                                    GridLines="None"
                                    OnRowCommand="gvDonationHistory_RowCommand"
                                    EmptyDataText="No donation records found.">
                                    <Columns>
                                        <asp:BoundField DataField="ReferenceNo" HeaderText="Reference" />
                                        <asp:BoundField DataField="PaymentForName" HeaderText="Payment for" />
                                        <asp:BoundField DataField="Amount" HeaderText="Amount (PKR)" DataFormatString="{0:N2}"
                                            ItemStyle-CssClass="amt" HeaderStyle-CssClass="amt" />
                                        <asp:BoundField DataField="PaymentDate" HeaderText="Paid on" DataFormatString="{0:dd MMM yyyy}" />
                                        <asp:TemplateField HeaderText="Status">
                                            <ItemTemplate>
                                                <span class='<%# StatusCss(Eval("Status")) %>'><%#: StatusText(Eval("Status")) %></span>
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                        <asp:TemplateField HeaderText="">
                                            <ItemTemplate>
                                                <asp:LinkButton ID="lnkSlip" runat="server"
                                                    CssClass="btn-view"
                                                    CommandName="slip"
                                                    CommandArgument='<%# Eval("DonationID") %>'>
                                                    <i class="fa-solid fa-file-pdf"></i> Download Slip
                                                </asp:LinkButton>
                                            </ItemTemplate>
                                        </asp:TemplateField>
                                    </Columns>
                                </asp:GridView>
                            </div>
                        </asp:Panel>
                    </div>
                </div>
            </asp:Panel>
        </div>
    </main>

    <footer class="site-footer no-print">
        &copy; <%= DateTime.Now.Year %> Kathiawar Sunni Vohra Jamat &middot; For help with a donation, contact the Jamat office.
    </footer>
</form>

<script src="https://cdnjs.cloudflare.com/ajax/libs/jquery/3.7.1/jquery.min.js"></script>
<script src="https://cdnjs.cloudflare.com/ajax/libs/jqueryui/1.13.3/jquery-ui.min.js"></script>
<script src="https://cdnjs.cloudflare.com/ajax/libs/chosen/1.8.7/chosen.jquery.min.js"></script>
<script src="<%= ResolveUrl("~/js/no-autocomplete.js") %>"></script>
            <script src="<%= ResolveUrl("~/js/input-formatters.js") %>"></script>

<script>
(function ($) {
    'use strict';

    var ID = {
        identityName:  '<%= txtIdentityName.ClientID %>',
        identityEmail: '<%= txtIdentityEmail.ClientID %>',
        otp:           '<%= txtOtp.ClientID %>',
        verifyBtn:     '<%= btnVerifyOtp.ClientID %>',
        resendBtn:     '<%= btnResendOtp.ClientID %>',
        paymentFor:    '<%= rblPaymentFor.ClientID %>',
        amount:        '<%= txtAmount.ClientID %>',
        mobile:        '<%= txtMobile.ClientID %>',
        date:          '<%= txtPaymentDate.ClientID %>',
        file:          '<%= fuReceipt.ClientID %>',
        declaration:   '<%= chkDeclaration.ClientID %>',
        verifiedName:  '<%= lblVerifiedName.ClientID %>'
    };
    function $id(id) { return document.getElementById(id); }

    /* ---------- plugins ---------- */
    function initPlugins() {
        $('.chzn-select').each(function () {
            var $el = $(this);
            if ($el.data('chosen')) $el.chosen('destroy');
            $el.chosen({ width: '100%', search_contains: true, disable_search_threshold: 8, no_results_text: 'No match for' });
        });

        $('.calendar').datepicker({
            showWeek: true, firstDay: 1,
            changeMonth: true, changeYear: true,
            dateFormat: 'dd-mm-yy',
            showOtherMonths: true, selectOtherMonths: true,
            maxDate: 0, yearRange: '-10:+0'
        });
    }

    /* ---------- field errors ---------- */
    function setError(el, msg) {
        if (!el) return false;
        var f = el.closest('.field');
        if (f) { f.classList.add('has-error'); f.querySelector('.field-msg').textContent = msg; }
        return false;
    }
    function clearError(el) {
        var f = el && el.closest ? el.closest('.field') : null;
        if (f) f.classList.remove('has-error');
    }
    document.addEventListener('input', function (e) { clearError(e.target); });
    document.addEventListener('change', function (e) { clearError(e.target); });

    function focusFirstError() {
        var f = document.querySelector('.field.has-error');
        if (!f) return;
        f.scrollIntoView({ behavior: 'smooth', block: 'center' });
        var inp = f.querySelector('input:not([type=hidden]):not([type=file]), textarea');
        if (inp) setTimeout(function () { inp.focus({ preventScroll: true }); }, 300);
    }

    var emailRe = /^[^\s@]+@[^\s@]+\.[^\s@]{2,}$/;

    var validators = {
        identity: function () {
            var ok = true, n = $id(ID.identityName), m = $id(ID.identityEmail);
            if (!n.value.trim()) ok = setError(n, 'Please enter your full name.');
            if (!emailRe.test(m.value.trim())) ok = setError(m, 'Please enter a valid email address.');
            return ok;
        },
        otp: function () {
            var o = $id(ID.otp);
            if (!/^\d{6}$/.test(o.value.trim())) return setError(o, 'Enter the 6-digit code from your email.');
            return true;
        },
        donation: function () {
            var ok = true;

            var pf = $id(ID.paymentFor);
            if (!pf.querySelector('input:checked')) ok = setError(pf, 'Please choose what this payment is for.');

            var amt = $id(ID.amount), a = parseFloat((amt.value || '').replace(/,/g, ''));
            if (!(a > 0)) ok = setError(amt, 'Please enter an amount greater than zero.');

            var d = $id(ID.date), m = /^(\d{2})-(\d{2})-(\d{4})$/.exec(d.value.trim());
            if (!m) ok = setError(d, 'Please pick the date you made the payment.');
            else {
                var dt = new Date(+m[3], +m[2] - 1, +m[1]), today = new Date(); today.setHours(0, 0, 0, 0);
                if (dt.getDate() !== +m[1]) ok = setError(d, 'That date is not valid.');
                else if (dt > today) ok = setError(d, 'Payment date cannot be in the future.');
            }

            if (a > 100000000) ok = setError(amt, 'This amount is too large for online submission. Please contact the Jamat office.');

            var mob = $id(ID.mobile);
            var mn = mob ? normalizeMobile(mob.value) : '';
            if (mn === null) ok = setError(mob, 'Enter a number with country code, e.g. +92 321 2427626.');
            else if (mn) mob.value = mn;

            var fu = $id(ID.file), fileErr = checkFile(fu.files && fu.files[0]);
            if (fileErr) ok = setError(fu, fileErr);

            var dc = $id(ID.declaration);
            if (!dc.checked) ok = setError(dc, 'Please tick the confirmation to continue.');

            return ok;
        }
    };

    /* ---------- submit: validate + loading state + no double submit ---------- */
    var busy = false;
    document.getElementById('form1').addEventListener('submit', function (e) {
        var btn = e.submitter;
        if (!btn) return;

        var v = btn.getAttribute('data-validate');
        if (v && validators[v] && !validators[v]()) {
            e.preventDefault();
            focusFirstError();
            return;
        }
        if (btn.hasAttribute('data-loading')) {
            if (busy) { e.preventDefault(); return; }
            busy = true;
            btn.classList.add('is-loading');
        }
    });
    window.addEventListener('pageshow', function () {
        busy = false;
        document.querySelectorAll('.is-loading').forEach(function (b) { b.classList.remove('is-loading'); });
    });

    /* ---------- OTP ---------- */
    function initOtp() {
        var o = $id(ID.otp);
        if (!o) return;
        o.focus();
        o.addEventListener('input', function () {
            var v = o.value.replace(/\D/g, '').slice(0, 6);
            if (v !== o.value) o.value = v;
            if (v.length === 6 && !busy) $id(ID.verifyBtn).click();   // auto-submit when complete
        });

        var r = $id(ID.resendBtn), secs = parseInt(r && r.getAttribute('data-cooldown'), 10);
        if (r && secs > 0) {
            var label = r.value;
            r.disabled = true;
            var t = setInterval(function () {
                secs--;
                r.value = 'Resend in ' + secs + 's';
                if (secs <= 0) { clearInterval(t); r.disabled = false; r.value = label; }
            }, 1000);
            r.value = 'Resend in ' + secs + 's';
        }
    }

    /* ---------- receipt upload ---------- */
    var allowed = ['jpg', 'jpeg', 'png', 'pdf'];
    function checkFile(f) {
        if (!f) return 'Please attach your payment receipt.';
        var ext = (f.name.split('.').pop() || '').toLowerCase();
        if (allowed.indexOf(ext) < 0) return 'Only JPG, PNG or PDF files are allowed.';
        if (f.size > 5 * 1024 * 1024) return 'File is larger than 5 MB. Please upload a smaller file.';
        if (f.size === 0) return 'This file is empty.';
        return null;
    }
    function fmtSize(b) { return b < 1024 * 1024 ? (b / 1024).toFixed(0) + ' KB' : (b / 1024 / 1024).toFixed(1) + ' MB'; }

    function initDropzone() {
        var box = $id('receiptBox'), fu = $id(ID.file);
        if (!box || !fu) return;
        var status = $id('rbStatus'), preview = $id('rbPreview'), objUrl = null;

        function reset() {
            fu.value = '';
            if (objUrl) { URL.revokeObjectURL(objUrl); objUrl = null; }
            preview.innerHTML = '';
            status.textContent = 'No file chosen';
            box.classList.remove('has-file');
        }

        function show(f) {
            if (objUrl) { URL.revokeObjectURL(objUrl); objUrl = null; }
            status.innerHTML = '';
            var nm = document.createElement('span'); nm.className = 'nm'; nm.textContent = f.name;
            status.appendChild(nm);
            status.appendChild(document.createTextNode(' (' + fmtSize(f.size) + ')'));

            if (/^image\//.test(f.type)) {
                objUrl = URL.createObjectURL(f);
                var img = document.createElement('img');
                img.src = objUrl; img.alt = 'Receipt preview'; img.title = 'Click to view full size';
                img.addEventListener('click', function () { window.open(objUrl, '_blank'); });
                preview.innerHTML = ''; preview.appendChild(img);
            } else {
                preview.innerHTML = '<div class="rb-pdf"><i class="fa-solid fa-file-pdf"></i><span>PDF attached</span></div>';
            }
            box.classList.add('has-file');
        }

        fu.addEventListener('change', function () {
            var f = fu.files && fu.files[0];
            if (!f) { reset(); return; }
            var err = checkFile(f);
            if (err) { reset(); setError(fu, err); return; }
            show(f);
        });

        $id('rbRemove').addEventListener('click', reset);

        // drag & drop anywhere on the box
        ['dragenter', 'dragover'].forEach(function (ev) {
            box.addEventListener(ev, function (e) { e.preventDefault(); box.classList.add('drag'); });
        });
        box.addEventListener('dragleave', function (e) {
            if (!box.contains(e.relatedTarget)) box.classList.remove('drag');
        });
        box.addEventListener('drop', function (e) {
            e.preventDefault();
            box.classList.remove('drag');
            if (!e.dataTransfer || !e.dataTransfer.files.length) return;
            try {
                var dt = new DataTransfer();
                dt.items.add(e.dataTransfer.files[0]);
                fu.files = dt.files;
            } catch (ex) { fu.files = e.dataTransfer.files; }
            fu.dispatchEvent(new Event('change', { bubbles: true }));
        });
    }

    /* ---------- quick amounts ---------- */
    function addCommas(s) { return s.replace(/\B(?=(\d{3})+(?!\d))/g, ','); }
    function initChips() {
        var wrap = $id('amountChips'), amt = $id(ID.amount);
        if (!wrap || !amt) return;

        function sync() {
            var v = parseFloat((amt.value || '').replace(/,/g, ''));
            wrap.querySelectorAll('.chip').forEach(function (c) {
                c.classList.toggle('active', +c.getAttribute('data-amount') === v);
            });
        }
        wrap.addEventListener('click', function (e) {
            var c = e.target.closest('.chip');
            if (!c) return;
            amt.value = addCommas(c.getAttribute('data-amount')) + '.00';
            clearError(amt);
            sync();
        });
        amt.addEventListener('input', sync);
        amt.addEventListener('blur', function () { setTimeout(sync, 0); });
        sync();
    }

    /* ---------- mobile number with country code: +92 3XX XXXXXXX ---------- */
    // returns the normalised number, '' if empty, or null if it can't be a valid number
    function normalizeMobile(v) {
        v = (v || '').trim();
        if (!v) return '';
        if (!/^\+?[\d\s\-()]+$/.test(v)) return null;
        var plus = v.charAt(0) === '+', d = v.replace(/\D/g, '');
        if (!plus) {
            if (d.indexOf('00') === 0) d = d.slice(2);                          // 0092...  -> 92...
            else if (d.charAt(0) === '0') d = '92' + d.slice(1);                // 0321...  -> 92321...
            else if (d.length === 10 && d.charAt(0) === '3') d = '92' + d;      // 321...   -> 92321...
            else if (!(d.indexOf('92') === 0 && d.length === 12)) return null;  // anything else needs a country code
        }
        if (d.length < 8 || d.length > 15) return null;
        if (d.indexOf('92') === 0) {
            if (d.length !== 12) return null;
            return '+92 ' + d.slice(2, 5) + ' ' + d.slice(5);
        }
        return '+' + d;
    }
    function initMobile() {
        var m = $id(ID.mobile);
        if (!m) return;
        m.addEventListener('blur', function () { var n = normalizeMobile(m.value); if (n) m.value = n; });
        var n = normalizeMobile(m.value); if (n) m.value = n;
    }

    /* ---------- copy to clipboard ---------- */
    document.addEventListener('click', function (e) {
        var b = e.target.closest('.copy-btn');
        if (!b) return;
        var text = b.getAttribute('data-copy'), html = b.innerHTML;
        function done() {
            b.classList.add('copied');
            b.innerHTML = '<i class="fa-solid fa-check me-1"></i>Copied';
            setTimeout(function () { b.classList.remove('copied'); b.innerHTML = html; }, 1600);
        }
        if (navigator.clipboard && window.isSecureContext) {
            navigator.clipboard.writeText(text).then(done);
        } else {
            var t = document.createElement('textarea');
            t.value = text; t.style.position = 'fixed'; t.style.opacity = '0';
            document.body.appendChild(t); t.select();
            try { document.execCommand('copy'); done(); } catch (ex) { }
            document.body.removeChild(t);
        }
    });

    /* ---------- avatar initials ---------- */
    function initAvatar() {
        var n = $id(ID.verifiedName), a = $id('avatarInitials');
        if (!n || !a) return;
        var parts = n.textContent.trim().split(/\s+/).filter(Boolean);
        if (parts.length) a.textContent = (parts[0][0] + (parts.length > 1 ? parts[parts.length - 1][0] : '')).toUpperCase();
    }

    $(function () {
        initPlugins();
        initOtp();
        initDropzone();
        initChips();
        initMobile();
        initAvatar();

        var alertEl = document.querySelector('.ksvj-alert-error');
        if (alertEl) alertEl.scrollIntoView({ behavior: 'smooth', block: 'center' });

        if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager) {
            Sys.WebForms.PageRequestManager.getInstance().add_endRequest(initPlugins);
        }
    });
})(jQuery);
</script>

<!-- number formatter for .num-input / .num-int (same as Site.master) -->
<script>
(function () {
    function isNum(el) {
        return el && el.classList &&
            (el.classList.contains('num-input') || el.classList.contains('num-int'));
    }
    function isDecimalField(el) { return el.classList.contains('num-input'); }
    function useCommas(el) { return el.getAttribute('data-comma') !== 'false'; }
    function decimals(el) {
        var d = parseInt(el.getAttribute('data-decimals') || '2', 10);
        return isNaN(d) ? 2 : d;
    }
    function addCommas(intPart) { return intPart.replace(/\B(?=(\d{3})+(?!\d))/g, ','); }

    function sanitize(el) {
        var raw = el.value;
        if (!isDecimalField(el)) {
            var digits = raw.replace(/\D/g, '');
            if (digits !== raw) el.value = digits;
            return;
        }
        var caret = el.selectionStart || 0;
        var sig = raw.slice(0, caret).replace(/[^0-9.\-]/g, '').length;
        var neg = raw.trim().charAt(0) === '-';
        var v = raw.replace(/[^0-9.]/g, '');
        var dot = v.indexOf('.');
        var intPart = dot === -1 ? v : v.slice(0, dot);
        var decPart = dot === -1 ? null : v.slice(dot + 1).replace(/\./g, '').slice(0, decimals(el));
        var out = (neg ? '-' : '') + (useCommas(el) ? addCommas(intPart) : intPart) + (decPart !== null ? '.' + decPart : '');
        if (out === raw) return;
        el.value = out;
        var pos = 0, count = 0;
        while (pos < out.length && count < sig) { if (out.charAt(pos) !== ',') count++; pos++; }
        try { el.setSelectionRange(pos, pos); } catch (ex) { }
    }

    function formatDecimal(el) {
        if (!isDecimalField(el)) return;
        var v = el.value.replace(/,/g, '').trim();
        if (v === '' || v === '-' || v === '.' || v === '-.') { el.value = ''; return; }
        var n = parseFloat(v);
        if (isNaN(n)) return;
        var fixed = n.toFixed(decimals(el));
        if (!useCommas(el)) { el.value = fixed; return; }
        var neg = fixed.charAt(0) === '-';
        if (neg) fixed = fixed.slice(1);
        var parts = fixed.split('.');
        el.value = (neg ? '-' : '') + addCommas(parts[0]) + (parts.length > 1 ? '.' + parts[1] : '');
    }

    document.addEventListener('focusin', function (e) {
        if (!isNum(e.target)) return;
        e.target.setAttribute('inputmode', isDecimalField(e.target) ? 'decimal' : 'numeric');
        e.target.setAttribute('autocomplete', 'off');
    });
    document.addEventListener('keydown', function (e) {
        var el = e.target;
        if (!isNum(el)) return;
        if (e.ctrlKey || e.metaKey || e.altKey) return;
        if (e.key.length > 1) return;
        var isDigit = e.key >= '0' && e.key <= '9';
        var isDot = e.key === '.' && isDecimalField(el);
        var isMinus = false;
        if (e.key === '-' && isDecimalField(el)) {
            var start = el.selectionStart || 0, end = el.selectionEnd || 0;
            var hasMinus = el.value.indexOf('-') !== -1;
            isMinus = start === 0 && (!hasMinus || end > 0);
        }
        if (!isDigit && !isDot && !isMinus) e.preventDefault();
    });
    document.addEventListener('input', function (e) { if (isNum(e.target)) sanitize(e.target); });
    document.addEventListener('focusout', function (e) { if (isNum(e.target)) formatDecimal(e.target); });

    function formatAll() {
        var list = document.querySelectorAll('.num-input');
        for (var i = 0; i < list.length; i++) formatDecimal(list[i]);
    }
    document.addEventListener('DOMContentLoaded', formatAll);
})();
</script>

</body>
</html>
