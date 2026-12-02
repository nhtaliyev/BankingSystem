// Replaces the template's js/main.js. That file needs jQuery plus chart, carousel and date-picker plugins,
// and it throws on every page that has no chart. The admin pages only need these three small behaviours.
(function () {
    "use strict";

    // Hide the loading spinner once the page has loaded.
    var spinner = document.getElementById("spinner");
    if (spinner) {
        var hideSpinner = function () { spinner.classList.remove("show"); };
        if (document.readyState === "loading") {
            document.addEventListener("DOMContentLoaded", hideSpinner);
        } else {
            hideSpinner();
        }
    }

    // Sidebar toggle button (the hamburger in the top bar).
    document.querySelectorAll(".sidebar-toggler").forEach(function (button) {
        button.addEventListener("click", function (event) {
            event.preventDefault();
            document.querySelectorAll(".sidebar, .content").forEach(function (element) {
                element.classList.toggle("open");
            });
        });
    });

    // "Back to top" button: appears after scrolling down.
    var backToTop = document.querySelector(".back-to-top");
    if (backToTop) {
        window.addEventListener("scroll", function () {
            backToTop.style.display = window.scrollY > 300 ? "block" : "none";
        });
        backToTop.addEventListener("click", function (event) {
            event.preventDefault();
            window.scrollTo({ top: 0, behavior: "smooth" });
        });
    }
})();
