(function () {
    function applyTheme(theme) {
        document.documentElement.setAttribute("data-theme", theme);
        try { localStorage.setItem("racetech-theme", theme); } catch (e) { }
    }

    document.addEventListener("DOMContentLoaded", function () {
        var toggle = document.getElementById("theme-toggle");
        if (toggle) {
            toggle.addEventListener("click", function () {
                var next = document.documentElement.getAttribute("data-theme") === "light" ? "dark" : "light";
                applyTheme(next);
            });
        }

        var sidebarToggle = document.getElementById("sidebar-toggle");
        var sidebar = document.getElementById("app-sidebar");
        if (sidebarToggle && sidebar) {
            sidebarToggle.addEventListener("click", function () {
                sidebar.classList.toggle("is-open");
            });
            document.addEventListener("click", function (event) {
                if (!sidebar.classList.contains("is-open")) {
                    return;
                }
                if (sidebar.contains(event.target) || sidebarToggle.contains(event.target)) {
                    return;
                }
                sidebar.classList.remove("is-open");
            });
        }

        document.querySelectorAll("[data-table-search]").forEach(function (input) {
            input.addEventListener("input", function () {
                filterTable(document.querySelector(input.getAttribute("data-table-search")));
            });
        });

        document.querySelectorAll("[data-filter-group]").forEach(function (group) {
            group.addEventListener("click", function (event) {
                var button = event.target.closest("[data-filter]");
                if (!button) {
                    return;
                }
                group.querySelectorAll("[data-filter]").forEach(function (pill) {
                    pill.classList.toggle("is-active", pill === button);
                });
                filterTable(document.querySelector(group.getAttribute("data-filter-group")));
            });
        });
    });

    function filterTable(table) {
        if (!table) {
            return;
        }
        var search = "";
        var searchInput = document.querySelector('[data-table-search="#' + table.id + '"]');
        if (searchInput) {
            search = (searchInput.value || "").toLowerCase();
        }
        var filters = [];
        document.querySelectorAll('[data-filter-group="#' + table.id + '"]').forEach(function (group) {
            var active = group.querySelector("[data-filter].is-active");
            if (active && active.getAttribute("data-filter") !== "all") {
                filters.push({
                    attr: group.getAttribute("data-filter-attr") || "status",
                    value: active.getAttribute("data-filter")
                });
            }
        });

        table.querySelectorAll("tbody tr").forEach(function (row) {
            var haystack = ((row.getAttribute("data-search") || row.textContent) + "").toLowerCase();
            var matchesSearch = !search || haystack.indexOf(search) >= 0;
            var matchesFilters = filters.every(function (filter) {
                return (row.getAttribute("data-" + filter.attr) || "") === filter.value;
            });
            row.style.display = matchesSearch && matchesFilters ? "" : "none";
        });
    }
})();
