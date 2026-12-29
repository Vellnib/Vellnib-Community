const commands = {
  '文件(F)': [
    ['起始页', 'home'],
    ['新建标签页', 'new', 'Ctrl+N'],
    ['新建窗口', 'newWindow', 'Ctrl+Shift+N'],
    ['打开文件（可多选）…', 'open', 'Ctrl+O'],
    ['打开文件夹…', 'folder'],
    ['快速打开…', 'quick', 'Ctrl+P'],
    ['重新打开关闭的文件', 'reopen', 'Ctrl+Shift+T'],
    null,
    ['保存', 'save', 'Ctrl+S'],
    ['另存为…', 'as', 'Ctrl+Shift+S'],
    ['从磁盘重新加载', 'reload'],
    ['在资源管理器中显示', 'openParent'],
    null,
    ['导入…', 'import'],
    ['导出…', 'exportCenter', 'Ctrl+Shift+E'],
    ['打印…', 'print'],
    null,
    ['历史与恢复…', 'history', 'Ctrl+Shift+H'],
    ['清空最近记录', 'clearList'],
    ['设置…', 'prefs', 'Ctrl+,'],
    ['关闭标签页', 'close', 'Ctrl+W'],
    ['关闭窗口', 'closeWindow', 'Ctrl+Shift+W'],
  ],
  '编辑(E)': [
    ['撤销', 'undo', 'Ctrl+Z'],
    ['重做', 'redo', 'Ctrl+Y'],
    null,
    ['剪切', 'cut', 'Ctrl+X'],
    ['复制', 'copy', 'Ctrl+C'],
    ['复制为 Markdown', 'copyMD', 'Ctrl+Shift+C'],
    ['复制为纯文本', 'plain'],
    ['复制为 HTML', 'copyHtml'],
    ['粘贴', 'paste', 'Ctrl+V'],
    ['粘贴为纯文本', 'pastePlain', 'Ctrl+Shift+V'],
    null,
    ['全选', 'all', 'Ctrl+A'],
    ['选中当前行', 'selectLine', 'Ctrl+L'],
    ['选中单词', 'word', 'Ctrl+D'],
    ['选中当前格式', 'scope', 'Ctrl+E'],
    ['跳至所选内容', 'jump', 'Ctrl+J'],
    null,
    ['查找…', 'find', 'Ctrl+F'],
    ['查找下一个', 'next', 'F3'],
    ['查找上一个', 'prev', 'Shift+F3'],
    ['替换…', 'replace', 'Ctrl+H'],
  ],
  '段落(P)': [
    ...['一', '二', '三', '四', '五', '六'].map((s, i) => [s + '级标题', 'h' + (i + 1), 'Ctrl+' + (i + 1)]),
    ['段落', 'para', 'Ctrl+0'],
    ['提升标题级别', 'promote', 'Ctrl+='],
    ['降低标题级别', 'demote', 'Ctrl+-'],
    null,
    ['表格…', 'table', 'Ctrl+T'],
    ['代码块', 'code', 'Ctrl+Shift+K'],
    ['公式块', 'formula', 'Ctrl+Shift+M'],
    ['引用', 'quote', 'Ctrl+Shift+Q'],
    null,
    ['有序列表', 'ordered-list', 'Ctrl+Shift+['],
    ['无序列表', 'list', 'Ctrl+Shift+]'],
    ['任务列表', 'check'],
    ['增加缩进', 'indent', 'Ctrl+['],
    ['减少缩进', 'outdent', 'Ctrl+]'],
    null,
    ['链接引用', 'ref'],
    ['脚注', 'footnote'],
    ['水平分割线', 'line'],
    ['内容目录', 'toc'],
  ],
  '格式(O)': [
    ['加粗', 'bold', 'Ctrl+B'],
    ['斜体', 'italic', 'Ctrl+I'],
    ['下划线', 'underline', 'Ctrl+U'],
    ['代码', 'inline-code', 'Ctrl+Shift+\x60'],
    ['删除线', 'strike', 'Alt+Shift+5'],
    ['高亮', 'highlight'],
    ['上标', 'sup'],
    ['下标', 'sub'],
    null,
    ['超链接', 'link', 'Ctrl+K'],
    ['图像…', 'image', 'Ctrl+Shift+I'],
    ['图片保存位置…', 'imagePrefs'],
    ['行内公式', 'inlineMath'],
    ['Mermaid 流程图', 'diagram'],
    null,
    ['清除格式', 'clear', 'Ctrl+\\'],
  ],
  '视图(V)': [
    ['显示 / 隐藏侧边栏', 'side', 'Ctrl+Shift+L'],
    ['大纲', 'outline', 'Ctrl+Shift+1'],
    ['文档列表', 'flat', 'Ctrl+Shift+2'],
    ['文件树', 'hierarchy', 'Ctrl+Shift+3'],
    ['搜索', 'search', 'Ctrl+Shift+F'],
    null,
    ['源代码模式', 'mode', 'Ctrl+/'],
    ['工具栏', 'toolbar'],
    null,
    ['专注模式', 'focus', 'F8'],
    ['打字机模式', 'typewriter', 'F9'],
    null,
    ['显示状态栏', 'bar'],
    ['字数统计窗口', 'stats'],
    null,
    ['切换全屏', 'fullscreen', 'F11'],
    ['保持窗口在最前端', 'pin'],
    null,
    ['实际大小', 'reset', 'Ctrl+Shift+0'],
    ['放大', 'bigger', 'Ctrl+Shift+='],
    ['缩小', 'smaller', 'Ctrl+Shift+-'],
    null,
    ['下一标签页', 'tabNext', 'Ctrl+Tab'],
    ['上一标签页', 'tabPrevious', 'Ctrl+Shift+Tab'],
  ],
  '主题(T)': [
    ['白纸', 'light'],
    ['暖笺', 'warm'],
    ['夜墨', 'dark'],
    ['书卷', 'book'],
    ['青瓷', 'jade'],
    null,
    ['自定义样式…', 'appearance'],
  ],
  '帮助(H)': [
    ['使用指南', 'help', 'F1'],
    ['Markdown 语法示例', 'examples'],
    ['快捷键', 'keyGuide'],
    null,
    ['关于 Vellnib 与隐私', 'about'],
  ],
};
const formats = [
  'headings',
  'bold',
  'italic',
  'strike',
  'link',
  'list',
  'ordered-list',
  'check',
  'quote',
  'line',
  'code',
  'inline-code',
  'table',
  'undo',
  'redo',
  'indent',
  'outdent',
];
const shortcuts = {};
let drop;
for (const [title, items] of Object.entries(commands)) {
  const group = document.createElement('div'),
    trigger = document.createElement('button'),
    panel = document.createElement('div');
  trigger.textContent = title.slice(0, 2);
  trigger.title = title;
  group.append(trigger, panel);
  $('header').append(group);
  panel.hidden = true;
  trigger.onclick = () => openMenu(panel);
  group.onmouseenter = () => {
    if (drop && drop !== panel) openMenu(panel);
  };
  shortcuts['Alt+' + title.at(-2)] = () => openMenu(panel);
  for (const item of items) {
    if (!item) {
      panel.append(document.createElement('hr'));
      continue;
    }
    const [label, cmd, key] = item,
      b = document.createElement('button');
    b.textContent = label;
    b.dataset.do = cmd;
    if (key) {
      const k = document.createElement('kbd');
      k.textContent = key;
      b.append(k);
      shortcuts[key] = () => act(cmd);
    }
    panel.append(b);
  }
}
function openMenu(panel) {
  const prev = drop;
  closeMenu();
  if (prev === panel) return;
  drop = panel;
  panel.hidden = false;
  panel.scrollTop = 0;
  fitMenu();
  panel.querySelectorAll('.hovered').forEach((node) => node.classList.remove('hovered'));
  const flags = {
    pin: isPinned,
    toolbar: prefs.toolbar,
    typewriter,
    flat: !treeMode && !$('#files').hidden,
    hierarchy: treeMode && !$('#files').hidden,
    mode: raw,
    bar: !$('footer').hidden,
    focus: focused,
    [theme]: true,
    outline: !$('#tree').hidden && !body.classList.contains('collapsed'),
    files: !$('#files').hidden && !body.classList.contains('collapsed'),
  };
  panel.querySelectorAll('button').forEach((b) => {
    b.classList.toggle('checked', !!flags[b.dataset.do]);
    b.disabled = raw && b.dataset.do === 'focus';
  });
}
function fitMenu() {
  if (!drop) return;
  const left = drop.parentElement.getBoundingClientRect().left;
  drop.style.left = Math.max(5 - left, Math.min(0, innerWidth - 6 - left - drop.offsetWidth)) + 'px';
}
window.addEventListener('resize', fitMenu);
function closeMenu() {
  if (drop) drop.hidden = true;
  drop = null;
}
