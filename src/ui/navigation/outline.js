let outlineCache = [],
  lastBlock = null,
  lastSection = null;
function update() {
  if (!loaded || (!raw && editor.vditor.wysiwyg.composingLock)) return;
  clearTimeout(updateTimer);
  const text = value(),
    changed = text !== original;
  queueSave(changed, text);
  syncStudio(text, changed);
  if (lastDirty !== changed) {
    host('dirty', changed ? '1' : '0');
    lastDirty = changed;
  }

  const plain = raw ? text : area().innerText;
  refreshMetrics(text, plain);
  if (raw) {
    sourceOutline(text);
    return;
  }
  const tree = $('#tree');
  if (tree.dataset.source) {
    delete tree.dataset.source;
    tree.replaceChildren();
    outlineCache = [];
  }
  const headings = [...area().querySelectorAll('h1,h2,h3,h4,h5,h6')];
  const labels = headings.map((h) => h.tagName + h.textContent);
  if (
    outlineCache.length === headings.length &&
    headings.every((h, i) => outlineCache[i].el === h && outlineCache[i].text === labels[i])
  ) {
    markSection();
    return;
  }
  outlineCache = headings.map((el, i) => ({ el, text: labels[i] }));
  tree.replaceChildren();
  const base = headings.reduce((v, h) => Math.min(v, Number(h.tagName[1])), 6);
  headings.forEach((h) => {
    const b = document.createElement('button');
    b.textContent = h.textContent.replace(/\u200b/g, '');
    b.title = b.textContent;
    b.style.paddingLeft = 12 + (h.tagName[1] - base) * 16 + 'px';
    b.onclick = () => {
      h.scrollIntoView({ block: 'start' });
      getSelection().collapse(h, 0);
      area().focus({ preventScroll: true });
      markSection();
    };
    tree.append(b);
  });
  foldOutline(headings);
  markSection();
}
function sourceOutline(text) {
  const tree = $('#tree');
  if (tree.dataset.source && text === lastOutlineSource) return;
  lastOutlineSource = text;
  tree.dataset.source = '1';
  const lines = text.split('\n'),
    indices = headingLines(text);
  const headings = indices.map((i) => ({ tagName: 'H' + lines[i].match(/^ {0,3}(#+)/)[1].length }));
  const base = headings.reduce((v, h) => Math.min(v, +h.tagName[1]), 6);
  tree.replaceChildren();
  indices.forEach((line, i) => {
    const b = document.createElement('button');
    b.title = b.textContent = lines[line].replace(/^ {0,3}#+\s+/, '').replace(/\s+#+\s*$/, '');
    b.style.paddingLeft = 12 + (headings[i].tagName[1] - base) * 16 + 'px';
    b.onclick = () => {
      cm.focus();
      cm.setCursor(line, 0);
      cm.scrollIntoView({ line, ch: 0 }, 60);
    };
    tree.append(b);
  });
  foldOutline(headings);
}
let lastOutlineSource = '';
function schedule() {
  clearTimeout(updateTimer);
  updateTimer = setTimeout(update, raw ? 130 : 210);
}
function markSection() {
  if (!loaded || raw) return;
  const node = getSelection().anchorNode;
  let here = node?.nodeType === 1 ? node : node?.parentElement;
  if (!area().contains(here)) return;
  while (here && here !== area() && here.parentElement !== area()) here = here.parentElement;
  if (here === area()) here = area().firstElementChild;
  if (lastBlock !== here || !focused) lastBlock?.classList.remove('current-block');
  if (focused && here !== lastBlock) here?.classList.add('current-block');
  else if (focused && here && !here.classList.contains('current-block'))
    here.classList.add('current-block');
  lastBlock = here;
  let start = 0,
    end = outlineCache.length;
  while (start < end) {
    const mid = (start + end) >> 1,
      el = outlineCache[mid].el;
    if (here && (here === el || el.compareDocumentPosition(here) & Node.DOCUMENT_POSITION_FOLLOWING))
      start = mid + 1;
    else end = mid;
  }
  const active = $('#tree').children[start - 1];
  if (active !== lastSection) {
    lastSection?.classList.remove('active');
    active?.classList.add('active');
    lastSection = active;
  }
}
let markFrame = 0;
document.addEventListener('selectionchange', () => {
  if (!markFrame)
    markFrame = requestAnimationFrame(() => {
      markFrame = 0;
      markSection();
    });
});
