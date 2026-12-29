async function testRelaunch() {
  assert(phase === 'restart' && !$('#recoverBanner').hidden, 'no previous draft');
  await capture('relaunch');
  $('#recoverBanner').click();
  await pause(410);
  assert($('#excerpt').textContent.includes('跨进程恢复验证'), 'relaunch preview');
  $('#restoreOne').click();
  await pause(400);
  assert(value().includes('跨进程恢复验证') && !currentPath, 'relaunch content');
  setRich('');
  update();
  act('history');
  await pause(350);
  $('#removeOne').click();
  $('#removeOne').click();
  await pause(400);
  vaultBox.close();
  act('home');
  await pause(380);
  assert(!homePage.hidden && $('#recoverBanner').hidden, 'home reset');
  const checkpoint = nextTest();
  postTest('relaunchVerified');
  await checkpoint;
}

async function testTemplates() {
  await capture('home');
  $('#templates button:nth-child(2)').click();
  await pause(190);
  assert(value().includes('会议纪要') && homePage.hidden, 'template failed');
  await capture('meeting');
  setRich('');
  update();
  act('outline');
  await capture('blank');
}

async function testWideTables() {
  const testWidth =
    '# 工作记录\n\n## 本机验收\n\n| 检查 | 结果 |\n| --- | --- |\n| 正文排版 | ' +
    '长中文段落需要在正文区域自动换行，同时支持 English words、表格、链接和代码。'.repeat(4) +
    ' |\n| 文件标识 | \`' +
    'AB1234'.repeat(33) +
    '\` |\n| 链接 | https://example.org/' +
    'abcdef'.repeat(40) +
    ' |\n';
  setRich(testWidth);
  await pause(230);
  const table = area().querySelector('table'),
    pane = area().parentElement;
  const verifyTable = () => {
    const box = getComputedStyle(area()),
      limit = area().clientWidth - parseFloat(box.paddingLeft) - parseFloat(box.paddingRight);
    assert(
      table.clientWidth <= limit + 2 && pane.scrollWidth <= pane.clientWidth + 2,
      'overflow ' + table.clientWidth + '/' + limit + ' pane ' + pane.scrollWidth + '/' + pane.clientWidth
    );
    assert(table.querySelector('td:nth-child(2)').offsetHeight > 55, 'no wrapping');
  };
  update();
  verifyTable();
  await capture('wrapped');
  const widen = nextTest();
  postTest('wide');
  await widen;
  await pause(450);
  verifyTable();
  await capture('wideTable');
  const shrink = nextTest();
  postTest('resetSize');
  await shrink;
  await pause(320);
  verifyTable();
  const page = document.querySelector('main');
  page.style.maxWidth = '395px';
  await pause(100);
  verifyTable();
  page.style.maxWidth = '';
  assert(value() === testWidth, 'table edited by layout');
  const wideTitle = '| ' + '项目 | '.repeat(13);
  setRich(wideTitle + '\n| ' + '--- | '.repeat(13) + '\n| ' + '123456789012345 | '.repeat(13) + '\n');
  await pause(240);
  const many = area().querySelector('table');
  assert(
    many && many.clientWidth <= area().clientWidth && many.scrollWidth > many.clientWidth,
    'wide table local scroll'
  );
  const pop = editor.vditor.wysiwyg.popover;
  setRich('第一段\n\n第二段\n\n第三段');
  area().focus();
  getSelection().collapse(area().querySelectorAll('p')[1].firstChild, 1);
  document.dispatchEvent(new Event('selectionchange'));
  area().dispatchEvent(new KeyboardEvent('keyup', { key: 'ArrowDown', bubbles: true }));
  await pause(430);
  assert(
    pop.querySelectorAll('[data-type=up],[data-type=down]').length === 0 && !pop.getClientRects().length,
    'move panel visible ' + pop.outerHTML.slice(0, 200)
  );
  const mockPanel = document.createElement('div');
  mockPanel.innerHTML =
    '<button data-type="up"></button><button data-type="down"></button><button></button>';
  editor.vditor.options.customWysiwygToolbar('block', mockPanel);
  assert(mockPanel.childElementCount === 0, 'unexpected paragraph controls');
  mockPanel.innerHTML = '<button data-type="up"></button><button data-type="table"></button>';
  editor.vditor.options.customWysiwygToolbar('table', mockPanel);
  assert(
    mockPanel.childElementCount === 1 && mockPanel.firstChild.dataset.type === 'table',
    'table controls'
  );
  await capture('paragraph');
}

async function testPandocDetection() {
  const pending = nextTest();
  postTest('plugin');
  await pending;
  assert(catalog.length === 25 && !pluginVersion, 'plugin missing mode');
  selectedOutput = catalog.find((f) => f.id === 'docx');
  drawFormats();
  exportBox.showModal();
  assert(exportButton.disabled && !$('#getPlugin').hidden, 'plugin prompt');
  await capture('pluginMissing');
  $('#retryPlugin').click();
  for (let i = 0; pluginBusy && i < 100; i++) await pause(100);
  assert(pluginVersion && !exportButton.disabled, 'plugin retry');
  await capture('exportRich');
  exportBox.close();
  selectedOutput = catalog[0];
  key('KeyE', 'e', true);
  assert(exportBox.open, 'export shortcut');
  for (let i = 0; pluginBusy && i < 100; i++) await pause(100);
  await capture('exportCenter');
  exportBox.close();
}

