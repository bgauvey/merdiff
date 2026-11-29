// MerDiff rendering module: renders Mermaid text into a pan/zoom viewport, keeps two viewports'
// pan and zoom in sync, and focuses (pans to and pulses) a node, edge or subgraph.
//
// A viewport is an element containing one child "stage" element; the SVG goes inside the stage and
// the stage is moved with a CSS transform, so the SVG itself is never edited.

const MIN_SCALE = 0.1;
const MAX_SCALE = 8;
const FOCUS_SCALE = 1.25;

let initializedTheme = null;
let renderCounter = 0;

/** Per-viewport pan/zoom state: { x, y, k, peer, group }. */
const states = new WeakMap();

function mermaidApi() {
    const mermaid = globalThis.mermaid;
    if (!mermaid) {
        throw new Error("Mermaid.js didn't load.");
    }

    // Follow the page's Bootstrap theme (data-bs-theme on <html>), so the diagrams always match the UI around them.
    const theme = document.documentElement.getAttribute("data-bs-theme") === "dark" ? "dark" : "default";
    if (initializedTheme !== theme) {
        // 'strict' sanitizes labels and disables click callbacks: diagrams may come from untrusted repositories.
        mermaid.initialize({ startOnLoad: false, securityLevel: "strict", theme });
        initializedTheme = theme;
    }

    return mermaid;
}

function stageOf(viewport) {
    return viewport.firstElementChild;
}

function stateOf(viewport) {
    let state = states.get(viewport);
    if (!state) {
        state = { x: 0, y: 0, k: 1, peer: null, group: null };
        states.set(viewport, state);
        attachInput(viewport);
    }

    return state;
}

function apply(viewport) {
    const s = stateOf(viewport);
    stageOf(viewport).style.transform = `translate(${s.x}px, ${s.y}px) scale(${s.k})`;
}

function syncedPeer(viewport) {
    const s = stateOf(viewport);
    return s.group?.synced ? s.peer : null;
}

function zoomAt(viewport, factor, px, py, propagate) {
    const s = stateOf(viewport);
    const k = Math.min(MAX_SCALE, Math.max(MIN_SCALE, s.k * factor));
    const f = k / s.k;
    s.x = px - (px - s.x) * f;
    s.y = py - (py - s.y) * f;
    s.k = k;
    apply(viewport);

    const peer = propagate ? syncedPeer(viewport) : null;
    if (peer) {
        zoomAt(peer, factor, px, py, false);
    }
}

function panBy(viewport, dx, dy, propagate) {
    const s = stateOf(viewport);
    s.x += dx;
    s.y += dy;
    apply(viewport);

    const peer = propagate ? syncedPeer(viewport) : null;
    if (peer) {
        panBy(peer, dx, dy, false);
    }
}

function attachInput(viewport) {
    // Plain wheel scrolls the page; Ctrl/⌘ + wheel zooms. Trackpad pinch arrives as Ctrl + wheel.
    viewport.addEventListener("wheel", e => {
        if (!e.ctrlKey && !e.metaKey) {
            return;
        }

        e.preventDefault();
        const r = viewport.getBoundingClientRect();
        zoomAt(viewport, Math.exp(-e.deltaY * 0.0015), e.clientX - r.left, e.clientY - r.top, true);
    }, { passive: false });

    let drag = null;
    viewport.addEventListener("pointerdown", e => {
        if (e.button !== 0) {
            return;
        }

        drag = { x: e.clientX, y: e.clientY };
        viewport.setPointerCapture(e.pointerId);
        viewport.classList.add("dragging");
    });
    viewport.addEventListener("pointermove", e => {
        if (!drag) {
            return;
        }

        panBy(viewport, e.clientX - drag.x, e.clientY - drag.y, true);
        drag = { x: e.clientX, y: e.clientY };
    });
    const end = () => {
        drag = null;
        viewport.classList.remove("dragging");
    };
    viewport.addEventListener("pointerup", end);
    viewport.addEventListener("pointercancel", end);
}

/** Fits the diagram inside the viewport (never enlarging past 100%) and centres it. */
export function fit(viewport) {
    const s = stateOf(viewport);
    const svg = stageOf(viewport).querySelector("svg");
    if (!svg) {
        return;
    }

    const w = svg.width.baseVal.value || 1;
    const h = svg.height.baseVal.value || 1;
    const vw = viewport.clientWidth;
    const vh = viewport.clientHeight;
    s.k = Math.min((vw - 32) / w, (vh - 32) / h, 1);
    s.x = (vw - w * s.k) / 2;
    s.y = Math.max(16, (vh - h * s.k) / 2);
    apply(viewport);
}

