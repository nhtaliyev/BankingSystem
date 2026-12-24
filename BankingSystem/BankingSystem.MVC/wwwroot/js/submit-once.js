// For forms marked data-submit-once: ignores a second click while the first one is being sent.
// The server is what guarantees that money moves once; this only avoids needless requests.
(function () {
    "use strict";

    var LOCK_MS = 10000;

    // Listening on the document runs this after the form's own checks, which may have cancelled the submit.
    document.addEventListener("submit", function (event) {
        var form = event.target;
        if (event.defaultPrevented || !form.hasAttribute("data-submit-once")) return;

        if (form.dataset.sending) {
            event.preventDefault();
            return;
        }

        var button = form.querySelector('button[type="submit"]');
        form.dataset.sending = "true";
        if (button) button.disabled = true;

        // If the page is still here (for example, loading was stopped), allow another try.
        setTimeout(function () {
            delete form.dataset.sending;
            if (button) button.disabled = false;
        }, LOCK_MS);
    });

    // The Back button can bring the page back from memory with its old key. Load it again to get a new one.
    window.addEventListener("pageshow", function (event) {
        if (event.persisted && document.querySelector("form[data-submit-once]")) window.location.reload();
    });
})();
