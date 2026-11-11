const app = document.querySelector("#app");
const $ = (s) => document.querySelector(s);
const marks = {
  chatgpt: "◉",
  codex: "◇",
  antigravity: "▲",
  copilot: "✦",
  claude: "✳",
};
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
  draft = "",
  lastScreen = "",
  lastCandidate = "",
  mode = "fixture";
let setupPath = "",
  setupPending = false,
  sendPending = false,
  actionPending = "",
  composing = false;
let refreshPromise,
  pollTimer,
  failures = 0,
  connectionFailure = "",
  devPending = false,
  appliedDev;
let draftUpdates = Promise.resolve();
let commandVersion = 0;
let renderer =
  localStorage.getItem("aifront-dev-renderer") === "plain" ? "plain" : "rich";
const paths = new Map();
const commands = new Map();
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
    signal: AbortSignal.timeout(15000),
    ...options,
    headers: { "Content-Type": "application/json", "X-AIFront-Test": "1" },
  });
  if (!response.ok) {
    const error = new Error(
      "The test app rejected this action. Check your input and try again.",
    );
    error.rejected = true;
    throw error;
  }
  return response.json();
}
async function command(type, extra = {}) {
  if (actionPending && !["stop", "back", "close", "cancel-sign-in"].includes(type)) return false;
  const version = ++commandVersion;
  const setup = ["open", "confirm", "continue-account"].includes(type);
  actionPending = type;
  setupPending = ["confirm", "continue-account"].includes(type);
  if (state) render(state);
  try {
    await request("/api/command", {
      method: "POST",
      body: JSON.stringify({ type, ...extra }),
      signal: AbortSignal.timeout(setup ? 60000 : 15000),
    });
    if (version !== commandVersion) return true;
    connectionError("");
    if (type === "discover") {
      paths.delete(lastCandidate);
      lastCandidate = "";
    }
    await refresh();
    return true;
  } catch (error) {
    if (version !== commandVersion) return false;
    connectionError(
      error.rejected
        ? error.message
        : setup
          ? "The setup check has not finished. We’re checking its status; you can go back or try again."
          : "The local connection failed. Your input is kept here. Try the action again.",
      !error.rejected && setup ? "setup" : "command",
    );
    scheduleRefresh(400);
    return false;
  } finally {
    if (version === commandVersion) {
      actionPending = "";
      setupPending = false;
      if (state) render(state);
    }
  }
}
function safeRichHtml(html) {
  const document = new DOMParser().parseFromString(html, "text/html");
  const allowed = new Set([
    "P",
    "BR",
    "STRONG",
    "EM",
    "S",
    "CODE",
    "PRE",
    "BLOCKQUOTE",
    "UL",
    "OL",
    "LI",
    "H1",
    "H2",
    "H3",
    "H4",
    "H5",
    "H6",
    "HR",
    "A",
    "TABLE",
    "THEAD",
    "TBODY",
    "TR",
    "TH",
    "TD",
  ]);
  function clean(node) {
    if (node.nodeType === Node.TEXT_NODE)
      return document.createTextNode(node.textContent);
    if (node.nodeType !== Node.ELEMENT_NODE) return document.createTextNode("");
    const children = [...node.childNodes].map(clean);
    if (!allowed.has(node.tagName)) {
      const fragment = document.createDocumentFragment();
      fragment.append(...children);
      return fragment;
    }
    const element = document.createElement(node.tagName);
    if (node.tagName === "A") {
      try {
        const url = new URL(node.getAttribute("href"));
        if (["https:", "http:"].includes(url.protocol) && !url.username && !url.password) {
          element.href = url.href;
          element.rel = "noopener noreferrer";
        }
      } catch {}
    }
    if (
      node.tagName === "OL" &&
      /^\d{1,6}$/.test(node.getAttribute("start") || "")
    )
      element.setAttribute("start", node.getAttribute("start"));
    element.append(...children);
    return element;
  }
  const result = document.createElement("div");
  result.append(...[...document.body.childNodes].map(clean));
  return result.innerHTML;
}
function messageContent(message) {
  if (message.role === "assistant" && renderer === "rich" && message.html)
    return `<div class="rich-content">${safeRichHtml(message.html)}</div>`;
  return `<div class="plain-content">${esc(message.plainText ?? message.text)}</div>`;
}
function settingsScreen(s) {
  const provider = s.activeProvider;
  const account = provider?.setupKind === "Account";
  return `
    <div class="screen-head">
      <h1>Settings</h1>
      <button class="secondary" data-action="back">Back to chat</button>
    </div>
    ${errorBlock(s)}
    ${s.activeModelId ? `
      <section class="settings-section" aria-label="Model">
        <h2>Model</h2>
        <div class="setting-value">${esc(s.activeModelId)}</div>
        <button class="secondary" data-action="change-model">Change model</button>
        <p class="muted">Choosing a different model starts a new conversation and keeps your unsent question.</p>
      </section>` : ""}
    <section class="settings-section" aria-label="${account ? "Account" : "Client setup"}">
      <h2>${account ? "Account" : "Client setup"}</h2>
      <p>${account ? `Using ${esc(provider.name)} plan` : esc(provider?.name || "None")}${mode === "fixture" ? " · simulated" : ""}</p>
      ${account ? `
        ${s.activeAccountLabel ? `<p class="setting-value">${esc(s.activeAccountLabel)}</p>` : ""}
        <p>Your account’s plan permission and available credits apply.</p>
        ${mode === "fixture" ? '<p class="notice">Offline demo account. No real account is connected.</p>' : ""}
        ${provider.usageUrl ? `<p><a href="${esc(provider.usageUrl)}" rel="noopener noreferrer">Manage usage ↗</a></p>` : ""}
      ` : `<p>Your provider client manages sign-in.</p>`}
      <button class="secondary" data-action="configure-provider" data-testid="manage-provider">${account ? "Change account" : "Check provider setup"}</button>
    </section>
    <section class="settings-section" aria-label="Provider">
      <h2>Provider</h2>
      <p>${esc(provider?.name || "None")}</p>
      <button class="secondary" data-action="providers" data-testid="change-provider">Choose provider</button>
      <p class="muted">Browsing setup keeps your conversation. Confirming a different provider or connection starts a new conversation.</p>
    </section>
    ${account ? `<div class="disconnect-section"><button class="quiet" data-action="disconnect">Disconnect account</button></div>` : ""}`;
}
function chatScreen(s) {
  const conversation = s.messages.length
    ? s.messages.map((m) => `
        <div class="message ${esc(m.role)}">
          <strong class="message-role">${m.role === "user" ? "You" : "Assistant"}</strong>
          ${messageContent(m)}
        </div>`).join("")
    : '<div class="empty-chat"><h2>What would you like help with?</h2><p>The app’s context is included automatically with each message.</p></div>';
  return `
    <div class="chat-head">
      <div class="chat-heading">
        <h1>Chat</h1>
        <span class="muted">${esc(s.activeProvider?.name)}${mode === "fixture" ? " · simulated responses" : " · your account"}</span>
        ${s.activeModelId ? `
          <div class="model-control">
            <span class="current-model" title="${esc(s.activeModelId)}">${esc(s.activeModelId)}</span>
            <button class="quiet" data-action="change-model" data-testid="change-model" ${s.isWaiting ? "disabled" : ""}>Change model</button>
          </div>` : ""}
      </div>
      <button class="secondary" data-action="settings" data-testid="settings">Settings</button>
    </div>
    ${mode === "installed" && s.readiness === "UnknownAuth" ? '<p class="notice">Client found. Sign-in could not be verified automatically. If sending fails, sign in through the provider client and retry.</p>' : ""}
    <div id="conversation" class="conversation" role="log" aria-label="Conversation" aria-live="polite" aria-relevant="additions text" tabindex="0" data-testid="conversation">
      ${conversation}
      ${s.isWaiting ? '<div class="waiting" role="status" data-testid="waiting"><span class="pulse" aria-hidden="true"></span>Waiting for a response…</div>' : ""}
    </div>
    <div class="chat-recovery">${errorBlock(s)}</div>
    <label for="draft">Message</label>
    <textarea id="draft" data-testid="draft" rows="3" placeholder="Ask a question" aria-describedby="composer-help">${esc(draft)}</textarea>
    <div class="actions composer-actions">
      <button data-action="send" data-testid="send" ${s.isWaiting || sendPending || !draft.trim() ? "disabled" : ""}>${sendPending ? "Sending…" : "Send"}</button>
      ${s.isWaiting ? '<button class="secondary" data-action="stop" data-testid="stop">Stop</button>' : ""}
      <button class="secondary close" data-action="close">Close</button>
    </div>
    <p id="composer-help" class="muted">Enter to send · Shift+Enter for a new line${s.isWaiting ? " · You can draft your next message while waiting." : ""}</p>`;
}
function errorBlock(s) {
  const message =
    s.error ||
    (s.canRetry
      ? "The previous request did not complete. You can retry it."
      : "");
  return message
    ? `<div class="error" role="alert">${esc(message)}${s.canRetry ? `<div class="actions"><button class="secondary" data-action="retry" data-testid="retry" ${actionPending ? "disabled" : ""}>Retry response</button></div>` : ""}</div>`
    : "";
}
function commandBlock(command, id) {
  commands.set(id, command);
  return `<div class="command"><code tabindex="0">${esc(command)}</code><button class="secondary copy" data-copy="${esc(id)}" aria-label="Copy command">Copy</button></div>`;
}
function setupCommand(step, guide) {
  let path = setupPath.trim();
  if (
    path.length > 1 &&
    ["'", '"'].includes(path[0]) &&
    path.at(-1) === path[0]
  )
    path = path.slice(1, -1);
  const homeRelative = /^~[\\/]/.test(path);
  const absolute =
    path.startsWith("/") ||
    /^[a-z]:[\\/]/i.test(path) ||
    path.startsWith("\\\\");
  if (
    mode !== "installed" ||
    (!absolute && !homeRelative) ||
    !Array.isArray(step.executableArguments) ||
    (state &&
      matchesCandidatePath(state) &&
      ["Expected", "Unavailable"].includes(state.candidatePathStatus))
  )
    return step.command;
  const windows = guide.platform === "Windows PowerShell";
  const quote = (value) =>
    "'" + value.replaceAll("'", windows ? "''" : "'\\''") + "'";
  const executable = homeRelative
    ? windows
      ? `($HOME + ${quote(path.slice(1))})`
      : `"$HOME"${quote(path.slice(1))}`
    : quote(path);
  return [
    (windows ? "& " : "") + executable,
    ...step.executableArguments.map(quote),
  ].join(" ");
}
function findPathStep(guide) {
  if (!guide.findPathCommand) return "";
  return `<li data-testid="find-path-step">
    <h2>Find the client’s location (optional)</h2>
    <p>${esc(guide.pathHelp)}</p>
    ${commandBlock(guide.findPathCommand, "find-path")}
  </li>`;
}
function terminalHelp(guide) {
  const paste =
    guide.platform === "Windows PowerShell"
      ? "Ctrl + V"
      : guide.platform === "macOS Terminal"
        ? "Command + V"
        : "Ctrl + Shift + V";
  return `<div class="terminal-help">
    <h2>First, open ${esc(guide.platform)}</h2>
    <p>${esc(guide.terminalHelp || `Open ${guide.platform}.`)}</p>
    <p>For each command: choose Copy, click in the terminal window, paste with ${paste}, then press Enter. Wait for it to finish before moving to the next step.</p>
  </div>`;
}
function setupGuide(p) {
  const guide = p?.setup;
  const steps = guide?.steps || [];
  const instructions = steps
    .map((step, i) => {
      const command = setupCommand(step, guide);
      return `${i === steps.length - 1 ? findPathStep(guide) : ""}
      <li>
        <h2>${esc(step.title)}</h2>
        <p>${esc(step.text)}</p>
        ${command ? commandBlock(command, `step-${i}`) : ""}
        ${step.afterCommand ? `<p>${esc(step.afterCommand)}</p>` : ""}
      </li>`;
    })
    .join("");
  const links = (p?.links || [])
    .map(
      (link) =>
        `<li><a href="${esc(link.url)}" rel="noopener noreferrer">${esc(link.label)} ↗</a></li>`,
    )
    .join("");
  return `<p>${esc(p?.instructions)}</p>
    ${guide ? terminalHelp(guide) : ""}
    ${instructions ? `<ol class="setup-steps" data-testid="setup-steps">${instructions}</ol>` : ""}
    ${links ? `<details class="official-links"><summary>More help from the provider</summary><ul>${links}</ul></details>` : ""}`;
}
function candidateDisplayPath(s) {
  return s.candidatePathDisplay ?? s.candidatePath ?? "";
}
function matchesCandidatePath(s) {
  return [s.candidatePath, candidateDisplayPath(s)].includes(setupPath);
}
function pathStatus(s) {
  const edited = !matchesCandidatePath(s);
  const status = edited ? "Explicit" : s.candidatePathStatus;
  const sources = {
    PATH: "AI-front found this among the programs your terminal can open.",
    "Standard installation location":
      "AI-front found this in a usual installation folder.",
    "Expected installation location":
      "This is a usual installation folder, but AI-front has not found the client here.",
    "Host-provided location":
      "The test app found this client on your computer.",
    "Saved path": "This is the location you previously saved.",
  };
  return {
    label: !setupPath
      ? "Will detect when you continue"
      : {
          Found: "Found on this computer",
          Saved: "Saved client location",
          Expected: "Suggested location — not found yet",
          Explicit: "Custom location — not checked yet",
          Unavailable: "Client not found",
        }[status] || "Client location",
    source: edited
      ? "Your location will be checked when you continue."
      : sources[s.candidatePathSource] ||
        s.candidatePathSource ||
        "AI-front will look for the installed client when you continue.",
  };
}
function pathHelp(s) {
  const status = pathStatus(s);
  return `<div class="path-heading">
      <h2>Client location</h2>
      <span class="path-status" data-testid="path-status">${esc(status.label)}</span>
    </div>
    <p id="path-source" class="muted">${esc(status.source)}</p>
    <label for="path">Client file location</label>
    <input id="path" data-testid="path" value="${esc(setupPath)}" autocomplete="off" spellcheck="false" aria-describedby="path-help" placeholder="Automatic, or paste the client file location">
    <p id="path-help" class="muted">Keep this if it is correct, or paste the whole file location from the optional step. ~ means your own home folder. Leave this blank to let AI-front find the client.</p>
    <details class="path-discovery">
      <summary>How was this filled in?</summary>
      <p>AI-front uses your saved location first. Otherwise it looks among the programs your terminal can open, then in usual installation folders. This test app can also supply a detected client. A suggested location is a starting point; it does not mean a client was found.</p>
    </details>
    <div class="actions">
      <button class="secondary" data-action="discover" data-testid="find-installation" ${setupPending || s.isCheckingSetup ? "disabled" : ""}>Find installation again</button>
    </div>`;
}
let modelPicker = { provider: "", query: "", selected: "" };
function prepareModelPicker(s) {
  const provider = `${mode}:${s.candidate?.id || s.activeProvider?.id || ""}`;
  if (provider !== modelPicker.provider)
    modelPicker = { provider, query: "", selected: s.candidate?.id === s.activeProvider?.id ? s.activeModelId || "" : "" };
}
function modelDescription(value) {
  const description = String(value || "").slice(0, 2000);
  if (!description) return "";
  if (description.length <= 240)
    return `<div><dt>Description</dt><dd>${esc(description)}</dd></div>`;
  return `<div><dt>Description</dt><dd><p>${esc(description.slice(0, 200))}…</p><details class="model-description"><summary>Read full description</summary><p>${esc(description)}</p></details></dd></div>`;
}
function modelDetails(model) {
  if (!model) return "";
  const detail = (label, value, limit) => value
    ? `<div><dt>${label}</dt><dd>${esc(String(value).slice(0, limit))}</dd></div>` : "";
  const id = model.displayName === model.id ? "" : detail("Model ID", model.id, 512);
  return `<section class="model-details" aria-label="Selected model details" data-testid="model-details"><h2>Selected model</h2><p>${esc(model.displayName)}</p><dl>${id}${detail("Publisher", model.publisher, 160)}${modelDescription(model.description)}${detail("Price", model.priceDescription, 1000)}</dl>${model.priceDescription ? "" : '<p class="muted">Price unavailable. Check with your provider before sending.</p>'}</section>`;
}
function modelResults(s) {
  if (s.isCheckingSetup) return '<p role="status">Loading models…</p>';
  const models = s.models || [];
  const query = models.length > 5 ? modelPicker.query.trim().toLocaleLowerCase() : "";
  const filtered = models.filter(model => [model.displayName, model.id, model.publisher]
    .some(value => String(value || "").toLocaleLowerCase().includes(query)));
  const selected = models.find(model => model.id === modelPicker.selected);
  const visibleSelection = filtered.some(model => model.id === modelPicker.selected);
  const options = filtered.map(model => `<option value="${esc(model.id)}" ${model.id === modelPicker.selected ? "selected" : ""}>${esc(model.displayName)}${model.displayName !== model.id ? ` (${esc(model.id)})` : ""}</option>`).join("");
  return `<p id="model-count" class="muted" role="status">${filtered.length} of ${models.length} models${!models.length ? ". No models to show." : query && !filtered.length ? ". No matching models. Try another name or ID, or clear search." : "."}</p><label for="model">Model</label><select id="model" data-testid="model" aria-describedby="model-count" ${!filtered.length || s.isCheckingSetup ? "disabled" : ""}><option value="" ${!visibleSelection ? "selected" : ""}>Choose a model</option>${options}</select>${selected && !visibleSelection ? '<p class="notice model-selection-notice">Your selected model is outside these results. Clear search to find it in the list, or choose another model.</p>' : ""}${modelPicker.selected && !selected ? '<p class="notice model-selection-notice">The previously selected model is no longer available. Choose another model.</p>' : ""}${modelDetails(selected)}<div class="actions"><button data-action="choose-model" ${!selected || s.isCheckingSetup ? "disabled" : ""}>Open chat</button></div>`;
}
function updateModelResults() {
  const results = $("#model-results");
  if (results) results.innerHTML = modelResults(state);
  const clear = app.querySelector('[data-action="clear-model-search"]');
  if (clear) clear.disabled = !modelPicker.query;
}
function modelSetup(s, provider) {
  prepareModelPicker(s);
  const search = (s.models || []).length > 5
    ? `<label for="model-search">Search models</label><div class="model-search"><input id="model-search" data-testid="model-search" type="text" role="searchbox" enterkeyhint="search" value="${esc(modelPicker.query)}" placeholder="Name, model ID or publisher" autocomplete="off" spellcheck="false" aria-controls="model-results"><button class="secondary" data-action="clear-model-search" ${!modelPicker.query ? "disabled" : ""}>Clear search</button></div>` : "";
  return `<h1>Choose a ${esc(provider.name)} model</h1><p>Your saved connection is ready. Select a model before opening chat. Loading this list does not verify model access or pricing.</p>${s.activeModelId ? '<p class="notice">Choosing a different model starts a new conversation. Your unsent question will be kept for you to send. Back or choosing the current model keeps this conversation.</p>' : ""}${errorBlock(s)}${search}<div id="model-results">${modelResults(s)}</div><div class="actions"><button class="secondary" data-action="retry-models" ${s.isCheckingSetup ? "disabled" : ""}>Reload models</button><button class="secondary" data-action="back">Back</button></div>`;
}
let manualSignIn = null;
function accountSetup(s) {
  const provider = s.candidate;
  if (s.isChoosingModel) return modelSetup(s, provider);
  const notice =
    mode === "fixture"
      ? "Offline sign-in demonstration. No account or provider request is used."
      : `Your eligible ${provider.name} account and plan apply. Review the requested access before continuing.`;
  const savedAccounts = s.accounts || [];
  const accountCards = savedAccounts
    .map((account) => {
      const name = `Continue with ${provider.name} as ${account.label}`;

      const resume = account.connected
        ? `<button data-action="continue-account" data-id="${esc(account.id)}" aria-label="Open chat as ${esc(account.label)}">Open chat</button>`
        : `<button data-action="sign-in" data-id="${esc(account.id)}" aria-label="${esc(name)}">Continue with ${esc(provider.name)}</button>`;
      const reconnect = account.connected
        ? `<button class="secondary reconnect" data-action="sign-in" data-id="${esc(account.id)}" aria-label="Reconnect ${esc(account.label)}">Reconnect</button>`
        : "";
      return `<div class="saved-account"><p>${esc(account.label)}${account.connected ? "" : " · sign in again"}</p><div class="account-actions">${resume}${reconnect}</div></div>`;
    })
    .join("");
  const label = savedAccounts.length
    ? "Use another account"
    : `Continue with ${provider.name}`;
  const action = s.isCheckingSetup
    ? `<p role="status">${actionPending === "continue-account" ? "Checking saved connection…" : "Finish signing in in the browser. This page will continue automatically."}</p>
       ${manualSignIn ? `<p role="alert">${esc(manualSignIn.error)}</p><label for="manual-sign-in">Local sign-in link</label><input id="manual-sign-in" readonly value="${esc(manualSignIn.manualUrl)}"><p><a href="${esc(manualSignIn.manualUrl)}">Try opening sign-in in your browser ↗</a></p>` : ""}
       <button data-action="cancel-sign-in">${actionPending === "continue-account" ? "Cancel" : "Cancel sign-in"}</button>`
    : `${accountCards ? `<div class="account-list">${accountCards}</div>` : ""}
       <div class="account-add"><button class="${savedAccounts.length ? "secondary" : ""}" data-action="sign-in" data-testid="account-sign-in">${label}</button></div>`;
  const guidance = savedAccounts.some((account) => account.connected)
    ? `<li>Open chat with a connected account.</li>
       <li>Reconnect an expired sign-in, or use another account, in your default browser. Return here after approval.</li>`
    : `<li>Continue to ${esc(provider.name)} in your default browser to sign in and review plan permission.</li>
       <li>Return here after approval. AI-front will continue automatically.</li>`;
  return `<h1>Connect ${esc(provider.name)}</h1>
    <p>${esc(provider.instructions)}</p>
    <p class="notice">${notice}</p>
    <ol class="account-steps">
      ${guidance}
    </ol>
    ${errorBlock(s)}
    ${action}
    ${provider.usageUrl ? `<p><a href="${esc(provider.usageUrl)}" rel="noopener noreferrer">Manage usage ↗</a></p>` : ""}
    <div class="actions"><button class="secondary" data-action="back">Back</button></div>`;
}
function render(s) {
  if (composing) return;
  if (s.candidate || s.activeProvider) prepareModelPicker(s);
  const active = document.activeElement;
  const focus = app.contains(active)
    ? active?.id ||
      (active?.dataset.action && `[data-action="${active.dataset.action}"]`)
    : "";
  const start = active?.selectionStart,
    end = active?.selectionEnd;
  const expanded = [...app.querySelectorAll("details[open]")].map(
    (el) => el.className,
  );
  const oldLog = app.querySelector(".conversation");
  const atBottom =
    !oldLog ||
    oldLog.scrollHeight - oldLog.scrollTop - oldLog.clientHeight < 48;
  const oldScroll = oldLog?.scrollTop || 0;
  const screenChanged = s.screen !== lastScreen;
  commands.clear();
  app.setAttribute(
    "aria-busy",
    String(setupPending || s.isCheckingSetup || actionPending === "open"),
  );
  if (s.screen === "Launcher")
    app.innerHTML = `<div class="welcome"><span class="eyebrow">Your account. Your assistant.</span><h1>AI, inside your app</h1><p>Choose a provider, connect your personal account, and start a conversation with the app's context already included.</p>${mode === "fixture" ? '<div class="notice">You are in an offline demo. Responses are simulated; no installation, login or AI request is needed.</div>' : "<p>Your provider’s account and subscription apply. Sign-in uses the provider’s approved flow.</p>"}<button data-action="open" data-testid="open" ${actionPending === "open" || s.isCheckingSetup ? "disabled" : ""}>${actionPending === "open" || s.isCheckingSetup ? "Checking saved setup…" : "Open AI-front"}</button></div>`;
  if (s.screen === "Providers")
    app.innerHTML = `<h1>Choose a provider</h1><p>${mode === "fixture" ? "Try any provider with simulated responses. Nothing will be installed." : "Use a provider you have an eligible account for. Next, we’ll help you connect your account."}</p>${errorBlock(s)}<div class="provider-grid">${s.providers.map((p) => `<button class="provider" data-action="select" data-id="${esc(p.id)}" data-testid="provider-${esc(p.id)}"><span class="icon" aria-hidden="true">${esc(marks[p.iconKey] || "●")}</span><span>${esc(p.name)}<small>${p.id === s.activeProvider?.id ? "Current provider" : mode === "fixture" ? "Try offline demo" : "View setup instructions"}</small></span><span class="arrow" aria-hidden="true">→</span></button>`).join("")}</div><div class="actions"><button class="secondary" data-action="back">Back</button></div>`;
  if (s.screen === "Setup") {
    const p = s.candidate;
    if (p?.setupKind === "Account") {
      app.innerHTML = accountSetup(s);
    } else {
      const key = `${mode}:${p?.id}`;
      if (screenChanged || lastCandidate !== key) {
        setupPath = paths.has(key) ? paths.get(key) : candidateDisplayPath(s);
        lastCandidate = key;
      }
      const checking = setupPending || s.isCheckingSetup;
      const found = ["Found", "Saved", "Explicit"].includes(
        s.candidatePathStatus,
      );
      const needsInstructions = Boolean(s.error) || !found;
      const action = `<div class="actions"><button class="secondary" data-action="back">Back</button><button data-action="confirm" data-testid="use-provider" ${checking ? "disabled" : ""}>${checking ? "Checking setup…" : mode === "fixture" ? "Start offline demo" : "Check and continue"}</button></div>`;
      const contextNote = `<p class="muted">${mode === "fixture" ? "No provider request will be made." : "Checks the client without sending an AI message. Sign-in stays with the provider client."}${s.activeProvider && s.activeProvider.id !== p?.id ? " Switching provider starts a new conversation after confirmation." : ""}</p>`;
      const guide = setupGuide(p);
      const instructions = `<details class="installation-guide" data-testid="installation-guide" ${needsInstructions ? "open" : ""}><summary>Install or sign in to ${esc(p?.name)}</summary>${guide}</details>`;
      const connection = `<div class="setup-connection">${pathHelp(s)}${contextNote}${action}</div>`;
      app.innerHTML = `<h1>${mode === "fixture" ? "Try" : "Set up"} ${esc(p?.name)}</h1>${mode === "fixture" ? '<div class="notice">Offline demo: skip installation and sign-in. This only tests the frontend with simulated responses.</div>' + errorBlock(s) + contextNote + action + '<details class="real-setup"><summary>Preview real-client setup instructions</summary>' + guide + "</details>" : errorBlock(s) + (needsInstructions ? instructions + connection : connection + instructions)}<p id="copyStatus" role="status"></p>`;
      if (mode === "installed" && needsInstructions)
        app.querySelector(".installation-guide").dataset.required = "true";
    }
  }
  if (s.screen === "Settings") app.innerHTML = settingsScreen(s);
  if (s.screen === "Chat" && screenChanged) draft = s.draft;
  if (s.screen === "Chat") app.innerHTML = chatScreen(s);
  if (actionPending)
    for (const button of app.querySelectorAll("button[data-action]"))
      if (!["stop", "back", "close", "cancel-sign-in"].includes(button.dataset.action)) button.disabled = true;
  if (!screenChanged)
    for (const el of app.querySelectorAll("details"))
      el.open =
        el.dataset.required === "true" || expanded.includes(el.className);
  const log = app.querySelector(".conversation");
  if (log) log.scrollTop = atBottom ? log.scrollHeight : oldScroll;
  if (focus) {
    const el = focus.startsWith("[")
      ? app.querySelector(focus)
      : document.getElementById(focus);
    if (el && !el.disabled) {
      el.focus({ preventScroll: true });
      if (typeof start === "number" && el.setSelectionRange)
        el.setSelectionRange(start, end);
    } else if (s.screen === "Chat" && !s.isWaiting)
      $("#draft")?.focus({ preventScroll: true });
  } else if (
    screenChanged &&
    (app.contains(active) || active === document.body)
  ) {
    const target = s.screen === "Chat" ? $("#draft") : app.querySelector("h1");
    target?.setAttribute("tabindex", "-1");
    target?.focus({ preventScroll: true });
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
      if (s.screen === "Chat" && ["open", "confirm"].includes(actionPending)) {
        commandVersion++;
        actionPending = "";
        setupPending = false;
      }
      if (!appliedDev) await development();
      if (
        connectionFailure === "poll" ||
        (connectionFailure === "setup" && !s.isCheckingSetup)
      )
        connectionError("");
      const key = JSON.stringify(s);
      if (key !== last || actionPending === "discover") {
        state = s;
        last = key;
        render(s);
      }
    } catch {
      failures++;
      connectionError(
        "Cannot reach the local test app. Reconnecting… Your unsent input is kept in this tab.",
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
function saveDraft() {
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
        "The local connection failed. Your draft is kept in this tab; reconnect before leaving.",
        "command",
      );
      scheduleRefresh(400);
    });
}
app.addEventListener("input", (e) => {
  if (e.target.id === "model-search") {
    modelPicker.query = e.target.value;
    if (!composing) updateModelResults();
  }
  if (e.target.id === "path") {
    setupPath = e.target.value;
    paths.set(lastCandidate, setupPath);
    const status = pathStatus(state);
    app.querySelector('[data-testid="path-status"]').textContent = status.label;
    $("#path-source").textContent = status.source;
    for (const button of app.querySelectorAll('[data-copy^="step-"]')) {
      const index = Number(button.dataset.copy.slice(5));
      const command = setupCommand(
        state.candidate.setup.steps[index],
        state.candidate.setup,
      );
      commands.set(button.dataset.copy, command);
      button.previousElementSibling.textContent = command;
      button.textContent = "Copy";
    }
  }
  if (e.target.id === "draft") {
    draft = e.target.value;
    if (connectionFailure === "command") connectionError("");
    const button = app.querySelector('[data-action="send"]');
    if (button)
      button.disabled = state.isWaiting || sendPending || !draft.trim();
    if (!composing) saveDraft();
  }
});
app.addEventListener("compositionstart", () => {
  composing = true;
});
app.addEventListener("compositionend", (e) => {
  composing = false;
  if (e.target.id === "draft") {
    draft = e.target.value;
    saveDraft();
  }
  if (state) render(state);
});
app.addEventListener("keydown", (e) => {
  if (
    e.target.id === "draft" &&
    e.key === "Enter" &&
    !e.shiftKey &&
    !e.isComposing &&
    !composing &&
    e.keyCode !== 229
  ) {
    e.preventDefault();
    if (!state.isWaiting) send();
  }
  if (
    e.target.id === "path" &&
    e.key === "Enter" &&
    !e.isComposing &&
    !composing
  ) {
    e.preventDefault();
    if (!setupPending) command("confirm", { path: setupPath });
  }
});
async function send() {
  if (!draft.trim() || sendPending || state.isWaiting || actionPending) return;
  const text = draft;
  if (new TextEncoder().encode(text).length > 16384) {
    connectionError(
      "This message is too long. Shorten it to 16 KB or less; your draft is kept.",
      "command",
    );
    return;
  }
  sendPending = true;
  await draftUpdates;
  draft = "";
  if (!(await command("send", { text }))) draft = text;
  sendPending = false;
  if (state) render(state);
  $("#draft")?.focus({ preventScroll: true });
}
app.addEventListener("click", async (e) => {
  const copy = e.target.closest("[data-copy]");
  if (copy) {
    try {
      await navigator.clipboard.writeText(commands.get(copy.dataset.copy));
      $("#copyStatus").textContent = "Command copied. Run it in your terminal.";
      copy.textContent = "Copied";
    } catch {
      $("#copyStatus").textContent =
        "Select the command text and copy it with your keyboard.";
      copy.previousElementSibling.focus();
    }
    return;
  }
  const b = e.target.closest("[data-action]");
  if (!b || b.disabled) return;
  const action = b.dataset.action;
  if (action === "sign-in") {
    manualSignIn = null;
    b.disabled = true;
    try {
      const response = await fetch("/api/account/start", {
        method: "POST",
        headers: { "Content-Type": "application/json", "X-AIFront-Test": "1" },
        body: JSON.stringify({
          provider: state.candidate.id,
          account: b.dataset.id || null,
        }),
        signal: AbortSignal.timeout(15000),
      });
      const result = await response.json();
      if (!response.ok)
        throw new Error(result.error || "Sign-in could not start. Try again.");
      if (result.manualUrl) manualSignIn = result;
      await refresh();
      if (state) render(state);
    } catch (error) {
      connectionError(error.message, "command");
      if (state) render(state);
    }
    return;
  }
  if (action === "cancel-sign-in") manualSignIn = null;
  if (action === "clear-model-search") {
    modelPicker.query = "";
    $("#model-search").value = "";
    updateModelResults();
    $("#model-search").focus();
    return;
  }
  if (action === "send") send();
  else if (action === "select") command("select", { id: b.dataset.id });
  else if (action === "choose-model")
    command(action, { id: modelPicker.selected });
  else if (action === "continue-account") command(action, { id: b.dataset.id });
  else if (action === "confirm") command("confirm", { path: setupPath });
  else {
    await draftUpdates;
    command(action);
  }
});
function showMode() {
  $("#modeBadge").textContent =
    mode === "fixture"
      ? "OFFLINE DEMO · no real AI"
      : "YOUR ACCOUNTS · personal providers";
  $("#modeHelp").textContent =
    (mode === "fixture"
      ? "Simulated responses. No installation, sign-in or live AI requests."
      : "Uses your eligible provider account or installed official client. Choose a provider below for setup.") +
    " Changing mode restarts the conversation.";
  $("#scenario").disabled = mode !== "fixture";
}
async function development() {
  const d = await request("/api/development");
  appliedDev = d;
  mode = d.mode;
  $("#mode").value = d.mode;
  $("#scenario").value = d.scenario;
  $("#context").value = d.context;
  $("#guidance").value = d.guidance;
  showMode();
}
async function updateDev(reset = false) {
  if (devPending) return;
  devPending = true;
  const previousMode = mode;
  const contextValue =
    reset && appliedDev ? appliedDev.context : $("#context").value;
  const guidanceValue =
    reset && appliedDev ? appliedDev.guidance : $("#guidance").value;
  const unsavedContext = $("#context").value;
  const unsavedGuidance = $("#guidance").value;
  for (const id of ["mode", "scenario", "apply", "reset"])
    $("#" + id).disabled = true;
  try {
    await draftUpdates;
    await request("/api/development", {
      method: "PUT",
      body: JSON.stringify({
        mode: $("#mode").value,
        scenario: $("#scenario").value,
        context: contextValue,
        guidance: guidanceValue,
        reset,
      }),
    });
    $("#devStatus").textContent = reset
      ? "Session restarted."
      : "Context and guidance saved for the next message.";
    last = "";
    if (reset) {
      commandVersion++;
      actionPending = "";
      setupPending = false;
      draft = "";
      setupPath = "";
      lastScreen = "";
      lastCandidate = "";
    }
    await development();
    if (reset) {
      $("#context").value = unsavedContext;
      $("#guidance").value = unsavedGuidance;
    }
    if (
      reset &&
      (unsavedContext !== contextValue || unsavedGuidance !== guidanceValue)
    )
      $("#devStatus").textContent +=
        " Your context edits are still unsaved; use Apply context when ready.";
    await refresh();
  } catch (e) {
    mode = previousMode;
    $("#mode").value = mode;
    showMode();
    $("#devStatus").textContent = e.message;
  } finally {
    devPending = false;
    for (const id of ["mode", "apply", "reset"]) $("#" + id).disabled = false;
    $("#scenario").disabled = mode !== "fixture";
  }
}
for (const id of ["context", "guidance"])
  $("#" + id).oninput = () => {
    $("#devStatus").textContent =
      "Unsaved context changes. Apply context to use them with the next message.";
  };
