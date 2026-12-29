function applyTheme(name) {
  theme = name;
  if (localStorage.theme !== name) localStorage.theme = name;
  if (body.dataset.theme === name) return;
  body.dataset.theme = name;
  host('surface', name);
  const dark = name === 'dark';
  editor.setTheme(
    dark ? 'dark' : 'classic',
    dark ? 'dark' : 'light',
    dark ? 'github-dark' : 'github',
    '/v/dist/css/content-theme'
  );
}
function format(cmd) {
  if (!raw) {
    editor.focus();
    const selector = /^h\d$/.test(cmd) ? '[data-tag="' + cmd + '"]' : '[data-type="' + cmd + '"]';
    $('#edit .vditor-toolbar ' + selector)?.click();
    schedule();
    return;
  }
  cm.focus();
  if (['undo', 'redo'].includes(cmd)) return cm[cmd]();
  const prefix = { quote: '> ', list: '- ', 'ordered-list': '1. ', check: '- [ ] ' };
  const pair = {
    bold: ['**', '**'],
    italic: ['*', '*'],
    strike: ['~~', '~~'],
    link: ['[', '](https://)'],
    'inline-code': ['\x60', '\x60'],
    code: ['\n\x60\x60\x60\n', '\n\x60\x60\x60\n'],
    line: ['\n\n---\n\n', ''],
    table: ['\n| 列一 | 列二 |\n| --- | --- |\n| 内容 | 内容 |\n', ''],
  };
  if (pair[cmd]) {
    const [a, b] = pair[cmd];
    const pos = cm.indexFromPos(cm.getCursor('from')) + a.length;
    const selection = cm.getSelection();
    cm.replaceSelection(a + selection + b);
    cm.setSelection(cm.posFromIndex(pos), cm.posFromIndex(pos + selection.length));
  } else {
    const line = cm.getCursor().line;
    const heading = /^h\d$/.test(cmd);
    cm.replaceRange(
      heading ? '#'.repeat(+cmd[1]) + ' ' : prefix[cmd],
      { line, ch: 0 },
      { line, ch: heading ? cm.getLine(line).match(/^#{1,6} /)?.[0].length || 0 : 0 }
    );
  }
}
async function act(cmd) {
  closeMenu();
  if (!loaded) return;
  if (studioAction(cmd) || desktopAction(cmd) || extraAction(cmd)) return;
  if (formats.includes(cmd) || /^h\d$/.test(cmd)) return format(cmd);
  switch (cmd) {
    case 'mode':
      toggleMode();
      break;
    case 'files':
    case 'outline':
      localStorage.sidebar = cmd;
      localStorage.collapsed = '0';
      if (cmd === 'files' && !panel.hidden) hidePicker();
      body.classList.remove('collapsed');
      setSidebar(cmd);
      break;
    case 'side':
      body.classList.toggle('collapsed');
      localStorage.collapsed = body.classList.contains('collapsed') ? '1' : '0';
      break;
    case 'bar':
      $('footer').hidden = !$('footer').hidden;
      localStorage.bar = $('footer').hidden ? '0' : '1';
      break;
    case 'focus':
      if (!raw) {
        focused = body.classList.toggle('focus');
        markSection();
      }
      break;
    case 'light':
    case 'warm':
    case 'dark':
      applyTheme(cmd);
      break;
    case 'all':
      if (raw) {
        cm.focus();
        cm.execCommand('selectAll');
      } else {
        editor.focus();
        getSelection().selectAllChildren(area());
      }
      break;
    case 'bigger':
    case 'smaller':
    case 'reset': {
      const size =
        cmd === 'reset'
          ? prefs.size
          : Math.max(
              12,
              Math.min(
                30,
                parseInt(getComputedStyle(body).getPropertyValue('--size')) + (cmd === 'bigger' ? 1 : -1)
              )
            );
      body.style.setProperty('--size', size + 'px');
      cm.refresh();
      break;
    }
    case 'find':
      syncFindPosition();
      $('#find').hidden = false;
      $('#find input').focus();
      $('#find input').select();
      find(0);
      break;
    case 'prev':
    case 'next':
      find(cmd === 'prev' ? -1 : 1);
      break;
    case 'hideFind':
      hideFind();
      raw ? cm.focus() : editor.focus();
      break;
    case 'exportCenter':
      showExports();
      break;
    case 'print':
      await exportNote(cmd);
      break;
    case 'close':
    case 'closeWindow':
    case 'tabNext':
    case 'tabPrevious':
    case 'reopen':
    case 'help':
    case 'examples':
    case 'new':
    case 'newWindow':
    case 'pin':
    case 'fullscreen':
    case 'openParent':
    case 'image':
    case 'import':
      host(cmd);
      break;
    default:
      host(cmd, value());
  }
}
