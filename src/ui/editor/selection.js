function centerCaret() {
  if (!typewriter || !loaded) return;
  if (raw) {
    if (cm.hasFocus())
      cm.scrollTo(null, cm.cursorCoords(null, 'local').top - cm.getScrollInfo().clientHeight / 2);
    return;
  }
  const s = getSelection();
  if (!s.rangeCount || !s.isCollapsed || !area().contains(s.anchorNode)) return;
  const r = s.getRangeAt(0).getBoundingClientRect();
  if (r.height) {
    const scroller = area().scrollHeight > area().clientHeight ? area() : area().parentElement;
    scroller.scrollTop += r.top - innerHeight / 2;
  }
}
function showFloat() {
  const bar = $('#float'),
    sel = getSelection();
  bar.hidden = true;
  if (
    !prefs.toolbar ||
    raw ||
    !loaded ||
    $('dialog[open]') ||
    sel.isCollapsed ||
    !area().contains(sel.anchorNode) ||
    !area().contains(sel.focusNode)
  )
    return;
  const r = sel.getRangeAt(0).getBoundingClientRect();
  if (r.bottom < 36 || r.top > innerHeight - 35) return;
  bar.hidden = false;
  bar.style.left =
    Math.min(innerWidth - bar.offsetWidth - 12, Math.max(10, r.left + (r.width - bar.offsetWidth) / 2)) +
    'px';
  bar.style.top = (r.top > 78 ? r.top - 47 : r.bottom + 8) + 'px';
}
function setupWorkspace() {
  applyPrefs();
  host('scan', prefs.hidden ? '1' : '0');
  for (const [cmd, name, label] of [
    ['h1', 'Heading1', '一级标题'],
    ['h2', 'Heading2', '二级标题'],
    ['bold', 'Bold', '加粗'],
    ['italic', 'Italic', '斜体'],
    ['strike', 'Strikethrough', '删除线'],
    ['inline-code', 'CodeXml', '行内代码'],
    ['link', 'Link', '链接'],
    ['quote', 'Quote', '引用'],
  ]) {
    const b = document.createElement('button');
    b.title = label;
    b.append(icon(name));
    b.onmousedown = (e) => e.preventDefault();
    b.onclick = () => act(cmd);
    $('#float').append(b);
  }
  let paintFrame = 0;
  document.addEventListener('selectionchange', () => {
    if (!paintFrame)
      paintFrame = requestAnimationFrame(() => {
        paintFrame = 0;
        showFloat();
        centerCaret();
      });
  });
  document.addEventListener('scroll', showFloat, true);
  cm.on('cursorActivity', centerCaret);
  area().addEventListener('contextmenu', (e) => {
    if (!getSelection().isCollapsed && prefs.toolbar) showFloat();
  });
}
