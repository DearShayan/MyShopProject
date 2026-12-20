(() => {
    "use strict";

    const THEME_KEY = "sp_theme";

    const getSystemTheme = () => {
        return window.matchMedia && window.matchMedia("(prefers-color-scheme: dark)").matches ? "dark" : "light";
    };

    const getStoredTheme = () => {
        try {
            const saved = localStorage.getItem(THEME_KEY);
            if (saved === "dark" || saved === "light") {
                return saved;
            }
        } catch (e) {
            // LocalStorage might be inaccessible (e.g. private browsing)
        }
        return null;
    };

    const applyTheme = (theme, save = true) => {
        const root = document.documentElement;
        root.setAttribute("data-theme", theme);
        root.setAttribute("data-bs-theme", theme);

        const metaThemeColor = document.querySelector('meta[name="theme-color"]');
        if (metaThemeColor) {
            metaThemeColor.setAttribute("content", theme === "dark" ? "#090d16" : "#0c1222");
        }

        if (save) {
            try {
                localStorage.setItem(THEME_KEY, theme);
            } catch (e) {}
        }

        const nextLabel = theme === "dark" ? "تغییر به حالت روشن" : "تغییر به حالت تاریک";
        const nextAria = theme === "dark" ? "Switch to light mode" : "Switch to dark mode";

        document.querySelectorAll("[data-theme-toggle]").forEach((btn) => {
            btn.setAttribute("aria-label", nextAria);
            btn.setAttribute("title", nextLabel);
            btn.setAttribute("data-current-theme", theme);
        });

        window.dispatchEvent(new CustomEvent("sp:themechange", { detail: { theme } }));
    };

    const toggleTheme = () => {
        const current = document.documentElement.getAttribute("data-theme") || getStoredTheme() || getSystemTheme();
        const next = current === "dark" ? "light" : "dark";
        applyTheme(next, true);
    };

    // Apply initial theme immediately before DOMContentLoaded to avoid FOUC without inline scripts
    const initialTheme = getStoredTheme() || getSystemTheme();
    document.documentElement.setAttribute("data-theme", initialTheme);
    document.documentElement.setAttribute("data-bs-theme", initialTheme);

    // Expose helpers globally
    window.spToggleTheme = toggleTheme;
    window.spSetTheme = applyTheme;

    // Listen for click on toggle buttons
    document.addEventListener("click", (event) => {
        const toggleBtn = event.target.closest("[data-theme-toggle]");
        if (toggleBtn) {
            event.preventDefault();
            toggleTheme();
        }
    });

    // Handle OS preference changes if no user choice is stored
    if (window.matchMedia) {
        window.matchMedia("(prefers-color-scheme: dark)").addEventListener("change", (e) => {
            if (!getStoredTheme()) {
                applyTheme(e.matches ? "dark" : "light", false);
            }
        });
    }

    // Sync button attributes on load
    document.addEventListener("DOMContentLoaded", () => {
        const activeTheme = document.documentElement.getAttribute("data-theme") || getStoredTheme() || getSystemTheme();
        applyTheme(activeTheme, false);
    });
})();
