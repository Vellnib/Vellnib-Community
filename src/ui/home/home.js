const homePage = $('#startPage');
const now = new Date(),
  day = now.toLocaleDateString('zh-CN', { month: 'long', day: 'numeric', weekday: 'long' });
$('#today').textContent = day;
for (const [name, glyph, sub, template] of [
  ['日常随笔', 'Feather', '记录想法与灵感', '# ' + day + '\n\n## 今日所见\n\n\n\n## 随想\n\n'],
  [
    '会议纪要',
    'MessagesSquare',
    '议题、决策与跟进',
    '# 会议纪要\n\n' +
      day +
      '\n\n## 讨论事项\n\n- \n\n## 会议结论\n\n\n\n## 下一步\n\n| 任务 | 负责人 | 截止日期 |\n| --- | --- | --- |\n| 待办事项 | 待定 | 待定 |\n',
  ],
  [
    '任务清单',
    'ListChecks',
    '安排今天的计划',
    '# 今日计划\n\n## 优先处理\n\n- [ ] 第一项任务\n- [ ] 第二项任务\n\n## 稍后跟进\n\n- [ ] 待确认\n',
  ],
]) {
  const b = glyphButton(name, glyph),
    t = document.createElement('strong'),
    d = document.createElement('small');
  t.textContent = name;
  d.textContent = sub;
  b.append(t, d);
  b.onclick = () => {
    if (!body.classList.contains('home') || value() !== '' || currentPath) return;
    enterWriter();
    setRich(template);
    update();
    focusBody();
  };
  $('#templates').append(b);
}
function paintHome() {
  const holder = $('#homeNotes'),
    key = JSON.stringify(recentNotes.slice(0, 8));
  if (holder.dataset.recent === key) return;
  holder.dataset.recent = key;
  holder.replaceChildren();
  $('#clearButton').hidden = !recentNotes.length;
  $('#homeLabel').textContent = recentNotes.length ? '最近文档' : '快速入门';
  for (const p of recentNotes.slice(0, 8)) {
    const b = glyphButton(p, 'FileText'),
      name = document.createElement('span'),
      dir = document.createElement('small');
    name.textContent = p.split('\\').pop();
    dir.textContent = p.split('\\').slice(-2, -1)[0] || '';
    b.append(name, dir, icon('ChevronRight'));
    b.onclick = () => host('recent', value(), p);
    holder.append(b);
  }
  if (!recentNotes.length) {
    for (const [name, glyph, action] of [
      ['Vellnib 使用指南', 'BookOpen', 'help'],
      ['Markdown 语法示例', 'FileCode', 'examples'],
    ]) {
      const b = glyphButton(name, glyph);
      b.append(document.createTextNode(name), icon('ChevronRight'));
      b.onclick = () => act(action);
      holder.append(b);
    }
  }
}
