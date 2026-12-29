function openPicker(kind) {
  if (!folder) {
    pendingPicker = kind;
    host('folder', value());
    return;
  }
  const previous = query.value;
  act('files');
  query.value = previous;
  searchKind = kind;
  panel.hidden = matches.hidden = false;
  fileBox.hidden = true;
  panel
    .querySelectorAll('button')
    .forEach((b) => b.classList.toggle('active', b.dataset.do === (kind === 'quick' ? 'byName' : kind)));
  query.placeholder = kind === 'quick' ? '输入文件名' : '在文件夹内搜索正文';
  query.focus();
  query.select();
  refreshSearch();
}
function hidePicker() {
  panel.hidden = matches.hidden = true;
  fileBox.hidden = false;
  searchKind = '';
  query.value = '';
  clearTimeout(queryTimer);
  searchId++;
}
function refreshSearch() {
  if (!searchKind || !folder) return;
  const text = query.value.trim();
  matches.replaceChildren();
  clearTimeout(queryTimer);
  searchId++;
  if (searchKind === 'quick') {
    const ids = visibleIds().filter((i) => folder.files[i].toLowerCase().includes(text.toLowerCase()));
    $('#total').textContent = ids.length + ' 个匹配文件' + (ids.length > 200 ? '，显示前 200 个' : '');
    ids.slice(0, 200).forEach((i) => matches.append(noteButton(i, folder.files[i])));
  } else {
    $('#total').textContent = text ? '正在查找…' : '输入关键词搜索磁盘上的文件';
    if (text) queryTimer = setTimeout(() => host('search', text, searchId), 230);
  }
}
query.oninput = refreshSearch;
$('#files').addEventListener('keydown', (e) => {
  const list = [...$('#files').querySelectorAll('button[data-id],summary')].filter(
    (x) => x.getClientRects().length
  );
  const i = list.indexOf(e.target);
  let dest;
  if (e.key === 'Escape') {
    hidePicker();
    editor.focus();
    return;
  }
  if (e.key === 'ArrowDown') dest = list[i + 1];
  if (e.key === 'ArrowUp') dest = list[i - 1] || (!panel.hidden ? query : null);
  if (e.key === 'Enter' && e.target === query) {
    list[0]?.click();
    return;
  }
  if (e.key === 'ArrowRight' && e.target.tagName === 'SUMMARY') {
    if (e.target.parentElement.open) dest = list[i + 1];
    else e.target.parentElement.open = true;
  }
  if (e.key === 'ArrowLeft' && i >= 0) {
    if (e.target.tagName === 'SUMMARY' && e.target.parentElement.open) e.target.parentElement.open = false;
    else dest = e.target.parentElement.parentElement.closest('details')?.firstChild;
    if (e.target.tagName === 'BUTTON') dest = e.target.closest('details')?.firstChild;
  }
  if (dest) {
    e.preventDefault();
    dest.focus();
  }
});
