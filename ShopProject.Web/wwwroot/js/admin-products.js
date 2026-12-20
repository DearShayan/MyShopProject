const initializeAdminProductEditor = () => {
    const input = document.getElementById("ImageFile");
    const preview = document.getElementById("imagePreview");
    const previewImage = document.getElementById("imagePreviewImage");
    const placeholder = document.getElementById("imagePreviewPlaceholder");
    const fileName = document.getElementById("imageFileName");
    const actions = document.getElementById("imagePreviewActions");
    const openBtn = document.getElementById("imagePreviewOpen");
    const changeBtn = document.getElementById("imagePreviewChange");
    if (!input || !preview || !previewImage || !placeholder || !fileName) return;

    const originalSrc = previewImage.getAttribute("src") || "";
    let objectUrl = null;
    let reader = null;

    const setActionsVisible = (visible) => {
        if (!actions) return;
        actions.hidden = !visible;
    };

    const showEmpty = () => {
        previewImage.removeAttribute("src");
        previewImage.hidden = true;
        placeholder.hidden = false;
        preview.classList.add("is-empty");
        setActionsVisible(false);
    };

    const showSrc = (src) => {
        previewImage.src = src;
        previewImage.hidden = false;
        placeholder.hidden = true;
        preview.classList.remove("is-empty");
        setActionsVisible(true);
    };

    const restoreOriginal = () => {
        if (originalSrc) showSrc(originalSrc);
        else showEmpty();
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

    const openLightbox = (src, alt = "Product image preview") => {
        if (!isSafeImageUrl(src)) return;

        const existing = document.querySelector(".admin-lightbox");
        existing?.remove();

        const lightbox = document.createElement("div");
        lightbox.className = "admin-lightbox";
        const closeBtn = document.createElement("button");
        closeBtn.type = "button";
        closeBtn.className = "admin-lightbox-close";
        closeBtn.setAttribute("aria-label", "Close preview");
        closeBtn.textContent = "×";
        const figure = document.createElement("figure");
        figure.className = "admin-lightbox-figure";
        const img = document.createElement("img");
        img.src = src;
        img.alt = String(alt || "Product image preview");
        figure.appendChild(img);
        lightbox.append(closeBtn, figure);
        document.body.appendChild(lightbox);
        document.body.classList.add("admin-lightbox-open");

        const close = () => {
            lightbox.classList.add("is-leaving");
            document.body.classList.remove("admin-lightbox-open");
            window.setTimeout(() => lightbox.remove(), 180);
            document.removeEventListener("keydown", onKey);
        };

        const onKey = (event) => {
            if (event.key === "Escape") close();
        };

        lightbox.addEventListener("click", (event) => {
            if (event.target === lightbox || event.target.closest(".admin-lightbox-close")) close();
        });
        document.addEventListener("keydown", onKey);
        window.requestAnimationFrame(() => lightbox.classList.add("is-in"));
    };

    if (originalSrc) {
        showSrc(originalSrc);
    } else {
        showEmpty();
    }

    previewImage.addEventListener("click", () => {
        if (previewImage.hidden || !previewImage.src) return;
        openLightbox(previewImage.currentSrc || previewImage.src, previewImage.alt || "Product image preview");
    });

    openBtn?.addEventListener("click", (event) => {
        event.preventDefault();
        event.stopPropagation();
        if (previewImage.hidden || !previewImage.src) return;
        openLightbox(previewImage.currentSrc || previewImage.src, previewImage.alt || "Product image preview");
    });

    changeBtn?.addEventListener("click", (event) => {
        event.preventDefault();
        event.stopPropagation();
        input.click();
    });

    input.addEventListener("change", () => {
        const file = input.files?.[0];

        if (objectUrl) {
            URL.revokeObjectURL(objectUrl);
            objectUrl = null;
        }
        if (reader) {
            reader.onload = null;
            reader.onerror = null;
            reader = null;
        }

        if (!file) {
            fileName.textContent = originalSrc ? "Current image" : "No image selected";
            restoreOriginal();
            return;
        }

        if (file.size > 5 * 1024 * 1024) {
            fileName.textContent = "File is larger than 5 MB";
            input.value = "";
            restoreOriginal();
            return;
        }

        fileName.textContent = `${file.name} · ${(file.size / 1024 / 1024).toFixed(2)} MB`;

        try {
            objectUrl = URL.createObjectURL(file);
            showSrc(objectUrl);
            previewImage.onerror = () => {
                previewImage.onerror = null;
                if (objectUrl) {
                    URL.revokeObjectURL(objectUrl);
                    objectUrl = null;
                }
                reader = new FileReader();
                reader.onload = () => {
                    if (typeof reader.result === "string") showSrc(reader.result);
                };
                reader.onerror = () => restoreOriginal();
                reader.readAsDataURL(file);
            };
        } catch {
            reader = new FileReader();
            reader.onload = () => {
                if (typeof reader.result === "string") showSrc(reader.result);
            };
            reader.onerror = () => restoreOriginal();
            reader.readAsDataURL(file);
        }
    });
};

if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", initializeAdminProductEditor);
else initializeAdminProductEditor();
document.addEventListener("admin:modal-content-loaded", initializeAdminProductEditor);
