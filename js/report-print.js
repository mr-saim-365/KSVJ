// One print page for the reports and lists: the same letterhead and black-and-white look as the voucher.
// The Print button (window.print) prints a clean copy of the report only: no menu, no filters, no cut-off columns.
// A wide month-wise report is split into parts, each repeating the leading columns.
// Pages without one of the print areas below print as before.
(function () {
    var COMPANY = 'Kathiawar Sunni Vohra Jamat';
    var ADDRESS = '553/C, Haji Suleman Haji Omer Street, Adamjee Nagar, K.C.H.S. Karachi-75350';
    var PER_PAGE = 13;                  // value columns that fit beside the leading columns on A4 landscape
    var SOURCE = document.currentScript ? document.currentScript.src : '';
    var LOGO = SOURCE.replace(/js\/report-print\.js.*$/i, 'Images/Jamaat-Logo.jpeg');

    // print areas; a title is given where the area does not carry its own
    var AREAS = [
        { selector: '#rkPrintArea', title: '' },
        { selector: '#erPrintArea', title: 'Election Result' },
        { selector: '#coaPrintArea', title: 'Chart of Accounts' },
        { selector: 'table[id$="gvUsers"]', title: 'User List' }
    ];

    var CSS =
        'body{margin:0;font-family:"Segoe UI",Arial,Helvetica,sans-serif;font-size:11px;color:#000;background:#fff}' +
        '.lh{display:flex;align-items:center;gap:12px;padding-bottom:6px}' +
        '.lh img{width:58px;height:58px;-webkit-filter:grayscale(100%);filter:grayscale(100%)}' +
        '.co{font-size:19px;font-weight:700;line-height:1.15}.ad{font-size:10px;margin-top:2px}' +
        '.band{border-top:2px solid #000;border-bottom:2px solid #000;text-align:center;font-size:13px;font-weight:700;letter-spacing:.16em;text-transform:uppercase;padding:4px}' +
        '.rk-line{font-size:10px;margin-top:3px}.part{font-size:10px;font-weight:700;margin-top:4px}' +
        'table{width:100%;border-collapse:collapse;margin-top:8px}' +
        'th,td{border:1px solid #000;padding:3px 4px;vertical-align:top;text-align:left}' +
        'th{font-weight:700;border-bottom:2px solid #000}' +
        '.rk-n{text-align:right;white-space:nowrap}.rk-nw{white-space:nowrap}' +
        'thead tr:first-child th.first,tbody tr:not(.rk-group):not(.rk-sub):not(.rk-total) td.rk-n:first-child{text-align:left}' +
        'tr{page-break-inside:avoid}thead{display:table-header-group}' +
        'tr.rk-group td,tr.rk-sub td,tr.rk-total td{font-weight:700}' +
        'tr.rk-group td{background:#e6e6e6;-webkit-print-color-adjust:exact;print-color-adjust:exact}' +
        'tr.rk-total td{border-top:2px solid #000;border-bottom:2px solid #000}' +
        'a{color:#000;text-decoration:none}img.photo{width:28px;height:28px;border-radius:50%;object-fit:cover}' +
        '.next{page-break-before:always}' +
        '.foot{margin-top:8px;border-top:1px solid #000;padding-top:4px;font-size:9px}' +
        // election result blocks
        '.er-kpi{display:inline-block;border:1px solid #000;padding:4px 10px;margin:8px 6px 0 0}' +
        '.er-pos-h{font-weight:700;font-size:12px;margin-top:12px;display:flex;justify-content:space-between}' +
        '.er-bar{display:none}.row{display:flex;flex-wrap:wrap}';

    function escapeHtml(s) {
        return String(s || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;');
    }

    function letterhead(title) {
        return '<div class="lh"><img src="' + LOGO + '" alt=""><div><div class="co">' + COMPANY + '</div><div class="ad">' + ADDRESS + '</div></div></div>' +
               '<div class="band">' + escapeHtml(title) + '</div>';
    }

    // screen-only things: buttons, inputs, the action column, the grid's inline widths
    function clean(node) {
        Array.prototype.forEach.call(node.querySelectorAll('table'), function (table) {
            var head = table.rows[0];
            if (!head) return;

            for (var i = head.cells.length - 1; i >= 0; i--) {
                if (/^\s*actions?\s*$/i.test(head.cells[i].textContent) || head.cells[i].classList.contains('act'))
                    Array.prototype.forEach.call(table.rows, function (row) { if (row.cells.length === head.cells.length) row.deleteCell(i); });
            }
        });

        Array.prototype.forEach.call(node.querySelectorAll('script, style, button, input, select, textarea, .act, .no-print'), function (e) { e.remove(); });
        Array.prototype.forEach.call(node.querySelectorAll('img'), function (e) { e.className = 'photo'; });
        Array.prototype.forEach.call(node.querySelectorAll('[style]'), function (e) { if (e.style.display !== 'none') var align = e.style.textAlign; e.removeAttribute('style'); if (align) e.style.textAlign = align; });

        var first = node.querySelectorAll('thead tr:first-child th:first-child');
        Array.prototype.forEach.call(first, function (th) { if (/^\s*(s\s*#|sr\.?\s*#?|#)\s*$/i.test(th.textContent)) { th.classList.add('first'); th.style.textAlign = 'left'; } });
    }

    // the leading columns (serial, name, category...) end where the first amount column starts
    function leadingColumns(table) {
        var rows = table.tBodies[0] ? table.tBodies[0].rows : [];
        var total = table.tHead.rows[0].cells.length;

        for (var r = 0; r < rows.length; r++) {
            if (rows[r].cells.length !== total || rows[r].className) continue;

            for (var i = 1; i < total; i++)
                if (rows[r].cells[i].classList.contains('rk-n')) return Math.min(i, 4);
        }

        return 0;
    }

    // a copy of the row holding the leading columns and the value columns from..to-1
    function sliceRow(row, total, fixed, from, to) {
        var copy = row.cloneNode(false), at = 0;

        Array.prototype.forEach.call(row.cells, function (cell) {
            var span = cell.colSpan;

            if (span >= total) {                       // a group heading across the table
                var whole = cell.cloneNode(true);
                whole.colSpan = fixed + to - from;
                copy.appendChild(whole);
            } else if (at < fixed || (at >= from && at < to)) {
                copy.appendChild(cell.cloneNode(true));
            }

            at += span;
        });

        return copy;
    }

    function split(table) {
        var head = table.tHead;
        if (!head || head.rows.length !== 1 || !table.tBodies[0]) return null;

        var total = head.rows[0].cells.length;
        var fixed = leadingColumns(table);
        var values = total - fixed;
        if (!fixed || values <= PER_PAGE) return null;

        var parts = Math.ceil(values / PER_PAGE), size = Math.ceil(values / parts), tables = [];

        for (var p = 0; p < parts; p++) {
            var from = fixed + p * size, to = Math.min(total, from + size);
            var t = table.cloneNode(false), h = t.appendChild(document.createElement('thead')), b = t.appendChild(document.createElement('tbody'));

            h.appendChild(sliceRow(head.rows[0], total, fixed, from, to));
            Array.prototype.forEach.call(table.tBodies[0].rows, function (row) { b.appendChild(sliceRow(row, total, fixed, from, to)); });
            tables.push(t);
        }

        return tables;
    }

    function columnsOf(table) {
        var row = table.rows[0], n = 0;
        if (row) Array.prototype.forEach.call(row.cells, function (c) { n += c.colSpan; });
        return n;
    }

    function findArea() {
        for (var i = 0; i < AREAS.length; i++) {
            var node = document.querySelector(AREAS[i].selector);
            if (node && node.textContent.trim()) return { node: node, title: AREAS[i].title };
        }
        return null;
    }

    // the whole print page as text; empty when this page has nothing of its own to print
    function build() {
        var area = findArea();
        if (!area) return '';

        var report = area.node.querySelector('.rk-report');
        var box = document.createElement('div');
        box.appendChild((report || area.node).cloneNode(true));
        clean(box);

        var title = area.title || document.title, lines = '';

        if (report) {
            var t = box.querySelector('.rk-title');
            if (t) { title = t.textContent; t.remove(); }

            Array.prototype.forEach.call(box.querySelectorAll('.rk-line'), function (l) {
                if (l.textContent.trim().toLowerCase() !== COMPANY.toLowerCase()) lines += l.outerHTML;
                l.remove();
            });

            var printed = box.querySelector('.rk-foot');
            if (printed) printed.remove();
        }

        var table = box.querySelector('table');
        var tables = report && table ? split(table) : null;
        var widest = 0, body = '';

        if (tables) {
            widest = 14;
            tables.forEach(function (part, i) {
                body += '<div class="' + (i ? 'next' : '') + '">' + letterhead(title) + lines +
                        '<div class="part">Part ' + (i + 1) + ' of ' + tables.length + '</div>' + part.outerHTML + '</div>';
            });
        } else {
            Array.prototype.forEach.call(box.querySelectorAll('table'), function (x) { widest = Math.max(widest, columnsOf(x)); });
            body = letterhead(title) + lines + box.innerHTML;
        }

        var landscape = widest > 7;
        var small = !tables && widest > 12 ? 'table{font-size:8px}th,td{padding:2px}' : '';
        var now = new Date();

        return '<!DOCTYPE html><html><head><meta charset="utf-8"><title>' + escapeHtml(title) + '</title><style>' +
               '@page{size:A4 ' + (landscape ? 'landscape' : 'portrait') + ';margin:9mm 9mm 14mm;' +
               '@bottom-center{content:"Page " counter(page) " of " counter(pages);font:600 13px "Segoe UI",Arial,sans-serif;color:#000}}' + CSS + small + '</style></head><body>' +
               body + '<div class="foot">Printed on ' + now.toLocaleDateString('en-GB', { day: '2-digit', month: 'short', year: 'numeric' }) + ' ' +
               now.toLocaleTimeString('en-GB', { hour: '2-digit', minute: '2-digit' }) + '</div></body></html>';
    }

    var browserPrint = window.print.bind(window);

    window.rkBuildPrintHtml = build;

    window.print = function () {
        var html = build();
        if (!html) { browserPrint(); return; }

        // a hidden frame, so no pop-up is needed
        var old = document.getElementById('rkPrintFrame');
        if (old) old.remove();

        var frame = document.createElement('iframe');
        frame.id = 'rkPrintFrame';
        frame.style.cssText = 'position:fixed;right:0;bottom:0;width:0;height:0;border:0';
        frame.onload = function () { frame.contentWindow.focus(); frame.contentWindow.print(); };
        frame.srcdoc = html;
        document.body.appendChild(frame);
    };
})();