$("#renderer").value = renderer;
$("#renderer").onchange = () => {
  renderer = $("#renderer").value;
  localStorage.setItem("aifront-dev-renderer", renderer);
  if (state) render(state);
};
$("#apply").onclick = () => updateDev(false);
$("#reset").onclick = () => updateDev(true);
$("#mode").onchange = () => updateDev(true);
$("#scenario").onchange = () => updateDev(true);
document.addEventListener("visibilitychange", () => {
  if (!document.hidden) scheduleRefresh(0);
});
development()
  .catch(() =>
    connectionError("Cannot reach the local test app. Reconnecting…", "poll"),
  )
  .finally(async () => {
    await refresh();
    if (
      new URLSearchParams(location.search).get("provider") === "poe" &&
      state?.screen === "Launcher" &&
      mode === "installed"
    )
      await command("open");
  });

app.addEventListener("change", (e) => {
  if (e.target.id === "model") {
    modelPicker.selected = e.target.value;
    const results = $("#model-results");
    results.querySelector(".model-details")?.remove();
    results.querySelector(".model-selection-notice")?.remove();
    const selected = (state.models || []).find(model => model.id === modelPicker.selected);
    results.querySelector(".actions").insertAdjacentHTML("beforebegin", modelDetails(selected));
    results.querySelector('[data-action="choose-model"]').disabled = !selected || !!actionPending;
  }
});

async function openExternalLink(event) {
  const link = event.target.closest("a[href]");
  if (!link || (event.type === "auxclick" && event.button !== 1)) return;
  event.preventDefault();
  if (!event.isTrusted) return;
  try {
    const address = new URL(link.getAttribute("href"), location.href);
    if (!["http:", "https:"].includes(address.protocol) || address.username || address.password)
      throw new Error("Only HTTP and HTTPS links without embedded credentials can open.");
    const response = await fetch("/api/browser/open", {
      method: "POST",
      headers: { "Content-Type": "application/json", "X-AIFront-Test": "1" },
      body: JSON.stringify({ url: address.href }),
      signal: AbortSignal.timeout(15000),
    });
    const result = await response.json();
    if (!response.ok) throw new Error(result.error);
    connectionError("");
    if (result.simulated) {
      const status = $("#connectionStatus");
      status.textContent = "Offline demo: browser opening simulated. No external page was opened.";
      status.hidden = false;
      status.className = "notice";
    }
  } catch (error) {
    connectionError(error.message || "The browser could not open. Copy the link address into your browser.", "browser");
  }
}
document.addEventListener("click", openExternalLink);
document.addEventListener("auxclick", openExternalLink);
