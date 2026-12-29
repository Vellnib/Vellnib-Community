let treeMode = true,
  folder = null,
  queryTimer,
  searchId = 0,
  searchKind = '',
  pendingPicker = '';
const query = $('#query'),
  fileBox = $('#folder'),
  matches = $('#matches'),
  panel = $('#picker');
function icon(name) {
  const svg = lucide.createElement(lucide.icons[name]);
  svg.setAttribute('aria-hidden', 'true');
  return svg;
}
function visibleIds() {
  const patterns = prefs.exclude
    .split(',')
    .map((p) => p.trim())
    .filter(Boolean)
    .map(
      (p) =>
        new RegExp(
          '^' +
            p
              .replace(/[.+^$\{\}()|[\]\\]/g, '\\$&')
              .replace(/\*/g, '.*')
              .replace(/\?/g, '.') +
            '$',
          'i'
        )
    );
  const ids = [];
  folder.files.forEach((p, i) => {
    if (!prefs.txt && /\.txt$/i.test(p)) return;
    if (!patterns.some((r) => r.test(p.replaceAll('\\', '/')) || r.test(p.split('\\').pop()))) ids.push(i);
  });
  return ids;
}
function noteButton(id, label, hit) {
  const b = document.createElement('button'),
    p = folder.files[id];
  b.dataset.id = id;
  b.title = folder.dir.replace(/\\$/, '') + '\\' + p;
  const span = document.createElement('span');
  span.textContent = label;
  b.append(icon('FileText'), span);
  if (hit) {
    const snippet = document.createElement('small');
    snippet.textContent = hit.line + '  ' + hit.excerpt;
    b.append(snippet);
  }
  b.onclick = () =>
    bridge.postMessage({
      op: 'item',
      text: value(),
      id: folder.version + ':' + id + (hit ? ':' + hit.line : ''),
      query: hit ? query.value.trim() : '',
    });
  return b;
}
let treeRevision = 0;
function renderTree() {
  const generation = ++treeRevision;
  fileBox.replaceChildren();
  if (!folder) return;
  const dirs = new Map([['', fileBox]]),
    ids = visibleIds();
  let at = 0;
  function renderBatch() {
    if (generation !== treeRevision) return;
    const stop = Math.min(ids.length, at + 160);
    while (at < stop) {
      const i = ids[at++];
      const path = folder.files[i],
        parts = path.split('\\'),
        name = parts.pop();
      let parent = fileBox,
        key = '';
      if (treeMode)
        for (const part of parts) {
          key += part + '\\';
          if (!dirs.has(key)) {
            const details = document.createElement('details'),
              summary = document.createElement('summary');
            summary.append(icon('ChevronRight'), icon('Folder'), document.createTextNode(part));
            summary.title = part;
            details.append(summary);
            parent.append(details);
            dirs.set(key, details);
          }
          parent = dirs.get(key);
        }
      parent.append(noteButton(i, treeMode ? name : path));
    }
    if (at < ids.length) requestAnimationFrame(renderBatch);
    else syncCurrent();
  }
  if (!ids.length) fileBox.textContent = '没有匹配的文档';
  renderBatch();
}
function receiveFiles(m) {
  folder = m;
  $('#rootName').textContent = m.dir.split('\\').pop() || m.dir;
  $('#rootName').title = m.dir;
  if (!m.auto && $('#files').hidden) act('files');
  renderTree();
  if (pendingPicker) {
    openPicker(pendingPicker);
    pendingPicker = '';
  } else refreshSearch();
  if (m.skipped) tip('部分目录无法读取或列表已到 30000 个文件上限');
}
