const folds = new Set();
function foldOutline(headings) {
  const buttons = Array.from($('#tree').children);
  let hiddenBy = 7;
  for (const [i, b] of buttons.entries()) {
    const level = Number(headings[i].tagName[1]),
      key = i + '-' + b.title;
    if (level <= hiddenBy) hiddenBy = 7;
    b.hidden = level > hiddenBy;
    if (!headings[i + 1] || Number(headings[i + 1].tagName[1]) <= level) continue;
    const collapsed = folds.has(key);
    if (collapsed && !b.hidden) hiddenBy = level;
    const arrow = document.createElement('span');
    arrow.className = 'fold';
    arrow.title = collapsed ? '展开子标题' : '折叠子标题';
    arrow.append(icon(collapsed ? 'ChevronRight' : 'ChevronDown'));
    arrow.onclick = (e) => {
      e.stopPropagation();
      if (collapsed) folds.delete(key);
      else folds.add(key);
      outlineCache = [];
      lastOutlineSource = '';
      update();
    };
    b.prepend(arrow);
  }
}
