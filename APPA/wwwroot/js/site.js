// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
document.addEventListener("DOMContentLoaded", function () {
    const btn = document.getElementById("menuBtn");
    const sidebar = document.getElementById("sidebar");

    sidebar.classList.add("open");
    document.body.classList.add("sidebar-open")

    btn.addEventListener("click", function () {
        sidebar.classList.toggle("open");
        document.body.classList.toggle("sidebar-open");

        setTimeout(() => {
            if (window.calendar) calendar.updateSize();
        }, 310);
    });
   

    const closeBtn = document.getElementById("closeSidebar");
    if (closeBtn) {
        closeBtn.addEventListener("click", function () {
            sidebar.classList.remove("open");
            document.body.classList.remove("sidebar-open");
        });
    }
});