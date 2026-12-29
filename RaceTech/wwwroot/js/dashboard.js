(function () {
    function cssVar(name) {
        return getComputedStyle(document.documentElement).getPropertyValue(name).trim();
    }

    function drawChart(canvas) {
        if (!canvas) {
            return;
        }
        var raw = canvas.getAttribute("data-chart") || "[]";
        var data = [];
        try { data = JSON.parse(raw); } catch (e) { data = []; }
        var ctx = canvas.getContext("2d");
        var width = canvas.clientWidth || canvas.parentElement?.clientWidth || 320;
        var height = Number(canvas.getAttribute("height")) || 180;
        canvas.style.width = width + "px";
        canvas.style.height = height + "px";
        canvas.width = width * (window.devicePixelRatio || 1);
        canvas.height = height * (window.devicePixelRatio || 1);
        ctx.scale(window.devicePixelRatio || 1, window.devicePixelRatio || 1);
        ctx.clearRect(0, 0, width, height);

        var max = Math.max.apply(null, data.map(function (item) { return item.Count || item.count || 0; }).concat([1]));
        var gap = 12;
        var barWidth = Math.max(18, (width - gap * (data.length + 1)) / Math.max(data.length, 1));
        data.forEach(function (item, index) {
            var value = item.Count || item.count || 0;
            var barHeight = (height - 42) * (value / max);
            var x = gap + index * (barWidth + gap);
            var y = height - 28 - barHeight;
            ctx.fillStyle = item.Color || item.color || cssVar("--accent");
            ctx.fillRect(x, y, barWidth, barHeight);
            ctx.fillStyle = cssVar("--muted");
            ctx.font = "11px sans-serif";
            ctx.fillText(String(value), x, y - 6);
            ctx.fillText((item.Name || item.name || "").slice(0, 12), x, height - 10);
        });
    }

    function refreshQueue() {
        var target = document.getElementById("dashboard-sync-queue");
        if (!target || !window.indexedDB) {
            return;
        }
        var request = indexedDB.open("racetech-offline", 1);
        request.onupgradeneeded = function () {
            var db = request.result;
            if (!db.objectStoreNames.contains("queue")) {
                db.createObjectStore("queue", { keyPath: "clientSyncId" });
            }
        };
        request.onsuccess = function () {
            var db = request.result;
            if (!db.objectStoreNames.contains("queue")) {
                target.textContent = "0";
                return;
            }
            try {
                var tx = db.transaction("queue", "readonly");
                var getAll = tx.objectStore("queue").getAll();
                getAll.onsuccess = function () {
                    target.textContent = String((getAll.result || []).length);
                };
            } catch (e) {
                target.textContent = "0";
            }
        };
    }

    document.addEventListener("DOMContentLoaded", function () {
        ["chart-instruments", "chart-calibrations", "chart-passfail", "chart-due"].forEach(function (id) {
            drawChart(document.getElementById(id));
        });
        refreshQueue();
        setInterval(refreshQueue, 5000);
        window.addEventListener("resize", function () {
            ["chart-instruments", "chart-calibrations", "chart-passfail", "chart-due"].forEach(function (id) {
                drawChart(document.getElementById(id));
            });
        });
    });
})();
