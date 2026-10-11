(() => {
    "use strict";

    const STORAGE_KEY = "admin.sidebar.collapsed";

    document.addEventListener("DOMContentLoaded", () => {
        const shell = document.getElementById("adminShell");
        const sidebar = document.getElementById("adminSidebar");
        const backdrop = document.getElementById("adminBackdrop");
        const menu = document.getElementById("adminMenuBtn");
        const rail = document.getElementById("adminRailBtn");

        const isMobile = () => window.matchMedia("(max-width: 800px)").matches;

        const closeDrawer = () => {
            sidebar?.classList.remove("open");
            backdrop?.classList.remove("show");
            menu?.setAttribute("aria-expanded", "false");
        };

        const setCollapsed = (collapsed) => {
            if (!shell || !rail) return;
            shell.classList.toggle("admin-shell--collapsed", collapsed);
            rail.setAttribute("aria-expanded", String(!collapsed));
            rail.setAttribute("aria-label", collapsed ? "Expand sidebar" : "Collapse sidebar");
            try {
                localStorage.setItem(STORAGE_KEY, collapsed ? "1" : "0");
            } catch {
                /* ignore */
            }
        };

        if (shell && rail) {
            let initial = false;
            try {
                initial = localStorage.getItem(STORAGE_KEY) === "1";
            } catch {
                initial = false;
            }
            if (!isMobile()) setCollapsed(initial);

            rail.addEventListener("click", () => {
                if (isMobile()) {
                    const open = !sidebar?.classList.contains("open");
                    sidebar?.classList.toggle("open", open);
                    backdrop?.classList.toggle("show", open);
                    menu?.setAttribute("aria-expanded", String(open));
                    return;
                }
                setCollapsed(!shell.classList.contains("admin-shell--collapsed"));
            });
        }

        if (menu && sidebar && backdrop) {
            menu.setAttribute("aria-expanded", "false");
            menu.addEventListener("click", () => {
                const open = !sidebar.classList.contains("open");
                sidebar.classList.toggle("open", open);
                backdrop.classList.toggle("show", open);
                menu.setAttribute("aria-expanded", String(open));
            });
            backdrop.addEventListener("click", closeDrawer);
            sidebar.querySelectorAll("a").forEach((link) => {
                link.addEventListener("click", () => {
                    if (isMobile()) closeDrawer();
                });
            });
            document.addEventListener("keydown", (event) => {
                if (event.key === "Escape") closeDrawer();
            });
        }

        window.addEventListener("resize", () => {
            if (isMobile()) {
                shell?.classList.remove("admin-shell--collapsed");
                closeDrawer();
            } else {
                closeDrawer();
                try {
                    setCollapsed(localStorage.getItem(STORAGE_KEY) === "1");
                } catch {
                    /* ignore */
                }
            }
        });

        document.addEventListener("click", (event) => {
            const button = event.target.closest("[data-dismiss-flash]");
            if (button) button.closest(".admin-flash")?.remove();
        });
    });
})();