async function testInputCommands() {
  setRich('# 测试\n\n第一句话\n\n定位到当前段落。\n');
  getSelection().collapse(area().querySelectorAll('p')[1].firstChild, 4);
  toggleMode();
  assert(cm.getCursor().line === 4 && cm.getCursor().ch === 4, 'locate source');
  cm.setCursor(2, 3);
  toggleMode();
  assert(
    getSelection().anchorOffset === 3 && getSelection().anchorNode.textContent.includes('第一句'),
    'locate rich'
  );
  setRich('');
  key('KeyP', 'p');
  assert(quickBox.open, 'quick shortcut');
  quickBox.close();
  key('KeyT', 't');
  assert(gridBox.open, 'table shortcut');
  gridSelect(4, 5);
  await capture('grid');
  gridBox.querySelector('form').requestSubmit();
  await pause(270);
  assert(
    area().querySelectorAll('tr').length === 5 && area().querySelectorAll('th').length === 4,
    'table inserted: ' + value()
  );
  setRich('');
  editor.focus();
  getSelection().collapse(area(), 0);
  editor.focus();
  document.execCommand('insertText', false, '标题测试');
  await pause(230);
  format('h1');
  await pause(250);
  assert(value().startsWith('# 标题测试'), 'heading: ' + value());
  key('Digit0', '0');
  await pause(220);
  assert(!value().startsWith('#'), 'paragraph ' + value());
  setRich('中文加粗测试');
  let r = new Range(),
    n = area().firstChild.firstChild;
  r.setStart(n, 2);
  r.setEnd(n, 4);
  const sel = getSelection();
  sel.removeAllRanges();
  sel.addRange(r);
  key('KeyB', 'b');
  await pause(300);
  assert(value().includes('**加粗**'), 'bold: ' + value());
  setRich('文字样式');
  sel.selectAllChildren(area().querySelector('p'));
  key('KeyU', 'u');
  await pause(240);
  assert(value().includes('<u>文字样式</u>'), 'underline ' + value());
  key('Slash', '/');
  assert(raw, 'shortcut mode');
  cm.setValue(
    '# 试一试\n\n- [x] 第一步\n\n| 一 | 二 |\n| --- | --- |\n| a | b |\n\n\x60\x60\x60js\nlet i=0;\n\x60\x60\x60\n\n$x^2$'
  );
  key('Slash', '/');
  await pause(600);
  assert(area().querySelector('table') && area().querySelector('input'), 'table and checkbox');
  await capture('formats');
}

async function testGuideModes() {
  // UI activation and tab reuse run in --test-details. Keep this formatting fixture in one editor.
  setRich('');
  original = '';
  const guideLoaded = nextTest();
  postTest('guideFixture');
  await guideLoaded;
  await pause(550);
  assert(value().includes('Vellnib 使用指南'), 'help: ' + value());
  const md = value();
  await capture('rich');
  $('#tree .fold').click();
  assert($('#tree').children[1].hidden, 'fold');
  $('#tree .fold').click();
  assert(!$('#tree').children[1].hidden, 'unfold');
  act('stats');
  assert(!statsBox.hidden && statsBox.children.length === 5, 'stats');
  await capture('stats');
  act('stats');
  $('header>div:nth-child(5)>button').click();
  await capture('viewMenu');
  closeMenu();
  const first = area().querySelector('p').firstChild;
  let chosen = new Range();
  chosen.setStart(first, 0);
  chosen.setEnd(first, Math.min(first.length, 10));
  getSelection().removeAllRanges();
  getSelection().addRange(chosen);
  prefs.toolbar = true;
  showFloat();
  assert(!$('#float').hidden, 'selection toolbar');
  await capture('toolbar');
  prefs.toolbar = false;
  getSelection().collapse(first, 0);
  act('mode');
  assert(raw && value() === md, 'markdown view');
  await capture('source');
  cm.replaceRange(' · 中文', { line: 0, ch: 8 });
  const changed = value();
  act('mode');
  assert(value() === changed && area().querySelector('h1').textContent.includes('中文'), 'edited source');
  act('dark');
  await capture('dark');
}

async function testPreferences() {
  act('light');
  act('prefs');
  await capture('settings');
  form.elements.namedItem('size').value = 18;
  form.querySelector('[value=ok]').click();
  await pause(150);
  assert(!settings.open && prefs.size === 18, 'prefs save');
  act('prefs');
  $('#defaults').click();
  form.querySelector('[value=ok]').click();
  await pause(150);
  assert(prefs.size === 16, 'prefs restore');
}

async function testWorkspaceSearch() {
  postTest('folderTest');
  await pause(400);
  assert(folder?.files.length === 3 && fileBox.querySelector('details'), 'nested files');
  key('KeyP', 'p');
  quickInput.value = '开会';
  paintQuick();
  assert(quickChoices.length === 1, 'file lookup');
  await capture('quick');
  quickBox.close();
  act('search');
  query.value = '文件检索';
  refreshSearch();
  await pause(650);
  assert(matches.querySelector('button small')?.textContent.includes('文件检索'), 'search');
  assert(value() === '' && !raw, 'blank editor before search navigation');
  matches.querySelector('button').click();
  await pause(500);
  assert(raw && cm.getSelection() === '文件检索', 'search navigation');
  act('replace');
  $('#find input').value = '检索';
  find(0);
  $('#replace input').value = '查找';
  $('#replace button').click();
  assert(value().includes('文件查找'), 'replace');
  act('hideFind');
  toggleMode();
  hidePicker();
  fileBox.querySelector('details').open = true;
  await capture('tree');
  postTest('disk');
}