/**
 * Renders Mermaid text into a viewport and fits it.
 * @returns {Promise<string|null>} null on success, otherwise Mermaid's error message.
 */
export async function render(viewport, source) {
    const stage = stageOf(viewport);
    const id = `merdiff-svg-${++renderCounter}`;
    try {
        const { svg } = await mermaidApi().render(id, source);
        stage.innerHTML = svg;

        // Mermaid sizes the SVG to its container; give it its natural size so pan/zoom owns scaling.
        const el = stage.querySelector("svg");
        const box = el.viewBox.baseVal;
        el.removeAttribute("style");
        el.setAttribute("width", box.width);
        el.setAttribute("height", box.height);

        stateOf(viewport);
        fit(viewport);
        return null;
    } catch (e) {
        document.getElementById(`d${id}`)?.remove(); // Mermaid can leave a temporary element behind on failure
        stage.innerHTML = "";
        return String(e?.message ?? e);
    }
}

/** Links two viewports so panning or zooming one moves the other while sync is on. */
export function link(a, b, synced) {
    const group = { synced };
    Object.assign(stateOf(a), { peer: b, group });
    Object.assign(stateOf(b), { peer: a, group });
}

/** Turns pan/zoom sync on or off for a linked pair. */
export function setSynced(viewport, synced) {
    const group = stateOf(viewport).group;
    if (group) {
        group.synced = synced;
    }
}

/** Zooms each viewport by a factor around its centre. */
export function zoomAll(viewports, factor) {
    for (const vp of viewports) {
        zoomAt(vp, factor, vp.clientWidth / 2, vp.clientHeight / 2, false);
    }
}

/** Fits every viewport. */
export function fitAll(viewports) {
    viewports.forEach(fit);
}

