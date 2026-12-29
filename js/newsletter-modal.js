// Shared newsletter modal (Admin/NewsLetter.aspx and Default.aspx).
// docUrls: array of file URLs (a single string is still accepted).
var NL_IMAGE_EXT = ["jpg", "jpeg", "png", "gif", "bmp", "webp", "tif", "tiff"];

// Inline !important wins over any stylesheet rule
function setVisible(el, visible) {
    if (visible) {
        el.style.removeProperty("display");
    } else {
        el.style.setProperty("display", "none", "important");
    }
}

function nlExt(url) {
    var path = url.split("?")[0];
    return path.substring(path.lastIndexOf(".") + 1).toLowerCase();
}

function nlFileName(url) {
    var path = url.split("?")[0];
    return decodeURIComponent(path.substring(path.lastIndexOf("/") + 1));
}

function nlIconClass(ext) {
    return NL_IMAGE_EXT.indexOf(ext) >= 0 ? "fa-regular fa-file-image" :
        ext === "pdf" ? "fa-regular fa-file-pdf" :
            (ext === "xls" || ext === "xlsx") ? "fa-regular fa-file-excel" :
                "fa-regular fa-file-word";
}

// Modal state: the files of the newsletter being shown and the current one
var nlFiles = [];
var nlIndex = 0;
var nlDate = "";

// Arrows, counter and their styles are created once (shared by both pages)
function nlEnsureNav() {

    if (document.getElementById("newsletterModalPrev")) return;

    var style = document.createElement("style");
    style.textContent =
        ".newsletter-modal-picture-box{position:relative}" +
        ".newsletter-modal-date{margin-left:auto;margin-right:18px;text-align:right;position:relative;z-index:3}" +
        ".newsletter-modal-date .newsletter-modal-eyebrow{margin-bottom:1px}" +
        ".newsletter-modal-date-value{color:#fff;font-size:14px;font-weight:700;white-space:nowrap}" +
        "@media(max-width:576px){.newsletter-modal-date .newsletter-modal-eyebrow{display:none}.newsletter-modal-date-value{font-size:11px;white-space:normal;max-width:90px}.newsletter-modal-date{margin-right:8px}}" +
        ".nl-nav{position:absolute;top:50%;transform:translateY(-50%);z-index:5;width:38px;height:38px;border:0;border-radius:50%;" +
        "background:rgba(13,31,60,.72);color:#fff;font-size:16px;display:flex;align-items:center;justify-content:center;cursor:pointer;" +
        "box-shadow:0 3px 10px rgba(0,0,0,.25)}" +
        ".nl-nav:hover{background:rgba(13,31,60,.9)}" +
        "#newsletterModalPrev{left:14px}#newsletterModalNext{right:14px}" +
        ".nl-counter{position:absolute;top:14px;right:16px;z-index:5;padding:2px 10px;border-radius:12px;" +
        "background:rgba(13,31,60,.72);color:#fff;font-size:12px;font-weight:700}" +
        ".nl-tile-inner{text-align:center;padding:12px}.nl-tile-inner i{font-size:56px;margin-bottom:10px;display:block}" +
        ".nl-tile-inner small{display:block;margin-top:6px;font-size:12px;letter-spacing:0;font-weight:600;color:#8a94a6}";
    document.head.appendChild(style);

    var box = document.querySelector(".newsletter-modal-picture-box");

    function mk(id, cls, html, handler) {
        var b = document.createElement(cls === "nl-counter" ? "span" : "button");
        b.id = id;
        b.className = cls;
        if (cls !== "nl-counter") b.type = "button";
        b.innerHTML = html;
        if (handler) b.addEventListener("click", handler);
        box.appendChild(b);
    }

    mk("newsletterModalPrev", "nl-nav", '<i class="fa-solid fa-chevron-left"></i>', function () { nlStep(-1); });
    mk("newsletterModalNext", "nl-nav", '<i class="fa-solid fa-chevron-right"></i>', function () { nlStep(1); });
    mk("newsletterModalCounter", "nl-counter", "", null);

    // Keyboard arrows while the modal is open
    document.addEventListener("keydown", function (e) {
        var m = document.getElementById("newsletterModal");
        if (!m || !m.classList.contains("show") || nlFiles.length < 2) return;
        if (e.key === "ArrowLeft") nlStep(-1);
        else if (e.key === "ArrowRight") nlStep(1);
    });

    // Swipe on touch screens
    var sx = null;
    box.addEventListener("touchstart", function (e) { sx = e.touches[0].clientX; }, { passive: true });
    box.addEventListener("touchend", function (e) {
        if (sx === null || nlFiles.length < 2) return;
        var dx = e.changedTouches[0].clientX - sx;
        sx = null;
        if (Math.abs(dx) > 60) nlStep(dx < 0 ? 1 : -1);
    }, { passive: true });
}

function nlStep(dir) {
    if (nlFiles.length < 2) return;
    nlShow((nlIndex + dir + nlFiles.length) % nlFiles.length);
}

