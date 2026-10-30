(() => {
    "use strict";

    const manager = {
        overlay: null,
        dialog: null,
        body: null,
        title: null,
        status: null,
        returnFocus: null,
        submitting: false,
        dirty: false,

        init() {
            if (document.getElementById("adminModalOverlay")) return;
            this.overlay = document.createElement("div");
            this.overlay.className = "admin-modal-overlay";
            this.overlay.id = "adminModalOverlay";
            this.overlay.setAttribute("aria-hidden", "true");
            this.overlay.innerHTML = `<section class="admin-modal" id="adminModal" role="dialog" aria-modal="true" aria-labelledby="adminModalTitle" tabindex="-1">
                <header class="admin-modal-header"><h2 id="adminModalTitle"></h2>
                    <button type="button" class="admin-modal-close" aria-label="Close dialog" data-modal-close>
                        <svg viewBox="0 0 24 24" width="20" height="20" aria-hidden="true"><path d="m6 6 12 12M18 6 6 18" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round"/></svg>
                    </button>
                </header>
                <div class="admin-modal-status" role="alert" aria-live="assertive" hidden></div>
                <div class="admin-modal-body"></div>
            </section>`;
            document.body.appendChild(this.overlay);
            this.dialog = this.overlay.querySelector(".admin-modal");
            this.body = this.overlay.querySelector(".admin-modal-body");
            this.title = this.overlay.querySelector("#adminModalTitle");
            this.status = this.overlay.querySelector(".admin-modal-status");

            this.overlay.addEventListener("click", (event) => {
                if (event.target === this.overlay || event.target.closest("[data-modal-close]")) this.close();
            });
            document.addEventListener("keydown", (event) => this.onKeyDown(event));
            document.addEventListener("click", (event) => {
                const cancelEdit = event.target.closest("#adminModal .admin-form-actions a.admin-btn.soft");
                if (cancelEdit) {
                    event.preventDefault();
                    this.close();
                    return;
                }
                const edit = event.target.closest("a[data-edit-modal]");
                if (edit) {
                    event.preventDefault();
                    this.loadEdit(edit);
                    return;
                }
                const deleteForm = event.target.closest("form[data-delete-modal]");
                if (deleteForm && event.target.closest("button[type=submit]")) {
                    event.preventDefault();
                    this.openDelete(deleteForm);
                }
            });
            document.addEventListener("submit", (event) => {
                if (event.target.matches("form[data-delete-modal]")) {
                    event.preventDefault();
                    this.openDelete(event.target);
                    return;
                }
                if (this.overlay.classList.contains("active") && event.target.closest("#adminModal")) {
                    event.preventDefault();
                    this.submit(event.target);
                }
            });
        },

        open(title, trigger) {
            this.returnFocus = trigger;
            this.submitting = false;
            this.dirty = false;
            this.title.textContent = title;
            this.status.hidden = true;
            this.status.textContent = "";
            this.dialog.removeAttribute("aria-describedby");
            this.body.replaceChildren();
            this.body.textContent = "Loading…";
            this.overlay.setAttribute("aria-hidden", "false");
            this.overlay.classList.add("active");
            document.body.classList.add("admin-modal-open");
            this.dialog.focus();
        },

        async loadEdit(link) {
            this.open("Loading edit form", link);
            this.showStatus("Loading edit form…", false);
            try {
                const response = await fetch(link.href, { headers: { "X-Requested-With": "XMLHttpRequest" }, credentials: "same-origin" });
                if (!response.ok) throw new Error(`The edit form could not be loaded (HTTP ${response.status}).`);
                const documentHtml = new DOMParser().parseFromString(await response.text(), "text/html");
                const page = documentHtml.querySelector(".admin-page");
                const form = page?.querySelector("form.admin-form-layout");
                if (!page || !form) throw new Error("The server did not return a usable edit form.");
                this.title.textContent = page.querySelector("h2")?.textContent?.trim() || "Edit record";
                page.querySelector(".admin-page-hero")?.remove();
                this.body.replaceChildren(page);
                this.status.hidden = true;
                this.initializeDynamicForm(form);
            } catch (error) {
                this.showStatus(error.message || "The edit form could not be loaded.");
                this.body.replaceChildren();
            }
        },

        openDelete(sourceForm) {
            if (this.overlay.classList.contains("active")) return;
            const record = sourceForm.dataset.recordName || "this record";
            this.open(`Delete ${record}?`, sourceForm.querySelector("button[type=submit]"));
            const message = document.createElement("p");
            message.className = "admin-modal-warning";
            message.textContent = sourceForm.dataset.confirm || "This destructive action cannot be undone.";
            const name = document.createElement("strong");
            name.className = "admin-modal-record";
            name.textContent = record;
            const form = document.createElement("form");
            form.action = sourceForm.action;
            form.method = "post";
            form.dataset.confirmDelete = "true";
            for (const [key, value] of new FormData(sourceForm).entries()) {
                if (typeof value !== "string") continue;
                const input = document.createElement("input");
                input.type = "hidden";
                input.name = key;
                input.value = value;
                form.appendChild(input);
            }
            const actions = document.createElement("div");
            actions.className = "admin-modal-actions";
            const cancel = document.createElement("button");
            cancel.type = "button";
            cancel.className = "admin-btn soft";
            cancel.textContent = "Cancel";
            cancel.addEventListener("click", () => this.close());
            const confirm = document.createElement("button");
            confirm.type = "submit";
            confirm.className = "admin-btn danger";
            confirm.textContent = "Delete permanently";
            actions.append(cancel, confirm);
            form.appendChild(actions);
            this.body.replaceChildren(name, message, form);
            this.dialog.setAttribute("aria-describedby", message.id || "adminModalWarning");
            message.id = "adminModalWarning";
            cancel.focus();
        },

        initializeDynamicForm(form) {
            form.addEventListener("input", () => { this.dirty = true; });
            form.addEventListener("change", () => { this.dirty = true; });
            document.dispatchEvent(new CustomEvent("admin:modal-content-loaded", { detail: { form } }));
            if (window.jQuery?.validator?.unobtrusive) window.jQuery.validator.unobtrusive.parse(form);
            this.status.hidden = true;
            this.dialog.removeAttribute("aria-describedby");
            form.querySelector("input:not([type=hidden]):not([disabled]), select:not([disabled]), textarea:not([disabled])")?.focus();
        },

        async submit(form) {
            if (this.submitting || !form.checkValidity()) {
                if (!form.checkValidity()) form.reportValidity();
                return;
            }
            this.submitting = true;
            const selectedFiles = [...form.querySelectorAll('input[type="file"]')].map((input) => ({
                name: input.name,
                files: [...(input.files || [])]
            }));
            const buttons = form.querySelectorAll("button[type=submit]");
            buttons.forEach((button) => { button.disabled = true; });
            this.showStatus("Saving…", false);
            try {
                const response = await fetch(form.action, {
                    method: form.method.toUpperCase() || "POST",
                    body: new FormData(form),
                    credentials: "same-origin",
                    headers: { "X-Requested-With": "XMLHttpRequest" }
                });
                if (response.redirected) {
                    const destination = new URL(response.url, window.location.href);
                    if (destination.origin !== window.location.origin) throw new Error("The server returned an invalid redirect.");
                    window.location.assign(destination.href);
                    return;
                }
                const returned = new DOMParser().parseFromString(await response.text(), "text/html");
                const page = returned.querySelector(".admin-page");
                const returnedForm = page?.querySelector("form.admin-form-layout");
                if (returnedForm) {
                    page.querySelector(".admin-page-hero")?.remove();
                    this.body.replaceChildren(page);
                    this.title.textContent = page.querySelector("h2")?.textContent?.trim() || "Edit record";
                    this.submitting = false;
                    this.initializeDynamicForm(returnedForm);
                    selectedFiles.forEach(({ name, files }) => {
                        const input = [...returnedForm.querySelectorAll('input[type="file"]')].find((candidate) => candidate.name === name);
                        if (!input || !files.length || typeof DataTransfer === "undefined") return;
                        const transfer = new DataTransfer();
                        files.forEach((file) => transfer.items.add(file));
                        input.files = transfer.files;
                        input.dispatchEvent(new Event("change", { bubbles: true }));
                    });
                    this.showStatus("Please correct the highlighted fields and try again.");
                    return;
                }
                if (!response.ok) throw new Error(`The request failed (HTTP ${response.status}). Please try again.`);
                throw new Error("The server did not confirm the change. Refresh the list to check its status.");
            } catch (error) {
                this.submitting = false;
                this.showStatus(error.message || "The request failed. Please try again.");
                buttons.forEach((button) => { button.disabled = false; });
            }
        },

        showStatus(message, alert = true) {
            this.status.textContent = message;
            this.status.hidden = false;
            this.status.classList.toggle("is-error", alert);
            this.status.classList.toggle("is-loading", !alert);
        },

        close() {
            if (this.submitting) return;
            this.overlay.classList.remove("active");
            this.overlay.setAttribute("aria-hidden", "true");
            document.body.classList.remove("admin-modal-open");
            this.body.replaceChildren();
            this.returnFocus?.focus?.();
            this.returnFocus = null;
            this.dirty = false;
        },

        onKeyDown(event) {
            if (!this.overlay?.classList.contains("active")) return;
            if (event.key === "Escape") {
                event.preventDefault();
                if (!this.dirty) this.close();
                return;
            }
            if (event.key !== "Tab") return;
            const focusable = [...this.dialog.querySelectorAll("a[href], button:not([disabled]), input:not([type='hidden']):not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex='-1'])")]
                .filter((element) => !element.hidden);
            if (!focusable.length) { event.preventDefault(); this.dialog.focus(); return; }
            const first = focusable[0];
            const last = focusable[focusable.length - 1];
            if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last.focus(); }
            else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first.focus(); }
        }
    };

    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", () => manager.init());
    else manager.init();
    window.AdminModal = manager;
})();
