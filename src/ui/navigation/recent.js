let recentNotes = [];
function listFiles(el, paths, action) {
  const key = JSON.stringify([action, currentPath, paths]);
  if (el._listKey === key && el.childElementCount === paths.length) return;
  el._listKey = key;
  const top = el.scrollTop;
  el.replaceChildren();
  paths.forEach((p, i) => {
    const b = document.createElement('button');
    const parts = p.split('\\');
    let n = 1;
    while (
      n < parts.length &&
      paths.some((q) => q !== p && q.split('\\').slice(-n).join('\\') === parts.slice(-n).join('\\'))
    )
      n++;
    const label = document.createElement('span');
    label.textContent = parts.slice(-n).join(' / ');
    b.append(icon('FileText'), label);
    b.title = p;
    b.classList.toggle('active', p === currentPath);
    b.onclick = () => host(action, value(), action === 'recent' ? p : i);
    el.append(b);
  });
  el.scrollTop = top;
}