// Show file #i, update arrows + counter
function nlShow(i) {
    nlIndex = i;

    var many = nlFiles.length > 1;
    setVisible(document.getElementById("newsletterModalPrev"), many);
    setVisible(document.getElementById("newsletterModalNext"), many);

    var counter = document.getElementById("newsletterModalCounter");
    setVisible(counter, many);
    counter.textContent = (i + 1) + " / " + nlFiles.length;

    nlSelectFile(nlFiles[i] || "", nlDate);

    // Download button: one file = that file, several = zip of all
    var dl = document.getElementById("newsletterModalDownload");
    if (many) {
        dl.innerHTML = '<i class="fa-solid fa-file-zipper me-2"></i>Download all (' + nlFiles.length + ')';
        dl.style.width = "auto";
        dl.style.padding = "0 16px";
        dl.title = "Download all files as one zip";
    } else {
        dl.innerHTML = '<i class="fa-solid fa-cloud-arrow-down"></i>';
        dl.style.width = "";
        dl.style.padding = "";
        dl.title = "Download";
    }
}

function nlSelectFile(url, uploadDate) {

    var box = document.getElementById("newsletterModalPreview");
    var viewBtn = document.getElementById("newsletterModalView");
    var dlBtn = document.getElementById("newsletterModalDownload");
    var captionName = document.getElementById("newsletterModalFileName");
    var captionDate = document.getElementById("newsletterModalFileDate");
    var captionIcon = document.getElementById("newsletterModalFileIcon");
    var caption = captionName.parentNode;

    box.innerHTML = "";

    if (!url) {
        box.innerHTML = '<div class="newsletter-file-tile">NO FILE</div>';
        setVisible(viewBtn, false);
        setVisible(dlBtn, false);
        setVisible(caption, false);
        return;
    }

    viewBtn.href = url;
    // Several files: the button downloads all of them as one zip
    dlBtn.href = nlFiles.length > 1 ? nlZipUrl(url) : url;

    var ext = nlExt(url);

    // View (new tab) only for files the browser can open (image / PDF)
    setVisible(viewBtn, NL_IMAGE_EXT.indexOf(ext) >= 0 || ext === "pdf");
    setVisible(dlBtn, true);
    setVisible(caption, true);

    captionName.textContent = nlFileName(url).replace(/(\.(jpe?g|png|gif|bmp|webp|tiff?|pdf|docx?|xlsx?))+$/i, "");
    captionDate.textContent = "";
    captionIcon.className = nlIconClass(ext);

    if (NL_IMAGE_EXT.indexOf(ext) >= 0) {
        var img = document.createElement("img");
        img.className = "newsletter-preview-img";
        img.src = url;
        box.appendChild(img);
    }
    else if (ext === "pdf") {
        var frame = document.createElement("iframe");
        frame.className = "newsletter-preview-frame";
        frame.src = url + "#toolbar=0&navpanes=0";
        box.appendChild(frame);
    }
    else {
        // Word / Excel cannot be previewed in the browser: type tile + hint
        var isExcel = (ext === "xls" || ext === "xlsx");
        var tile = document.createElement("div");
        tile.className = "newsletter-file-tile";
        tile.innerHTML =
            '<div class="nl-tile-inner">' +
            '<i class="' + nlIconClass(ext) + '" style="color:' + (isExcel ? "#16a05d" : "#2868e8") + '"></i>' +
            (isExcel ? "EXCEL" : "WORD") +
            '<small>Preview not available &mdash; use the download button</small>' +
            '</div>';
        box.appendChild(tile);
    }
}

function showNewsletterModal(title, uploadDate, description, docUrls) {

    if (typeof docUrls === "string") docUrls = docUrls ? [docUrls] : [];
    docUrls = docUrls || [];

    document.getElementById("newsletterModalTitle").textContent = title || "KSVJ Newsletter";
    document.getElementById("newsletterModalUploadDate").textContent = uploadDate || "-";
    document.getElementById("newsletterModalDescription").textContent = description || "No description available.";

    nlEnsureNav();

    // Thumbnail tile click can ask to open on a specific file
    var start = window.nlStartIndex || 0;
    window.nlStartIndex = 0;
    if (start >= docUrls.length) start = 0;

    nlFiles = docUrls;
    nlDate = uploadDate;

    // The old chip strip is replaced by the arrows
    setVisible(document.getElementById("newsletterModalFiles"), false);

    nlShow(start);

    bootstrap.Modal
        .getOrCreateInstance(document.getElementById("newsletterModal"))
        .show();
}

// Thumbnail tiles on a card: open the card's modal on the clicked file.
// Capture phase, so it also beats the card-level onclick on the home page.
document.addEventListener("click", function (e) {
    var t = e.target.closest ? e.target.closest(".newsletter-thumb") : null;
    if (!t) return;

    e.preventDefault();
    e.stopPropagation();

    var card = t.closest(".newsletter-item");
    var view = card ? card.querySelector(".newsletter-view") : null;

    if (view) {
        window.nlStartIndex = parseInt(t.getAttribute("data-idx"), 10) || 0;
        view.click();
    }
}, true);

// Zip download URL of the newsletter that owns this file URL:
// {app root}Default.aspx?dl={id}  (the id is the folder name Documents/News/{id}/)
function nlZipUrl(url) {
    var m = /^(.*?)Admin\/Documents\/News\/(\d+)\//i.exec(url.split("?")[0]);
    return m ? m[1] + "Default.aspx?dl=" + m[2] : url;
}
