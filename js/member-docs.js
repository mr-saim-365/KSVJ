// Member documents popup (Admin/MemberList.aspx): upload and gallery, through Admin/MemberDocUpload.ashx.
(function () {
    var modalEl = document.getElementById('memberDocsModal');
    if (!modalEl) return;

    var url = modalEl.getAttribute('data-url');
    var fileInput = document.getElementById('memberDocFile');
    var titleInput = document.getElementById('memberDocTitle');
    var drop = document.getElementById('memberDocDrop');
    var dropText = document.getElementById('memberDocDropText');
    var statusEl = document.getElementById('memberDocsStatus');
    var listEl = document.getElementById('memberDocsList');
    var noteEl = document.getElementById('memberDocsNote');

    var emptyDropText = dropText.textContent;
    var memberId = null;
    var waiting = [];         // files picked or dropped, uploading one after the other
    var busy = false;

    var IMAGES = ['.jpg', '.jpeg', '.png', '.gif'];
    var ICONS = {
        '.pdf': 'fa-file-pdf text-danger', '.doc': 'fa-file-word text-primary', '.docx': 'fa-file-word text-primary',
        '.xls': 'fa-file-excel text-success', '.xlsx': 'fa-file-excel text-success'
    };

    function esc(text) {
        return String(text || '').replace(/[&<>"']/g, function (c) {
            return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c];
        });
    }

    // a CNIC is recognised by its name, as the older records are named: "CNIC FRONT", "Tahir Aziz NIC Back",
    // and also an image named only "Shaukat Ali Back" / "... Front"
    function cnicSide(doc) {
        var name = doc.fileName || '';
        if (/(^|[^a-z])c?nic([^a-z]|$)/i.test(name)) return /back/i.test(name) ? 'back' : 'front';
        var m = IMAGES.indexOf(doc.fileExt) >= 0 && /(^|[^a-z])(front|back)\s*$/i.exec(name);
        return m ? m[2].toLowerCase() : '';
    }

    function card(d) {
        var side = cnicSide(d);
        var preview;
        if (d.missing) preview = '<span class="md-thumb md-missing"><i class="fa-solid fa-file-circle-exclamation"></i><small>File not found</small></span>';
        else if (IMAGES.indexOf(d.fileExt) >= 0) preview = '<a class="md-thumb" href="' + esc(d.fileUrl) + '" target="_blank" rel="noopener"><img src="' + esc(d.fileUrl) + '" alt="' + esc(d.fileName) + '" loading="lazy" /></a>';
        else preview = '<a class="md-thumb" href="' + esc(d.fileUrl) + '" target="_blank" rel="noopener"><i class="fa-solid ' + (ICONS[d.fileExt] || 'fa-file text-secondary') + '"></i></a>';

        var actions = '';
        if (!d.missing) {
            actions += '<a class="btn" href="' + esc(d.fileUrl) + '" target="_blank" rel="noopener" title="View"><i class="fa-solid fa-eye"></i></a>';
            actions += d.docId
                ? '<a class="btn" href="' + esc(url + '?action=download&docId=' + d.docId) + '" title="Download"><i class="fa-solid fa-download"></i></a>'
                : '<a class="btn" href="' + esc(d.fileUrl) + '" download title="Download"><i class="fa-solid fa-download"></i></a>';
        }
        // a file without a database record has no delete
        if (d.docId) actions += '<button type="button" class="btn md-delete" data-id="' + d.docId + '" title="Delete"><i class="fa-solid fa-trash"></i></button>';

        return '<div class="md-card' + (side ? ' md-cnic' : '') + '">' +
            (side ? '<span class="md-badge"><i class="fa-solid fa-id-card"></i> CNIC ' + side.toUpperCase() + '</span>' : '') +
            preview +
            '<div class="md-info"><div class="md-name" title="' + esc(d.fileName) + '">' + esc(d.fileName) + '</div>' +
            '<div class="md-meta">' + esc(d.uploadedDate) + (d.missing ? '' : ' &bull; ' + (d.fileSizeKB >= 1024 ? (d.fileSizeKB / 1024).toFixed(1) + ' MB' : d.fileSizeKB + ' KB')) + '</div></div>' +
            '<div class="md-actions">' + actions + '</div></div>';
    }

    function render(docs) {
        // CNICs first, then files that can be opened, then records whose file is missing
        function rank(d) { return (d.missing ? 4 : 0) + ({ front: 0, back: 1 }[cnicSide(d)] + 1 || 3); }
        docs.sort(function (a, b) { return rank(a) - rank(b); });

        statusEl.innerHTML = ['front', 'back'].map(function (side) {
            var found = docs.filter(function (d) { return cnicSide(d) === side; });
            var ok = found.some(function (d) { return !d.missing; });
            var icon = ok ? 'fa-circle-check' : found.length ? 'fa-triangle-exclamation' : 'fa-circle-xmark';
            var text = ok ? 'on file' : found.length ? 'recorded, file not found' : 'not uploaded';
            return '<span class="md-chip ' + (ok ? 'ok' : found.length ? 'warn' : 'no') + '"><i class="fa-solid ' + icon + '"></i> CNIC ' + side + ': ' + text + '</span>';
        }).join('');

        listEl.innerHTML = docs.length ? docs.map(card).join('')
            : '<div class="md-empty"><i class="fa-solid fa-folder-open"></i> No documents uploaded yet</div>';

        var missing = docs.filter(function (d) { return d.missing; }).length;
        noteEl.textContent = missing ? missing + ' record(s) point to a file that is not in Admin/Documents/MemberDocs on this server.' : '';
    }

    function message(html) {
        statusEl.innerHTML = '';
        noteEl.textContent = '';
        listEl.innerHTML = '<div class="md-empty">' + html + '</div>';
    }

    function load() {
        var id = memberId;
        if (!busy) message('<i class="fa-solid fa-spinner fa-spin"></i> Loading...');
        fetch(url + '?action=list&memberId=' + encodeURIComponent(id))
            .then(function (r) { return r.json(); })
            .then(function (data) {
                if (id !== memberId) return;                    // another member was opened meanwhile
                if (!data.success) message(esc(data.message || 'Failed to load documents.'));
                else render(data.documents);
            })
            .catch(function () { if (id === memberId) message('Failed to load documents. Please reload the page.'); });
    }

    function kind() { return modalEl.querySelector('input[name="mdKind"]:checked').value; }

    function baseName(file) { return file.name.replace(/\.[^.]+$/, ''); }

    function progress() {
        drop.classList.toggle('has-file', busy);
        dropText.innerHTML = busy
            ? '<i class="fa-solid fa-spinner fa-spin"></i> Uploading ' + esc(waiting[0].file.name) +
              (waiting.length > 1 ? ' (' + (waiting.length - 1) + ' more waiting)' : '')
            : esc(emptyDropText);
    }

    // picked or dropped files go straight up, with the type and name chosen above
    function addFiles(files) {
        var list = Array.prototype.filter.call(files, function (file) {
            if (file.size <= 3 * 1024 * 1024) return true;
            toastr.error(esc(file.name) + ' is too large (max 3MB).');
            return false;
        });
        fileInput.value = '';                       // so the same file can be picked again
        if (!list.length) return;

        var mark = kind(), typed = titleInput.value.trim();
        if (mark && list.length > 1) {
            toastr.warning('Pick one file for ' + (mark === 'CNIC FRONT' ? 'CNIC Front' : 'CNIC Back') + '.');
            return;
        }

        list.forEach(function (file, i) {
            var title = typed ? typed + (list.length > 1 ? ' ' + (i + 1) : '') : (mark || baseName(file));
            // a CNIC keeps its mark even when a different name was typed
            if (mark && !cnicSide({ fileName: title })) title += ' - ' + mark;
            waiting.push({ file: file, title: title, member: memberId });
        });

        clearFields();                              // the next pick starts fresh
        if (!busy) send(0);
    }

    // one request per file
    function send(done) {
        var item = waiting[0];
        if (!item) {
            busy = false;
            progress();
            if (done) toastr.success(done === 1 ? 'Document uploaded.' : done + ' documents uploaded.');
            return;
        }

        busy = true;
        progress();

        var data = new FormData();
        data.append('action', 'upload');
        data.append('memberId', item.member);       // stays right if another member is opened meanwhile
        data.append('title', item.title);
        data.append('file', item.file);

        post(data, function (ok) {
            waiting.shift();
            if (ok && item.member === memberId) load();
            send(ok ? done + 1 : done);
        }, 'Failed to upload ' + esc(item.file.name) + '.');
    }

    function clearFields() {
        titleInput.value = '';
        modalEl.querySelector('input[name="mdKind"][value=""]').checked = true;
    }

    window.openMemberDocs = function (id, name, shipNo) {
        memberId = id;
        document.getElementById('memberDocsModalLabel').innerHTML = 'Documents - ' + esc(name) +
            (shipNo ? ' <span class="md-shipno">Membership # ' + esc(shipNo) + '</span>' : '');
        clearFields();
        progress();
        bootstrap.Modal.getOrCreateInstance(modalEl).show();
        load();
    };

    modalEl.querySelectorAll('input[name="mdKind"]').forEach(function (radio) {
        radio.addEventListener('change', function () {
            if (this.value) titleInput.value = this.value;
            else if (/^CNIC (FRONT|BACK)$/.test(titleInput.value)) titleInput.value = '';
        });
    });

    // the whole page is one ASP.NET form: Enter must not post it back
    titleInput.addEventListener('keydown', function (e) { if (e.key === 'Enter') e.preventDefault(); });

    fileInput.setAttribute('multiple', 'multiple');
    fileInput.addEventListener('change', function () { addFiles(fileInput.files); });
    ['dragenter', 'dragover'].forEach(function (name) {
        drop.addEventListener(name, function (e) { e.preventDefault(); drop.classList.add('over'); });
    });
    ['dragleave', 'drop'].forEach(function (name) {
        drop.addEventListener(name, function (e) { e.preventDefault(); drop.classList.remove('over'); });
    });
    drop.addEventListener('drop', function (e) { addFiles(e.dataTransfer.files); });

    function post(data, done, failText) {
        fetch(url, { method: 'POST', body: data })
            .then(function (r) { return r.json(); })
            .then(function (res) {
                if (!res.success) toastr.error(res.message || failText);
                done(res.success);
            })
            .catch(function () { toastr.error(failText); done(false); });
    }

    listEl.addEventListener('click', function (e) {
        var btn = e.target.closest('.md-delete');
        if (!btn) return;

        Swal.fire({
            title: 'Delete Document?', text: 'This document will be removed from the list.', icon: 'warning',
            showCancelButton: true, confirmButtonText: 'Delete', confirmButtonColor: '#d33', reverseButtons: true
        }).then(function (result) {
            if (!result.isConfirmed) return;
            var data = new FormData();
            data.append('action', 'delete');
            data.append('docId', btn.getAttribute('data-id'));
            post(data, function (ok) {
                if (!ok) return;
                toastr.success('Document deleted.');
                load();
            }, 'Failed to delete document.');
        });
    });
})();
