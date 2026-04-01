(() => {
    const getStoredTheme = () => localStorage.getItem('theme');
    const setStoredTheme = theme => localStorage.setItem('theme', theme);

    const getPreferredTheme = () => {
        const storedTheme = getStoredTheme();
        if (storedTheme) return storedTheme;
        return window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
    }

    const setTheme = theme => {
        document.documentElement.setAttribute('data-bs-theme', theme);
        updateIcon(theme);
    }

    const updateIcon = (theme) => {
        const icon = document.getElementById('themeIcon');
        if (!icon) return;

        if (theme === 'dark') {
            icon.classList.remove('bi-sun-fill');
            icon.classList.add('bi-moon-stars-fill');
        } else {
            icon.classList.remove('bi-moon-stars-fill');
            icon.classList.add('bi-sun-fill');
        }
    }

    // Immediate execution to prevent flicker
    setTheme(getPreferredTheme());

    window.addEventListener('DOMContentLoaded', () => {
        const toggleBtn = document.getElementById('themeToggleButton');
        if (!toggleBtn) return;

        toggleBtn.addEventListener('click', () => {
            const currentTheme = document.documentElement.getAttribute('data-bs-theme');
            const newTheme = currentTheme === 'dark' ? 'light' : 'dark';

            setStoredTheme(newTheme);
            setTheme(newTheme);
        });
    });
})();