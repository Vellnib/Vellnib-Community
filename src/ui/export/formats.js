'use strict';
const exportBox = $('#exportDialog'),
  exportButton = $('#exportNow'),
  plugin = $('#pluginInfo');
let catalog = [],
  pluginVersion = '',
  available = [],
  selectedOutput,
  pluginBusy = false,
  importMode = false;
const descriptions = {
  pdf: '分页排版，适合打印和分享',
  html: '包含排版样式和嵌入图片',
  bare: '无正文样式，适合二次排版',
  png: '无损长图，适合截取文字',
  jpeg: '压缩长图，适合分享',
  plain: '仅保留可读文字',
  source: '保留当前 Markdown 源文',
  docx: '可编辑的 Word 文档',
  odt: '适用于 LibreOffice',
  rtf: '通用带格式文本',
  pptx: '按标题拆分演示文稿',
  epub3: '适合电子阅读器',
  latex: '用于后续编译排版',
  typst: '用于 Typst 排版',
  opml: '按标题组织大纲',
  org: 'Emacs 文档',
  rst: 'Sphinx 文档',
  textile: '轻量标记文本',
  asciidoc: '技术文档标记',
  gfm: 'GitHub 风格标记',
  mediawiki: '维基页面源码',
  dokuwiki: '知识库页面源码',
  jira: 'Jira 文本标记',
  json: 'Pandoc 抽象语法树',
  ipynb: 'Jupyter 笔记本',
};
const progress = document.createElement('div');
progress.id = 'progress';
progress.hidden = true;
document.body.append(progress);
function drawFormats() {
  if (!selectedOutput) return;
  const tabs = $('#exportTabs'),
    types = $('#exportTypes');
  tabs.replaceChildren();
  types.replaceChildren();
  types.scrollTop = 0;
  const groups = [...new Set(catalog.map((f) => f.group))];
  groups.forEach((group, i) => {
    const b = document.createElement('button');
    b.append(icon(['FileText', 'BookOpen', 'ListTree', 'CodeXml'][i]), document.createTextNode(group));
    b.classList.toggle('active', group === selectedOutput.group);
    b.setAttribute('aria-pressed', String(group === selectedOutput.group));
    b.onclick = () => {
      if (preparing) return;
      selectedOutput = catalog.find((f) => f.group === group);
      drawFormats();
    };
    tabs.append(b);
  });
  for (const f of catalog.filter((f) => f.group === selectedOutput.group)) {
    const b = document.createElement('button'),
      title = document.createElement('b'),
      text = document.createElement('small'),
      ext = document.createElement('span');
    b.dataset.format = f.id;
    title.textContent = f.title;
    text.textContent = descriptions[f.id];
    ext.textContent = '.' + f.ext;
    b.classList.toggle('chosen', f.id === selectedOutput.id);
    b.setAttribute('aria-pressed', f.id === selectedOutput.id);
    b.title = f.title + ' · ' + descriptions[f.id];
    b.append(title, ext, text);
    b.onclick = () => {
      if (preparing) return;
      selectedOutput = f;
      for (const other of types.children) {
        other.classList.toggle('chosen', other === b);
        other.setAttribute('aria-pressed', other === b);
      }
      paintPlugin();
    };
    types.append(b);
  }
  paintPlugin();
  if (exportBox.open && !importMode) {
    tabs.querySelector('.active')?.scrollIntoView({ block: 'nearest' });
    types.querySelector('.chosen')?.scrollIntoView({ block: 'nearest' });
  }
}
function paintPlugin() {
  const f = selectedOutput;
  if (preparing) return;
  if (!f) {
    exportButton.disabled = true;
    exportButton.textContent = '正在检测…';
    return;
  }
  const builtin = f.mode === 'native' && !importMode,
    ready = builtin || Boolean(pluginVersion && (importMode || available.includes(f.id)));
  plugin.hidden = builtin;
  $('#pluginInfo b').textContent = pluginBusy
    ? '正在检测 Pandoc…'
    : ready
      ? 'Pandoc ' + pluginVersion + ' 已就绪'
      : pluginVersion
        ? '需要更新 Pandoc'
        : '需要安装 Pandoc 3 或更高版本';
  $('#pluginInfo p').textContent = ready
    ? '文档在本机转换。'
    : '安装 Windows 版后点击「重新检测」，也可选择解压后的 pandoc.exe。';
  $('#getPlugin').hidden = ready;
  $('#exportHint').textContent = importMode
    ? '导入为新文档，保留原文件'
    : builtin
      ? '内置格式 · 无需插件'
      : f.mode === 'text'
        ? '转换为标记文本，图片保留引用'
        : '复杂排版可能与原稿不同';
  exportButton.disabled = pluginBusy || preparing || !ready;
  exportButton.textContent = importMode ? '继续导入' : ready ? '导出 .' + f.ext : '等待组件';
  $('#retryPlugin').disabled = $('#choosePlugin').disabled = pluginBusy;
  $('#exportDialog .formats').hidden = importMode;
  $('#exportTitle').textContent = importMode ? '文档导入组件' : '导出文档';
}
function checkPlugin(which = 'catalog') {
  if (pluginBusy || preparing) return;
  pluginBusy = true;
  paintPlugin();
  host(which);
}
function showExports(asImport = false) {
  if (preparing) return;
  importMode = asImport;
  exportBox.classList.toggle('importing', asImport);
  $('#exportTitle').textContent = asImport ? '文档导入组件' : '导出文档';
  if (!exportBox.open) exportBox.showModal();
  if (catalog.length) drawFormats();
  checkPlugin();
}
$('#getPlugin').onclick = () => host('installPlugin');
$('#choosePlugin').onclick = () => checkPlugin('choosePlugin');
$('#retryPlugin').onclick = () => checkPlugin();
$('#closeExports').onclick = () => {
  if (!preparing) exportBox.close();
};
exportBox.oncancel = (e) => {
  if (preparing) e.preventDefault();
};
exportButton.onclick = async () => {
  if (!selectedOutput || exportButton.disabled || preparing) return;
  if (importMode) {
    exportBox.close();
    act('import');
    return;
  }
  localStorage.lastExport = selectedOutput.id;
  exportButton.disabled = true;
  exportButton.textContent = '正在准备…';
  $('#retryPlugin').disabled = $('#choosePlugin').disabled = true;
  await exportNote(selectedOutput);
};
bridge.addEventListener('message', ({ data: m }) => {
  if (m.type === 'formatsReady') {
    catalog = m.formats;
    selectedOutput = catalog.find((f) => f.id === localStorage.lastExport) || catalog[0];
  }
  if (m.type === 'catalog') {
    pluginBusy = false;
    catalog = m.formats;
    available = m.available;
    pluginVersion = m.version;
    selectedOutput =
      catalog.find((f) => f.id === (selectedOutput?.id || localStorage.lastExport)) || catalog[0];
    if ($('#exportTypes').childElementCount) paintPlugin();
    else drawFormats();
  }
  if (m.type === 'needsImport') showExports(true);
  if (m.type === 'working') {
    if (exportBox.open) exportButton.textContent = m.text;
    progress.textContent = m.text;
    progress.hidden = false;
  }
  if (m.type === 'done' && ['catalog', 'choosePlugin'].includes(m.operation) && pluginBusy) {
    pluginBusy = false;
    paintPlugin();
  }
});
window.addEventListener('focus', () => {
  if (exportBox.open && !pluginVersion && !pluginBusy && !preparing)
    setTimeout(() => {
      if (exportBox.open && !pluginVersion) checkPlugin();
    }, 350);
});
