'use strict';
const storageKinds = ['data', 'history', 'browser'];
const storageLabels = ['应用数据', '草稿与历史', '编辑器缓存'];
const storageDescriptions = [
  '最近文件、窗口状态和图片库设置',
  '自动恢复草稿和保存前的历史版本',
  'WebView2 运行组件、网页缓存和编辑偏好',
];
const noLocation = { data: '', history: '', browser: '' };
let storagePlan = { revision: 0, anchor: '', active: noLocation, plan: noLocation },
  openingStorageRevision = 0,
  openingStorage = noLocation,
  editStorage = noLocation;
function storagePaths(plan) {
  const base = plan.data || storagePlan.anchor;
  return [base, plan.history || base + '\\Versions', plan.browser || base + '\\WebView'];
}
function storageEqual(a, b) {
  return storageKinds.every((k) => a[k] === b[k]);
}
function storageChanged() {
  return !storageEqual(editStorage, openingStorage);
}
function storageSize(bytes) {
  if (bytes === 0) return '0 B';
  const power = Math.min(3, Math.floor(Math.log(bytes) / Math.log(1024)));
  return (
    Number((bytes / 1024 ** power).toFixed(power > 0 ? 1 : 0)) + ' ' + ['B', 'KiB', 'MiB', 'GiB'][power]
  );
}
const storageRows = storageKinds.map((key, index) => {
  const row = document.createElement('div');
  row.className = 'storageRow';
  row.innerHTML =
    '<div class="diskName"><strong></strong><small></small><span>计算中…</span></div><p></p><div class="diskPath"><output></output><button type="button">打开</button><button type="button">更改</button></div>';
  row.querySelector('strong').textContent = storageLabels[index];
  row.querySelector('p').textContent = storageDescriptions[index];
  const reset = document.createElement('button');
  reset.type = 'button';
  reset.textContent = index === 0 ? '恢复默认' : '跟随应用';
  reset.onclick = () => setStorageDraft({ ...editStorage, [key]: '' });
  const usage = row.querySelector('.diskName span');
  usage.before(reset);
  const [open, pick] = row.querySelectorAll('.diskPath button');
  open.setAttribute('aria-label', '打开当前' + storageLabels[index] + '目录');
  pick.setAttribute('aria-label', '更改' + storageLabels[index] + '目录');
  open.onclick = () => host('storage', 'open', index);
  pick.onclick = () => host('storage', 'pick', index);
  $('#storageList').append(row);
  return { row, reset, usage, open, output: row.querySelector('output'), flag: row.querySelector('small') };
});
function setStorageDraft(plan) {
  editStorage = { ...plan };
  const paths = storagePaths(plan),
    current = storagePaths(storagePlan.active);
  storageKinds.forEach((k, i) => {
    const { row, output, flag, open, reset } = storageRows[i],
      changed = paths[i] !== current[i];
    row.classList.toggle('moving', changed);
    output.textContent = paths[i];
    output.title = changed ? '当前使用 ' + current[i] + '\n下次使用 ' + paths[i] : current[i];
    flag.textContent = changed ? '待切换' : plan[k] ? '自定义' : i ? '跟随应用' : '默认';
    open.title = '打开当前目录  ' + current[i];
    reset.hidden = !plan[k];
  });
  let pending = !storageEqual(plan, storagePlan.active);
  const msg = $('#storageInfo');
  msg.replaceChildren(
    document.createTextNode(
      pending
        ? storageChanged()
          ? '应用后下次启动迁移，保留原目录。'
          : '已安排迁移，完全退出后重开生效。'
        : storagePlan.pending
          ? '点击「应用」取消迁移。'
          : storagePlan.info || '选择父目录后会创建专用子文件夹。'
    )
  );
  if (pending) {
    const undo = document.createElement('button');
    undo.type = 'button';
    undo.textContent = '撤销变更';
    undo.onclick = () => {
      setStorageDraft(storagePlan.active);
      prefsMessage();
    };
    msg.append(undo);
  }
}
function beginStorage() {
  openingStorageRevision = storagePlan.revision;
  openingStorage = { ...storagePlan.plan };
  setStorageDraft(openingStorage);
  $('#clearResult').textContent = '';
  resetClear();
}
function measureStorage() {
  host('storage', 'size');
}
const clearCacheButton = $('#clearDiskCache');
let clearTimer;
function resetClear() {
  clearTimeout(clearTimer);
  clearTimer = null;
  clearCacheButton.disabled = false;
  clearCacheButton.lastChild.textContent = '清理网页磁盘缓存';
}
$('#measureStorage').onclick = measureStorage;
clearCacheButton.onclick = () => {
  if (!clearTimer) {
    clearCacheButton.lastChild.textContent = '确认清理';
    clearTimer = setTimeout(resetClear, 4500);
    return;
  }
  clearTimeout(clearTimer);
  clearTimer = null;
  clearCacheButton.disabled = true;
  clearCacheButton.lastChild.textContent = '正在清理…';
  $('#clearResult').textContent = '';
  host('storage', 'clear');
};
bridge.addEventListener('message', ({ data: m }) => {
  if (m.type === 'storagePlan') {
    storagePlan = m;
    if (!settings.open) beginStorage();
  }
  if (m.type === 'storageUsage') {
    storageRows.forEach(({ usage }, i) => (usage.textContent = storageSize(m.sizes[i])));
    if (m.cleared) {
      resetClear();
      $('#clearResult').textContent = '已清理网页磁盘缓存';
    }
  }
  if (m.type === 'storagePicked' && settings.open) {
    prefsMessage();
    setStorageDraft({ ...editStorage, [storageKinds[m.index]]: m.path });
  }
  if (m.type === 'storageError' && settings.open) {
    resetClear();
    prefsMessage(m.message, true);
  }
});
