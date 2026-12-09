// Dark / light theme (Bootstrap 5.3 data-bs-theme), remembered in localStorage.
(function () {
    var saved = localStorage.getItem('theme');
    var theme = saved || (window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light');
    document.documentElement.setAttribute('data-bs-theme', theme);
    document.addEventListener('DOMContentLoaded', function () {
        var btn = document.getElementById('themeBtn');
        if (!btn) return;
        function label() { btn.textContent = document.documentElement.getAttribute('data-bs-theme') === 'dark' ? 'Light mode' : 'Dark mode'; }
        label();
        btn.addEventListener('click', function () {
            var next = document.documentElement.getAttribute('data-bs-theme') === 'dark' ? 'light' : 'dark';
            document.documentElement.setAttribute('data-bs-theme', next);
            localStorage.setItem('theme', next);
            label();
        });
    });
})();
