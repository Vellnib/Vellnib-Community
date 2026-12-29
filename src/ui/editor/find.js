let index = 0,
  findHits = [];
function syncFindPosition() {
  const line = $('#docLine');
  if (line.offsetHeight)
    $('main').style.setProperty('--find-top', line.offsetTop + line.offsetHeight + 7 + 'px');
}
const findLayout = new ResizeObserver(syncFindPosition);
findLayout.observe($('#docLine'));
findLayout.observe($('#tabLine'));
function hideFind() {
  $('#replace').hidden = true;
  $('#find').hidden = true;
  CSS.highlights.clear();
}
function find(step) {
  const q = $('#find input').value,
    found = [];
  CSS.highlights.clear();
  if (q && raw) {
    const search = cm.getSearchCursor(q, CodeMirror.Pos(0, 0), true);
    while (search.findNext()) found.push([search.from(), search.to()]);
  } else if (q) {
    const w = document.createTreeWalker(area(), NodeFilter.SHOW_TEXT);
    const pattern = new RegExp(q.replace(/[.*+?^$()|[\]\\]/g, '\\$&'), 'gi');
    while (w.nextNode()) {
      const n = w.currentNode;
      if (!n.parentElement.getClientRects().length) continue;
      for (const m of n.data.matchAll(pattern)) {
        const r = new Range();
        r.setStart(n, m.index);
        r.setEnd(n, m.index + m[0].length);
        found.push(r);
      }
    }
  }
  findHits = found;
  index = step ? (index + step + found.length) % (found.length || 1) : 0;
  $('#find span').textContent = q ? (found.length ? index + 1 + ' / ' + found.length : '0 / 0') : '';
  for (const b of document.querySelectorAll('#find [data-do=prev],#find [data-do=next],#replace button'))
    b.disabled = !found.length;
  if (!found.length) return;
  if (raw) {
    cm.setSelection(...found[index]);
    cm.scrollIntoView(found[index][0], 90);
  } else {
    CSS.highlights.set('match', new Highlight(found[index]));
    const r = found[index].getBoundingClientRect();
    if (
      r.top < ($('#replace').hidden ? $('#find') : $('#replace')).getBoundingClientRect().bottom + 8 ||
      r.bottom > innerHeight - 40
    )
      found[index].startContainer.parentElement.scrollIntoView({ block: 'center' });
  }
}
$('#find input').oninput = () => find(0);
