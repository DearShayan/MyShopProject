(() => {
    "use strict";

    const clampQuantity = (input) => {
        const min = Number.isFinite(Number(input.min)) ? Number(input.min) : 1;
        const max = Number.isFinite(Number(input.max)) ? Number(input.max) : 999999;
        let value = Number.parseInt(input.value, 10);
        if (!Number.isFinite(value)) value = min;
        input.value = String(Math.min(max, Math.max(min, value)));
    };

    const isSafeImageUrl = (src) => {
        if (typeof src !== "string") return false;
        const trimmed = src.trim();
        if (!trimmed) return false;
        if (trimmed.startsWith("/") && !trimmed.startsWith("//")) return true;
        if (trimmed.startsWith("blob:") || /^data:image\/(png|jpeg|jpg|webp|gif);/i.test(trimmed)) return true;
        try {
            const parsed = new URL(trimmed, window.location.origin);
            return parsed.protocol === "https:" || parsed.protocol === "http:";
        } catch {
            return false;
        }
    };

    const showToast = (message, type = "success") => {
        const host = document.querySelector("[data-toast-host]");
        if (!host || !message) return;

        const toast = document.createElement("div");
        toast.className = `sp-toast sp-toast-${type}`;
        const text = document.createElement("span");
        text.textContent = String(message);
        const closeBtn = document.createElement("button");
        closeBtn.type = "button";
        closeBtn.setAttribute("aria-label", "Dismiss");
        closeBtn.textContent = "×";
        toast.append(text, closeBtn);
        host.appendChild(toast);

        const dismiss = () => {
            toast.classList.add("is-leaving");
            window.setTimeout(() => toast.remove(), 280);
        };

        closeBtn.addEventListener("click", dismiss);
        window.requestAnimationFrame(() => toast.classList.add("is-in"));
        window.setTimeout(dismiss, 3200);
    };

    const initializeServerToasts = () => {
        document.querySelectorAll("[data-server-toast]").forEach((node) => {
            const message = node.textContent?.trim();
            const type = node.getAttribute("data-toast-type") || "success";
            if (message) showToast(message, type);
            node.remove();
        });
    };

    const initializeImageFallbacks = () => {
        document.addEventListener("error", (event) => {
            const image = event.target;
            if (!(image instanceof HTMLImageElement) || !image.hasAttribute("data-hide-on-error")) return;

            const previewButton = image.closest("[data-image-preview]");
            if (previewButton) previewButton.hidden = true;
            else image.hidden = true;
        }, true);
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
                input.dispatchEvent(new Event("input", { bubbles: true }));
                input.dispatchEvent(new Event("change", { bubbles: true }));
            });
        });

        document.querySelectorAll("[data-qty-input]").forEach((input) => {
            input.addEventListener("blur", () => clampQuantity(input));
            input.addEventListener("change", () => clampQuantity(input));
        });
    };

    const initializeDetailPrice = () => {
        const priceEl = document.querySelector("[data-price-display]");
        const qtyInput = document.querySelector(".sp-add-cart [data-qty-input]");
        if (!priceEl || !qtyInput) return;

        const unit = Number.parseFloat(priceEl.dataset.unitPrice || "0");
        if (!Number.isFinite(unit)) return;

        const formatter = new Intl.NumberFormat(undefined, {
            style: "currency",
            currency: "USD"
        });

        const updatePrice = () => {
            clampQuantity(qtyInput);
            const qty = Number.parseInt(qtyInput.value || "1", 10) || 1;
            priceEl.textContent = formatter.format(unit * qty);
        };

        qtyInput.addEventListener("input", updatePrice);
        qtyInput.addEventListener("change", updatePrice);
        updatePrice();
    };

    const initializeImagePreview = () => {
        const openPreview = (src, alt = "") => {
            if (!isSafeImageUrl(src)) return;

            const existing = document.querySelector(".sp-lightbox");
            existing?.remove();

            const lightbox = document.createElement("div");
            lightbox.className = "sp-lightbox";
            const closeBtn = document.createElement("button");
            closeBtn.type = "button";
            closeBtn.className = "sp-lightbox-close";
            closeBtn.setAttribute("aria-label", "Close preview");
            closeBtn.textContent = "×";
            const figure = document.createElement("figure");
            figure.className = "sp-lightbox-figure";
            const img = document.createElement("img");
            img.src = src;
            img.alt = String(alt || "");
            figure.appendChild(img);
            lightbox.append(closeBtn, figure);
            document.body.appendChild(lightbox);
            document.body.classList.add("sp-lightbox-open");

            const close = () => {
                lightbox.classList.add("is-leaving");
                document.body.classList.remove("sp-lightbox-open");
                window.setTimeout(() => lightbox.remove(), 180);
                document.removeEventListener("keydown", onKey);
            };

            const onKey = (event) => {
                if (event.key === "Escape") close();
            };

            lightbox.addEventListener("click", (event) => {
                if (event.target === lightbox || event.target.closest(".sp-lightbox-close")) close();
            });
            document.addEventListener("keydown", onKey);
            window.requestAnimationFrame(() => lightbox.classList.add("is-in"));
        };

        document.querySelectorAll("[data-image-preview]").forEach((trigger) => {
            trigger.addEventListener("click", () => {
                const src = trigger.getAttribute("data-image-preview");
                const alt = trigger.querySelector("img")?.getAttribute("alt") || "";
                openPreview(src, alt);
            });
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
            document.body.classList.toggle("nav-open", open);
        };

        toggle.addEventListener("click", () => setOpen(!nav.classList.contains("is-open")));

        nav.querySelectorAll("a").forEach((link) => link.addEventListener("click", () => {
            if (window.innerWidth <= 900) setOpen(false);
        }));

        window.addEventListener("resize", () => {
            if (window.innerWidth > 900) setOpen(false);
        });
    };

    const initializeHeaderScroll = () => {
        const header = document.querySelector("[data-site-header]");
        if (!header) return;

        const sync = () => {
            header.classList.toggle("is-scrolled", window.scrollY > 12);
        };

        sync();
        window.addEventListener("scroll", sync, { passive: true });
    };

    const initializeReveal = () => {
        const nodes = document.querySelectorAll("[data-reveal]");
        if (!nodes.length) return;

        if (!("IntersectionObserver" in window)) {
            nodes.forEach((node) => node.classList.add("is-in"));
            return;
        }

        const observer = new IntersectionObserver((entries) => {
            entries.forEach((entry) => {
                if (!entry.isIntersecting) return;
                entry.target.classList.add("is-in");
                observer.unobserve(entry.target);
            });
        }, { threshold: 0.12, rootMargin: "0px 0px -40px 0px" });

        nodes.forEach((node) => observer.observe(node));
    };

    const initializeNewsletter = () => {
        const form = document.querySelector("[data-newsletter-form]");
        if (!form) return;

        form.addEventListener("submit", (event) => {
            event.preventDefault();
            const input = form.querySelector('input[type="email"]');
            const email = input?.value?.trim();
            if (!email) return;

            try {
                sessionStorage.setItem("sp-newsletter", email);
            } catch {
                // ignore storage failures
            }

            form.classList.add("is-done");
            form.innerHTML = "You’re on the list. We’ll keep you posted.";
        });
    };

    const initializeAccountMenu = () => {
        const trigger = document.querySelector("[data-account-menu]");
        const panel = document.querySelector("[data-account-panel]");
        const account = trigger?.closest(".sp-account");
        if (!trigger || !panel || !account) return;

        const setOpen = (open) => {
            panel.hidden = !open;
            trigger.setAttribute("aria-expanded", String(open));
            account.classList.toggle("is-open", open);
        };

        trigger.addEventListener("click", (event) => {
            event.stopPropagation();
            setOpen(panel.hidden);
        });

        document.addEventListener("click", (event) => {
            if (!account.contains(event.target)) setOpen(false);
        });

        document.addEventListener("keydown", (event) => {
            if (event.key === "Escape") setOpen(false);
        });
    };

    const setWishButtonState = (button, added) => {
        if (!button) return;
        button.classList.toggle("active", added);
        button.setAttribute("aria-pressed", String(added));
        button.setAttribute("aria-label", added ? "Remove from wishlist" : "Add to wishlist");
        const label = button.querySelector("[data-wish-label]");
        if (label) label.textContent = added ? "Saved" : "Save";
    };

    const isWishlistPageContext = (node) => {
        if (node?.closest?.("[data-wishlist-page], [data-wishlist-grid], .is-wishlist-item")) return true;
        return /\/wishlist(?:\/|$|\?)/i.test(window.location.pathname);
    };

    const refreshWishlistPageState = () => {
        const grid = document.querySelector("[data-wishlist-grid]");
        const empty = document.querySelector("[data-wishlist-empty]");
        const clearForm = document.querySelector("[data-wishlist-clear]");
        const remaining = document.querySelectorAll("[data-wishlist-grid] .sp-product-card, .sp-product-card.is-wishlist-item").length;

        if (remaining === 0) {
            grid?.remove();
            empty?.classList.remove("is-hidden");
            clearForm?.classList.add("is-hidden");
        }
    };

    const removeWishlistCard = (form) => {
        const card = form.closest(".sp-product-card");
        if (!card) return false;
        card.remove();
        refreshWishlistPageState();
        return true;
    };

    const initializeWishlistToggle = () => {
        document.querySelectorAll("form[data-wishlist-toggle]").forEach((form) => {
            if (form.dataset.bound === "1") return;
            form.dataset.bound = "1";

            form.addEventListener("submit", async (event) => {
                event.preventDefault();
                event.stopPropagation();
                const button = form.querySelector("button[type='submit']");
                if (!button || button.disabled) return;

                button.disabled = true;
                try {
                    const response = await fetch(form.action, {
                        method: "POST",
                        body: new FormData(form),
                        headers: {
                            "X-Requested-With": "XMLHttpRequest",
                            Accept: "application/json"
                        },
                        credentials: "same-origin"
                    });

                    if (response.status === 401 || (response.redirected && response.url.includes("Login"))) {
                        window.location.href = "/Identity/Account/Login";
                        return;
                    }

                    if (!response.ok) throw new Error("Wishlist request failed");

                    const data = await response.json();
                    const added = Boolean(data.added ?? data.Added);

                    if (!added && isWishlistPageContext(form)) {
                        removeWishlistCard(form);
                    } else {
                        setWishButtonState(button, added);
                    }

                    showToast(data.message || data.Message || (added ? "Saved to wishlist." : "Removed from wishlist."), "success");
                } catch {
                    showToast("Could not update wishlist. Try again.", "error");
                } finally {
                    if (button.isConnected) button.disabled = false;
                }
            });
        });
    };

    const initializeCategoryBrandFilter = () => {
        const form = document.querySelector("[data-filter-form]");
        if (!form) return;

        const categorySelect = form.querySelector("[data-category-filter]");
        const brandSelect = form.querySelector("[data-brand-filter]");
        const seriesSelect = form.querySelector("[data-series-filter]");
        const brandWrap = form.querySelector("[data-brand-filter-wrap]");
        const seriesWrap = form.querySelector("[data-series-filter-wrap]");
        if (!categorySelect || !brandSelect || !brandWrap) return;

        let brandsMap = {};
        let seriesMap = {};
        try {
            brandsMap = JSON.parse(document.getElementById("sp-brands-map")?.textContent || "{}");
            seriesMap = JSON.parse(document.getElementById("sp-series-map")?.textContent || "{}");
        } catch {
            brandsMap = {};
            seriesMap = {};
        }

        const refreshFancy = (select) => {
            select?.dispatchEvent(new Event("change", { bubbles: true }));
        };

        const fillSelect = (select, items, allLabel, previous) => {
            select.innerHTML = "";
            const allOption = document.createElement("option");
            allOption.value = "";
            allOption.textContent = allLabel;
            select.appendChild(allOption);
            items.forEach((item) => {
                const option = document.createElement("option");
                option.value = String(item.id);
                option.textContent = item.name;
                if (String(item.id) === previous) option.selected = true;
                select.appendChild(option);
            });
            if (!items.some((item) => String(item.id) === previous)) {
                select.value = "";
            }
        };

        const syncSeriesField = () => {
            if (!seriesSelect || !seriesWrap) return;
            const brandId = brandSelect.value;
            const series = brandId && seriesMap[brandId] ? seriesMap[brandId] : [];
            fillSelect(seriesSelect, series, "All series", seriesSelect.value);
            const show = series.length > 0;
            seriesWrap.classList.toggle("is-hidden", !show);
            form.classList.toggle("has-series", show);
            refreshFancy(seriesSelect);
        };

        const syncBrandField = () => {
            const rootId = categorySelect.value;
            const brands = rootId && brandsMap[rootId] ? brandsMap[rootId] : [];
            fillSelect(brandSelect, brands, "All brands", brandSelect.value);
            const show = brands.length > 0;
            brandWrap.classList.toggle("is-hidden", !show);
            form.classList.toggle("has-brand", show);
            refreshFancy(brandSelect);
            syncSeriesField();
        };

        categorySelect.addEventListener("change", syncBrandField);
        brandSelect.addEventListener("change", syncSeriesField);
        syncBrandField();
    };

    const initializeMegaMenu = () => {
        const mega = document.querySelector("[data-mega-menu]");
        if (!mega) return;

        const trigger = mega.querySelector("[data-mega-trigger]");
        const panel = mega.querySelector("[data-mega-panel]");
        if (!trigger || !panel) return;

        const rootButtons = [...mega.querySelectorAll("[data-mega-root]")];
        const brandGroups = [...mega.querySelectorAll("[data-mega-brand-group]")];
        const leafGroups = [...mega.querySelectorAll("[data-mega-leaf-group]")];

        const setOpen = (open) => {
            mega.classList.toggle("is-open", open);
            panel.hidden = !open;
            trigger.setAttribute("aria-expanded", String(open));
        };

        const showRoot = (rootId) => {
            rootButtons.forEach((btn) => btn.classList.toggle("is-active", btn.dataset.megaRoot === rootId));
            brandGroups.forEach((group) => {
                const active = group.dataset.megaBrandGroup === rootId;
                group.hidden = !active;
                group.classList.toggle("is-active", active);
            });

            const activeGroup = brandGroups.find((group) => group.dataset.megaBrandGroup === rootId);
            const firstBrand = activeGroup?.querySelector("[data-mega-brand]");
            if (firstBrand) showBrand(firstBrand.dataset.megaBrand);
            else {
                leafGroups.forEach((group) => {
                    group.hidden = true;
                    group.classList.remove("is-active");
                });
            }
        };

        const showBrand = (brandId) => {
            mega.querySelectorAll("[data-mega-brand]").forEach((btn) => {
                btn.classList.toggle("is-active", btn.dataset.megaBrand === brandId);
            });
            leafGroups.forEach((group) => {
                const active = group.dataset.megaLeafGroup === brandId;
                group.hidden = !active;
                group.classList.toggle("is-active", active);
            });
        };

        // Hover opens the mega menu; clicking Shop navigates via the link.
        mega.addEventListener("mouseenter", () => {
            if (window.matchMedia("(hover: hover) and (pointer: fine)").matches) {
                setOpen(true);
            }
        });
        mega.addEventListener("mouseleave", () => setOpen(false));

        trigger.addEventListener("focus", () => setOpen(true));
        panel.addEventListener("focusin", () => setOpen(true));

        rootButtons.forEach((btn) => {
            btn.addEventListener("mouseenter", () => showRoot(btn.dataset.megaRoot));
            btn.addEventListener("focus", () => showRoot(btn.dataset.megaRoot));
            btn.addEventListener("click", () => {
                const href = btn.dataset.href;
                if (href) window.location.href = href;
            });
        });

        mega.querySelectorAll("[data-mega-brand]").forEach((btn) => {
            btn.addEventListener("mouseenter", () => showBrand(btn.dataset.megaBrand));
            btn.addEventListener("focus", () => showBrand(btn.dataset.megaBrand));
            btn.addEventListener("click", () => {
                const href = btn.dataset.href;
                if (href) window.location.href = href;
            });
        });

        document.addEventListener("keydown", (event) => {
            if (event.key === "Escape") setOpen(false);
        });
    };

    const initializeFancySelects = () => {
        document.querySelectorAll("select[data-fancy-select], .sp-review-form select").forEach((select) => {
            if (select.dataset.fancyReady === "1") return;
            select.dataset.fancyReady = "1";

            const wrap = document.createElement("div");
            wrap.className = "sp-fancy-select";
            select.parentNode?.insertBefore(wrap, select);
            wrap.appendChild(select);

            const trigger = document.createElement("button");
            trigger.type = "button";
            trigger.className = "sp-fancy-trigger";
            trigger.setAttribute("aria-haspopup", "listbox");
            trigger.setAttribute("aria-expanded", "false");

            const menu = document.createElement("div");
            menu.className = "sp-fancy-menu";
            menu.setAttribute("role", "listbox");
            menu.hidden = true;

            const syncLabel = () => {
                const selected = select.options[select.selectedIndex];
                trigger.textContent = selected?.textContent?.trim() || "Select";
            };

            const close = () => {
                wrap.classList.remove("is-open");
                trigger.setAttribute("aria-expanded", "false");
                menu.hidden = true;
            };

            const open = () => {
                document.querySelectorAll(".sp-fancy-select.is-open").forEach((node) => {
                    if (node !== wrap) node.classList.remove("is-open");
                    const btn = node.querySelector(".sp-fancy-trigger");
                    const panel = node.querySelector(".sp-fancy-menu");
                    btn?.setAttribute("aria-expanded", "false");
                    if (panel) panel.hidden = true;
                });
                wrap.classList.add("is-open");
                trigger.setAttribute("aria-expanded", "true");
                menu.hidden = false;
            };

            const renderOptions = () => {
                menu.innerHTML = "";
                Array.from(select.options).forEach((option) => {
                    const item = document.createElement("button");
                    item.type = "button";
                    item.className = "sp-fancy-option";
                    item.setAttribute("role", "option");
                    item.dataset.value = option.value;
                    item.textContent = option.textContent?.trim() || "";
                    if (option.selected) item.classList.add("is-selected");
                    item.addEventListener("click", () => {
                        select.value = option.value;
                        select.dispatchEvent(new Event("change", { bubbles: true }));
                        syncLabel();
                        renderOptions();
                        close();
                    });
                    menu.appendChild(item);
                });
            };

            trigger.addEventListener("click", () => {
                if (wrap.classList.contains("is-open")) close();
                else open();
            });

            select.addEventListener("change", () => {
                syncLabel();
                renderOptions();
            });

            wrap.appendChild(trigger);
            wrap.appendChild(menu);
            syncLabel();
            renderOptions();
        });

        document.addEventListener("click", (event) => {
            if (event.target.closest(".sp-fancy-select")) return;
            document.querySelectorAll(".sp-fancy-select.is-open").forEach((node) => {
                node.classList.remove("is-open");
                node.querySelector(".sp-fancy-trigger")?.setAttribute("aria-expanded", "false");
                const panel = node.querySelector(".sp-fancy-menu");
                if (panel) panel.hidden = true;
            });
        });
    };

    const initializeProductCarousels = () => {
        const mobileQuery = window.matchMedia("(max-width: 720px)");

        const setupCarousel = (grid) => {
            if (grid.dataset.carouselReady === "1") return;
            const cards = [...grid.querySelectorAll(".sp-product-card")];
            if (cards.length < 2) return;

            grid.dataset.carouselReady = "1";
            const wrap = document.createElement("div");
            wrap.className = "sp-product-carousel";
            grid.parentNode?.insertBefore(wrap, grid);
            wrap.appendChild(grid);

            const dots = document.createElement("div");
            dots.className = "sp-carousel-dots";
            dots.setAttribute("role", "tablist");
            dots.setAttribute("aria-label", "Product slides");
            wrap.appendChild(dots);

            const setActive = (index) => {
                [...dots.children].forEach((dot, i) => {
                    dot.classList.toggle("is-active", i === index);
                    dot.setAttribute("aria-selected", i === index ? "true" : "false");
                });
            };

            const scrollToCard = (index) => {
                const card = cards[index];
                if (!card) return;
                const left = card.offsetLeft - (grid.clientWidth - card.clientWidth) / 2;
                grid.scrollTo({ left: Math.max(0, left), behavior: "smooth" });
                setActive(index);
            };

            cards.forEach((card, index) => {
                const dot = document.createElement("button");
                dot.type = "button";
                dot.className = "sp-carousel-dot";
                dot.setAttribute("role", "tab");
                dot.setAttribute("aria-label", `Go to product ${index + 1}`);
                dot.addEventListener("click", () => scrollToCard(index));
                dots.appendChild(dot);
            });
            setActive(0);

            let ticking = false;
            const syncDots = () => {
                ticking = false;
                if (!mobileQuery.matches) return;

                const centerX = grid.scrollLeft + grid.clientWidth / 2;
                let bestIndex = 0;
                let bestDistance = Number.POSITIVE_INFINITY;

                cards.forEach((card, index) => {
                    const cardCenter = card.offsetLeft + card.clientWidth / 2;
                    const distance = Math.abs(cardCenter - centerX);
                    if (distance < bestDistance) {
                        bestDistance = distance;
                        bestIndex = index;
                    }
                });

                setActive(bestIndex);
            };

            grid.addEventListener("scroll", () => {
                if (ticking) return;
                ticking = true;
                window.requestAnimationFrame(syncDots);
            }, { passive: true });

            window.addEventListener("resize", syncDots, { passive: true });
        };

        document.querySelectorAll(".sp-product-grid:not([data-wishlist-grid])").forEach(setupCarousel);
    };

    const initializePasswordToggles = () => {
        document.querySelectorAll("[data-password-toggle]").forEach((button) => {
            if (button.dataset.bound === "1") return;
            button.dataset.bound = "1";

            button.addEventListener("click", (event) => {
                event.preventDefault();
                const field = button.closest(".sp-password-field");
                const input = field?.querySelector("input");
                if (!input) return;

                const show = input.type === "password";
                input.type = show ? "text" : "password";
                button.setAttribute("aria-pressed", show ? "true" : "false");
                button.setAttribute("aria-label", show ? "Hide password" : "Show password");

                const eyeShow = button.querySelector(".sp-eye-show");
                const eyeHide = button.querySelector(".sp-eye-hide");
                if (eyeShow) eyeShow.hidden = show;
                if (eyeHide) eyeHide.hidden = !show;
            });
        });
    };

    document.addEventListener("DOMContentLoaded", () => {
        initializeImageFallbacks();
        initializeQuantityControls();
        initializeDetailPrice();
        initializeImagePreview();
        initializeDismissButtons();
        initializeConfirmations();
        initializeCheckoutPayment();
        initializeCopyButtons();
        initializeMobileNav();
        initializeHeaderScroll();
        initializeReveal();
        initializeNewsletter();
        initializeAccountMenu();
        initializeWishlistToggle();
        initializeFancySelects();
        initializeCategoryBrandFilter();
        initializeMegaMenu();
        initializeProductCarousels();
        initializePasswordToggles();
        initializeServerToasts();
    });
})();
