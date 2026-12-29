// Turns the browser's own "saved values" dropdown (autocomplete / autofill history) off for every text box of the page, so it never
// covers the date pickers and drop-downs and old values are not suggested. Applies to the fields that exist on load, the ones that
// appear later (partial postbacks, popups) and the ones the page adds by script. Password fields are left to the browser on purpose.
(function () {
    var SKIP = 'input[type=password],input[type=hidden],input[type=checkbox],input[type=radio],input[type=file],input[type=submit],input[type=button]';

    function off(root) {
        var scope = root && root.querySelectorAll ? root : document;
        var list = scope.querySelectorAll('input,textarea');
        for (var i = 0; i < list.length; i++) {
            var e = list[i];
            if (e.matches && e.matches(SKIP)) continue;
            if (e.getAttribute('autocomplete') !== 'off') e.setAttribute('autocomplete', 'off');
        }
        var forms = scope.querySelectorAll ? scope.querySelectorAll('form') : [];
        for (var f = 0; f < forms.length; f++) if (forms[f].getAttribute('autocomplete') !== 'off') forms[f].setAttribute('autocomplete', 'off');
    }

    function start() {
        off(document);
        try { new MutationObserver(function () { off(document); }).observe(document.body, { childList: true, subtree: true }); } catch (x) { }
        try {
            if (window.Sys && Sys.WebForms && Sys.WebForms.PageRequestManager)
                Sys.WebForms.PageRequestManager.getInstance().add_endRequest(function () { off(document); });
        } catch (x) { }
    }

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start); else start();
})();
