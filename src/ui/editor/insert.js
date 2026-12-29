function findInSource(text, line) {
  const pos = cm.getLine(line)?.toLowerCase().indexOf(text.toLowerCase());
  if (pos >= 0) cm.setSelection({ line, ch: pos }, { line, ch: pos + text.length });
}
function insertMarkdown(text) {
  if (raw) {
    cm.focus();
    cm.replaceSelection(text);
  } else {
    editor.focus();
    editor.insertMD(text);
  }
  schedule();
}
function extraAction(cmd) {
  $('#float').hidden = true;
  switch (cmd) {
    case 'prefs':
      openSettings('write');
      break;
    case 'imagePrefs':
      openSettings('images');
      break;
    case 'toolbar':
      prefs.toolbar = !prefs.toolbar;
      localStorage.prefs = JSON.stringify(prefs);
      showFloat();
      break;
    case 'typewriter':
      typewriter = !typewriter;
      tip(typewriter ? '打字机模式已开启' : '打字机模式已关闭');
      centerCaret();
      break;
    case 'flat':
    case 'hierarchy':
      treeMode = cmd === 'hierarchy';
      hidePicker();
      act('files');
      renderTree();
      if (!folder) host('folder', value());
      break;
    case 'refresh':
      if (folder) host('scan', prefs.hidden ? '1' : '0');
      else host('folder', value());
      break;
    case 'search':
      openPicker(cmd);
      break;
    case 'formula':
      insertMarkdown('\n$$\nE = mc^2\n$$\n');
      break;
    case 'diagram':
      insertMarkdown('\n\x60\x60\x60mermaid\nflowchart LR\n    A[开始] --> B[完成]\n\x60\x60\x60\n');
      break;
    case 'replace':
      act('find');
      $('#replace').hidden = false;
      break;
    case 'plain':
    case 'copyHtml':
    case 'copyMD': {
      const md = raw ? cm.getSelection() || value() : value();
      const temp = document.createElement('div');
      temp.innerHTML = DOMPurify.sanitize(editor.vditor.lute.Md2HTML(md));
      if (!raw && area().contains(getSelection().anchorNode) && !getSelection().isCollapsed)
        temp.replaceChildren(getSelection().getRangeAt(0).cloneContents());
      const output =
        cmd === 'copyMD'
          ? raw || getSelection().isCollapsed
            ? md
            : editor.html2md(temp.innerHTML)
          : cmd === 'plain'
            ? temp.innerText || temp.textContent
            : temp.innerHTML;
      const copy = (e) => {
        e.stopImmediatePropagation();
        e.clipboardData.setData('text/plain', output);
        e.preventDefault();
      };
      document.addEventListener('copy', copy, { once: true, capture: true });
      let ok = document.execCommand('copy');
      document.removeEventListener('copy', copy, true);
      tip(ok ? '已复制' : '复制失败');
      break;
    }
    default:
      return false;
  }
  return true;
}
