// Sidebar quick access: "Recent" (the last pages opened) at the top of the side menu.
// Works only on the links the user already has in the menu (a link the role cannot see is never shown), so nothing is exposed.
// Stored in the browser (localStorage) per user id: <aside id="sidebar" data-user="...">. Nothing is sent to the server.
(function () {
    var sidebar = document.getElementById('sidebar');
    var nav = document.getElementById('sidebarNav');
    var host = document.getElementById('sbQuick');

    if (!sidebar || !nav || !host) return;

    var MAX_RECENT = 6;
    var KEY = 'sbQuick:' + (sidebar.getAttribute('data-user') || 'anon');

    function load() {
        try {
            var s = JSON.parse(localStorage.getItem(KEY) || '{}');
            return { recent: Array.isArray(s.recent) ? s.recent : [] };
        } catch (e) { return { recent: [] }; }
    }

    function save(s) {
        try { localStorage.setItem(KEY, JSON.stringify(s)); } catch (e) { }
    }

    // "file.aspx?query" in lower case: the same key the active-link highlight of the master uses
    function keyOf(href) {
        var h = (href || '').split('#')[0];
        var file = h.split('?')[0].split('/').pop().toLowerCase();
        var q = h.indexOf('?') > -1 ? '?' + h.split('?')[1].toLowerCase() : '';
        return file + q;
    }

    // the real menu links (the ones the user is allowed to open), not the links this script adds
    function menuLinks() {
        return Array.prototype.filter.call(nav.querySelectorAll('.submenu li a[href]'), function (a) {
            return !a.closest('.sbq') && a.getAttribute('href') !== '#' && !a.classList.contains('submenu-link-main');
        });
    }

    function textOf(a) { return (a.textContent || '').replace(/\s+/g, ' ').trim(); }

    var state = load();
    var links = menuLinks();
    var byKey = {};
    links.forEach(function (a) { byKey[keyOf(a.getAttribute('href'))] = a; });

    // ---- remember the page that is open now (only when it is a menu page) ----
    var here = keyOf(window.location.pathname.split('/').pop() + window.location.search);

    if (byKey[here] && here.indexOf('dashboard.aspx') !== 0) {
        state.recent = state.recent.filter(function (k) { return k !== here; });
        state.recent.unshift(here);
        state.recent = state.recent.slice(0, MAX_RECENT);
        save(state);
    }

    // ---- the group ----
    function makeGroup(id, label, icon) {
        var item = document.createElement('div');
        item.className = 'nav-item sbq';
        item.setAttribute('data-group', id);
        item.id = 'sbq-' + id;
        item.innerHTML = '<a class="nav-link-main" data-label="' + label + '" href="#"><i class="fa-solid ' + icon + ' nav-ic"></i>' +
            '<span class="nav-text">' + label + '</span><i class="fa-solid fa-chevron-right chev"></i></a><ul class="submenu"></ul>';

        var link = item.querySelector('.nav-link-main');
        link.addEventListener('click', function (e) {
            e.preventDefault();
            var open = item.classList.contains('open');
            nav.querySelectorAll(':scope > .nav-item.open').forEach(function (o) { if (o !== item) o.classList.remove('open'); });
            item.classList.toggle('open', !open);
        });

        // collapsed (icon) sidebar: the flyout opens beside the icon, like the other groups
        item.addEventListener('mouseenter', function () {
            var sub = item.querySelector('.submenu');
            if (sidebar.classList.contains('collapsed') && sub) sub.style.top = item.getBoundingClientRect().top + 'px';
            else if (sub) sub.style.top = '';
        });

        host.parentNode.insertBefore(item, host);     // a direct child of the menu, so the menu's own accordion closes it too
        return item;
    }

    var recItem = makeGroup('recent', 'Recent', 'fa-clock-rotate-left');

    function fill(item, keys, emptyText, clearable) {
        var ul = item.querySelector('.submenu');
        ul.innerHTML = '';
        var shown = 0;

        keys.forEach(function (k) {
            var a = byKey[k];
            if (!a) return;     // not in this user's menu any more
            var li = document.createElement('li');
            var l = document.createElement('a');
            l.href = a.getAttribute('href');
            l.textContent = textOf(a);
            if (k === here) l.classList.add('active');
            li.appendChild(l);
            ul.appendChild(li);
            shown++;
        });

        if (clearable && shown > 0) {
            var c = document.createElement('li');
            c.className = 'sb-clear-li';
            c.innerHTML = '<a href="#" class="sb-clear">Clear list</a>';
            c.firstChild.addEventListener('click', function (e) {
                e.preventDefault();
                state.recent = [];
                save(state);
                render();
            });
            ul.appendChild(c);
        }

        item.style.display = shown > 0 ? '' : 'none';
        return shown;
    }

    function render() {
        fill(recItem, state.recent, '', true);
    }

    render();
})();
