let draftTimer,
  draftContent = '',
  draftReady = false;
function setSidebar(mode) {
  $('#files').hidden = mode !== 'files';
  $('#tree').hidden = mode !== 'outline';
  for (const b of document.querySelectorAll('nav button')) b.classList.toggle('on', b.dataset.do === mode);
}
function enterWriter() {
  if (!homePage.hidden) {
    host('editing');
    setSidebar(localStorage.sidebar || 'files');
  }
  homePage.hidden = true;
  body.classList.remove('home');
  if (raw) cm.refresh();
  if (loaded) focusBody();
}
function syncTitle(m) {
  $('#noteTitle').textContent = m.kind === 'new' ? m.name.replace(/\.md$/i, '') : m.name;
  $('#noteTitle').title = m.path || m.name;
  if (m.type === 'load') {
    $('#toast').hidden = true;
    draftContent = '';
    draftReady = false;
    if (m.mode === 'home' && m.kind === 'new' && !m.text && !m.path) {
      if (raw) {
        raw = false;
        body.classList.remove('raw');
        $('#source').hidden = true;
        $('#edit').hidden = false;
      }
      focused = false;
      body.classList.remove('focus');
      statsBox.hidden = true;
      homePage.hidden = false;
      body.classList.add('home');
      homePage.scrollTop = 0;
      setSidebar('files');
      paintHome();
    } else enterWriter();
  } else {
    draftReady = false;
    draftContent = '';
    clearTimeout(draftTimer);
  }
}
function syncStudio(text, changed) {
  if ((text || raw) && !homePage.hidden) enterWriter();
  $('#status').textContent = changed
    ? draftReady && draftContent === text
      ? '草稿已备份'
      : '未保存'
    : currentPath
      ? '已保存'
      : '';
  $('#viewSwitch').children[0].setAttribute('aria-pressed', !raw);
  $('#viewSwitch').children[1].setAttribute('aria-pressed', raw);
  if (!changed) {
    clearTimeout(draftTimer);
    if (draftReady || draftContent) host('draft', text, currentPath || '');
    draftContent = '';
    draftReady = false;
    return;
  }
  if (text === draftContent && (draftReady || draftTimer)) return;
  clearTimeout(draftTimer);
  draftReady = false;
  draftContent = text;
  const path = currentPath;
  draftTimer = setTimeout(() => {
    draftTimer = null;
    if (loaded && path === currentPath && value() === text && text !== original)
      host('draft', text, path || '');
  }, 900);
}
function studioAction(cmd) {
  if (
    !homePage.hidden &&
    [
      'mode',
      'writeMode',
      'codeMode',
      'save',
      'as',
      'find',
      'replace',
      'start',
      'table',
      'focus',
      'paste',
      'image',
      'print',
      'exportCenter',
      ...formats,
    ].includes(cmd)
  )
    enterWriter();
  switch (cmd) {
    case 'home':
      if (homePage.hidden) host('home', value());
      break;
    case 'start':
      break;
    case 'writeMode':
    case 'codeMode':
      if (raw !== (cmd === 'codeMode')) toggleMode();
      focusBody();
      break;
    case 'night':
      applyTheme(theme === 'dark' ? 'light' : 'dark');
      break;
    case 'history':
      host('history');
      break;
    case 'clearList':
      host('clearList');
      break;
    case 'about':
      $('#infoSheet').showModal();
      break;
    default:
      return false;
  }
  return true;
}
