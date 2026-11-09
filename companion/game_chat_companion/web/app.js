"use strict";

const fragment = new URLSearchParams(location.hash.slice(1));
const sessionId = fragment.get("session");
const capability = fragment.get("token");
let selectedProvider = fragment.get("provider");
history.replaceState(null, "", "/");
fragment.delete("token");

const element = id => document.getElementById(id);
let activeJob = null;
let replyVersion = 0;
let partialText = "";
let snapshot = null;
let sending = false;
let refreshing = false;
let conversationSignature = "";
let stopped = false;

function showError(error) {
  element("error").textContent = error.message || "The request failed. Please retry.";
  element("error").hidden = false;
}

function notice(message = "") {
  element("notice").textContent = message;
}

async function api(action, data = {}) {
  const response = await fetch(`/v1/ui/${sessionId}/${action}`, {
    method: "POST",
    headers: { "Authorization": `Bearer ${capability}`, "Content-Type": "application/json" },
    credentials: "omit",
    cache: "no-store",
    body: JSON.stringify(data)
  });
  const result = await response.json();
  if (!response.ok) {
    const error = new Error(result.error?.message || "The companion could not complete the request.");
    error.code = result.error?.code;
    if (response.status === 401 && ["session_expired", "unauthorized"].includes(error.code)) {
      stopped = true;
      element("session").hidden = true;
    }
    throw error;
  }
  return result;
}

function option(value, label) {
  const result = document.createElement("option");
  result.value = value;
  result.textContent = label;
  return result;
}

function render() {
  const config = snapshot.configuration;
  const provider = snapshot.providers[selectedProvider];
  const integrated = provider?.mode === "integrated";
  const authenticated = integrated && provider.authenticated;
  element("game-name").textContent = config.displayName;
  const pending = snapshot.pendingContext || [];
  const selectedPairing = element("pairing").value;
  element("context-pairing").hidden = pending.length === 0;
  element("pairing").replaceChildren(...pending.map(item => option(item.pairingId, `${snapshot.providers[item.provider]?.label || item.provider} · ${item.code}`)));
  if (pending.some(item => item.pairingId === selectedPairing)) element("pairing").value = selectedPairing;
  else element("pairing-consent").checked = false;
  element("pairing-preview").textContent = JSON.stringify({game: config.displayName, guidance: config.guidance, state: config.state}, null, 2);
  element("provider").replaceChildren(...config.allowedProviders.map(id => option(id, snapshot.providers[id]?.label || id)));
  element("provider").value = selectedProvider;
  element("provider").disabled = false;
  element("guidance").textContent = config.guidance || "No additional developer guidance.";
  element("state").textContent = JSON.stringify(config.state, null, 2);
  element("context-version").textContent = `Game-provided snapshot, revision ${snapshot.revision}. This is reference data from the game.`;
  element("share-context").disabled = !authenticated || sending;
  element("login").hidden = !integrated || authenticated;
  element("logout").hidden = !authenticated;
  element("usage").hidden = !provider?.usageUrl || !integrated;
  if (provider?.usageUrl) element("usage").href = provider.usageUrl;
  element("login").textContent = `Continue with ${provider?.label || selectedProvider}`;
  element("remember-control").hidden = !integrated || !provider?.vaultAvailable;
  element("remember").checked = Boolean(provider?.rememberSession);
  element("remember").disabled = sending;
  element("authorize").textContent = `Complete sign-in with ${provider?.label || selectedProvider}`;
  element("model-controls").hidden = !authenticated;
  element("conversation").hidden = !authenticated;
  element("website").hidden = !provider?.site;
  element("website").textContent = `Open ${provider?.label || selectedProvider} website`;

  if (!integrated) {
    element("provider-status").textContent = provider?.site
      ? "Integrated access is unavailable. The official website opens separately; no messages or game context are transferred."
      : "This provider is not configured.";
    element("share-context").checked = false;
  } else {
    element("provider-status").textContent = authenticated
      ? `Connected to ${provider.label}. Choose a model from your account.`
      : `Sign in with ${provider.label} to continue.`;
  }
  if (provider?.error) element("provider-status").textContent += ` ${provider.error}`;
  if (provider?.vaultError) element("provider-status").textContent += ` ${provider.vaultError}`;

  const previousModel = element("model").value;
  element("model").replaceChildren(option("", "Choose a model"),
    ...(provider?.models || []).map(model => option(model.id, model.label || model.id)));
  if ((provider?.models || []).some(model => model.id === previousModel)) element("model").value = previousModel;
  element("model").disabled = sending;
  element("refresh-models").disabled = sending;
  element("send").disabled = sending || !element("model").value;
  element("message").disabled = sending;
  element("sending").hidden = !sending;
  element("stop").hidden = !sending;

  const messages = snapshot.histories[selectedProvider] || [];
  const signature = JSON.stringify([selectedProvider, messages, partialText]);
  if (signature !== conversationSignature) {
    conversationSignature = signature;
    const nodes = messages.map(message => {
      const article = document.createElement("article");
      article.className = "message";
      const label = document.createElement("strong");
      label.textContent = message.role === "user" ? "You" : snapshot.providers[selectedProvider]?.label || selectedProvider;
      const text = document.createTextNode(message.content);
      article.append(label, text);
      return article;
    });
    if (partialText && sending) {
      const article = document.createElement("article");
      article.className = "message";
      const label = document.createElement("strong");
      label.textContent = snapshot.providers[selectedProvider]?.label || selectedProvider;
      article.append(label, document.createTextNode(partialText));
      nodes.push(article);
    }
    if (!nodes.length) {
      const empty = document.createElement("p");
      empty.className = "muted";
      empty.textContent = "Ask a question to begin. Game context is shared only when you opt in above.";
      nodes.push(empty);
    }
    element("messages").replaceChildren(...nodes);
    element("messages").scrollTop = element("messages").scrollHeight;
  }
}

