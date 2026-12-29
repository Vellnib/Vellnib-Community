document.addEventListener('mousedown', (e) => {
  if (!e.target.closest('header')) closeMenu();
  if (e.target.closest('header,footer,nav,#find button')) e.preventDefault();
});
document.addEventListener('click', (e) => {
  const b = e.target.closest(
    '#menuLine button[data-do],#docLine button[data-do],#startPage button[data-do],header button[data-do],footer button[data-do],aside button[data-do],#find button[data-do]'
  );
  if (b) act(b.dataset.do);
});
document.addEventListener(
  'keydown',
  (e) => {
    if (e.isComposing || $('dialog[open]')) return;
    if (
      body.classList.contains('home') &&
      !e.ctrlKey &&
      !e.altKey &&
      e.key.length === 1 &&
      !e.target.closest?.('input,button')
    )
      enterWriter();
    if (e.ctrlKey && !e.altKey && e.code === 'Tab') {
      e.preventDefault();
      e.stopImmediatePropagation();
      act(e.shiftKey ? 'tabPrevious' : 'tabNext');
      return;
    }
    if (e.target.closest?.('#picker,#replace')) return;
    const code =
      {
        Slash: '/',
        Equal: '=',
        Minus: '-',
        Backquote: '\x60',
        Backslash: '\\',
        BracketLeft: '[',
        BracketRight: ']',
        Tab: 'Tab',
        Comma: ',',
      }[e.code] || e.key.toUpperCase();
    const key =
      (e.altKey ? 'Alt+' : '') +
      (e.ctrlKey ? 'Ctrl+' : '') +
      (e.shiftKey ? 'Shift+' : '') +
      (e.code.startsWith('Digit') ? e.code.slice(-1) : code);
    let run = shortcuts[key];
    if (!run && key === 'Alt+Ctrl+S') run = () => act('prefs');
    if (e.key === 'Escape')
      run = () => {
        if (!$('#float').hidden) $('#float').hidden = true;
        else if (drop) closeMenu();
        else if (!$('#find').hidden) act('hideFind');
        else if (focused) act('focus');
      };
    if (e.target === $('#find input')) {
      if (e.key === 'Enter') run = () => find(e.shiftKey ? -1 : 1);
      if (['Ctrl+A', 'Ctrl+Z', 'Ctrl+Y'].includes(key)) return;
    }
    if (['Ctrl+Z', 'Ctrl+Y', 'Ctrl+C', 'Ctrl+X', 'Ctrl+V', 'Ctrl+Shift+V'].includes(key)) return;
    if (key === 'Ctrl+Shift+O') run = () => act('quick');
    if (key === 'Ctrl+Shift+9') run = () => act('reset');
    if (run) {
      e.preventDefault();
      e.stopImmediatePropagation();
      run();
    }
  },
  true
);
const handle = $('#handle');
handle.onpointerdown = (e) => handle.setPointerCapture(e.pointerId);
handle.onpointermove = (e) => {
  if (handle.hasPointerCapture(e.pointerId))
    body.style.setProperty('--side', Math.max(150, Math.min(innerWidth / 2, e.clientX)) + 'px');
};
