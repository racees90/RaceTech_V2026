(function () {
    function applyStandard() {
        var select = document.getElementById("calibration-standard");
        var usa = select && select.value === "USA";
        document.querySelectorAll(".iso-only").forEach(function (el) {
            el.style.display = usa ? "none" : (el.tagName === "TD" || el.tagName === "TH" ? "table-cell" : "");
        });
        document.querySelectorAll(".usa-only").forEach(function (el) {
            el.style.display = usa ? (el.tagName === "TD" || el.tagName === "TH" ? "table-cell" : "") : "none";
        });
    }

    document.addEventListener("DOMContentLoaded", function () {
        var select = document.getElementById("calibration-standard");
        if (!select) {
            return;
        }
        applyStandard();
        select.addEventListener("change", applyStandard);
    });
})();
