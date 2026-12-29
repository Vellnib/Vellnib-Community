for (const d of [settings, quickBox, gridBox])
  d.addEventListener('click', (e) => {
    if (e.target === d && !(d === settings && pendingApply)) {
      const r = d.getBoundingClientRect();
      if (e.clientX < r.left || e.clientX > r.right || e.clientY < r.top || e.clientY > r.bottom) d.close();
    }
  });

let isPinned = false;
function desktopAction(cmd) {
  if (cmd !== 'stats') statsBox.hidden = true;
  switch (cmd) {
    case 'quick':
      quickInput.value = '';
      paintQuick();
      quickBox.showModal();
      quickInput.focus();
      break;
    case 'byName':
      openPicker('quick');
      break;
    case 'stats':
      statsBox.hidden = !statsBox.hidden;
      paintStats();
      break;
    case 'table':
      gridSelect(3, 3);
      gridBox.showModal();
      dims[0].select();
      break;
    case 'para':
    case 'promote':
    case 'demote':
      setLevel(cmd);
      break;
    case 'jump':
    case 'scope':
    case 'selectLine':
    case 'word':
      selectText(cmd);
      break;
    case 'cut':
    case 'copy':
      focusBody();
      document.execCommand(cmd);
      break;
    case 'underline':
    case 'sup':
    case 'sub':
    case 'clear':
    case 'highlight':
    case 'inlineMath':
      inlineStyle(cmd);
      break;
    case 'indent':
    case 'outdent':
      if (raw) {
        cm.indentSelection(cmd === 'indent' ? 'add' : 'subtract');
        cm.focus();
      } else format(cmd);
      break;
    case 'footnote':
      insertMarkdown('注释[^1]\n\n[^1]: 注释内容\n');
      break;
    case 'ref':
      insertMarkdown('[链接文字][链接]\n\n[链接]: https://example.com\n');
      break;
    case 'toc':
      insertMarkdown('\n[TOC]\n');
      break;
    case 'jade':
    case 'book':
      applyTheme(cmd);
      break;
    case 'keyGuide':
    case 'appearance':
      openSettings(cmd === 'keyGuide' ? 'keys' : 'look');
      break;
    case 'next':
    case 'prev':
      if ($('#find').hidden) {
        act('find');
        return true;
      }
      return false;
    default:
      return false;
  }
  return true;
}
function setupDesktop() {
  if (localStorage.sideWidth)
    body.style.setProperty(
      '--side',
      Math.max(150, Math.min(innerWidth / 2, +localStorage.sideWidth)) + 'px'
    );
  handle.onpointerup = () => (localStorage.sideWidth = $('aside').offsetWidth);
  $('footer').hidden = localStorage.bar === '0';
  body.classList.toggle('collapsed', localStorage.collapsed === '1');
  setSidebar(localStorage.sidebar || 'files');
  let statsFrame = 0;
  const queueStats = () => {
    if (!statsFrame)
      statsFrame = requestAnimationFrame(() => {
        statsFrame = 0;
        paintStats();
      });
  };
  document.addEventListener('selectionchange', queueStats);
  cm.on('cursorActivity', queueStats);
  statsBox.onmousedown = (e) => e.preventDefault();
  document.addEventListener('mousedown', (e) => {
    if (!e.target.closest('#metrics,#count')) statsBox.hidden = true;
  });
  document.addEventListener(
    'keydown',
    (e) => {
      if (e.key === 'Escape') statsBox.hidden = true;
      if (!drop || !['ArrowLeft', 'ArrowRight', 'ArrowUp', 'ArrowDown', 'Enter'].includes(e.key)) return;
      const keys = [...drop.querySelectorAll('button:not(:disabled)')];
      let index = keys.findIndex((x) => x.classList.contains('hovered'));
      if (e.key === 'Enter') {
        if (index >= 0) keys[index].click();
      } else if (e.key === 'ArrowLeft' || e.key === 'ArrowRight') {
        const groups = [...$('header').children];
        let i = groups.indexOf(drop.parentElement);
        openMenu(groups[(i + groups.length + (e.key === 'ArrowLeft' ? -1 : 1)) % groups.length].lastChild);
      } else {
        keys[index]?.classList.remove('hovered');
        index =
          index === -1
            ? e.key === 'ArrowUp'
              ? keys.length - 1
              : 0
            : (index + keys.length + (e.key === 'ArrowUp' ? -1 : 1)) % keys.length;
        keys[index].classList.add('hovered');
        keys[index].scrollIntoView({ block: 'nearest' });
      }
      e.preventDefault();
      e.stopImmediatePropagation();
    },
    true
  );
  $('#external button').onclick = () => {
    act('reload');
    $('#external').hidden = true;
  };
  $('#external button+button').onclick = () => ($('#external').hidden = true);
}
bridge.addEventListener('message', ({ data: m }) => {
  if (m.type === 'import') {
    enterWriter();
    if (raw) cm.setValue(m.text);
    else setRich(m.text);
    focusBody();
    update();
  }
  if (m.type === 'clipboard') {
    if (raw) cm.replaceSelection(m.text);
    else if (m.plain) {
      editor.focus();
      document.execCommand('insertText', false, m.text);
    } else insertMarkdown(m.text);
  }
  if (m.type === 'external') {
    $('#external').hidden = false;
    conflict = true;
  }
  if (m.type === 'load' || m.type === 'saved') $('#external').hidden = true;
  if (m.type === 'pinned') isPinned = m.on;
});
window.addEventListener('afterprint', () => {
  if (!preparing) clearExport();
});
