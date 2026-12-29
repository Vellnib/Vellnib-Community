// Map plain text back to its Markdown line within the current section.
// Fall back to the enclosing heading when the source contains only syntax.
function sourceLocation(text, headings, section) {
  const sel = getSelection();
  if (!area().contains(sel.anchorNode) || sel.anchorNode.nodeType !== 3) return null;
  const part = sel.anchorNode.nodeValue.replace(/\u200b/g, '');
  if (!part.trim()) return null;
  const src = text.split('\n'),
    start = headings[section] || 0,
    end = headings[section + 1] ?? src.length;
  const offset = sel.anchorNode.nodeValue.slice(0, sel.anchorOffset).replace(/\u200b/g, '').length;
  const probe = part.slice(0, offset).split('\n').pop() + part.slice(offset).split('\n')[0];
  if (!probe.trim()) return null;
  for (let line = start; line < end; line++) {
    const at = src[line].indexOf(probe);
    if (at >= 0) return { line, ch: at + part.slice(0, offset).split('\n').pop().length };
  }
  return null;
}
function richLocation(cursor, lines, section) {
  const line = cm.getLine(cursor.line);
  if (!line?.trim()) return false;
  const hs = area().querySelectorAll('h1,h2,h3,h4,h5,h6');
  const start = hs[section],
    end = hs[section + 1];
  const walker = document.createTreeWalker(area(), NodeFilter.SHOW_TEXT);
  while (walker.nextNode()) {
    const node = walker.currentNode;
    if (end?.contains(node)) break;
    if (start && !(start.compareDocumentPosition(node) & Node.DOCUMENT_POSITION_FOLLOWING)) continue;
    if (node.parentElement.closest('[contenteditable=false],.vditor-wysiwyg__preview')) continue;
    const t = node.nodeValue.replace(/\u200b/g, '');
    if (!t.trim()) continue;
    const begin = line.indexOf(t);
    if (begin < 0 || cursor.ch < begin || cursor.ch > begin + t.length) continue;
    let distance = cursor.ch - begin,
      offset = 0;
    while (distance > 0 && offset < node.length) if (node.nodeValue[offset++] !== '\u200b') distance--;
    getSelection().collapse(node, offset);
    node.parentElement.scrollIntoView({ block: 'nearest' });
    return true;
  }
  return false;
}
