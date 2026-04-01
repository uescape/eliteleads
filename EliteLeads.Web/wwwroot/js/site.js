// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
document.addEventListener("DOMContentLoaded", function () {
    const welcome = document.getElementById('welcomeText');
    const hour = new Date().getHours();

    if (hour < 12) welcome.textContent = "Good morning,";
    else if (hour < 18) welcome.textContent = "Good afternoon,";
    else welcome.textContent = "Good evening,";
});