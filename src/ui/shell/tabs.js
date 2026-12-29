'use strict';
const tabList = $('#tabList'),
  tabLine = $('#tabLine');
let selectedTab = '',
  tabRows = [];
function paintTabs(m) {
  const switched = selectedTab !== m.selected || tabRows.length !== m.rows.length;
  selectedTab = m.selected;
  tabRows = m.rows;
  const previous = tabList.scrollLeft;
  const labels = new Map();
  for (const row of tabRows) labels.set(row.name, (labels.get(row.name) || 0) + 1);
  const existing = new Map([...tabList.children].map((el) => [el.dataset.key, el]));
  for (const row of tabRows) {
    let el = existing.get(row.id);
    if (!el) {
      el = document.createElement('div');
      el.dataset.key = row.id;
      el.className = 'noteTab';
      const main = document.createElement('button'),
        name = document.createElement('span'),
        x = glyphButton('关闭标签页', 'X');
      main.setAttribute('role', 'tab');
      main.append(icon('FileText'), name);
      main.onclick = () => host('tab', '', row.id);
      main.onkeydown = (e) => {
        if (e.key === 'ArrowLeft' || e.key === 'ArrowRight') {
          e.preventDefault();
          host(e.key === 'ArrowLeft' ? 'tabPrevious' : 'tabNext');
        }
      };
      x.onclick = () => host('closeTab', '', row.id);
      el.onauxclick = (e) => {
        if (e.button === 1) host('closeTab', '', row.id);
      };
      el.onmousedown = (e) => e.preventDefault();
      el.append(main, x);
      tabList.append(el);
    }
    existing.delete(row.id);
    const main = el.firstChild,
      name = main.lastChild,
      active = row.id === m.selected;
    let label = row.name;
    if (!row.path && active && row.name.startsWith('未命名 ')) $('#noteTitle').textContent = row.name;
    if (row.path && labels.get(row.name) > 1) {
      const bits = row.path.split('\\');
      let n = 2;
      while (
        n < bits.length &&
        tabRows.some(
          (t) =>
            t.id !== row.id &&
            t.path &&
            t.path.split('\\').slice(-n).join('\\') === bits.slice(-n).join('\\')
        )
      )
        n++;
      label = bits.slice(-n).join(' / ');
    }
    if (name.textContent !== label) name.textContent = label;
    const glyph = row.loading ? 'LoaderCircle' : row.home ? 'House' : 'FileText';
    if (main.dataset.glyph !== glyph) {
      main.firstChild.replaceWith(icon(glyph));
      main.dataset.glyph = glyph;
    }
    main.tabIndex = active ? 0 : -1;
    main.title = (row.path || label) + (row.dirty ? ' · 未保存' : '');
    main.setAttribute('aria-selected', active);
    main.setAttribute('aria-label', label + (row.dirty ? ' 未保存' : ''));
    el.classList.toggle('selected', active);
    el.classList.toggle('modified', row.dirty);
    el.lastChild.title = '关闭 ' + label + (active ? '  Ctrl+W' : '');
    el.lastChild.setAttribute('aria-label', '关闭 ' + label);
  }
  for (const el of existing.values()) el.remove();
  tabLine.hidden = tabRows.length === 1 && tabRows[0].home;
  tabList.scrollLeft = previous;
  resizeTabs(switched);
}
const back = $('#tabsBack'),
  forward = $('#tabsForward');
