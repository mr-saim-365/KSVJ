// Frozen headings on every report and list: the column headings stay while scrolling down, and on wide tables the
// serial / name columns stay while scrolling right. Desktop and tablet only (phones use the card layout).
(function () {
    var NAME = /particulars|borrower|member name|^name$|full name|account title|title|candidate|user|nature|head/i;

    var style = document.createElement('style');
    style.textContent =
        '@media screen and (min-width:768px){' +
        '.fz-box{max-height:calc(100vh - 96px);overflow:auto!important}' +
        '.fz-box table{border-collapse:separate;border-spacing:0}' +
        '.fz-box .rk-table th,.fz-box .rk-table td{border-width:0 1px 1px 0}' +
        '.fz-box .rk-table tr>*:first-child{border-left-width:1px}' +
        '.fz-head{position:sticky!important;z-index:3;box-shadow:0 2px 4px rgba(13,31,60,.18)}' +
        '.fz-col{position:sticky!important;z-index:2}' +
        '.fz-head.fz-col{z-index:4}' +
        '.fz-edge{box-shadow:4px 0 6px -3px rgba(13,31,60,.28)}' +
        '.fz-box .rk-title,.fz-box .rk-line,.fz-label{position:sticky;left:0;width:max-content;max-width:100%}' +
        '.fz-label{display:inline-block}' +
        '.fz-box .rk-report{width:max-content;min-width:100%}' +
        '}';
    document.head.appendChild(style);

    function headRows(table) {
        if (table.tHead && table.tHead.rows.length) return Array.prototype.slice.call(table.tHead.rows);

        // a GridView puts its heading row in the body
        var first = table.rows[0];
        return first && first.querySelector('th') && !first.querySelector('td') ? [first] : [];
    }

    function scrollBox(table) {
        for (var p = table.parentElement; p && !p.matches('.main-content, main, form, body'); p = p.parentElement) {
            var o = getComputedStyle(p);
            if (/(auto|scroll)/.test(o.overflowX + o.overflowY)) return p;
        }

        var box = document.createElement('div');
        table.parentNode.insertBefore(box, table);
        box.appendChild(table);
        return box;
    }

    function solid(cell, fallback) {
        var row = getComputedStyle(cell).backgroundColor;
        if (row === 'rgba(0, 0, 0, 0)' || row === 'transparent') cell.style.backgroundColor = fallback;
    }

    // how many leading columns to keep: up to the name column, and the category beside it
    function leading(cells) {
        for (var i = 0; i < Math.min(cells.length, 4); i++)
            if (NAME.test(cells[i].textContent.trim()))
                return cells[i + 1] && /^category$/i.test(cells[i + 1].textContent.trim()) ? i + 2 : i + 1;
        return 0;
    }

    function freeze(table) {
        var head = headRows(table);
        if (!head.length || table.rows.length < 3 || !table.offsetWidth) return;

        var parent = table.parentElement;
        var wide = table.scrollWidth > parent.clientWidth + 4;
        if (table.rows.length < 9 && !wide) return;     // short tables need nothing

        var box = scrollBox(table);
        box.classList.add('fz-box');

        var top = 0;

        head.forEach(function (row) {
            Array.prototype.forEach.call(row.cells, function (cell) {
                cell.classList.add('fz-head');
                cell.style.top = top + 'px';
                solid(cell, '#eef1f6');
            });
            top += row.offsetHeight;
        });

        var fixed = table.scrollWidth > box.clientWidth + 4 && head.length === 1 ? leading(head[0].cells) : 0;
        var left = [], x = 0;

        for (var i = 0; i < fixed; i++) { left.push(x); x += head[0].cells[i].offsetWidth; }
        if (x > box.clientWidth * 0.6) fixed = 0;          // never let the frozen part fill the screen

        Array.prototype.forEach.call(table.rows, function (row) {
            var at = 0;

            // a group heading across the whole table keeps its text in view
            if (row.cells.length === 1 && row.cells[0].colSpan > 1) {
                var only = row.cells[0];
                if (!only.querySelector('.fz-label') && !only.children.length) {
                    var label = document.createElement('span');
                    label.className = 'fz-label';
                    label.style.left = '6px';
                    label.textContent = only.textContent;
                    only.textContent = '';
                    only.appendChild(label);
                }
                return;
            }

            Array.prototype.forEach.call(row.cells, function (cell) {
                var span = cell.colSpan;

                if (at < fixed && at + span <= fixed) {
                    cell.classList.add('fz-col');
                    cell.style.left = left[at] + 'px';
                    if (at + span === fixed) cell.classList.add('fz-edge');
                    solid(cell, '#fff');
                }

                at += span;
            });
        });
    }

    function run() {
        if (window.innerWidth < 768) return;

        Array.prototype.forEach.call(document.querySelectorAll('table'), function (table) {
            if (table.dataset.frozen || table.closest('.modal, .ui-datepicker, .mega-menu, .sidebar, .topbar, table table, .no-freeze')) return;
            if (!table.offsetWidth) return;              // hidden tab or panel: picked up when it is shown
            table.dataset.frozen = '1';
            freeze(table);
        });
    }

    window.addEventListener('load', function () {
        setTimeout(run, 150);
        document.addEventListener('shown.bs.tab', run);
        if (window.jQuery) jQuery(document).on('draw.dt', function () { setTimeout(run, 0); });
        if (window.Sys && Sys.WebForms)
            Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () { setTimeout(run, 100); });
    });
})();
