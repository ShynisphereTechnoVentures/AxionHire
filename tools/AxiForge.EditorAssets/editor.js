import * as monaco from 'monaco-editor/editor/editor.api.js';
import 'monaco-editor/features/register.all.js';
import 'monaco-editor/languages/definitions/csharp/register.js';
import 'monaco-editor/languages/definitions/python/register.js';
import 'monaco-editor/languages/definitions/javascript/register.js';
import 'monaco-editor/languages/definitions/java/register.js';
import 'monaco-editor/languages/definitions/cpp/register.js';

self.MonacoEnvironment = { getWorker: () => new Worker(new URL('./worker.js', import.meta.url), { type: 'module' }) };
const sessions = new Map();
function draftKey(s, language = s.language) { return `axiforge:draft:v1:${s.account}:${s.problem}:${language}`; }
function notify(s, text) { s.status.textContent = text; }
function save(s) {
  if (!s.model || s.loading) return;
  try {
    const code = s.model.getValue();
    if (new TextEncoder().encode(code).length > 100000) { notify(s, 'Code exceeds the 100 KB limit; draft not saved.'); return; }
    localStorage.setItem(draftKey(s), JSON.stringify({ code, savedAt: new Date().toISOString() }));
    notify(s, 'Saved on this device');
  } catch { notify(s, 'Device storage unavailable — copy your code before leaving.'); }
}
function load(s, language, starter) {
  save(s); s.loading = true;
  s.change?.dispose();
  s.model?.dispose();
  s.language = language;
  let code = starter, message = 'Starter code · saved on this device when edited';
  try {
    const raw = localStorage.getItem(draftKey(s));
    if (raw) {
      const draft = JSON.parse(raw);
      if (typeof draft.code === 'string' && new TextEncoder().encode(draft.code).length <= 100000) { code = draft.code; message = 'Draft restored from this device'; }
    }
  } catch { message = 'Device storage unavailable — copy your code before leaving.'; }
  s.model = monaco.editor.createModel(code, language);
  s.editor.setModel(s.model);
  s.loading = false; notify(s, message);
  s.change = s.model.onDidChangeContent(() => { clearTimeout(s.timer); notify(s, 'Saving…'); s.timer = setTimeout(() => save(s), 300); });
}
export function create(id, host, status, account, problem, language, starter, callback) {
  const s = { account, problem, language, status, callback, loading: true };
  s.editor = monaco.editor.create(host, { automaticLayout: true, fontSize: 14, lineNumbers: 'on', minimap: { enabled: false },
    tabSize: 4, insertSpaces: true, scrollBeyondLastLine: false, wordWrap: 'on', ariaLabel: 'Code editor',
    fixedOverflowWidgets: true, padding: { top: 16 }, renderWhitespace: 'selection' });
  const setTheme = () => {
    const setting = document.documentElement.getAttribute('data-theme');
    monaco.editor.setTheme(setting === 'dark' || (setting !== 'light' && matchMedia('(prefers-color-scheme: dark)').matches) ? 'vs-dark' : 'vs');
  };
  s.theme = new MutationObserver(setTheme); s.theme.observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] });
  s.media = matchMedia('(prefers-color-scheme: dark)'); s.media.addEventListener('change', setTheme); s.setTheme = setTheme; setTheme();
  s.editor.addCommand(monaco.KeyMod.CtrlCmd | monaco.KeyCode.Enter, () => callback.invokeMethodAsync('RunShortcut', false));
  s.editor.addCommand(monaco.KeyMod.CtrlCmd | monaco.KeyMod.Shift | monaco.KeyCode.Enter, () => callback.invokeMethodAsync('RunShortcut', true));
  s.leave = () => save(s); window.addEventListener('pagehide', s.leave);
  sessions.set(id, s); load(s, language, starter);
  // SPA navigation can detach DOM before Blazor disposal reaches JS.
  s.detach = new MutationObserver(() => { if (!host.isConnected) dispose(id); });
  s.detach.observe(document.body, { childList: true, subtree: true });
}
export function changeLanguage(id, language, starter) { const s = sessions.get(id); if(s) load(s, language, starter); }
export function getValue(id) { const s = sessions.get(id); if(!s) return ''; save(s); return s.model.getValue(); }
export function replace(id, code, prompt) { const s = sessions.get(id); if (!s || !confirm(prompt)) return false; s.model.setValue(code); save(s); return true; }
export function restoreSubmission(id, language, starter, code) {
  const s = sessions.get(id);
  if (!s || !confirm('Load this submission? The saved draft for its language will be replaced.')) return false;
  if(s.language !== language) load(s, language, starter);
  s.model.setValue(code); save(s); return true;
}
export function dispose(id) {
  const s = sessions.get(id); if (!s) return; save(s); clearTimeout(s.timer); s.change?.dispose(); s.theme.disconnect(); s.detach?.disconnect();
  s.media.removeEventListener('change', s.setTheme); window.removeEventListener('pagehide', s.leave); s.editor.dispose(); s.model?.dispose(); sessions.delete(id);
}
export function attachSplitter(grid, handle) {
  const update = percent => { const p = Math.max(25, Math.min(65, percent)); grid.style.setProperty('--problem-width', `${p}%`); handle.setAttribute('aria-valuenow', String(Math.round(p))); };
  handle.onpointerdown = e => { handle.setPointerCapture(e.pointerId); };
  handle.onpointermove = e => { if (!handle.hasPointerCapture(e.pointerId)) return; const r=grid.getBoundingClientRect(); update((e.clientX-r.left)/r.width*100); };
  handle.onpointerup = e => { if(handle.hasPointerCapture(e.pointerId))handle.releasePointerCapture(e.pointerId); };
  handle.onkeydown = e => { if(e.key==='ArrowLeft'||e.key==='ArrowRight'){ e.preventDefault(); update(Number(handle.getAttribute('aria-valuenow'))+(e.key==='ArrowLeft'?-2:2)); } };
}
