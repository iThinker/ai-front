const status = document.querySelector('#status');
const saved = document.querySelector('#saved');
const connect = document.querySelector('#connect');
const cancel = document.querySelector('#cancel');
const forget = document.querySelector('#forget');
let token;
let busy = false;
let actionError;
let authorizationWindow;
let revision = 0;

async function request(path, options = {}) {
  const response = await fetch(path, { ...options, signal: AbortSignal.timeout(5000) });
  if (!response.ok) throw new Error('Local request failed');
  return response;
}

function disableActions() {
  connect.disabled = true;
  cancel.disabled = true;
  forget.disabled = true;
}

async function refresh() {
  if (busy) return;
  const currentRevision = ++revision;
  try {
    const state = await (await request('/api/status')).json();
    if (busy || currentRevision !== revision) return;
    token = state.token;
    const waiting = ['waiting', 'exchanging'].includes(state.status.phase);
    status.textContent = actionError || state.storageError || (!state.configured
      ? 'Set AIFRONT_POE_CLIENT_ID and restart this probe to connect.' : state.status.message);
    saved.textContent = state.saved
      ? `A protected credential is saved.${state.expires ? ' Expires ' + new Date(state.expires).toLocaleString() + '.' : ' Poe reported no expiration.'}`
      : 'No valid saved credential.';
    connect.disabled = waiting || !state.configured || !!state.storageError;
    connect.textContent = state.saved ? 'Connect again with Poe' : 'Connect with Poe';
    cancel.hidden = !waiting;
    cancel.disabled = false;
    forget.hidden = !state.hasCredential;
    forget.disabled = false;
  } catch {
    if (busy || currentRevision !== revision) return;
    token = undefined;
    disableActions();
    cancel.hidden = true;
    saved.textContent = 'Saved credential status is unavailable. Stored credentials have not been cleared.';
    status.textContent = 'Local probe is offline. Cancellation cannot be confirmed. Restart the probe; this page will reconnect automatically.';
  }
}

async function action(name) {
  if (busy || !token) return;
  const handoff = name === 'connect' ? window.open('about:blank', '_blank') : null;
  if (name === 'connect' && !handoff) {
    actionError = 'Allow a new tab for the Poe sign-in, then try again.';
    status.textContent = actionError;
    return;
  }
  busy = true;
  revision++;
  actionError = undefined;
  disableActions();
  status.textContent = name === 'cancel' ? 'Cancelling connection…'
    : name === 'forget' ? 'Removing the local credential…' : 'Opening Poe sign-in…';
  try {
    const response = await request('/api/' + name, {
      method: 'POST', headers: { 'X-Probe-Token': token }
    });
    if (handoff) {
      handoff.opener = null;
      handoff.location = (await response.json()).url;
      authorizationWindow = handoff;
    } else if (name === 'cancel') {
      try { authorizationWindow?.close(); } catch {}
      authorizationWindow = undefined;
      actionError = 'Connection cancelled. You can close any remaining Poe sign-in tab.';
    }
  } catch {
    handoff?.close();
    actionError = name === 'cancel'
      ? 'Cancellation was not confirmed. Try Cancel again when the local probe is available.'
      : 'The action did not complete. Try again when the local probe is available.';
  } finally {
    busy = false;
    await refresh();
  }
}

connect.addEventListener('click', () => action('connect'));
cancel.addEventListener('click', () => action('cancel'));
forget.addEventListener('click', () => action('forget'));
refresh();
setInterval(refresh, 2000);
