// Drag a column header OUT of a report table to hide that column. A small bar above the table lists the hidden
// columns - click one to bring it back, or "Show all". The choice is remembered in this browser, per page and table; Print follows it.
// Applies by itself to plain data tables (header row + 3 or more data rows, no merged header cells, not input forms).
// Opt out: put data-nocols on the <table>, or class "no-colhide" on a parent. Opt in a table that has dropdowns / inputs in its rows: data-colhide.
// Excel files follow the choice too: the names of the hidden columns are kept in a cookie (ch_ + page path) that clsExcelExport reads.
(function () {
    var STORE = 'colhide:' + location.pathname;
    function load() { try { return JSON.parse(localStorage.getItem(STORE) || '{}'); } catch (e) { return {}; } }
    function save(o) { try { localStorage.setItem(STORE, JSON.stringify(o)); } catch (e) { } }

    var css = '.cp-bar{margin:4px 0;font-size:12px;color:#475569}.cp-bar span.cp-chip{display:inline-block;margin:0 4px 2px 0;padding:1px 9px;border-radius:20px;background:#eef2f7;border:1px solid #cbd5e1;cursor:pointer}'
        + '.cp-bar span.cp-chip:hover{background:#dbeafe;border-color:#93c5fd}.cp-bar a{cursor:pointer;margin-left:6px}table.cp-dragging{outline:2px dashed #94a3b8}'
        + 'th[draggable=true]{cursor:grab}@media print{.cp-bar{display:none!important}}';
    var st = document.createElement('style'); st.appendChild(document.createTextNode(css)); document.head.appendChild(st);

    function txt(th, i) { var t = (th.textContent || '').replace(/\s+/g, ' ').trim(); return t || ('Column ' + (i + 1)); }

    function eligible(tbl) {
        if (tbl.__cp || tbl.hasAttribute('data-nocols') || tbl.closest('.no-colhide') || tbl.offsetParent === null) return false;
        if (tbl.querySelector('table')) return false;                                   // layout table holding other tables
        var rows = tbl.rows; if (rows.length < 4) return false;
        var head = rows[0], hc = head.cells; if (hc.length < 3) return false;
        var th = 0; for (var i = 0; i < hc.length; i++) { if (hc[i].tagName === 'TH') th++; if (hc[i].colSpan > 1 || hc[i].rowSpan > 1) return false; }
        if (th < hc.length) return false;
        var withForm = 0, data = 0;
        for (var r = 1; r < rows.length; r++) {
            data++;
            for (var c = 0; c < rows[r].cells.length; c++) if (rows[r].cells[c].rowSpan > 1) return false;
            if (rows[r].querySelector('input:not([type=hidden]):not([type=checkbox]),select,textarea')) withForm++;
        }
        return tbl.hasAttribute('data-colhide') || withForm * 100 / data < 30;
    }

    function apply(tbl) {
        var hidden = tbl.__cp.hidden, n = tbl.__cp.n;
        for (var r = 0; r < tbl.rows.length; r++) {
            var pos = 0, cells = tbl.rows[r].cells;
            for (var c = 0; c < cells.length; c++) {
                var cell = cells[c], span = cell.colSpan || 1, vis = 0;
                for (var k = pos; k < pos + span && k < n; k++) if (!hidden[k]) vis++;
                if (cell.__ocs === undefined) cell.__ocs = span;
                cell.style.display = vis === 0 ? 'none' : '';
                if (cell.__ocs > 1) cell.colSpan = Math.max(vis, 1);
                pos += cell.__ocs;
            }
        }
        var cols = tbl.querySelectorAll('colgroup col');
        if (cols.length === n) {
            var cut = 0;
            for (var q = 0; q < n; q++) {
                cols[q].style.display = hidden[q] ? 'none' : '';
                if (hidden[q]) { var pw = parseFloat(cols[q].style.width); cut += isNaN(pw) ? 100 : pw; }
            }
            if (tbl.__cp.minw === undefined) tbl.__cp.minw = parseFloat(tbl.style.minWidth) || 0;
            if (tbl.__cp.minw) tbl.style.minWidth = Math.max(0, tbl.__cp.minw - cut) + 'px';
        }
        bar(tbl);
    }

    function bar(tbl) {
        var cp = tbl.__cp, names = [], hid = [];
        for (var i = 0; i < cp.n; i++) if (cp.hidden[i]) { names.push(cp.names[i]); hid.push(i); }
        if (!cp.bar) { cp.bar = document.createElement('div'); cp.bar.className = 'cp-bar no-print'; tbl.parentNode.insertBefore(cp.bar, tbl); }
        if (!hid.length) { cp.bar.style.display = 'none'; return; }
        cp.bar.style.display = '';
        cp.bar.innerHTML = 'Hidden columns (click to show): ';
        hid.forEach(function (i) {
            var s = document.createElement('span'); s.className = 'cp-chip'; s.textContent = cp.names[i] + ' +';
            s.onclick = function () { cp.hidden[i] = false; persist(tbl); apply(tbl); };
            cp.bar.appendChild(s);
        });
        var a = document.createElement('a'); a.textContent = 'Show all'; a.onclick = function () { cp.hidden = {}; persist(tbl); apply(tbl); };
        cp.bar.appendChild(a);
    }

    var all = [];
    function syncCookie() {
        var names = {};
        all.forEach(function (t) { for (var k in t.__cp.hidden) if (t.__cp.hidden[k]) names[t.__cp.names[k]] = 1; });
        var list = Object.keys(names), key = "ch_" + location.pathname.toLowerCase().replace(/[^a-z0-9]/g, "_");
        try { document.cookie = key + "=" + (list.length ? encodeURIComponent(JSON.stringify(list)) : "") + "; path=/; max-age=" + (list.length ? 31536000 : 0) + "; SameSite=Lax"; } catch (e) { }
    }

    function persist(tbl) {
        var o = load(), list = [];
        for (var k in tbl.__cp.hidden) if (tbl.__cp.hidden[k]) list.push(+k);
        if (list.length) o[tbl.__cp.sig] = list; else delete o[tbl.__cp.sig];
        save(o); syncCookie();
    }

    function prep(tbl) {
        var hc = tbl.rows[0].cells, names = [];
        for (var i = 0; i < hc.length; i++) names.push(txt(hc[i], i));
        var sig = tbl.rows.length > 0 ? names.join('|') : '';
        tbl.__cp = { n: hc.length, names: names, sig: sig, hidden: {}, bar: null }; all.push(tbl);
        var saved = load()[sig]; if (saved) saved.forEach(function (i) { if (i < hc.length) tbl.__cp.hidden[i] = true; });

        Array.prototype.forEach.call(hc, function (th, idx) {
            th.setAttribute('draggable', 'true');
            th.title = (th.title ? th.title + ' - ' : '') + 'Drag outside the table to hide this column';
            th.addEventListener('dragstart', function (e) { try { e.dataTransfer.setData('text/plain', names[idx]); } catch (x) { } tbl.classList.add('cp-dragging'); });
            th.addEventListener('dragend', function (e) {
                tbl.classList.remove('cp-dragging');
                var r = tbl.getBoundingClientRect(), x = e.clientX, y = e.clientY;
                if (x === 0 && y === 0) return;                                          // browser did not report a drop point
                if (x >= r.left && x <= r.right && y >= r.top && y <= r.bottom) return; // dropped back inside the table
                var visible = 0; for (var k = 0; k < tbl.__cp.n; k++) if (!tbl.__cp.hidden[k]) visible++;
                if (visible <= 1) return;                                                // always keep one column
                tbl.__cp.hidden[idx] = true; persist(tbl); apply(tbl);
            });
        });
        if (Object.keys(tbl.__cp.hidden).length) { apply(tbl); syncCookie(); }
    }

    function scan() {
        var tabs = document.getElementsByTagName('table');
        for (var i = 0; i < tabs.length; i++) { try { if (eligible(tabs[i])) prep(tabs[i]); } catch (e) { } }
    }
    var timer = null;
    function later() { clearTimeout(timer); timer = setTimeout(scan, 250); }
    window.addEventListener('load', function () {
        scan();
        try { new MutationObserver(later).observe(document.body, { childList: true, subtree: true }); } catch (e) { }
    });
})();
