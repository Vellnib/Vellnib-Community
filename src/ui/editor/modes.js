// Keep the current section in view when switching between the two editors.
function sectionAtCursor() {
  const node = getSelection().anchorNode;
  if (!node || !area().contains(node)) return -1;
  let section = -1;
  area()
    .querySelectorAll('h1,h2,h3,h4,h5,h6')
    .forEach((h, i) => {
      if (h.contains(node) || h.compareDocumentPosition(node) & Node.DOCUMENT_POSITION_FOLLOWING)
        section = i;
    });
  return section;
}
function headingLines(text) {
  let fence = null;
  const lines = [];
  text.split('\n').forEach((line, i) => {
    const match = line.match(/^ {0,3}(`{3,}|~{3,})/);
    if (match) {
      if (!fence) fence = match[1];
      else if (match[1].startsWith(fence)) fence = null;
    } else if (!fence && /^ {0,3}#{1,6}\s/.test(line)) lines.push(i);
  });
  return lines;
}
function toggleMode() {
  hideFind();
  const text = value(),
    lines = headingLines(text);
  const section = raw ? lines.filter((line) => line <= cm.getCursor().line).length - 1 : sectionAtCursor();
  const focus = raw ? cm.getCursor() : null;
  const sourcePos = raw ? null : sourceLocation(text, lines, section);
  raw = !raw;
  body.classList.toggle('raw', raw);
  $('#edit').hidden = raw;
  $('#source').hidden = !raw;
  if (raw) {
    if (cm.getValue() !== text) {
      cm.setValue(text);
      cm.clearHistory();
    }
    cm.refresh();
    cm.focus();
    const target = lines[section] ?? 0;
    if (sourcePos) {
      cm.setCursor(sourcePos);
      cm.scrollIntoView(sourcePos, 80);
    } else if (cm.getCursor().line < target || cm.getCursor().line >= (lines[section + 1] ?? Infinity)) {
      cm.setCursor(target, 0);
      cm.scrollIntoView({ line: target, ch: 0 }, 80);
    }
  } else {
    const changed = text !== value();
    if (changed) setRich(text);
    editor.focus();
    const h = area().querySelectorAll('h1,h2,h3,h4,h5,h6')[section];
    if (!richLocation(focus, lines, section) && h && (changed || sectionAtCursor() !== section)) {
      getSelection().collapse(h, 0);
      h.scrollIntoView({ block: 'nearest' });
    }
  }
  update();
}
