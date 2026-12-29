function here() {
  const node = getSelection().anchorNode;
  return node?.nodeType === 1 ? node : node?.parentElement;
}
function selectText(cmd) {
  if (raw) {
    const cur = cm.getCursor();
    if (cmd === 'word') {
      const w = cm.findWordAt(cur);
      cm.setSelection(w.anchor, w.head);
    } else if (cmd === 'jump') cm.scrollIntoView(cur, 100);
    else cm.setSelection({ line: cur.line, ch: 0 }, { line: cur.line, ch: cm.getLine(cur.line).length });
    cm.focus();
    return;
  }
  editor.focus();
  const sel = getSelection(),
    el = here();
  if (!area().contains(el)) return;
  if (cmd === 'jump') {
    el.scrollIntoView({ block: 'center' });
    return;
  }
  if (cmd === 'word') {
    sel.modify('move', 'backward', 'word');
    sel.modify('extend', 'forward', 'word');
    return;
  }
  const target = el.closest(
    cmd === 'scope'
      ? 'td,th,strong,em,s,mark,a,u,code,sup,sub,p,li,h1,h2,h3,h4,h5,h6'
      : 'tr,p,li,h1,h2,h3,h4,h5,h6,pre'
  );
  if (target && target !== area()) sel.selectAllChildren(target);
}
function setLevel(cmd) {
  const line = cm.getCursor().line;
  const level = raw
    ? cm.getLine(line).match(/^#{1,6}(?= )/)?.[0].length || 0
    : Number(here()?.closest('h1,h2,h3,h4,h5,h6')?.tagName[1] || 0);
  const wanted = cmd === 'para' ? 0 : cmd === 'promote' ? Math.max(1, level - 1) : Math.min(6, level + 1);
  if (raw) {
    cm.replaceRange(
      wanted ? '#'.repeat(wanted) + ' ' : '',
      { line, ch: 0 },
      { line, ch: level ? level + 1 : 0 }
    );
    cm.focus();
  } else if (wanted) format('h' + wanted);
  else if (level) {
    editor.focus();
    document.execCommand('formatBlock', false, 'p');
    const p = here()?.closest('p');
    if (p) p.dataset.block = '0';
    schedule();
  }
}
function inlineStyle(cmd) {
  const pair = {
    underline: ['<u>', '</u>'],
    highlight: ['==', '=='],
    sup: ['^', '^'],
    sub: ['~', '~'],
    inlineMath: ['$', '$'],
  };
  const text = raw ? cm.getSelection() : getSelection().toString();
  if (cmd === 'clear') {
    if (raw) cm.replaceSelection(text.replace(/(\*\*|__|~~|==|\x60|<\/?(?:u|sup|sub|mark)>)/gi, ''));
    else {
      editor.focus();
      document.execCommand('removeFormat');
      schedule();
    }
    return;
  }
  const [a, b] = pair[cmd];
  if (raw) {
    const pos = cm.indexFromPos(cm.getCursor('from')) + a.length;
    cm.replaceSelection(a + text + b);
    cm.setSelection(cm.posFromIndex(pos), cm.posFromIndex(pos + text.length));
    cm.focus();
    return;
  }
  editor.focus();
  if (cmd === 'underline' || cmd === 'sup' || cmd === 'sub') {
    document.execCommand({ underline: 'underline', sup: 'superscript', sub: 'subscript' }[cmd]);
    schedule();
    return;
  }
  if (cmd === 'highlight' && text) {
    const mark = document.createElement('mark');
    mark.textContent = text;
    document.execCommand('insertHTML', false, mark.outerHTML);
    schedule();
    return;
  }
  insertMarkdown(a + (text || (cmd === 'highlight' ? '高亮' : 'x')) + b);
}
function focusBody() {
  if (raw) cm.focus();
  else editor.focus();
}