function cssEscape(s) {
    return globalThis.CSS?.escape ? CSS.escape(s) : s.replace(/["\\]/g, "\\$&");
}

function escapeRegExp(s) {
    return s.replace(/[.*+?^${}()|[\]\\]/g, "\\$&");
}

/** Finds the SVG element for a diagram element; see the comments for the id formats relied on. */
export function findElement(viewport, kind, id, index) {
    const svg = stageOf(viewport).querySelector("svg");
    if (!svg) {
        return null;
    }

    if (kind === "node") {
        // Mermaid gives node groups ids ending in "flowchart-<id>-<n>", and newer versions also a data-id.
        const byData = svg.querySelector(`g.node[data-id="${cssEscape(id)}"]`);
        if (byData) {
            return byData;
        }

        const re = new RegExp(`(^|-)flowchart-${escapeRegExp(id)}-\\d+$`);
        return [...svg.querySelectorAll("g.node")].find(g => re.test(g.id)) ?? null;
    }

    if (kind === "subgraph") {
        const byData = svg.querySelector(`g.cluster[data-id="${cssEscape(id)}"]`);
        if (byData) {
            return byData;
        }

        return [...svg.querySelectorAll("g.cluster")].find(g => g.id === id || g.id.endsWith(`-${id}`)) ?? null;
    }

    if (kind === "message" || kind === "note" || kind === "block") {
        return sequenceElement(svg, kind, index);
    }

    if (kind === "participant") {
        return svg.querySelector(`[data-et="participant"][data-id="${cssEscape(id)}"]`);
    }

    if (kind === "activation") {
        return null; // activations aren't drawn as separate elements
    }

    // Edges: Mermaid draws edge paths in declaration order, which is the index linkStyle uses.
    const paths = svg.querySelectorAll(".edgePaths > path, .edgePaths > g > path");
    return index != null && index < paths.length ? paths[index] : null;
}

/**
 * Pans and zooms a viewport to centre an element, then pulses it.
 * @returns {boolean} whether the element was found.
 */
export function focus(viewport, kind, id, index) {
    const el = findElement(viewport, kind, id, index);
    if (!el) {
        return false;
    }

    const s = stateOf(viewport);
    const v = viewport.getBoundingClientRect();
    const r = el.getBoundingClientRect();
    const cx = (r.left + r.width / 2 - v.left - s.x) / s.k;
    const cy = (r.top + r.height / 2 - v.top - s.y) / s.k;
    s.k = Math.max(s.k, FOCUS_SCALE);
    s.x = viewport.clientWidth / 2 - cx * s.k;
    s.y = viewport.clientHeight / 2 - cy * s.k;
    apply(viewport);

    el.classList.remove("merdiff-pulse");
    void el.getBoundingClientRect(); // restart the animation if it's already running
    el.classList.add("merdiff-pulse");
    setTimeout(() => el.classList.remove("merdiff-pulse"), 1700);
    return true;
}

// ---- Sequence diagram highlights -------------------------------------------------------------
// Mermaid has no styling syntax for sequence messages, so highlights are applied to the rendered SVG.
// Mermaid 12 tags drawn statements with data-et (element type) and data-id="i<n>", where n is the
// statement's index in Mermaid's internal list; the C# parser computes the same index.

const SVG_NS = "http://www.w3.org/2000/svg";
const BADGES = { added: "+", removed: "−", modified: "~", renamed: "→" };
const SEQUENCE_TYPES = { message: "message", note: "note", block: "control-structure" };

function sequenceElement(svg, kind, index) {
    return index == null ? null : svg.querySelector(`[data-et="${SEQUENCE_TYPES[kind]}"][data-id="i${index}"]`);
}

/** The shapes to colour for one marked element. */
function sequenceShapes(svg, kind, id, index, change) {
    if (kind === "participant") {
        const top = svg.querySelector(`[data-et="participant"][data-id="${cssEscape(id)}"]`);
        // The lifeline runs through every message, so only colour it when the whole participant is new or gone.
        const withLifeline = change === "added" || change === "removed";
        const named = [...svg.querySelectorAll(`[name="${cssEscape(id)}"]`)]
            .filter(el => withLifeline || !el.classList.contains("actor-line"));
        const topShapes = top ? [...top.querySelectorAll("rect, circle, line, path")] : [];
        return [...new Set([...topShapes, ...named])];
    }

    const el = sequenceElement(svg, kind, index);
    if (!el) {
        return [];
    }

    if (kind === "message") {
        return [el];
    }

    return [...el.querySelectorAll(kind === "note" ? "rect" : "line")];
}

function addBadge(anchor, change, dx, dy) {
    const symbol = BADGES[change];
    if (!symbol || !anchor) {
        return;
    }

    const box = anchor.getBBox();
    const g = document.createElementNS(SVG_NS, "g");
    g.setAttribute("class", `merdiff-badge merdiff-badge-${change}`);
    g.setAttribute("transform", `translate(${box.x + dx}, ${box.y + dy})`);
    const rect = document.createElementNS(SVG_NS, "rect");
    Object.entries({ x: 0, y: 0, width: 16, height: 16, rx: 3 }).forEach(([k, v]) => rect.setAttribute(k, v));
    const text = document.createElementNS(SVG_NS, "text");
    Object.entries({ x: 8, y: 12.5, "text-anchor": "middle" }).forEach(([k, v]) => text.setAttribute(k, v));
    text.textContent = symbol;
    g.append(rect, text);
    anchor.parentNode.appendChild(g);
}

/**
 * Highlights changed sequence diagram elements in a rendered viewport.
 * @param {Array<{kind: string, id: string|null, index: number|null, change: string}>} marks
 * @returns {number} how many marks were found and applied.
 */
export function markSequence(viewport, marks) {
    const svg = stageOf(viewport).querySelector("svg");
    if (!svg || !marks?.length) {
        return 0;
    }

    const messages = [...svg.querySelectorAll('[data-et="message"]')];
    const messageTexts = [...svg.querySelectorAll(".messageText")];
    let applied = 0;

    for (const mark of marks) {
        const shapes = sequenceShapes(svg, mark.kind, mark.id, mark.index, mark.change);
        if (shapes.length === 0) {
            continue;
        }

        applied++;
        shapes.forEach(s => s.classList.add("merdiff-mark", `merdiff-${mark.change}`));

        if (mark.kind === "message") {
            // Message texts aren't tagged, but are drawn in the same order as message lines.
            if (messages.length === messageTexts.length) {
                messageTexts[messages.indexOf(shapes[0])]?.classList.add("merdiff-text", `merdiff-text-${mark.change}`);
            }

            addBadge(shapes[0], mark.change, -6, -20);
        } else if (mark.kind === "participant") {
            addBadge(shapes[0], mark.change, -8, -8);
        } else if (mark.kind === "note") {
            addBadge(shapes[0], mark.change, -8, -8);
        } else {
            addBadge(shapes[0], mark.change, -20, 0);
        }
    }

    return applied;
}
