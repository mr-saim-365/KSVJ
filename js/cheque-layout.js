// Cheque Layout page: the details of a cheque on a drawing in millimetres (the SVG viewBox is the cheque, so 1 unit = 1 mm).
// The positions live in "fields" and go to the server as JSON in hdnFields. The same rules print the PDF (App_Code/DAL/ChequePdf.cs).
(function () {
    var NS = 'http://www.w3.org/2000/svg', PT = 25.4 / 72;
    var NAMES = [
        ['date', 'Date', '02012027'], ['payee', 'Payee name', 'Muhammad Ali'], ['words1', 'Amount in words, line 1', 'One Lakh Twenty Three Thousand'],
        ['words2', 'Amount in words, line 2', 'Four Hundred Fifty Six Only'], ['figures', 'Amount in figures', '**123,456/-'], ['crossing', 'A/C Payee Only', 'A/C PAYEE ONLY']
    ];
    var OPTIONAL = { words2: 1, crossing: 1 };
    var svg = document.getElementById('clSvg'), body = document.querySelector('#clTable tbody');
    var hidden = document.getElementById('hdnFields'), wBox = document.getElementById('txtWidth'), hBox = document.getElementById('txtHeight');
    var fields, selected = '', drag = null;

    try { fields = JSON.parse(hidden.value); } catch (e) { return; }

    function num(v) { v = parseFloat(v); return isNaN(v) ? 0 : v; }
    function round(v) { return Math.round(v * 10) / 10; }
    function width() { return num(wBox.value) || 180; }
    function height() { return num(hBox.value) || 80; }
    function room(n) { var f = fields[n]; return n === 'date' ? (f.pitch ? 8 * f.pitch + 2 * f.gap : 6 * f.size * PT) : f.w; }

    function el(name, attrs, parent) {
        var x = document.createElementNS(NS, name);
        for (var k in attrs) x.setAttribute(k, attrs[k]);
        parent.appendChild(x);
        return x;
    }

    function draw() {
        svg.setAttribute('viewBox', '0 0 ' + width() + ' ' + height());
        while (svg.firstChild) svg.removeChild(svg.firstChild);

        var scan = document.getElementById('hdnScan').value;
        if (scan) el('image', { href: 'data:image/jpeg;base64,' + scan, x: 0, y: 0, width: width(), height: height(), preserveAspectRatio: 'none' }, svg);

        NAMES.forEach(function (d) {
            var n = d[0], f = fields[n];
            if (!f.on) return;
            var mm = f.size * PT, g = el('g', { 'class': 'f' + (n === selected ? ' sel' : ''), 'data-n': n }, svg);
            el('rect', { 'class': 'room', x: f.x, y: f.y - mm, width: Math.max(room(n), 1), height: mm }, g);
            if (n === 'date' && f.pitch) {
                for (var i = 0; i < 8; i++)
                    el('text', { x: f.x + f.pitch * (i + .5) + f.gap * (i >= 4 ? 2 : i >= 2 ? 1 : 0), y: f.y, 'font-size': mm, 'text-anchor': 'middle' }, g).textContent = d[2][i];
            } else {
                el('text', { x: f.x, y: f.y, 'font-size': mm }, g).textContent = n === 'date' ? '02-01-2027' : d[2];
            }
        });
        hidden.value = JSON.stringify(fields);
    }

    function table() {
        body.innerHTML = '';
        NAMES.forEach(function (d) {
            var n = d[0], f = fields[n], tr = document.createElement('tr');
            tr.setAttribute('data-n', n);

            var c = tr.insertCell(), on = document.createElement('input');
            on.type = 'checkbox'; on.checked = f.on; on.disabled = !OPTIONAL[n];
            on.setAttribute('aria-label', 'Print ' + d[1]);
            on.onchange = function () { f.on = on.checked; draw(); };
            c.appendChild(on);
            tr.insertCell().textContent = d[1];

            [['x', 1], ['y', 1], ['w', n !== 'date'], ['size', n !== 'words2'], ['pitch', n === 'date'], ['gap', n === 'date']].forEach(function (k) {
                var cell = tr.insertCell();
                if (!k[1]) return;
                var i = document.createElement('input');
                i.type = 'number'; i.step = k[0] === 'pitch' || k[0] === 'gap' ? '0.05' : '0.1'; i.className = 'form-control form-control-sm'; i.value = f[k[0]];
                i.setAttribute('data-k', k[0]);
                i.setAttribute('aria-label', d[1] + ' ' + k[0]);
                i.oninput = function () { f[k[0]] = num(i.value); if (n === 'words1' && k[0] === 'size') fields.words2.size = f.size; draw(); };
                i.onfocus = function () { select(n); };
                cell.appendChild(i);
            });
            body.appendChild(tr);
        });
    }

    function select(n) {
        selected = n;
        Array.prototype.forEach.call(body.rows, function (r) { r.className = r.getAttribute('data-n') === n ? 'sel' : ''; });
        draw();
    }

    function move(n, x, y) {
        var f = fields[n];
        f.x = round(Math.min(Math.max(x, 0), Math.max(width() - room(n), 0)));
        f.y = round(Math.min(Math.max(y, 0), height()));
        var row = body.querySelector('tr[data-n="' + n + '"]');
        row.querySelector('[data-k=x]').value = f.x;
        row.querySelector('[data-k=y]').value = f.y;
        draw();
    }

    function point(e) {
        var p = svg.createSVGPoint();
        p.x = e.clientX; p.y = e.clientY;
        return p.matrixTransform(svg.getScreenCTM().inverse());
    }

    svg.addEventListener('pointerdown', function (e) {
        var g = e.target.closest ? e.target.closest('.f') : null;
        if (!g) { select(''); return; }
        var n = g.getAttribute('data-n'), p = point(e);
        drag = { n: n, dx: p.x - fields[n].x, dy: p.y - fields[n].y };
        svg.setPointerCapture(e.pointerId);
        if (document.activeElement && document.activeElement.blur) document.activeElement.blur();
        select(n);
        e.preventDefault();
    });
    svg.addEventListener('pointermove', function (e) {
        if (!drag) return;
        var p = point(e);
        move(drag.n, p.x - drag.dx, p.y - drag.dy);
    });
    ['pointerup', 'pointercancel'].forEach(function (t) { svg.addEventListener(t, function () { drag = null; }); });

    document.addEventListener('keydown', function (e) {
        var step = { ArrowLeft: [-.5, 0], ArrowRight: [.5, 0], ArrowUp: [0, -.5], ArrowDown: [0, .5] }[e.key];
        if (!step || !selected || !fields[selected].on || /^(INPUT|SELECT|TEXTAREA)$/.test(document.activeElement.tagName)) return;
        e.preventDefault();
        move(selected, fields[selected].x + step[0], fields[selected].y + step[1]);
    });

    wBox.addEventListener('input', draw);
    hBox.addEventListener('input', draw);

    // before every button: the positions go to the server, the large picture does not
    window.clKeep = function () { hidden.value = JSON.stringify(fields); document.getElementById('hdnScan').value = ''; };

    table();
    draw();
})();
