window.cryptotaxScrollToElement = (elementId) => {
    const element = document.getElementById(elementId);
    if (!element) {
        return;
    }

    element.scrollIntoView({ behavior: "smooth", block: "start" });
    element.classList.add("scroll-focus-target");
    window.setTimeout(() => element.classList.remove("scroll-focus-target"), 2500);
};

window.cryptotaxDownloadTextFile = (fileName, contentType, content) => {
    const blob = new Blob([content], { type: contentType || "application/octet-stream" });
    const url = URL.createObjectURL(blob);
    const anchor = document.createElement("a");
    anchor.href = url;
    anchor.download = fileName;
    anchor.rel = "noopener";
    document.body.appendChild(anchor);
    anchor.click();
    anchor.remove();
    URL.revokeObjectURL(url);
};