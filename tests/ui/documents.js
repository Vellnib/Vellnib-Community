async function testHistory() {
  await pause(400);
  assert(value().endsWith('换行'), 'round trip');
  toggleMode();
  toggleMode();
  assert(value().endsWith('换行'), 'round trip 2');
  area().focus();
  getSelection().collapse(area().lastChild, area().lastChild.childNodes.length);
  document.execCommand('insertText', false, '再编辑');
  await pause(400);
  assert(value().includes('再编辑'), 'edit formatted ' + value());
  await pause(1280);
  assert(draftReady, 'missing draft');
  const confirmDraft = nextTest();
  postTest('checkRecovery');
  await confirmDraft;
  host('save', value());
  await pause(350);
  assert(original.includes('再编辑'), 'save');
  prefs.auto = true;
  toggleMode();
  cm.replaceRange('自动保存', { line: 0, ch: 4 });
  await pause(3700);
  assert(original.includes('自动保存'), 'auto save');
  prefs.auto = false;
  act('history');
  await pause(480);
  assert(vaultBox.open && timeline.children.length === 3, 'missing versions ' + timeline.children.length);
  assert($('#excerpt').textContent.includes('临时草稿内容'), 'draft preview');
  await capture('history');
  $('#removeOne').click();
  $('#removeOne').click();
  await pause(450);
  assert(
    timeline.children.length === 2 && $('#excerpt').textContent.includes('再编辑'),
    'delete or preview'
  );
  vaultBox.close();
  act('about');
  await capture('privacy');
  $('#infoSheet').close();
}

async function testPasteAndChart() {
  const canvas = document.createElement('canvas');
  canvas.width = 160;
  canvas.height = 60;
  const ctx = canvas.getContext('2d');
  ctx.fillStyle = '#237666';
  ctx.fillRect(0, 0, 160, 60);
  const data = new DataTransfer();
  data.items.add(
    new File([await new Promise((r) => canvas.toBlob(r))], 'paste.png', { type: 'image/png' })
  );
  cm.getInputField().dispatchEvent(
    new ClipboardEvent('paste', { clipboardData: data, bubbles: true, cancelable: true })
  );
  await pause(500);
  const pic = value().match(/!\[图片\]\(assets\/.*?\.png\)/)?.[0];
  assert(pic, 'paste ' + value());
  cm.setValue(
    '# 导出验证\n\n中文段落，包含 **强调** 和 $x^2$。\n\n| 条目 | 状态 |\n| --- | --- |\n| 保存 | 通过 |\n\n' +
      pic +
      '\n\n\x60\x60\x60mermaid\nflowchart LR\n  A[编辑] --> B[保存]\n\x60\x60\x60\n'
  );
  toggleMode();
  await pause(1400);
  await capture('imageCheck');
  assert(
    area().querySelector('img')?.naturalWidth === 160,
    'local image ' + area().querySelector('img')?.outerHTML
  );
  assert(area().querySelector('.language-mermaid svg'), 'chart');
  await capture('chart');
}

async function testExportFormats() {
  for (const [target, testOp] of [
    ['docx', 'docTest'],
    ['html', 'webTest'],
  ]) {
    const html = await renderExport($('#print'), target);
    assert(
      html.includes('data:image/png') && html.includes('<table') && html.includes('中文段落'),
      'export'
    );
    const p = nextTest();
    postTest(html, testOp);
    await p;
    clearExport();
  }
  assert(catalog.length === 25, 'missing export formats');
  for (const fmt of catalog) {
    const payload = await exportPayload(fmt);
    const p = nextTest();
    chrome.webview.postMessage({ op: 'allTest', text: payload, id: fmt.id });
    await p;
    clearExport();
  }
}

async function testLongDocument() {
  const article = $('#print');
  await renderExport(article, 'pdf');
  for (let i = 1; i <= 95; i++) {
    const para = document.createElement('p');
    para.textContent = '长文段落 ' + i + ' · 文字与图表';
    article.append(para);
  }
  const tail = document.createElement('div');
  tail.style.cssText = 'height:50px;background:#2a7d68';
  article.append(tail);
  parent.mountPrint(window.name, article);
  const waitLong = nextTest();
  postTest('longTest');
  await waitLong;
  clearExport();
  await renderExport($('#print'), 'pdf');
  await pause(320);
}

async function testRestoreAndPrint() {
  setRich(original);
  update();
  const savedPath = currentPath,
    savedText = value();
  act('history');
  await pause(420);
  $('#restoreOne').click();
  const restored = nextTest();
  postTest('verifyRestoredTab');
  await restored;
  assert(
    currentPath === savedPath && value() === savedText && value() === original,
    'source changed during recovery'
  );
  assert(recentNotes.length === 0, 'recent cleanup');
  postTest('print');
}
