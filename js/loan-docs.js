// Documents popup for a loan and for its payment / recovery lines (Admin/LoanDocs.ashx).
// Any button with data-loandoc data-lid="..." [data-pid="..."] [data-title="..."] opens it; the button shows how many files it has.
(function () {
    var MAX = 3 * 1024 * 1024, OK = ['pdf', 'jpg', 'jpeg', 'png', 'gif', 'webp'];
    var API = 'LoanDocs.ashx?action=';
    var lid = 0, pid = 0, modal;

    function el(i) { return document.getElementById(i); }
    function esc(s) { return String(s).replace(/[&<>"']/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]; }); }
    function size(b) { return b >= 1048576 ? (b / 1048576).toFixed(1) + ' MB' : Math.max(1, Math.round(b / 1024)) + ' KB'; }
    function msg(t, ok) { if (window.toastr) (ok ? toastr.success : toastr.error)(t); else alert(t); }
    function link(a, d) { return API + a + '&doc=' + d; }
    function json(url, options) {
        options = options || {};
        options.credentials = 'same-origin';
        return fetch(url, options).then(function (r) { return r.json(); });
    }

    function build() {
        if (el('ldModal')) return;

        var style = document.createElement('style');
        style.textContent =
            '.ld-drop{border:2px dashed #b9c2d6;border-radius:10px;padding:18px;text-align:center;cursor:pointer;color:#52667d;background:#f6f8fb}' +
            '.ld-drop.over{border-color:#1d2440;background:#e9eef7}.ld-drop i{font-size:22px;display:block;margin-bottom:4px}' +
            '.ld-grid{display:grid;grid-template-columns:repeat(auto-fill,minmax(160px,1fr));gap:10px;margin-top:12px}' +
            '.ld-card{border:1px solid #e3e8ef;border-radius:10px;padding:8px;text-align:center;background:#fff}' +
            '.ld-prev{height:100px;display:flex;align-items:center;justify-content:center;overflow:hidden}.ld-prev img{max-width:100%;max-height:100px}.ld-prev i{font-size:46px;color:#c0392b}' +
            '.ld-name{font-size:12px;font-weight:600;word-break:break-all;margin-top:4px}.ld-meta{font-size:11px;color:#6c757d;margin:2px 0 6px}' +
            '.ld-count{font-size:10px;font-weight:700;margin-left:3px}';
        document.head.appendChild(style);

        var box = document.createElement('div');
        box.innerHTML =
            '<div class="modal fade" id="ldModal" tabindex="-1" aria-hidden="true"><div class="modal-dialog modal-lg modal-dialog-scrollable"><div class="modal-content">' +
            '<div class="modal-header"><h5 class="modal-title">Documents <small class="text-muted ms-1" id="ldTitle"></small></h5><button type="button" class="btn-close" data-bs-dismiss="modal"></button></div>' +
            '<div class="modal-body"><div class="ld-drop" id="ldDrop"><i class="fa-solid fa-cloud-arrow-up"></i><b>Click to upload or drag &amp; drop</b> &bull; PDF or images, max 3 MB each</div>' +
            '<input type="file" id="ldFile" multiple accept=".pdf,.jpg,.jpeg,.png,.gif,.webp" style="display:none" /><div class="ld-grid" id="ldGrid"></div></div></div></div></div>';
        modal = box.firstChild;
        document.body.appendChild(modal);

        var drop = el('ldDrop'), file = el('ldFile');
        drop.addEventListener('click', function () { file.click(); });
        file.addEventListener('change', function () { if (file.files.length) upload(file.files); file.value = ''; });
        ['dragenter', 'dragover'].forEach(function (e) { drop.addEventListener(e, function (ev) { ev.preventDefault(); drop.classList.add('over'); }); });
        ['dragleave', 'drop'].forEach(function (e) { drop.addEventListener(e, function (ev) { ev.preventDefault(); drop.classList.remove('over'); }); });
        drop.addEventListener('drop', function (ev) { if (ev.dataTransfer.files.length) upload(ev.dataTransfer.files); });
        el('ldGrid').addEventListener('click', function (ev) {
            var b = ev.target.closest('[data-del]');
            if (b) confirmDelete(b.getAttribute('data-del'));
        });
    }

    function load() {
        var at = lid + '-' + pid;

        json(API + 'list&lid=' + lid + '&pid=' + pid)
            .then(function (d) {
                if (at !== lid + '-' + pid) return;
                if (!d.ok) { msg(d.message || 'Could not load the documents.', false); return; }
                render(d.files);
            })
            .catch(function () { msg('Could not load the documents.', false); });
    }

    function render(files) {
        if (!files.length) { el('ldGrid').innerHTML = '<div class="text-muted small">No documents attached yet.</div>'; return; }

        el('ldGrid').innerHTML = files.map(function (f) {
            var prev = f.IsImage ? '<img src="' + link('view', f.DocId) + '" alt="" />' : '<i class="fa-solid fa-file-pdf"></i>';
            return '<div class="ld-card"><div class="ld-prev">' + prev + '</div><div class="ld-name">' + esc(f.Name) + '</div>' +
                '<div class="ld-meta">' + size(f.Size) + ' &bull; ' + esc(f.By || '') + '<br/>' + esc(f.On) + '</div><div>' +
                '<a class="btn btn-sm btn-outline-secondary me-1" target="_blank" title="View" href="' + link('view', f.DocId) + '"><i class="fa-solid fa-eye"></i></a>' +
                '<a class="btn btn-sm btn-outline-secondary me-1" title="Download" href="' + link('download', f.DocId) + '"><i class="fa-solid fa-download"></i></a>' +
                '<button type="button" class="btn btn-sm btn-outline-secondary" title="Delete" data-del="' + f.DocId + '"><i class="fa-solid fa-trash"></i></button></div></div>';
        }).join('');
    }

    function upload(list) {
        var picked = [];

        Array.prototype.forEach.call(list, function (f) {
            var ext = f.name.split('.').pop().toLowerCase();
            if (OK.indexOf(ext) < 0) { msg(f.name + ': only PDF or images are allowed.', false); return; }
            if (f.size > MAX) { msg(f.name + ': larger than 3 MB.', false); return; }
            picked.push(f);
        });

        if (!picked.length) return;

        // one request per file, so many files together do not exceed the server's request limit
        var url = API + 'upload&lid=' + lid + '&pid=' + pid, saved = 0;

        picked.reduce(function (chain, f) {
            return chain.then(function () {
                var fd = new FormData();
                fd.append('files', f, f.name);
                return json(url, { method: 'POST', body: fd })
                    .then(function (d) { if (d.message) msg(d.message, false); saved += d.saved || 0; })
                    .catch(function () { msg(f.name + ': upload failed.', false); });
            });
        }, Promise.resolve()).then(function () {
            if (saved) msg(saved + ' document(s) uploaded.', true);
            load();
            counts();
        });
    }

    function remove(id) {
        json(link('delete', id), { method: 'POST' })
            .then(function (d) {
                if (d.ok) { msg('Document deleted.', true); load(); counts(); }
                else msg(d.message || 'Could not delete.', false);
            });
    }

    function confirmDelete(id) {
        if (window.Swal)
            Swal.fire({ title: 'Delete document?', text: 'This document will be removed from the loan.', icon: 'warning', showCancelButton: true, confirmButtonColor: '#d33', confirmButtonText: 'Delete' })
                .then(function (r) { if (r.isConfirmed) remove(id); });
        else if (confirm('Delete this document?')) remove(id);
    }

    function counts() {
        var buttons = document.querySelectorAll('[data-loandoc]');
        if (!buttons.length) return;

        json(API + 'counts').then(function (d) {
            if (!d.ok) return;

            Array.prototype.forEach.call(buttons, function (b) {
                var n = d.counts[b.getAttribute('data-lid') + '-' + (b.getAttribute('data-pid') || 0)] || 0;
                var badge = b.querySelector('.ld-count');
                if (!badge) { badge = b.appendChild(document.createElement('span')); badge.className = 'ld-count'; }
                badge.textContent = n ? n : '';
                b.classList.toggle('btn-secondary', n > 0);
                b.classList.toggle('btn-outline-secondary', n === 0);
            });
        }).catch(function () { });
    }

    document.addEventListener('click', function (ev) {
        var b = ev.target.closest('[data-loandoc]');
        if (!b) return;

        ev.preventDefault();
        build();
        lid = b.getAttribute('data-lid');
        pid = b.getAttribute('data-pid') || 0;
        el('ldTitle').textContent = b.getAttribute('data-title') || '';
        el('ldGrid').innerHTML = '';
        load();
        bootstrap.Modal.getOrCreateInstance(modal).show();
    });

    document.addEventListener('DOMContentLoaded', function () {
        build();
        counts();
        // the grids sit in an UpdatePanel: put the numbers back after it refreshes
        if (window.Sys && Sys.WebForms) Sys.WebForms.PageRequestManager.getInstance().add_endRequest(counts);
    });
})();
