'use strict';
const glyphButton = (title, glyph) => {
  const b = document.createElement('button');
  b.title = title;
  b.setAttribute('aria-label', title);
  b.append(icon(glyph));
  return b;
};
for (const item of [
  ['undo', 'Undo2', '撤销'],
  ['redo', 'Redo2', '重做'],
  null,
  ['h1', 'Heading1', '一级标题'],
  ['h2', 'Heading2', '二级标题'],
  ['para', 'Pilcrow', '正文'],
  null,
  ['bold', 'Bold', '加粗'],
  ['italic', 'Italic', '斜体'],
  ['strike', 'Strikethrough', '删除线'],
  ['inline-code', 'CodeXml', '行内代码'],
  null,
  ['list', 'List', '列表'],
  ['check', 'ListChecks', '任务列表'],
  ['quote', 'Quote', '引用'],
  ['link', 'Link', '链接'],
  ['table', 'Table2', '表格'],
  ['image', 'Image', '插入图片'],
  null,
  ['find', 'Search', '查找'],
  ['focus', 'Scan', '专注模式 F8'],
]) {
  if (!item) {
    $('#ribbon').append(document.createElement('em'));
    continue;
  }
  const [cmd, glyph, name] = item,
    b = glyphButton(name, glyph);
  b.onmousedown = (e) => e.preventDefault();
  b.onclick = () => act(cmd);
  if (cmd === 'focus') b.id = 'focusTool';
  $('#ribbon').append(b);
}
