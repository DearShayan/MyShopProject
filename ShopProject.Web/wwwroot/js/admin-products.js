document.addEventListener("DOMContentLoaded", () => {
    const input = document.getElementById("ImageFile");
    const preview = document.getElementById("imagePreview");
    const previewImage = document.getElementById("imagePreviewImage");
    const placeholder = document.getElementById("imagePreviewPlaceholder");
    const fileName = document.getElementById("imageFileName");
    if (!input || !preview || !previewImage || !placeholder || !fileName) return;

    const originalSrc = previewImage.getAttribute("src") || "";
    let objectUrl = null;

    input.addEventListener("change", () => {
        const file = input.files?.[0];
        if (objectUrl) URL.revokeObjectURL(objectUrl);
        objectUrl = null;
        if (!file) {
            fileName.textContent = originalSrc ? "Current image" : "No image selected";
            if (originalSrc) { previewImage.src = originalSrc; previewImage.hidden = false; placeholder.hidden = true; preview.classList.remove("is-empty"); }
            else { previewImage.hidden = true; placeholder.hidden = false; preview.classList.add("is-empty"); }
            return;
        }
        if (file.size > 5 * 1024 * 1024) {
            fileName.textContent = "File is larger than 5 MB";
            input.value = "";
            if (originalSrc) {
                previewImage.src = originalSrc;
                previewImage.hidden = false;
                placeholder.hidden = true;
                preview.classList.remove("is-empty");
            } else {
                previewImage.hidden = true;
                placeholder.hidden = false;
                preview.classList.add("is-empty");
            }
            return;
        }
        fileName.textContent = `${file.name} · ${(file.size / 1024 / 1024).toFixed(2)} MB`;
        objectUrl = URL.createObjectURL(file);
        previewImage.src = objectUrl;
        previewImage.hidden = false;
        placeholder.hidden = true;
        preview.classList.remove("is-empty");
    });
});
