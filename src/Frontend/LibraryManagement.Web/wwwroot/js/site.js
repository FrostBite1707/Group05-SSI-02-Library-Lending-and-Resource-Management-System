// Global lightweight loading indicator on form submissions to prevent duplicate clicks.
(function () {
    document.addEventListener("submit", function (event) {
        const form = event.target;
        if (!(form instanceof HTMLFormElement) || event.defaultPrevented) {
            return;
        }
        // Skip if jQuery unobtrusive validation marks the form invalid.
        if (window.jQuery && window.jQuery(form).data("validator") && !window.jQuery(form).valid()) {
            return;
        }
        const submitBtn = form.querySelector('button[type="submit"]:not([disabled])');
        if (submitBtn && !submitBtn.dataset.loadingApplied) {
            submitBtn.dataset.loadingApplied = "true";
            submitBtn.disabled = true;
            const originalText = submitBtn.textContent ? submitBtn.textContent.trim() : "Submitting";
            submitBtn.textContent = originalText + "...";
        }
    });
})();
