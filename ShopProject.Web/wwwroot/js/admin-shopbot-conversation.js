(() => {
    "use strict";

    document.addEventListener("DOMContentLoaded", () => {
        document.querySelectorAll("[data-copy-text]").forEach((button) => {
            button.addEventListener("click", () => {
                const text = button.getAttribute("data-copy-text") || "";
                const label = button.querySelector("span");
                const originalText = label ? label.textContent : "Copy";
                navigator.clipboard.writeText(text).then(() => {
                    if (label) label.textContent = "Copied!";
                    button.classList.add("copied");
                    window.setTimeout(() => {
                        if (label) label.textContent = originalText;
                        button.classList.remove("copied");
                    }, 2000);
                });
            });
        });

        const transcriptBtn = document.getElementById("copyTranscriptBtn");
        if (transcriptBtn) {
            transcriptBtn.addEventListener("click", () => {
                const messages = [];
                document.querySelectorAll(".shopbot-transcript-thread .shopbot-msg-row").forEach((row) => {
                    const sender = row.getAttribute("data-sender") || "Unknown";
                    const time = row.getAttribute("data-timestamp") || "";
                    const bubble = row.querySelector(".shopbot-bubble-text, .shopbot-msg-bubble, .shopbot-system-content");
                    const text = bubble ? bubble.textContent.trim() : "";
                    if (text) {
                        messages.push(`[${time}] ${sender}:\n${text}`);
                    }
                });

                const id = transcriptBtn.dataset.convoId || "";
                const started = transcriptBtn.dataset.convoStarted || "";
                const user = transcriptBtn.dataset.convoUser || "";
                const role = transcriptBtn.dataset.convoRole || "";

                const fullTranscript =
                    `ShopBot Conversation #${id}\n` +
                    `Started: ${started}\n` +
                    `User: ${user} (${role})\n` +
                    `----------------------------------------\n\n` +
                    messages.join("\n\n");

                const label = transcriptBtn.querySelector("span");
                const originalText = label ? label.textContent : "Copy transcript";

                navigator.clipboard.writeText(fullTranscript).then(() => {
                    if (label) label.textContent = "Transcript copied!";
                    window.setTimeout(() => {
                        if (label) label.textContent = originalText;
                    }, 2500);
                });
            });
        }
    });
})();
