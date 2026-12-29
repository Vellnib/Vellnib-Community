const quickBox = $('#jumpBox'),
  quickInput = $('#jumpBox input');
let quickIndex = 0,
  quickChoices = [];
function paintQuick() {
  const q = quickInput.value.toLowerCase().trim(),
    list = $('#jumpList'),
    seen = new Set();
  const buffer = [];
  function push(path, op, id) {
    const key = path.toLowerCase(),
      name = path.split('\\').pop();
    if (seen.has(key) || !key.includes(q)) return;
    seen.add(key);
    buffer.push({
      path,
      name,
      id,
      op,
      rank: name.toLowerCase().startsWith(q) ? 0 : name.toLowerCase().includes(q) ? 1 : 2,
    });
  }
  recentNotes.forEach((path) => push(path, 'recent', path));
  if (folder)
    visibleIds().forEach((i) =>
      push(folder.dir.replace(/\\$/, '') + '\\' + folder.files[i], 'item', folder.version + ':' + i)
    );
  quickChoices = buffer.sort((a, b) => a.rank - b.rank).slice(0, 100);
  list.replaceChildren();
  quickIndex = 0;
  list.scrollTop = 0;
  if (!quickChoices.length) {
    const p = document.createElement('p');
    p.textContent = q ? '未找到匹配文档' : '打开文件或文件夹后，可在这里快速查找。';
    list.append(p);
  }
  quickChoices.forEach((entry, i) => {
    const b = document.createElement('button'),
      path = document.createElement('small'),
      title = document.createElement('span');
    title.textContent = entry.name;
    path.textContent = entry.path;
    b.title = entry.path;
    b.append(icon('FileText'), title, path);
    b.classList.toggle('active', i === 0);
    b.onclick = () => chooseQuick(i);
    list.append(b);
  });
}
function chooseQuick(i) {
  const e = quickChoices[i];
  if (!e) return;
  quickBox.close();
  if (e.path !== currentPath) host(e.op, value(), e.id);
}
quickInput.oninput = paintQuick;
quickInput.onkeydown = (e) => {
  if (e.isComposing) return;
  if (e.key === 'Enter') {
    e.preventDefault();
    chooseQuick(quickIndex);
    return;
  }
  if (!quickChoices.length || !['ArrowDown', 'ArrowUp'].includes(e.key)) return;
  e.preventDefault();
  const items = $('#jumpList').children;
  items[quickIndex].classList.remove('active');
  quickIndex = (quickIndex + items.length + (e.key === 'ArrowDown' ? 1 : -1)) % items.length;
  items[quickIndex].classList.add('active');
  items[quickIndex].scrollIntoView({ block: 'nearest' });
};
for (const b of quickBox.querySelectorAll('[data-open]'))
  b.onclick = () => {
    quickBox.close();
    act(b.dataset.open);
  };
