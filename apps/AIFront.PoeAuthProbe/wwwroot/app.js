const status = document.querySelector('#status');
const saved = document.querySelector('#saved');
const connect = document.querySelector('#connect');
const cancel = document.querySelector('#cancel');
const forget = document.querySelector('#forget');
let token;
let busy = false;
async function refresh() {
  try {
    const response = await fetch('/api/status');
    if (!response.ok) throw new Error();
    const state = await response.json();
    token = state.token;
    const waiting = ['waiting', 'exchanging'].includes(state.status.phase);
    status.textContent = state.storageError || (!state.configured ? 'Set AIFRONT_POE_CLIENT_ID and restart this probe to connect.' : state.status.message);
    saved.textContent = state.saved ? `A protected credential is saved.${state.expires ? ' Expires ' + new Date(state.expires).toLocaleString() + '.' : ' Poe reported no expiration.'}` : 'No valid saved credential.';
    connect.disabled = busy || waiting || !state.configured || !!state.storageError;
    connect.textContent = state.saved ? 'Connect again with Poe' : 'Connect with Poe';
    cancel.hidden = !waiting;
    forget.hidden = !state.hasCredential;
  } catch { status.textContent = 'Local probe is unavailable. Restart it, then reload this page.'; connect.disabled = true; }
}
async function action(name) {
  const handoff = name === 'connect' ? window.open('about:blank', '_blank') : null;
  if (name === 'connect' && !handoff) { status.textContent = 'Allow a new tab for the Poe sign-in, then try again.'; return; }
  busy = true;
  try {
    const response = await fetch('/api/' + name, { method: 'POST', headers: { 'X-Probe-Token': token } });
    if (!response.ok) throw new Error();
    if (name === 'connect') { handoff.opener = null; handoff.location = (await response.json()).url; await refresh(); }
    else await refresh();
  } catch { handoff?.close(); status.textContent = 'The action could not complete. Reload and try again.'; }
  finally { busy = false; }
}
connect.addEventListener('click', () => action('connect'));
cancel.addEventListener('click', () => action('cancel'));
forget.addEventListener('click', () => action('forget'));
refresh();
setInterval(refresh, 2000);
