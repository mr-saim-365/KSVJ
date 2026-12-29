// Side menu as a mega menu: icon tiles, hover switching between open groups, and a search over all pages.
// Works only on the links the server rendered for this user, so role access is unchanged. Styles: Css/mega-menu.css.
(function () {
    var sidebar = document.getElementById('sidebar');
    var nav = document.getElementById('sidebarNav');
    var input = document.getElementById('sidebarSearchInput');
    var none = document.getElementById('sidebarSearchNone');

    if (!sidebar || !nav || !input) return;

    var ICONS = {
        'memberlist': 'fa-address-book', 'memberdonationhistory': 'fa-hand-holding-heart',
        'loanregister': 'fa-hand-holding-dollar', 'memberupdateinformation': 'fa-user-pen',
        'financialstatistics': 'fa-chart-pie', 'memberidcard': 'fa-id-card', 'events': 'fa-calendar-check',
        'fiscalyear': 'fa-calendar-days', 'workingfiscalyear': 'fa-calendar-check', 'chartofaccount': 'fa-sitemap',
        'askdata': 'fa-comments', 'voucherslist': 'fa-receipt', 'voucherdoublepostcheck': 'fa-clone',
        'memberlistdetail': 'fa-list', 'memberduesdetail': 'fa-money-bill-wave', 'memberchilddetail': 'fa-children',
        'membereducationsupportdetail': 'fa-graduation-cap', 'membergraveyarddetail': 'fa-monument',
        'membersledger': 'fa-book', 'donationpivot': 'fa-table', 'loanreports': 'fa-chart-column',
        'accountsledger': 'fa-book-open', 'groupledger': 'fa-layer-group', 'accountsummary': 'fa-calculator',
        'dailyvouchersnature': 'fa-calendar-day',
        'membercategorymanage': 'fa-tags', 'memberfamilymanage': 'fa-people-roof', 'electionyear': 'fa-calendar',
        'memberelectionpositionmanage': 'fa-ranking-star', 'memberelectioncontributorlist': 'fa-coins',
        'electionvoting': 'fa-check-to-slot', 'electionresult': 'fa-trophy', 'electionvotersetup': 'fa-user-check',
        'membermonthlyfeeslab': 'fa-money-check-dollar', 'membermonthdetail': 'fa-calendar-plus',
        'emailhistory': 'fa-envelope', 'whatsapphistory': 'fa-comment-dots', 'supportaccountsetup': 'fa-credit-card',
        'newsletter': 'fa-newspaper', 'companylist': 'fa-building', 'companybrancheslist': 'fa-code-branch',
        'companydepartmentslist': 'fa-diagram-project', 'countrylist': 'fa-globe', 'citylist': 'fa-city',
        'userlist': 'fa-users-gear', 'userrolelist': 'fa-user-lock', 'activitylog': 'fa-clock-rotate-left',
        'dbmaintenance': 'fa-database'
    };

    function iconFor(a) {
        var file = (a.getAttribute('href') || '').split('?')[0].split('/').pop().toLowerCase().replace('.aspx', '');
        var i = document.createElement('i');
        i.className = 'fa-solid ' + (ICONS[file] || 'fa-file-lines') + ' mm-ic';
        return i;
    }

    function groups() { return nav.querySelectorAll(':scope > .nav-item[data-group]'); }

    function pageLinks(group) {
        return Array.prototype.filter.call(group.querySelectorAll('.submenu li a[href]'), function (a) {
            return a.getAttribute('href') !== '#' && !a.classList.contains('sb-clear');
        });
    }

    function textOf(el) { return (el.textContent || '').replace(/\s+/g, ' ').trim(); }

    function closeAll() {
        nav.querySelectorAll(':scope > .nav-item.open').forEach(function (o) { o.classList.remove('open'); });
    }

    // each heading and the links under it become one column of the panel
    function makeColumns(ul) {
        if (!ul.querySelector(':scope > li.submenu-group-title')) return;    // "Recent": no headings, plain tiles

        var col = null, count = 0;
        function newColumn() {
            var li = document.createElement('li');
            li.className = 'mm-col';
            li.appendChild(document.createElement('ul'));
            ul.appendChild(li);
            col = li.firstChild;
        }

        Array.prototype.slice.call(ul.children).forEach(function (li) {
            var nested = li.classList.contains('nav-item-sub');             // Admin > User: a column of its own
            if (nested || li.classList.contains('submenu-group-title') || !col) newColumn();
            col.appendChild(li);
            if (nested) col = null;
        });

        // links the user may not open are not there: a column with none left is hidden
        ul.querySelectorAll(':scope > li.mm-col').forEach(function (c) {
            if (c.querySelector('a[href]')) count++; else c.classList.add('mm-empty');
        });
        ul.style.setProperty('--mm-cols', count);
    }

    // the open panel starts level with the clicked main menu, moved up only as far as needed to fit
    function place(group) {
        var ul = group.querySelector(':scope > .submenu');
        ul.style.top = '';
        if (window.innerWidth < 992 || !group.classList.contains('open')) return;
        var wanted = group.getBoundingClientRect().top;
        ul.style.top = Math.max(8, Math.min(wanted, window.innerHeight - ul.offsetHeight - 8)) + 'px';
    }

    // ---- prepare the panels ----
    groups().forEach(function (group) {
        var ul = group.querySelector(':scope > .submenu');
        var title = group.querySelector(':scope > .nav-link-main .nav-text');
        if (!ul || !title) return;

        ul.setAttribute('data-title', textOf(title));

        // links the user may not open leave an empty <li>; a heading with nothing under it is hidden too
        ul.querySelectorAll('li').forEach(function (li) {
            if (!textOf(li)) li.classList.add('mm-empty');
        });
        makeColumns(ul);

        pageLinks(group).forEach(function (a) { a.insertBefore(iconFor(a), a.firstChild); });

        new MutationObserver(function () { place(group); }).observe(group, { attributes: true, attributeFilter: ['class'] });

        // the panel is closed on page load, so mark the group that holds the current page
        if (group.getAttribute('data-group') !== 'recent' && ul.querySelector('a.active'))
            group.classList.add('has-active');

        // once a panel is open, pointing at another group switches to it (short delay: moving into the panel must not switch)
        var timer;
        group.querySelector(':scope > .nav-link-main').addEventListener('mouseenter', function () {
            if (window.innerWidth < 992 || !nav.querySelector(':scope > .nav-item.open')) return;
            timer = setTimeout(function () { closeAll(); group.classList.add('open'); }, 150);
        });
        group.querySelector(':scope > .nav-link-main').addEventListener('mouseleave', function () { clearTimeout(timer); });
    });

    // ---- search: one panel with every matching page, grouped ----
    var results = document.createElement('div');
    results.className = 'mm-search';
    input.closest('.sidebar-search').appendChild(results);

    var selected = 0;

    function hits() { return results.querySelectorAll('a'); }

    function select(i) {
        var list = hits();
        if (!list.length) return;
        selected = (i + list.length) % list.length;
        list.forEach(function (a, n) { a.classList.toggle('sel', n === selected); });
        list[selected].scrollIntoView({ block: 'nearest' });
    }

    function clearSearch() {
        input.value = '';
        results.classList.remove('show');
        results.innerHTML = '';
        if (none) none.style.display = 'none';
    }

    input.addEventListener('input', function () {
        var q = this.value.trim().toLowerCase();
        results.innerHTML = '';
        closeAll();

        if (q) {
            groups().forEach(function (group) {
                if (group.getAttribute('data-group') === 'recent') return;
                var found = pageLinks(group).filter(function (a) { return textOf(a).toLowerCase().indexOf(q) >= 0; });
                if (!found.length) return;

                var head = document.createElement('h6');
                head.textContent = group.querySelector(':scope > .submenu').getAttribute('data-title');
                var grid = document.createElement('div');
                grid.className = 'mm-grid';

                found.forEach(function (a) {
                    var copy = document.createElement('a');
                    copy.href = a.getAttribute('href');
                    copy.appendChild(iconFor(a));
                    // "Staff" and "Members" sit under "User": say so in the results
                    var sub = a.closest('li.nav-item-sub');
                    var prefix = sub ? textOf(sub.querySelector('.submenu-link-main')) + ' \u203a ' : '';
                    copy.appendChild(document.createTextNode(prefix + textOf(a)));
                    grid.appendChild(copy);
                });

                results.appendChild(head);
                results.appendChild(grid);
            });
        }

        results.classList.toggle('show', !!results.firstChild);
        if (none) none.style.display = (q && !results.firstChild) ? '' : 'none';
        select(0);
    });

    input.addEventListener('keydown', function (e) {
        if (e.key === 'ArrowDown') { e.preventDefault(); select(selected + 1); }
        else if (e.key === 'ArrowUp') { e.preventDefault(); select(selected - 1); }
        else if (e.key === 'Enter') {
            e.preventDefault();             // the whole page is one ASP.NET form: Enter must not post it back
            var list = hits();
            if (list[selected]) window.location.href = list[selected].href;
        }
    });

    // ---- close ----
    document.addEventListener('click', function (e) {
        if (!sidebar.contains(e.target)) { closeAll(); clearSearch(); }
    });

    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape') { closeAll(); clearSearch(); }
        if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k' && !sidebar.classList.contains('collapsed')) {
            e.preventDefault();
            input.focus();
        }
    });

    nav.addEventListener('click', function (e) {
        var link = e.target.closest('.nav-link-main');
        if (link && link.getAttribute('href') === '#') clearSearch();
    });

    input.placeholder = 'Search menu... (Ctrl+K)';
})();
