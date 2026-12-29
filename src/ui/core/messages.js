function loadEditorText(text) {
  hideFind();
  loaded = false;
  try {
    cm.setValue(text);
    cm.clearHistory();
    cm.scrollTo(0, 0);
    setRich(text);
  } finally {
    loaded = true;
  }
  if (raw) {
    cm.refresh();
    cm.focus();
  } else editor.focus();
}
function syncDocument(m) {
  const opening = m.type === 'load';
  if (opening) {
    resetDoc();
    clearTimeout(draftTimer);
  }
  currentPath = m.path;
  original = m.text;
  lastDirty = false;
  if (opening) loadEditorText(m.text);
  else if (!m.automatic) tip('已保存');
  recentNotes = m.recent;
  syncTitle(m);
  listFiles($('#recent'), m.recent, 'recent');
  update();
}
bridge.addEventListener('message', ({ data: m }) => {
  switch (m.type) {
    case 'load':
    case 'saved':
      syncDocument(m);
      break;
    case 'files':
      receiveFiles(m);
      break;
    case 'insert':
      if (raw) {
        cm.focus();
        cm.replaceSelection(m.text);
      } else {
        editor.focus();
        editor.insertMD(m.text);
      }
      break;
    case 'tip':
      tip(m.text);
      break;
    case 'close':
      act('close');
      break;
    case 'retryAuto': {
      const text = value();
      queueSave(text !== original, text);
      break;
    }
    case 'done':
      if (m.operation === 'exportFile') finishExport();
      break;
  }
});
