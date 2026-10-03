(() => {
    "use strict";

    const clampQuantity = (input) => {
        const min = Number.isFinite(Number(input.min)) ? Number(input.min) : 1;
        const max = Number.isFinite(Number(input.max)) ? Number(input.max) : 999999;
        let value = Number.parseInt(input.value, 10);
        if (!Number.isFinite(value)) value = min;
        input.value = String(Math.min(max, Math.max(min, value)));
    };

    const initializeQuantityControls = () => {
        document.querySelectorAll("[data-qty]").forEach((button) => {
            button.addEventListener("click", () => {
                const wrapper = button.closest(".sp-quantity");
                const input = wrapper?.querySelector("[data-qty-input]");
                if (!input) return;

                clampQuantity(input);
                const step = button.dataset.qty === "plus" ? 1 : -1;
                const max = Number.parseInt(input.max || "999999", 10);
                const min = Number.parseInt(input.min || "1", 10);
                const value = Number.parseInt(input.value || String(min), 10) + step;
                input.value = String(Math.min(max, Math.max(min, value)));
            });
        });

        document.querySelectorAll("[data-qty-input]").forEach((input) => {
            input.addEventListener("blur", () => clampQuantity(input));
            input.addEventListener("change", () => clampQuantity(input));
        });
    };

    const initializeDismissButtons = () => {
        document.addEventListener("click", (event) => {
            const button = event.target.closest("[data-dismiss-flash]");
            if (!button) return;
            button.closest(".sp-flash, .admin-flash, .sp-status-message")?.remove();
        });
    };

    const initializeConfirmations = () => {
        document.querySelectorAll("form[data-confirm]").forEach((form) => {
            form.addEventListener("submit", (event) => {
                const message = form.dataset.confirm;
                if (message && !window.confirm(message)) event.preventDefault();
            });
        });
    };

    const initializeCheckoutPayment = () => {
        const paymentInputs = document.querySelectorAll('input[name="PaymentMethod"]');
        const confirmation = document.querySelector("[data-demo-confirm]");
        if (!paymentInputs.length || !confirmation) return;

        const sync = () => {
            const selected = document.querySelector('input[name="PaymentMethod"]:checked')?.value;
            const demo = selected === "DemoCard";
            confirmation.hidden = !demo;
            const checkbox = confirmation.querySelector('input[type="checkbox"]');
            if (!demo && checkbox) checkbox.checked = false;
        };

        paymentInputs.forEach((input) => input.addEventListener("change", sync));
        sync();
    };


    const initializeCopyButtons = () => {
        document.querySelectorAll("[data-copy-target]").forEach((button) => {
            button.addEventListener("click", async () => {
                const selector = button.dataset.copyTarget;
                const source = selector ? document.querySelector(selector) : null;
                if (!source) return;

                const text = source.textContent?.trim() || "";
                if (!text) return;

                try {
                    await navigator.clipboard.writeText(text);
                    const original = button.textContent;
                    button.textContent = "Copied";
                    window.setTimeout(() => { button.textContent = original; }, 1400);
                } catch {
                    const range = document.createRange();
                    range.selectNodeContents(source);
                    const selection = window.getSelection();
                    selection?.removeAllRanges();
                    selection?.addRange(range);
                }
            });
        });
    };

    const initializeMobileNav = () => {
        const toggle = document.querySelector("[data-menu-toggle]");
        const nav = document.getElementById("mainNav");
        if (!toggle || !nav) return;

        const setOpen = (open) => {
            nav.classList.toggle("is-open", open);
            nav.setAttribute("aria-hidden", String(!open));
            toggle.setAttribute("aria-expanded", String(open));
            toggle.setAttribute("aria-label", open ? "Close navigation menu" : "Open navigation menu");
        };

        toggle.addEventListener("click", () => setOpen(!nav.classList.contains("is-open")));

        nav.querySelectorAll("a").forEach((link) => link.addEventListener("click", () => {
            if (window.innerWidth <= 900) setOpen(false);
        }));

        window.addEventListener("resize", () => {
            if (window.innerWidth > 900) setOpen(false);
        });
    };

    document.addEventListener("DOMContentLoaded", () => {
        initializeQuantityControls();
        initializeDismissButtons();
        initializeConfirmations();
        initializeCheckoutPayment();
        initializeCopyButtons();
        initializeMobileNav();
    });
})();
