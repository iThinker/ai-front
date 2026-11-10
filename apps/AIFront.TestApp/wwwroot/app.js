const app = document.querySelector("#app");
const $ = (s) => document.querySelector(s);
const marks = { codex: "◇", antigravity: "▲", copilot: "✦", claude: "✳" };
const esc = (s) =>
  String(s ?? "").replace(
    /[&<>"']/g,
    (c) =>
      ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[
        c
      ],
  );
let state,
  last = "",
  setupPath = "",
  draft = "",
  lastScreen = "",
  draftUpdates = Promise.resolve();
let setupPending = false,
  refreshPromise,
  pollTimer,
  failures = 0,
  connectionFailure = "";
function connectionError(message, source = "") {
  connectionFailure = source;
  const el = $("#connectionStatus");
  el.textContent = message;
  el.hidden = !message;
  el.className = message ? "error" : "";
}
function scheduleRefresh(delay) {
  clearTimeout(pollTimer);
  pollTimer = setTimeout(refresh, delay);
}
async function request(url, options = {}) {
  const response = await fetch(url, {
    ...options,
    headers: { "Content-Type": "application/json", "X-AIFront-Test": "1" },
  });
  if (!response.ok)
    throw new Error("The test harness could not complete that action.");
  return response.json();
}
async function command(type, extra = {}) {
  if (type === "confirm") {
    if (setupPending) return;
    setupPending = true;
    if (state) render(state);
  }
  try {
    await request("/api/command", {
      method: "POST",
      body: JSON.stringify({ type, ...extra }),
    });
    connectionError("");
    await refresh();
    return true;
  } catch {
    connectionError(
      "The local connection failed. Please try again.",
      "command",
    );
    scheduleRefresh(400);
    return false;
  } finally {
    if (type === "confirm") {
      setupPending = false;
      if (state) render(state);
    }
  }
}
function errorBlock(s) {
  return s.error
    ? `<div class="error" role="alert">${esc(s.error)} ${s.canRetry ? '<button data-action="retry" data-testid="retry">Retry</button>' : ""}</div>`
    : "";
}
function render(s) {
  const active = document.activeElement;
  const focus = active?.id;
  const start = active?.selectionStart,
    end = active?.selectionEnd;
  const oldLog = app.querySelector(".conversation");
  const atBottom =
    !oldLog ||
    oldLog.scrollHeight - oldLog.scrollTop - oldLog.clientHeight < 40;
  const oldScroll = oldLog?.scrollTop || 0;
  if (s.screen === "Launcher")
    app.innerHTML =
      '<h1>Welcome</h1><p>Chat with your own AI provider.</p><button data-action="open" data-testid="open">Open AI-front</button>';
  if (s.screen === "Providers")
    app.innerHTML = `<h1>Choose a provider</h1><p>Use your own provider account.</p>${s.providers.map((p) => `<button class="provider" data-action="select" data-id="${esc(p.id)}" data-testid="provider-${esc(p.id)}"><span class="icon" aria-hidden="true">${esc(marks[p.iconKey] || "●")}</span>${esc(p.name)}</button>`).join("")}<div class="actions"><button class="secondary" data-action="back">Back</button></div>`;
  if (s.screen === "Setup" && lastScreen !== "Setup")
    setupPath = s.candidatePath || "";
  if (s.screen === "Setup") {
    const p = s.candidate;
    app.innerHTML = `<h1>Set up ${esc(p?.name)}</h1><p>${esc(p?.instructions)}</p>${(p?.links || []).map((l) => `<p><a href="${esc(l.url)}" target="_blank" rel="noopener noreferrer">${esc(l.label)} ↗</a></p>`).join("")}<label>Executable path <span class="muted">(absolute path, if needed)</span><input id="path" data-testid="path" value="${esc(setupPath)}" autocomplete="off"></label>${errorBlock(s)}<div class="actions"><button class="secondary" data-action="back">Back</button><button data-action="confirm" data-testid="use-provider" ${setupPending ? "disabled" : ""}>${setupPending ? "Checking setup…" : "Use provider"}</button></div>`;
  }
  if (s.screen === "Settings")
    app.innerHTML = `<h1>Settings</h1><p>Current provider: ${esc(s.activeProvider?.name || "None")}</p><div class="actions"><button data-action="providers" data-testid="change-provider">Choose provider</button><button class="secondary" data-action="back">Back to chat</button></div>`;
  if (s.screen === "Chat" && lastScreen !== "Chat") draft = s.draft;
  if (s.screen === "Chat")
    app.innerHTML = `<div class="chat-head"><div><h1>Chat</h1><span class="muted">${esc(s.activeProvider?.name)}</span></div><button class="secondary" data-action="settings" data-testid="settings">Settings</button></div><div class="conversation" role="log" aria-live="polite" data-testid="conversation">${s.messages.map((m) => `<div class="message ${esc(m.role)}"><strong>${m.role === "user" ? "You" : "Assistant"}</strong><br>${esc(m.text)}</div>`).join("")}${s.isWaiting ? '<div class="waiting" role="status" data-testid="waiting">Thinking…</div>' : ""}</div>${errorBlock(s)}${s.error ? '<button class="secondary" data-action="settings">Check provider setup</button>' : ""}<label for="draft">Message</label><textarea id="draft" data-testid="draft" rows="3" placeholder="Ask a question">${esc(draft)}</textarea><div class="actions"><button data-action="send" data-testid="send" ${s.isWaiting ? "disabled" : ""}>Send</button>${s.isWaiting ? '<button class="secondary" data-action="stop" data-testid="stop">Stop</button>' : ""}<button class="secondary" data-action="close">Close</button></div><p class="muted">Enter to send · Shift+Enter for a new line</p>`;
  const log = app.querySelector(".conversation");
  if (log) log.scrollTop = atBottom ? log.scrollHeight : oldScroll;
  if (focus && document.getElementById(focus)) {
    const el = document.getElementById(focus);
    el.focus();
    if (typeof start === "number") el.setSelectionRange(start, end);
  } else if (s.screen !== lastScreen) {
    const target =
      s.screen === "Chat" ? $("#draft") : app.querySelector("button");
    target?.focus();
  }
  lastScreen = s.screen;
}
function refresh() {
  if (refreshPromise) return refreshPromise;
  clearTimeout(pollTimer);
  refreshPromise = (async () => {
    try {
      const s = await request("/api/state", {
        signal: AbortSignal.timeout(5000),
      });
      failures = 0;
      if (!$("#modeBadge").textContent) development().catch(() => {});
      if (connectionFailure === "poll") connectionError("");
      const key = JSON.stringify(s);
      if (key !== last) {
        state = s;
        last = key;
        render(s);
      }
    } catch {
      failures++;
      connectionError(
        "Cannot reach the local test harness. Reconnecting…",
        "poll",
      );
    } finally {
      refreshPromise = null;
      scheduleRefresh(
        failures ? Math.min(30000, 400 * 2 ** Math.min(failures, 7)) : 400,
      );
    }
  })();
  return refreshPromise;
}
app.addEventListener("input", (e) => {
  if (e.target.id === "path") setupPath = e.target.value;
  if (e.target.id === "draft") {
    draft = e.target.value;
    const text = draft;
    draftUpdates = draftUpdates
      .then(() =>
        request("/api/command", {
          method: "POST",
          body: JSON.stringify({ type: "draft", text }),
        }),
      )
      .catch(() => {
        connectionError(
          "The local connection failed. Your draft could not be saved.",
          "command",
        );
        scheduleRefresh(400);
      });
  }
});
app.addEventListener("keydown", (e) => {
  if (
    e.target.id === "draft" &&
    e.key === "Enter" &&
    !e.shiftKey &&
    !e.isComposing
  ) {
    e.preventDefault();
    if (!state.isWaiting) send();
  }
});
function send() {
  if (!draft.trim()) return;
  const text = draft;
  draft = "";
  draftUpdates.then(async () => {
    if (!(await command("send", { text }))) {
      draft = text;
      if (state) render(state);
    }
  });
}
app.addEventListener("click", (e) => {
  const b = e.target.closest("[data-action]");
  if (!b) return;
  const action = b.dataset.action;
  if (action === "send") send();
  else if (action === "select") {
    setupPath = "";
    command("select", { id: b.dataset.id });
  } else if (action === "confirm") command("confirm", { path: setupPath });
  else command(action);
});
async function development() {
  const d = await request("/api/development");
  $("#mode").value = d.mode;
  $("#scenario").value = d.scenario;
  $("#context").value = d.context;
  $("#guidance").value = d.guidance;
  $("#modeBadge").textContent =
    d.mode === "fixture"
      ? "OFFLINE FIXTURE · no real AI"
      : "INSTALLED CLIENTS · your account";
}
async function updateDev(reset = false) {
  try {
    await request("/api/development", {
      method: "PUT",
      body: JSON.stringify({
        mode: $("#mode").value,
        scenario: $("#scenario").value,
        context: $("#context").value,
        guidance: $("#guidance").value,
        reset,
      }),
    });
    $("#devStatus").textContent = reset
      ? "Session reset."
      : "Developer settings applied.";
    last = "";
    if (reset) {
      draft = "";
      setupPath = "";
    }
    await development();
    await refresh();
  } catch (e) {
    $("#devStatus").textContent = e.message;
  }
}
$("#apply").onclick = () => updateDev(false);
$("#reset").onclick = () => updateDev(true);
$("#mode").onchange = () => updateDev(true);
$("#scenario").onchange = () => updateDev(true);
document.addEventListener("visibilitychange", () => {
  if (!document.hidden) scheduleRefresh(0);
});
development()
  .catch(() =>
    connectionError(
      "Cannot reach the local test harness. Reconnecting…",
      "poll",
    ),
  )
  .finally(refresh);
