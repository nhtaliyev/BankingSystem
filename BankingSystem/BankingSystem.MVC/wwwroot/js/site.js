// Small behaviours shared by every page. Each one is switched on by a data attribute in the markup:
//   <form data-confirm="Question?" data-confirm-label="Close card">   asks before the form is sent
//   <select data-autosubmit>                                          sends its form when the choice changes
//   <button data-copy="text">                                         copies the text
//   <button data-print>                                               opens the print window
//   <time datetime="..." data-local>                                  shows the time in the visitor's time zone
//   <ul data-password-rules="NewPassword">                            ticks the rules while the password is typed
//   <span data-countdown="30" data-then="/url">                       counts down, then replaces the page
// Every password field also gets a Show button.
(function () {
    "use strict";

    // ---------- Ask before a step that matters ----------
    function askFirst(form, onYes) {
        var dialog = document.createElement("dialog");
        dialog.className = "confirm-dialog";

        var question = document.createElement("p");
        question.id = "confirm-question";
        question.textContent = form.dataset.confirm;
        dialog.setAttribute("aria-labelledby", question.id);

        var buttons = document.createElement("div");
        var no = document.createElement("button");
        no.type = "button";
        no.className = "btn btn-light";
        no.textContent = "Cancel";

        var yes = document.createElement("button");
        yes.type = "button";
        yes.className = form.hasAttribute("data-confirm-danger") ? "btn btn-danger" : "btn btn-primary";
        yes.textContent = form.dataset.confirmLabel || "Continue";

        no.addEventListener("click", function () { dialog.close(); });
        yes.addEventListener("click", function () { dialog.close(); onYes(); });
        dialog.addEventListener("close", function () { dialog.remove(); });

        buttons.append(no, yes);
        dialog.append(question, buttons);
        document.body.append(dialog);
        dialog.showModal();
    }

    // Capture phase, so no other submit handler runs until the person has said yes.
    document.addEventListener("submit", function (event) {
        var form = event.target;
        if (!form.dataset || !form.dataset.confirm) return;

        if (form.dataset.confirmed) {
            delete form.dataset.confirmed;
            return;
        }

        event.preventDefault();
        event.stopImmediatePropagation();

        var submitter = event.submitter;
        askFirst(form, function () {
            form.dataset.confirmed = "true";
            form.requestSubmit(submitter || undefined);
            delete form.dataset.confirmed;
        });
    }, true);

    // ---------- Filters ----------
    document.querySelectorAll("[data-autosubmit]").forEach(function (field) {
        field.addEventListener("change", function () { field.form.requestSubmit(); });
    });

    // ---------- Copy and print ----------
    document.querySelectorAll("[data-copy]").forEach(function (button) {
        var label = button.querySelector("[data-copy-label]") || button;
        var original = label.textContent;

        button.addEventListener("click", function () {
            navigator.clipboard.writeText(button.dataset.copy).then(function () {
                label.textContent = "Copied";
            }, function () {
                label.textContent = "Copy failed";
            }).then(function () {
                setTimeout(function () { label.textContent = original; }, 2000);
            });
        });
    });

    document.querySelectorAll("[data-print]").forEach(function (button) {
        button.addEventListener("click", function () { window.print(); });
    });

    // ---------- Times ----------
    var timeFormat = new Intl.DateTimeFormat("en-GB", {
        day: "numeric", month: "short", year: "numeric", hour: "2-digit", minute: "2-digit"
    });
    document.querySelectorAll("time[data-local]").forEach(function (element) {
        var date = new Date(element.dateTime);
        if (isNaN(date)) return;
        element.title = element.textContent.trim();
        element.textContent = timeFormat.format(date);
    });

    // ---------- Passwords ----------
    document.querySelectorAll('input[type="password"]').forEach(function (input) {
        if (input.closest(".input-group")) return;

        var group = document.createElement("div");
        group.className = "input-group";
        input.before(group);

        var toggle = document.createElement("button");
        toggle.type = "button";
        toggle.className = "btn btn-outline-secondary";
        toggle.textContent = "Show";
        toggle.setAttribute("aria-label", "Show password");
        group.append(input, toggle);

        toggle.addEventListener("click", function () {
            var show = input.type === "password";
            input.type = show ? "text" : "password";
            toggle.textContent = show ? "Hide" : "Show";
            toggle.setAttribute("aria-label", show ? "Hide password" : "Show password");
        });
    });

    var passwordRules = {
        length: function (v) { return v.length >= 10; },
        upper: function (v) { return /[A-Z]/.test(v); },
        lower: function (v) { return /[a-z]/.test(v); },
        digit: function (v) { return /[0-9]/.test(v); },
        symbol: function (v) { return /[^A-Za-z0-9]/.test(v); }
    };
    document.querySelectorAll("[data-password-rules]").forEach(function (list) {
        var input = document.getElementById(list.dataset.passwordRules);
        if (!input) return;

        input.setAttribute("aria-describedby", list.id);
        function check() {
            list.querySelectorAll("[data-rule]").forEach(function (item) {
                item.classList.toggle("is-met", passwordRules[item.dataset.rule](input.value));
            });
        }
        input.addEventListener("input", check);
        check();
    });

    // ---------- Card number shown for a limited time ----------
    document.querySelectorAll("[data-countdown]").forEach(function (element) {
        var end = Date.now() + Number(element.dataset.countdown) * 1000;

        // replace() swaps this history entry, so the Back button cannot return to the page with the full number.
        var timer = setInterval(function () {
            var left = Math.ceil((end - Date.now()) / 1000);
            element.textContent = Math.max(left, 0);
            if (left <= 0) {
                clearInterval(timer);
                window.location.replace(element.dataset.then);
            }
        }, 250);
    });

    // ---------- Take people to the first field that needs fixing ----------
    document.querySelectorAll(".input-validation-error").forEach(function (input) {
        input.setAttribute("aria-invalid", "true");
    });
    var firstError = document.querySelector(".input-validation-error");
    if (firstError) firstError.focus();
})();
