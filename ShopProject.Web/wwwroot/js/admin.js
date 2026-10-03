(() => {
    "use strict";

    document.addEventListener("DOMContentLoaded", () => {
        const sidebar = document.getElementById("adminSidebar");
        const backdrop = document.getElementById("adminBackdrop");
        const menu = document.getElementById("adminMenuBtn");
        const close = () => {
            sidebar?.classList.remove("open");
            backdrop?.classList.remove("show");
            menu?.setAttribute("aria-expanded", "false");
        };

        if (menu && sidebar && backdrop) {
            menu.setAttribute("aria-expanded", "false");
            menu.addEventListener("click", () => {
                const open = !sidebar.classList.contains("open");
                sidebar.classList.toggle("open", open);
                backdrop.classList.toggle("show", open);
                menu.setAttribute("aria-expanded", String(open));
            });
            backdrop.addEventListener("click", close);
            sidebar.querySelectorAll("a").forEach((link) => link.addEventListener("click", close));
            document.addEventListener("keydown", (event) => {
                if (event.key === "Escape") close();
            });
        }

        document.addEventListener("click", (event) => {
            const button = event.target.closest("[data-dismiss-flash]");
            if (button) button.closest(".admin-flash")?.remove();
        });
    });
})();
