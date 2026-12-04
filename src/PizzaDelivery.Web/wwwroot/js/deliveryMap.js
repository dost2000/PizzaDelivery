// Delivery map (Leaflet + OpenStreetMap) used by the DeliveryMap.razor component.
// The component sends plain data (branches, destination, routes, order points); this module only draws it.

const maps = new Map();

function icon(emoji, cssClass) {
    return L.divIcon({
        className: "pz-marker " + (cssClass || ""),
        html: `<span>${emoji}</span>`,
        iconSize: [34, 34],
        iconAnchor: [17, 17],
        popupAnchor: [0, -16],
    });
}

function escapeHtml(text) {
    const div = document.createElement("div");
    div.textContent = text ?? "";
    return div.innerHTML;
}

export function init(element, options, dotNetRef) {
    if (typeof L === "undefined") {
        element.innerHTML = '<div class="pz-map-offline">Карта жүктелмеді (интернет байланысын тексеріңіз).</div>';
        return;
    }

    const map = L.map(element, { scrollWheelZoom: false });
    L.tileLayer("https://tile.openstreetmap.org/{z}/{x}/{y}.png", {
        maxZoom: 18,
        attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>',
    }).addTo(map);

    const state = { map, layer: L.layerGroup().addTo(map), dotNetRef, selectable: false, fitted: false };
    map.on("click", e => {
        if (state.selectable && state.dotNetRef) {
            state.dotNetRef.invokeMethodAsync("OnMapClicked", e.latlng.lat, e.latlng.lng);
        }
    });

    maps.set(element, state);
    update(element, options);
}

export function update(element, options) {
    const state = maps.get(element);
    if (!state) {
        return;
    }

    state.selectable = !!options.selectable;
    element.classList.toggle("pz-map-selectable", state.selectable);
    state.layer.clearLayers();
    const bounds = [];

    for (const b of options.branches || []) {
        const active = b.id === options.activeBranchId;
        L.marker([b.lat, b.lng], { icon: icon("🍕", active ? "pz-marker-active" : "pz-marker-branch"), zIndexOffset: active ? 500 : 0 })
            .bindPopup(`<strong>${escapeHtml(b.name)} филиалы</strong><br>${escapeHtml(b.address)}`)
            .addTo(state.layer);
        bounds.push([b.lat, b.lng]);
    }

    for (const r of options.routes || []) {
        L.polyline([[r.fromLat, r.fromLng], [r.toLat, r.toLng]], {
            color: r.color || "#e4572e", weight: 4, opacity: 0.85, dashArray: "8 8",
        }).addTo(state.layer);
    }

    for (const p of options.points || []) {
        const marker = L.marker([p.lat, p.lng], { icon: icon(p.emoji || "📍", "pz-marker-point") }).addTo(state.layer);
        if (p.label) {
            marker.bindPopup(p.link ? `<a href="${escapeHtml(p.link)}">${escapeHtml(p.label)}</a>` : escapeHtml(p.label));
        }
        bounds.push([p.lat, p.lng]);
    }

    if (options.destination) {
        const d = options.destination;
        L.marker([d.lat, d.lng], { icon: icon("📍", "pz-marker-destination"), zIndexOffset: 1000 })
            .bindPopup("Жеткізу нүктесі")
            .addTo(state.layer);
        bounds.push([d.lat, d.lng]);
    }

    // Fit the view once (or when asked); later clicks should not make the map jump.
    if (!state.fitted || options.refit) {
        if (bounds.length > 1) {
            state.map.fitBounds(bounds, { padding: [30, 30], maxZoom: 14 });
        } else {
            state.map.setView([options.center.lat, options.center.lng], options.zoom || 12);
        }
        state.fitted = true;
    }

    // The map may have been created inside a hidden or resized container.
    setTimeout(() => state.map.invalidateSize(), 50);
}

export function dispose(element) {
    const state = maps.get(element);
    if (state) {
        state.map.remove();
        maps.delete(element);
    }
}
