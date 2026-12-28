// Terminal panel of .code 18: xterm.js sessions connected to Windows pseudo consoles (ConPTY) in the editor.
// The editor sends: create, output, select, close, clear, theme, font, focus. The page sends:
// ready, input, resize, copy, paste, link, command (shortcuts: new, closeTab, next, previous, duplicate, pasteKey,
// tab1-9, zoomIn, zoomOut, zoomReset, fullscreen, toggle).
(() => {
    "use strict";
    const host = window.chrome && window.chrome.webview;
    const post = message => host && host.postMessage(message);
    const container = document.getElementById("terminals");
    const sessions = new Map();
    let active = null;
    let themeName = "dark";
    let fontSize = 14;
    let buildNumber = 19044;

    const themes = {
        dark: {
            background: "#1e1e1e", foreground: "#cccccc", cursor: "#ffffff", cursorAccent: "#1e1e1e",
            selectionBackground: "rgba(38, 79, 120, 0.85)",
            black: "#000000", red: "#cd3131", green: "#0dbc79", yellow: "#e5e510", blue: "#2472c8", magenta: "#bc3fbc",
            cyan: "#11a8cd", white: "#e5e5e5", brightBlack: "#666666", brightRed: "#f14c4c", brightGreen: "#23d18b",
            brightYellow: "#f5f543", brightBlue: "#3b8eea", brightMagenta: "#d670d6", brightCyan: "#29b8db", brightWhite: "#e5e5e5",
        },
        light: {
            background: "#ffffff", foreground: "#333333", cursor: "#000000", cursorAccent: "#ffffff",
            selectionBackground: "#add6ff",
            black: "#000000", red: "#cd3131", green: "#00a000", yellow: "#795e26", blue: "#0451a5", magenta: "#bc05bc",
            cyan: "#0598bc", white: "#555555", brightBlack: "#666666", brightRed: "#cd3131", brightGreen: "#108a10",
            brightYellow: "#986801", brightBlue: "#0451a5", brightMagenta: "#bc05bc", brightCyan: "#0598bc", brightWhite: "#a5a5a5",
        },
    };

    function applyBackground() {
        document.documentElement.style.setProperty("--bg", themes[themeName].background);
    }

    function create(id) {
        const element = document.createElement("div");
        element.className = "session";
        container.appendChild(element);
        const term = new Terminal({
            fontFamily: "'Cascadia Mono', Consolas, 'Courier New', monospace",
            fontSize,
            lineHeight: 1.15,
            cursorBlink: true,
            cursorStyle: "bar",
            scrollback: 10000,
            allowProposedApi: true,
            theme: themes[themeName],
            windowsPty: { backend: "conpty", buildNumber },
        });
        const fit = new FitAddon.FitAddon();
        term.loadAddon(fit);
        term.loadAddon(new WebLinksAddon.WebLinksAddon((event, uri) => post({ type: "link", url: uri })));
        term.loadAddon(new Unicode11Addon.Unicode11Addon());
        term.unicode.activeVersion = "11";
        term.open(element);

        term.onData(data => post({ type: "input", id, data }));
        term.onResize(size => post({ type: "resize", id, cols: size.cols, rows: size.rows }));
        term.attachCustomKeyEventHandler(e => {
            if (e.type !== "keydown") return true;
            // Ctrl+C copies when text is selected (as in Windows Terminal), otherwise it stops the running program.
            if (e.ctrlKey && !e.altKey && e.code === "KeyC" && (e.shiftKey || term.hasSelection())) {
                if (term.hasSelection()) post({ type: "copy", text: term.getSelection() });
                term.clearSelection();
                return false;
            }
            if (e.ctrlKey && e.code === "Backquote") {
                post({ type: "command", name: e.shiftKey ? "new" : "toggle" });
                return false;
            }
            // Shortcuts of the window (as in Windows Terminal); the shell gets every other key.
            const command = shortcut(e);
            if (command) {
                e.preventDefault();
                post({ type: "command", name: command });
                return false;
            }
            return true;
        });
        // Ctrl+wheel: larger or smaller text.
        element.addEventListener("wheel", e => {
            if (!e.ctrlKey) return;
            e.preventDefault();
            post({ type: "command", name: e.deltaY < 0 ? "zoomIn" : "zoomOut" });
        }, { passive: false, capture: true });
        // Right click: copy the selection, or paste when nothing is selected.
        element.addEventListener("contextmenu", e => {
            e.preventDefault();
            if (term.hasSelection()) {
                post({ type: "copy", text: term.getSelection() });
                term.clearSelection();
            } else {
                post({ type: "paste", id });
            }
        });

        sessions.set(id, { term, fit, element });
        select(id);
    }

    function shortcut(e) {
        const ctrl = e.ctrlKey && !e.metaKey, shift = e.shiftKey, alt = e.altKey;
        if (ctrl && shift && !alt) {
            switch (e.code) {
                case "KeyT": return "new";
                case "KeyW": return "closeTab";
                case "KeyD": return "duplicate";
                case "KeyV": return "pasteKey";
                case "Tab": return "previous";
            }
        }
        if (ctrl && !shift && !alt) {
            switch (e.code) {
                case "Tab": return "next";
                case "Equal": case "NumpadAdd": return "zoomIn";
                case "Minus": case "NumpadSubtract": return "zoomOut";
                case "Digit0": case "Numpad0": return "zoomReset";
            }
        }
        if (ctrl && alt && !shift && /^Digit[1-9]$/.test(e.code)) return "tab" + e.code.slice(5);
        if (!ctrl && !alt && !shift && e.code === "F11") return "fullscreen";
        return null;
    }

    function select(id) {
        const s = sessions.get(id);
        if (!s) return;
        for (const other of sessions.values()) other.element.classList.toggle("active", other === s);
        active = id;
        fitActive();
        s.term.focus();
    }

    function fitActive() {
        const s = sessions.get(active);
        if (!s || container.clientWidth < 20 || container.clientHeight < 20) return;
        try { s.fit.fit(); } catch { /* hidden panel */ }
        post({ type: "resize", id: active, cols: s.term.cols, rows: s.term.rows });
    }

    function close(id) {
        const s = sessions.get(id);
        if (!s) return;
        s.term.dispose();
        s.element.remove();
        sessions.delete(id);
        if (active === id) active = null;
    }

    new ResizeObserver(() => fitActive()).observe(container);

    host && host.addEventListener("message", e => {
        const m = e.data;
        switch (m.type) {
            case "create": create(m.id); break;
            case "output": { const s = sessions.get(m.id); if (s) s.term.write(m.data); break; }
            case "select": select(m.id); break;
            case "close": close(m.id); break;
            case "clear": { const s = sessions.get(m.id); if (s) s.term.clear(); break; }
            case "paste": { const s = sessions.get(m.id); if (s && m.text) s.term.paste(m.text); break; }
            case "focus": { const s = sessions.get(active); if (s) { fitActive(); s.term.focus(); } break; }
            case "theme":
                themeName = themes[m.name] ? m.name : "dark";
                applyBackground();
                for (const s of sessions.values()) s.term.options.theme = themes[themeName];
                break;
            case "font":
                fontSize = m.size || 14;
                for (const s of sessions.values()) s.term.options.fontSize = fontSize;
                fitActive();
                break;
            case "build": buildNumber = m.value || buildNumber; break;
        }
    });

    applyBackground();
    post({ type: "ready" });
})();
