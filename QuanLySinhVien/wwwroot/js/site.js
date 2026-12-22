// QLSV .NET 10 — Theme, Sidebar & Interactive UI Scripts
(function () {
    const THEME_KEY = 'qlsv_theme';
    const SIDEBAR_KEY = 'qlsv_sidebar_collapsed';

    function applyTheme(theme) {
        document.documentElement.setAttribute('data-bs-theme', theme);
        const icon = document.getElementById('themeToggleIcon');
        const label = document.getElementById('themeToggleLabel');
        if (icon) {
            icon.className = theme === 'dark' ? 'bi bi-sun-fill text-warning' : 'bi bi-moon-stars-fill text-secondary';
        }
        if (label) {
            label.textContent = theme === 'dark' ? 'Sáng' : 'Tối';
        }
        window.dispatchEvent(new CustomEvent('themeChanged', { detail: { theme } }));
    }

    // Initialize theme immediately to avoid FOUC
    const savedTheme = localStorage.getItem(THEME_KEY) || 'light';
    applyTheme(savedTheme);

    document.addEventListener('DOMContentLoaded', function () {
        // Re-sync icon state once DOM is ready
        applyTheme(localStorage.getItem(THEME_KEY) || 'light');

        // Restore sidebar state on desktop
        if (window.innerWidth >= 992 && localStorage.getItem(SIDEBAR_KEY) === 'true') {
            document.body.classList.add('sidebar-collapsed');
        }

        // Theme toggle button
        const themeBtn = document.getElementById('themeToggleBtn');
        if (themeBtn) {
            themeBtn.addEventListener('click', function () {
                const current = document.documentElement.getAttribute('data-bs-theme') === 'dark' ? 'dark' : 'light';
                const next = current === 'dark' ? 'light' : 'dark';
                localStorage.setItem(THEME_KEY, next);
                applyTheme(next);
            });
        }

        // Sidebar toggle button (handles both desktop collapse & mobile drawer)
        const sidebarToggle = document.getElementById('sidebarToggleBtn');
        const backdrop = document.getElementById('sidebarBackdrop');

        if (sidebarToggle) {
            sidebarToggle.addEventListener('click', function () {
                if (window.innerWidth < 992) {
                    document.body.classList.toggle('sidebar-mobile-open');
                } else {
                    const collapsed = document.body.classList.toggle('sidebar-collapsed');
                    localStorage.setItem(SIDEBAR_KEY, collapsed ? 'true' : 'false');
                }
            });
        }

        if (backdrop) {
            backdrop.addEventListener('click', function () {
                document.body.classList.remove('sidebar-mobile-open');
            });
        }

        // Auto-dismiss Bootstrap alerts after 5 seconds
        document.querySelectorAll('.alert-auto-dismiss').forEach(function (alertEl) {
            setTimeout(function () {
                if (window.bootstrap && bootstrap.Alert) {
                    const bsAlert = bootstrap.Alert.getOrCreateInstance(alertEl);
                    bsAlert.close();
                }
            }, 5000);
        });
    });
})();
