// <form data-confirm="..."> asks for confirmation before submitting.
document.addEventListener('submit', function (e) {
    var message = e.target && e.target.getAttribute && e.target.getAttribute('data-confirm');
    if (message && !window.confirm(message)) { e.preventDefault(); return; }
    // loading state: spinner on the pressed button, and no double submit
    var b = e.submitter;
    if (b && !e.defaultPrevented) { b.classList.add('is-loading'); setTimeout(function () { b.disabled = true; }, 0); }
});
window.addEventListener('pageshow', function () {
    document.querySelectorAll('.is-loading').forEach(function (b) { b.classList.remove('is-loading'); b.disabled = false; });
});
// mobile sidebar
(function () {
    var sidebar = document.getElementById('sidebar'), scrim = document.getElementById('scrim'), open = document.getElementById('menuOpen');
    if (!sidebar || !open) return;
    function setOpen(v) { sidebar.classList.toggle('open', v); if (scrim) scrim.hidden = !v; }
    open.addEventListener('click', function () { setOpen(true); });
    if (scrim) scrim.addEventListener('click', function () { setOpen(false); });
})();
// password reveal on the sign-in page
document.addEventListener('click', function (e) {
    var b = e.target.closest && e.target.closest('[data-toggle-password]');
    if (!b) return;
    var input = document.getElementById(b.getAttribute('data-toggle-password'));
    if (input) input.type = input.type === 'password' ? 'text' : 'password';
});
