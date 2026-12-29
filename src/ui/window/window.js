'use strict';
// One persistent native compositor per window. Switch the two local frames in a single DOM task.
const pages = document.getElementById('pages'),
  views = new Map();
const sheet = document.getElementById('print');
let activeFrame = null;
document.body.dataset.theme = localStorage.theme || 'light';
function selectPage(frame) {
  if (!frame || activeFrame === frame) return;
  const old = activeFrame;
  if (old?.contentWindow) old.contentWindow.rememberEditorFocus?.();
  frame.inert = false;
  frame.classList.add('front');
  frame.removeAttribute('aria-hidden');
  activeFrame = frame;
  if (old) {
    old.inert = true;
    old.setAttribute('aria-hidden', 'true');
    old.classList.remove('front');
  }
  frame.contentWindow?.restoreEditorFocus?.();
}
chrome.webview.addEventListener('message', ({ data: m }) => {
  if (!/^[0-9a-f]{32}$/.test(m.id)) return;
  if (m.type === 'mount' && !views.has(m.id)) {
    const frame = document.createElement('iframe');
    frame.name = m.id;
    frame.title = 'Vellnib 文档';
    frame.inert = true;
    frame.setAttribute('aria-hidden', 'true');
    frame.src = '/d/' + m.id + '/index.html';
    views.set(m.id, frame);
    pages.append(frame);
    if (m.front) selectPage(frame);
  }
  if (m.type === 'front') selectPage(views.get(m.id));
  if (m.type === 'unmount') {
    const frame = views.get(m.id);
    if (frame === activeFrame && m.next) selectPage(views.get(m.next));
    if (frame && frame !== activeFrame) {
      views.delete(m.id);
      frame.remove();
    }
    releasePrint(m.id);
  }
});
// The top-level print surface can paginate and capture past the editor viewport.
// Use already sanitized layout nodes. Resolve relative image URLs against their own page.
function mountPrint(id, source) {
  if (!views.has(id) || source.ownerDocument !== views.get(id).contentDocument) throw Error('无效的打印页');
  const copy = source.cloneNode(true);
  const images = source.querySelectorAll('img');
  copy.querySelectorAll('img').forEach((im, i) => {
    im.src = images[i].currentSrc || images[i].src;
  });
  sheet.dataset.owner = id;
  sheet.className = 'vditor-reset preparing';
  sheet.style.removeProperty('left');
  sheet.replaceChildren(...copy.childNodes);
  return sheet;
}
function releasePrint(id) {
  if (sheet.dataset.owner !== id) return;
  sheet.replaceChildren();
  sheet.className = 'vditor-reset';
  sheet.style.removeProperty('left');
  delete sheet.dataset.owner;
}
window.addEventListener('afterprint', () => releasePrint(sheet.dataset.owner));
