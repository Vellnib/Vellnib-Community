function setApplying(data) {
  pendingApply = data;
  for (const btn of form.querySelectorAll('button')) btn.disabled = !!data;
  form.querySelector('.panes').inert = !!data;
  form.querySelector('[value=ok]').textContent = data ? '应用中…' : '应用';
}
function commitPrefs(next) {
  const scan = prefs.hidden !== next.hidden;
  try {
    localStorage.prefs = JSON.stringify(next);
  } catch {
    setApplying(null);
    prefsMessage('无法保存设置，请检查本机可用空间。', true);
    return;
  }
  Object.assign(prefs, next);
  if (theme !== prefs.theme) applyTheme(prefs.theme);
  applyPrefs();
  setApplying(null);
  settings.close('ok');
  if (scan) host('scan', prefs.hidden ? '1' : '0');
  else if (folder) {
    renderTree();
    refreshSearch();
  }
  update();
}
form.onsubmit = (e) => {
  e.preventDefault();
  if (pendingApply) return;
  for (const name of ['size', 'speed']) {
    const input = form.elements.namedItem(name);
    if (!input.value || !input.validity.valid) {
      pageOf('write');
      input.focus();
      prefsMessage(
        (name === 'size' ? '字号' : '阅读速度') +
          '请输入 ' +
          input.min +
          ' 到 ' +
          input.max +
          ' 之间的整数。',
        true
      );
      return;
    }
  }
  const used = new Set([
    ...Object.keys(defaultKeys).filter((v) => !hotkeys.some((h) => h.defaultKey === v)),
    'Ctrl+C',
    'Ctrl+X',
    'Ctrl+V',
    'Ctrl+R',
    'Ctrl+T',
    'Ctrl+W',
    'Ctrl+Shift+O',
  ]);
  for (const k of hotkeys) {
    k.field.removeAttribute('aria-invalid');
    if (used.has(k.field.value)) {
      pageOf('keys');
      k.field.setAttribute('aria-invalid', 'true');
      k.field.focus();
      prefsMessage(k.field.value + ' 已被占用，请换一组快捷键。', true);
      return;
    }
    used.add(k.field.value);
  }
  const plan = pendingImages();
  if (plan.mode === 'folder' && !subdirValid(plan.folder)) {
    pageOf('images');
    subdir.focus();
    prefsMessage('请为图片子文件夹填写有效名称。', true);
    return;
  }
  if (plan.mode !== 'folder' && !subdirValid(plan.folder)) plan.folder = 'assets';
  if (plan.mode === 'library' && !plan.library) {
    pageOf('images');
    $('#imageBrowse').focus();
    prefsMessage('请先选择图片库文件夹。', true);
    return;
  }
  const next = prefsFromForm();
  const changeImages = ['mode', 'library', 'folder'].some((k) => plan[k] !== openingPlan[k]);
  if (storageChanged()) {
    setApplying(next);
    bridge.postMessage({
      op: 'imageApply',
      text: plan.mode,
      id: String(editingVersion),
      folder: plan.folder,
      library: plan.library,
      ...editStorage,
      storageRevision: String(openingStorageRevision),
      changeImages: changeImages ? '1' : '0',
    });
  } else if (changeImages) {
    setApplying(next);
    requestPlan('imageApply', plan);
  } else commitPrefs(next);
};
bridge.addEventListener('message', ({ data: m }) => {
  if (m.type === 'imagePlan') {
    imagePlan = { mode: m.mode, folder: m.folder, library: m.library };
    imageVersion = m.revision;
    if (m.warning) tip('图片设置读取失败，已暂用文档旁的 assets 文件夹。');
  }
  if (m.type === 'libraryPicked' && settings.open) {
    imageLibrary = m.path;
    imageMode.value = 'library';
    changeChoice();
  }
  if (m.type === 'storageApplyError' && pendingApply) {
    setApplying(null);
    pageOf('storage');
    prefsMessage(m.message, true);
  }
  if (m.type === 'imageApplied' && pendingApply) {
    commitPrefs(pendingApply);
    if (m.storageApplied)
      tip(m.pending ? '位置已记录。完全退出并重新打开 Vellnib 后迁移。' : '已取消目录变更。');
  }
  if (m.type === 'imageSettingsError' && settings.open) {
    setApplying(null);
    pageOf('images');
    prefsMessage(m.message, true);
  }
  if (m.type === 'done' && m.operation === 'imageApply' && pendingApply) {
    setApplying(null);
    prefsMessage('暂时无法保存设置，请稍后再试。', true);
  }
});
