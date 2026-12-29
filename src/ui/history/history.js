const vaultBox = $('#vault'),
  timeline = $('#timeline');
let entryId = null;
for (const b of document.querySelectorAll('[data-dismiss]')) b.onclick = () => b.closest('dialog').close();
$('#openLicenses').onclick = () => host('licenses');
function showTimeline(rows) {
  timeline.replaceChildren();
  entryId = null;
  $('#excerpt').textContent = '';
  $('#removeOne').disabled = $('#restoreOne').disabled = !rows.length;
  $('#removeOne').textContent = '删除此副本';
  for (const item of rows) {
    const b = document.createElement('button'),
      name = document.createElement('b'),
      time = document.createElement('small');
    name.textContent = (item.draft ? '恢复草稿 · ' : '') + item.name;
    time.textContent = item.when;
    b.append(name, time);
    b.onclick = () => {
      for (const other of timeline.children) other.classList.toggle('selected', other === b);
      entryId = item.id;
      $('#removeOne').textContent = '删除此副本';
      $('#excerpt').textContent = '读取中…';
      host('previewVersion', '', item.id);
    };
    timeline.append(b);
  }
  if (!vaultBox.open) vaultBox.showModal();
  if (rows.length) timeline.firstChild.click();
  else
    $('#excerpt').textContent =
      '暂无可恢复的版本。\n\n打开已保存文档并修改保存后，可在这里查看该文档之前的内容。意外退出留下的草稿也会显示在这里。';
}
$('#removeOne').onclick = () => {
  if (!entryId) return;
  if ($('#removeOne').textContent === '确认删除') host('removeVersion', '', entryId);
  else $('#removeOne').textContent = '确认删除';
};
$('#restoreOne').onclick = () => {
  if (entryId) {
    vaultBox.close();
    host('recover', value(), entryId);
  }
};
bridge.addEventListener('message', ({ data: m }) => {
  if (m.type === 'recoveryCount' || m.type === 'history') {
    $('#recoverBanner').hidden = $('#badge').hidden = !m.count;
    $('#badge').textContent = m.count;
  }
  if (m.type === 'draftSaved') {
    if (loaded && draftContent === value() && draftContent !== original) {
      draftReady = true;
      $('#status').textContent = '草稿已备份';
    }
  }
  if (m.type === 'history') showTimeline(m.rows);
  if (m.type === 'previewVersion' && entryId === m.id) $('#excerpt').textContent = m.text || '（空白文档）';
  if (m.type === 'listCleared') {
    recentNotes = [];
    $('#recent').replaceChildren();
    paintHome();
    tip('已清空最近记录，原文件保留');
  }
});
