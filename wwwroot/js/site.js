// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

document.addEventListener("DOMContentLoaded", () => {
    const sidebar = document.querySelector("#appSidebar");
    const openButton = document.querySelector("[data-sidebar-open]");
    const closeButtons = document.querySelectorAll("[data-sidebar-close]");

    openButton?.addEventListener("click", () => sidebar?.classList.add("open"));
    closeButtons.forEach((button) => {
        button.addEventListener("click", () => sidebar?.classList.remove("open"));
    });

    document.querySelectorAll(".auto-dismiss").forEach((alert) => {
        window.setTimeout(() => alert.remove(), 5000);
    });
});
