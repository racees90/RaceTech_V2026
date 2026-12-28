(function () {
    var DB_NAME = "racetech-offline";
    var STORE_NAME = "queue";
    var DB_VERSION = 1;
    var syncInFlight = false;

    function token() {
        var meta = document.querySelector('meta[name="request-verification-token"]');
        return meta ? meta.getAttribute("content") : "";
    }

    function openDb() {
        return new Promise(function (resolve, reject) {
            var request = indexedDB.open(DB_NAME, DB_VERSION);
            request.onupgradeneeded = function () {
                var db = request.result;
                if (!db.objectStoreNames.contains(STORE_NAME)) {
                    db.createObjectStore(STORE_NAME, { keyPath: "clientSyncId" });
                }
            };
            request.onsuccess = function () { resolve(request.result); };
            request.onerror = function () { reject(request.error); };
        });
    }

    function withStore(mode, work) {
        return openDb().then(function (db) {
            return new Promise(function (resolve, reject) {
                var tx = db.transaction(STORE_NAME, mode);
                var store = tx.objectStore(STORE_NAME);
                var result = work(store);
                tx.oncomplete = function () { resolve(result); };
                tx.onerror = function () { reject(tx.error); };
            });
        });
    }

    function getAllItems() {
        return openDb().then(function (db) {
            return new Promise(function (resolve, reject) {
                var tx = db.transaction(STORE_NAME, "readonly");
                var request = tx.objectStore(STORE_NAME).getAll();
                request.onsuccess = function () { resolve(request.result || []); };
                request.onerror = function () { reject(request.error); };
            });
        });
    }

    function putItem(item) {
        return withStore("readwrite", function (store) {
            store.put(item);
        });
    }

    function deleteItem(clientSyncId) {
        return withStore("readwrite", function (store) {
            store.delete(clientSyncId);
        });
    }

    function setBanner(message, kind) {
        var banner = document.getElementById("offline-sync-banner");
        if (!banner) {
            return;
        }
        if (!message) {
            banner.className = "alert d-none";
            banner.textContent = "";
            return;
        }
        banner.className = "alert alert-" + (kind || "info");
        banner.textContent = message;
    }

    function setPill(text, css) {
        var pill = document.getElementById("offline-sync-pill");
        if (!pill) {
            return;
        }
        pill.className = "status-pill " + css;
        pill.textContent = text;
    }

    function refreshStatus(online) {
        return getAllItems().then(function (items) {
            var pending = items.length;
            if (!online) {
                setPill(pending > 0 ? "Offline · Pending sync (" + pending + ")" : "Offline", "is-offline");
            } else if (pending > 0) {
                setPill("Pending sync (" + pending + ")", "is-pending");
            } else {
                setPill("Online", "is-online");
            }
            return pending;
        });
    }

    function ping() {
        return fetch("/api/sync/ping", {
            method: "GET",
            credentials: "same-origin",
            headers: { "Accept": "application/json" }
        }).then(function (response) {
            return response.ok;
        }).catch(function () {
            return false;
        });
    }

    function formToPayload(form, entityType) {
        var data = new FormData(form);
        var payload = {};
        data.forEach(function (value, key) {
            if (key === "__RequestVerificationToken") {
                return;
            }
            var field = key.indexOf(".") >= 0 ? key.split(".").pop() : key;
            payload[field] = value;
        });

        if (entityType === "Customer") {
            payload.Mobile = payload.Mobile ? Number(payload.Mobile) : 0;
        }
        if (entityType === "Micrometer") {
            payload.Scale_Div = payload.Scale_Div ? Number(payload.Scale_Div) : 0;
            payload.CalFrecuency = payload.CalFrecuency ? Number(payload.CalFrecuency) : 0;
        }
        if (entityType === "Calibration") {
            payload.CustomerID = payload.CustomerID ? Number(payload.CustomerID) : 0;
            ["DimP1", "DimP2", "DimP3", "DimP4", "DimP5",
                "Read1", "Read2", "Read3", "Read4", "Read5",
                "Read6", "Read7", "Read8", "Read9", "Read10",
                "Read11", "Read12", "Read13", "Read14", "Read15"].forEach(function (name) {
                payload[name] = payload[name] ? Number(payload[name]) : 0;
            });
        }
        if (entityType === "Dimension") {
            payload.DefaultTolerance = payload.DefaultTolerance ? Number(payload.DefaultTolerance) : 0;
        }
        if (entityType === "InstrumentType") {
            payload.DimensionID = payload.DimensionID ? Number(payload.DimensionID) : 0;
        }
        if (entityType === "Instrument") {
            payload.DimensionID = payload.DimensionID ? Number(payload.DimensionID) : 0;
            payload.InstrumentTypeID = payload.InstrumentTypeID ? Number(payload.InstrumentTypeID) : 0;
            payload.CustomerID = payload.CustomerID ? Number(payload.CustomerID) : null;
            payload.Resolution = payload.Resolution ? Number(payload.Resolution) : 0;
            payload.CalibrationIntervalMonths = payload.CalibrationIntervalMonths ? Number(payload.CalibrationIntervalMonths) : 12;
        }
        if (entityType === "InstrumentCalibration") {
            payload.CustomerID = payload.CustomerID ? Number(payload.CustomerID) : 0;
            payload.Tolerance = payload.Tolerance ? Number(payload.Tolerance) : 0;
            payload.CalibrationStandard = payload.CalibrationStandard || "ISO";
            payload.Points = [];
            for (var i = 0; i < 8; i++) {
                var nominal = data.get("Points[" + i + "].Nominal");
                if (nominal === null) {
                    break;
                }
                payload.Points.push({
                    PointNumber: i + 1,
                    Nominal: Number(nominal || 0),
                    Reading1: Number(data.get("Points[" + i + "].Reading1") || 0),
                    Reading2: data.get("Points[" + i + "].Reading2") ? Number(data.get("Points[" + i + "].Reading2")) : null,
                    Reading3: data.get("Points[" + i + "].Reading3") ? Number(data.get("Points[" + i + "].Reading3")) : null,
                    AsFoundReading: data.get("Points[" + i + "].AsFoundReading") ? Number(data.get("Points[" + i + "].AsFoundReading")) : null,
                    AsLeftReading: data.get("Points[" + i + "].AsLeftReading") ? Number(data.get("Points[" + i + "].AsLeftReading")) : null
                });
            }
        }
        return payload;
    }

    function queueForm(form, entityType) {
        var item = {
            clientSyncId: (window.crypto && crypto.randomUUID) ? crypto.randomUUID() : String(Date.now()),
            entityType: entityType,
            operation: "create",
            payload: formToPayload(form, entityType),
            queuedAtUtc: new Date().toISOString()
        };
        return putItem(item).then(function () {
            setBanner("Saved locally and queued for sync. This entry will upload automatically when the server is reachable.", "warning");
            return refreshStatus(false);
        });
    }

    function syncNow() {
        if (syncInFlight) {
            return Promise.resolve();
        }
        syncInFlight = true;
        return ping().then(function (online) {
            if (!online) {
                return refreshStatus(false);
            }
            return getAllItems().then(function (items) {
                if (!items.length) {
                    return refreshStatus(true);
                }
                return fetch("/api/sync/batch", {
                    method: "POST",
                    credentials: "same-origin",
                    headers: {
                        "Content-Type": "application/json",
                        "Accept": "application/json",
                        "RequestVerificationToken": token()
                    },
                    body: JSON.stringify({
                        items: items.map(function (item) {
                            return {
                                entityType: item.entityType,
                                operation: item.operation,
                                clientSyncId: item.clientSyncId,
                                payload: item.payload
                            };
                        })
                    })
                }).then(function (response) {
                    if (!response.ok) {
                        throw new Error("Sync failed");
                    }
                    return response.json();
                }).then(function (body) {
                    var results = (body && body.results) || [];
                    var deletions = results
                        .filter(function (result) {
                            return result.status === "created" || result.status === "updated" || result.status === "duplicate" || result.duplicate;
                        })
                        .map(function (result) { return deleteItem(result.clientSyncId); });
                    return Promise.all(deletions).then(function () {
                        var failed = results.filter(function (result) { return result.status === "error"; });
                        if (failed.length) {
                            setBanner("Some queued entries could not sync yet. They remain on this device.", "warning");
                        } else if (results.length) {
                            setBanner("Queued entries synced to the server.", "success");
                        }
                        return refreshStatus(true);
                    });
                });
            });
        }).catch(function () {
            return refreshStatus(false);
        }).then(function () {
            syncInFlight = false;
        });
    }

    function bindForms() {
        var forms = document.querySelectorAll("form[data-offline-entity]");
        Array.prototype.forEach.call(forms, function (form) {
            form.addEventListener("submit", function (event) {
                var entityType = form.getAttribute("data-offline-entity");
                if (!entityType) {
                    return;
                }

                event.preventDefault();
                ping().then(function (online) {
                    if (online) {
                        form.submit();
                        return;
                    }
                    if (window.jQuery && !window.jQuery(form).valid()) {
                        return;
                    }
                    return queueForm(form, entityType);
                });
            });
        });
    }

    document.addEventListener("DOMContentLoaded", function () {
        bindForms();
        var syncButton = document.getElementById("offline-sync-now");
        if (syncButton) {
            syncButton.addEventListener("click", function () {
                syncNow();
            });
        }

        ping().then(function (online) {
            return refreshStatus(online).then(function (pending) {
                if (online && pending > 0) {
                    return syncNow();
                }
            });
        });

        window.addEventListener("online", function () {
            syncNow();
        });
        window.addEventListener("offline", function () {
            refreshStatus(false);
        });

        setInterval(function () {
            getAllItems().then(function (items) {
                if (items.length) {
                    syncNow();
                } else {
                    ping().then(refreshStatus);
                }
            });
        }, 15000);
    });
})();