async function refresh() {
  if (refreshing || stopped) return;
  refreshing = true;
  try {
    const next = await api("status");
    if (snapshot && snapshot.revision !== next.revision) {
      element("share-context").checked = false;
      element("pairing-consent").checked = false;
      notice("Game context changed. Review the updated preview before enabling sharing again.");
    }
    if (!next.configuration.allowedProviders.includes(selectedProvider)) {
      if (sending) await stopReply();
      selectedProvider = next.configuration.allowedProviders[0];
      element("share-context").checked = false;
      notice("The game's allowed providers changed. Context sharing is off.");
    }
    if (next.providers[selectedProvider]?.authenticated) element("authorize").hidden = true;
    snapshot = next;
    element("session").hidden = false;
    render();
  } finally {
    refreshing = false;
  }
}

function action(id, callback) {
  element(id).addEventListener("click", async () => {
    element("error").hidden = true;
    element(id).disabled = true;
    try { await callback(); }
    catch (error) { showError(error); }
    finally { element(id).disabled = false; }
  });
}

element("provider").addEventListener("change", async () => {
  if (sending) await stopReply();
  selectedProvider = element("provider").value;
  element("share-context").checked = false;
  element("authorize").hidden = true;
  element("model").value = "";
  notice("Provider changed. Context sharing is off; conversations are separate.");
  render();
});

element("model").addEventListener("change", () => {
  element("send").disabled = sending || !element("model").value;
});

element("pairing").addEventListener("change", () => { element("pairing-consent").checked = false; });
action("approve-context", async () => {
  if (!element("pairing-consent").checked) throw new Error("Review the information and approve sharing first.");
  await api("approve-context", { pairingId: element("pairing").value, contextRevision: snapshot.revision });
  element("pairing-consent").checked = false;
  notice("Local context access approved for this request. It expires shortly.");
  await refresh();
});

action("website", async () => {
  await api("website", { provider: selectedProvider });
  notice("Official website opened. No messages or game context were transferred.");
});

action("login", async () => {
  const result = await api("login", { provider: selectedProvider });
  const url = new URL(result.url);
  if (url.protocol !== "https:") throw new Error("The provider returned an invalid sign-in address.");
  element("authorize").href = url.href;
  element("authorize").hidden = false;
  notice("Use the sign-in link to continue in a separate tab. This page will update when sign-in completes.");
});

action("logout", async () => {
  if (sending) await stopReply();
  const result = await api("logout", { provider: selectedProvider });
  element("share-context").checked = false;
  element("authorize").hidden = true;
  notice(result.message || "Signed out. All local companion conversations were cleared.");
  await refresh();
});

element("remember").addEventListener("change", async () => {
  try {
    await api("remember", { provider: selectedProvider, enabled: element("remember").checked });
    await refresh();
  } catch (error) {
    showError(error);
    await refresh();
  }
});

action("refresh-models", async () => {
  await api("models", { provider: selectedProvider });
  await refresh();
  notice("Available models refreshed from your account.");
});

action("clear", async () => {
  if (sending) await stopReply();
  await api("clear", { provider: selectedProvider });
  element("share-context").checked = false;
  await refresh();
  notice("Local conversation cleared. Context sharing is off.");
});

async function stopReply() {
  ++replyVersion;
  const job = activeJob;
  activeJob = null;
  partialText = "";
  if (job) await api("stop", { job });
  sending = false;
  if (snapshot) render();
}

action("stop", async () => {
  await stopReply();
  notice("Reply stopped. Partial text was discarded.");
});

element("message-form").addEventListener("submit", async event => {
  event.preventDefault();
  const message = element("message").value.trim();
  const model = element("model").value;
  if (!message || !model || sending) return;
  element("error").hidden = true;
  sending = true;
  const provider = selectedProvider;
  const version = ++replyVersion;
  const shareContext = element("share-context").checked;
  const contextRevision = snapshot.revision;
  render();
  try {
    const result = await api("start", { provider, message, model, shareContext, contextRevision });
    if (version !== replyVersion) {
      await api("stop", { job: result.job });
      return;
    }
    activeJob = result.job;
    while (activeJob === result.job) {
      const progress = await api("poll", { job: result.job });
      if (activeJob !== result.job) break;
      partialText = progress.text;
      render();
      if (progress.done) {
        if (progress.error) {
          const error = new Error(progress.error.message);
          error.code = progress.error.code;
          throw error;
        }
        element("message").value = "";
        notice("Reply received. It was not shared with the game.");
        break;
      }
      await new Promise(resolve => setTimeout(resolve, 250));
    }
  } catch (error) {
    if (error.code === "context_changed") element("share-context").checked = false;
    if (error.code !== "response_cancelled") showError(error);
  } finally {
    if (version === replyVersion) {
      activeJob = null;
      partialText = "";
      sending = false;
      try { await refresh(); } catch (error) { showError(error); }
      if (snapshot) render();
      element("message").focus();
    }
  }
});

if (!/^[A-Za-z0-9_-]{32}$/.test(sessionId || "") || !/^[A-Za-z0-9_-]{43}$/.test(capability || "")) {
  notice("Open Game Chat using the launcher in your game. Reloading this page clears its browser capability.");
} else {
  refresh().then(() => notice("Ready. Review game context before choosing to share it.")).catch(showError);
  setInterval(() => refresh().catch(showError), 5000);
  window.addEventListener("focus", () => refresh().catch(showError));
}
