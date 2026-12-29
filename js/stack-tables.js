// Narrow screens: list tables are shown as cards (Css/stack-tables.css). This labels every cell with
// its column heading. A table can opt out with class "no-stack".
(function () {
    'use strict';

    var LISTS = 'table.table, table.vs-table, table.pdh-table';
    var SKIP = '.no-stack, .member-dt';      // member lists already draw their own cards

    // the single heading row; null for layouts that cannot be turned into labelled cards
    function headingRow(table) {
        var row = null;
        if (table.tHead && table.tHead.rows.length) {
            if (table.tHead.rows.length > 1) return null;
            row = table.tHead.rows[0];
        } else if (table.rows.length && !table.rows[0].querySelector('td')) {
            row = table.rows[0];             // GridView without a <thead>
        }
        if (!row) return null;
        for (var i = 0; i < row.cells.length; i++)
            if (row.cells[i].colSpan > 1) return null;
        return row;
    }

    function label(table) {
        if (table.matches(SKIP) || table.parentElement.closest('table')) return;

        var head = headingRow(table);
        if (!head) return;

        var names = Array.prototype.map.call(head.cells, function (cell) {
            return cell.textContent.replace(/\s+/g, ' ').trim();
        });

        table.classList.add('stack-table');
        head.classList.add('stack-head');

        Array.prototype.forEach.call(table.rows, function (row) {
            if (row === head) return;
            var column = 0;
            Array.prototype.forEach.call(row.cells, function (cell) {
                if (cell.colSpan > 1) cell.classList.add('stack-full');          // totals, "no records", pager
                else if (!cell.hasAttribute('data-label')) cell.setAttribute('data-label', names[column] || '');
                column += cell.colSpan;
            });
        });
    }

    var waiting = false;

    function run() {
        waiting = false;
        document.querySelectorAll(LISTS).forEach(label);
    }

    // rows are redrawn by paging, searching and partial page updates
    new MutationObserver(function () {
        if (!waiting) { waiting = true; requestAnimationFrame(run); }
    }).observe(document.body, { childList: true, subtree: true });

    run();
})();