function scrollState() {
  back.disabled = tabList.scrollLeft < 1;
  forward.disabled = tabList.scrollLeft + tabList.clientWidth >= tabList.scrollWidth - 1;
}
function resizeTabs(reveal) {
  if (tabLine.hidden || !tabLine.clientWidth) return;
  const room =
    tabLine.clientWidth -
    2 * parseFloat(getComputedStyle(tabLine).paddingLeft) -
    ($('#addTab').offsetWidth ? $('#addTab').offsetWidth + 5 : 0);
  const overflow = tabList.scrollWidth > room + 1;
  tabList.setAttribute('aria-label', overflow ? '已打开的文档，滚轮可横向浏览' : '已打开的文档');
  back.hidden = forward.hidden = !overflow;
  const chosen = tabList.querySelector('.selected');
  if (reveal && chosen) {
    const r = chosen.getBoundingClientRect(),
      box = tabList.getBoundingClientRect();
    if (r.left < box.left) tabList.scrollLeft += r.left - box.left;
    else if (r.right > box.right) tabList.scrollLeft += r.right - box.right;
  }
  scrollState();
}
back.onclick = () => (tabList.scrollLeft -= Math.max(130, tabList.clientWidth * 0.7));
forward.onclick = () => (tabList.scrollLeft += Math.max(130, tabList.clientWidth * 0.7));
tabList.addEventListener('scroll', scrollState, { passive: true });
new ResizeObserver(() => resizeTabs(true)).observe(tabLine);
tabList.addEventListener(
  'wheel',
  (e) => {
    if (e.ctrlKey || Math.abs(e.deltaX) > Math.abs(e.deltaY)) return;
    tabList.scrollLeft += e.deltaY;
    e.preventDefault();
  },
  { passive: false }
);
$('#addTab').onclick = () => act('new');
window.addEventListener('storage', (e) => {
  if (e.key === 'theme' && e.newValue && e.newValue !== theme && e.newValue === localStorage.theme)
    applyTheme(e.newValue);
  if (e.key === 'collapsed') body.classList.toggle('collapsed', localStorage.collapsed === '1');
  if (e.key === 'prefs' && localStorage.prefs && !settings.open) {
    const next = JSON.parse(localStorage.prefs);
    if (!next.auto) clearTimeout(autoTimer);
    const scan = prefs.hidden !== next.hidden;
    Object.assign(prefs, next);
    applyPrefs();
    if (scan) host('scan', prefs.hidden ? '1' : '0');
    else if (folder) {
      renderTree();
      refreshSearch();
    }
  }
});
let lastEditorFocus = null;
function rememberEditorFocus() {
  const el = document.activeElement;
  lastEditorFocus = el?.matches('input,textarea,[contenteditable=true],select,button[role=tab]')
    ? el
    : null;
}
function restoreEditorFocus() {
  window.focus();
  const modal = $('dialog[open]');
  if (modal) {
    (modal.querySelector('input:not([disabled]),button:not([disabled])') || modal).focus({
      preventScroll: true,
    });
    return;
  }
  if (lastEditorFocus?.isConnected && lastEditorFocus.getClientRects().length) {
    lastEditorFocus.focus({ preventScroll: true });
    return;
  }
  if (!homePage.hidden) homePage.focus({ preventScroll: true });
  else if (raw) cm.focus();
  else area().focus({ preventScroll: true });
}
function syncChrome() {
  body.classList.toggle('collapsed', localStorage.collapsed === '1');
  setSidebar(homePage.hidden ? localStorage.sidebar || 'files' : 'files');
  if (localStorage.sideWidth)
    body.style.setProperty(
      '--side',
      Math.max(150, Math.min(innerWidth / 2, +localStorage.sideWidth)) + 'px'
    );
  if (localStorage.theme && theme !== localStorage.theme) applyTheme(localStorage.theme);
  if (raw) cm.refresh();
}
let frameQueued = false;
function postFirstFrame() {
  if (frameQueued || !loaded || !tabRows.length) return;
  frameQueued = true;
  let notified = false;
  const notify = () => {
    if (!notified) {
      notified = true;
      host('painted');
    }
  };
  // WebView can throttle RAF behind another native child window.
  const fallback = setTimeout(notify, 450);
  document.fonts.ready.then(() =>
    requestAnimationFrame(() =>
      requestAnimationFrame(() => {
        clearTimeout(fallback);
        notify();
      })
    )
  );
}
bridge.addEventListener('message', ({ data: m }) => {
  if (m.type === 'nativeShortcut' && loaded && !$('dialog[open]')) shortcuts[m.key]?.();
  if (m.type === 'tabs') paintTabs(m);
  if (m.type === 'resumeTab') {
    syncChrome();
    requestAnimationFrame(() => requestAnimationFrame(() => host('resumed', m.token)));
  }
  if (m.type === 'load' || m.type === 'tabs') postFirstFrame();
  if (m.type === 'tabActive') {
    closeMenu();
    recentNotes = m.recent;
    listFiles($('#recent'), recentNotes, 'recent');
    isPinned = m.pinned;
    if (!homePage.hidden) paintHome();
    syncChrome();
    requestAnimationFrame(() => {
      resizeTabs(true);
      if (
        !frameElement?.inert &&
        (document.activeElement === $('#signature') || !document.hasFocus()) &&
        !$('dialog[open]')
      ) {
        if (!homePage.hidden) homePage.focus({ preventScroll: true });
        else if (raw) cm.focus();
        else area().focus({ preventScroll: true });
      }
    });
    if (localStorage.prefs && !$('dialog[open]')) {
      const fresh = JSON.parse(localStorage.prefs);
      if (Object.keys(fresh).some((k) => JSON.stringify(prefs[k]) !== JSON.stringify(fresh[k]))) {
        Object.assign(prefs, fresh);
        applyPrefs();
      }
    }
  }
});

new ResizeObserver(() => {
  if (raw && loaded) cm.refresh();
}).observe($('#source'));
$('#source').addEventListener(
  'wheel',
  (e) => {
    if (e.ctrlKey || e.target.closest('.CodeMirror-scroll,.CodeMirror-vscrollbar')) return;
    cm.scrollTo(null, cm.getScrollInfo().top + e.deltaY * (e.deltaMode === 1 ? 18 : 1));
    e.preventDefault();
  },
  { passive: false }
);
