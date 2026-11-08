"use strict";

const fragment = new URLSearchParams(location.hash.slice(1));
const sessionId = fragment.get("session");
const capability = fragment.get("token");
let selectedProvider = fragment.get("provider");
history.replaceState(null, "", "/");
fragment.delete("token");

const element = id => document.getElementById(id);
const providerNames = { chatgpt: "ChatGPT", claude: "Claude" };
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
  element("provider").replaceChildren(...config.allowedProviders.map(id => option(id, providerNames[id])));
  element("provider").value = selectedProvider;
  element("provider").disabled = sending;
  element("guidance").textContent = config.guidance || "No additional developer guidance.";
  element("state").textContent = JSON.stringify(config.state, null, 2);
  element("context-version").textContent = `Game-provided snapshot, revision ${snapshot.revision}. This is reference data from the game.`;
  element("share-context").disabled = !authenticated || sending;
  element("login").hidden = !integrated || authenticated;
  element("logout").hidden = !snapshot.providers.chatgpt?.authenticated;
  element("usage").hidden = selectedProvider !== "chatgpt" || !integrated;
  element("model-controls").hidden = !authenticated;
  element("conversation").hidden = !authenticated;
  element("website").textContent = `Open ${providerNames[selectedProvider]}'s official website`;

  if (!integrated) {
    element("provider-status").textContent = selectedProvider === "claude"
      ? "Claude personal-account integration is not available to this plugin. Continue on Claude's official website. No game context or messages are transferred."
      : "ChatGPT integration is disabled in this preview. Continue on the official website, or start the companion with the eligible-app preview option. No game context or messages are transferred to the website.";
    element("share-context").checked = false;
  } else {
    element("provider-status").textContent = authenticated
      ? "Connected to ChatGPT. Requests use your account's available quota. Choose a model returned by your account before sending."
      : "Sign in with your personal ChatGPT account. This integration is a preview for eligible open-source or local apps; commercial game eligibility is unverified.";
  }
  if (provider?.error) element("provider-status").textContent += ` ${provider.error}`;

  const previousModel = element("model").value;
  element("model").replaceChildren(option("", "Choose a model"),
    ...(provider?.models || []).map(model => option(model.id, model.label || model.id)));
  if ((provider?.models || []).some(model => model.id === previousModel)) element("model").value = previousModel;
  element("model").disabled = sending;
  element("refresh-models").disabled = sending;
  element("send").disabled = sending || !element("model").value;
  element("message").disabled = sending;
  element("sending").hidden = !sending;

  const messages = snapshot.histories[selectedProvider] || [];
  const signature = JSON.stringify([selectedProvider, messages]);
  if (signature !== conversationSignature) {
    conversationSignature = signature;
    const nodes = messages.map(message => {
      const article = document.createElement("article");
      article.className = "message";
      const label = document.createElement("strong");
      label.textContent = message.role === "user" ? "You" : providerNames[selectedProvider];
      const text = document.createTextNode(message.content);
      article.append(label, text);
      return article;
    });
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
      notice("Game context changed. Review the updated preview before enabling sharing again.");
    }
    if (!next.configuration.allowedProviders.includes(selectedProvider)) {
      selectedProvider = next.configuration.allowedProviders[0];
      element("share-context").checked = false;
      notice("The game's allowed providers changed. Context sharing is off.");
    }
    if (next.providers.chatgpt?.authenticated) element("authorize").hidden = true;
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

element("provider").addEventListener("change", () => {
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
  const result = await api("logout");
  element("share-context").checked = false;
  element("authorize").hidden = true;
  notice(result.message || "Signed out. All local companion conversations were cleared.");
  await refresh();
});

action("refresh-models", async () => {
  await api("models", { provider: selectedProvider });
  await refresh();
  notice("Available models refreshed from your account.");
});

action("clear", async () => {
  await api("clear", { provider: selectedProvider });
  element("share-context").checked = false;
  await refresh();
  notice("Local conversation cleared. Context sharing is off.");
});

element("message-form").addEventListener("submit", async event => {
  event.preventDefault();
  const message = element("message").value.trim();
  const model = element("model").value;
  if (!message || !model || sending) return;
  element("error").hidden = true;
  sending = true;
  const shareContext = element("share-context").checked;
  const contextRevision = snapshot.revision;
  render();
  try {
    await api("send", { provider: selectedProvider, message, model, shareContext, contextRevision });
    element("message").value = "";
    notice("Reply received. It was not shared with the game.");
  } catch (error) {
    if (error.code === "context_changed") element("share-context").checked = false;
    showError(error);
  } finally {
    sending = false;
    try { await refresh(); } catch (error) { showError(error); }
    if (snapshot) render();
    element("message").focus();
  }
});

if (!/^[A-Za-z0-9_-]{32}$/.test(sessionId || "") || !/^[A-Za-z0-9_-]{43}$/.test(capability || "")) {
  notice("Open Game Chat using the launcher in your game. Reloading this page clears its browser capability.");
} else {
  refresh().then(() => notice("Ready. Review game context before choosing to share it.")).catch(showError);
  setInterval(() => refresh().catch(showError), 5000);
  window.addEventListener("focus", () => refresh().catch(showError));
}
