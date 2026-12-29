bridge.addEventListener('message', ({ data: m }) => {
  if (m.type === 'hits' && +m.token === searchId && searchKind === 'search') {
    const visible = new Set(visibleIds()),
      hits = m.hits.filter((h) => visible.has(h.id));
    $('#total').textContent =
      hits.length +
      ' 行匹配' +
      (m.hits.length === 180 ? '，仅显示前 180 行' : '') +
      (m.skipped ? '，跳过 ' + m.skipped + ' 份文档' : '');
    matches.replaceChildren(...hits.map((h) => noteButton(h.id, folder.files[h.id], h)));
  }
  if (m.type === 'conflict') {
    conflict = true;
    tip('文件已在外部更改。自动保存已暂停，请手动保存或另存。');
  }
  if (m.type === 'saved') {
    conflict = false;
    syncCurrent();
    if (
      folder &&
      currentPath.startsWith(folder.dir + '\\') &&
      !folder.files.includes(currentPath.slice(folder.dir.length + 1))
    )
      host('scan', prefs.hidden ? '1' : '0');
  }
  if (m.type === 'jump') {
    if (!raw) toggleMode();
    cm.setCursor(m.line - 1, 0);
    cm.scrollIntoView({ line: m.line - 1, ch: 0 }, 120);
    findInSource(m.query || query.value, m.line - 1);
  }
});
