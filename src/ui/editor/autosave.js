let autoTimer,
  conflict = false;
function resetDoc() {
  folds.clear();
  outlineCache = [];
  clearTimeout(autoTimer);
  conflict = false;
  $('#float').hidden = true;
  setTimeout(() => syncCurrent(), 0);
}
function queueSave(changed, text) {
  clearTimeout(autoTimer);
  if (!changed || !prefs.auto || !currentPath || conflict) return;
  const path = currentPath;
  autoTimer = setTimeout(() => {
    if (
      currentPath === path &&
      value() === text &&
      !conflict &&
      prefs.auto &&
      !editor.vditor.wysiwyg.composingLock
    )
      host('auto', text, path);
  }, 3000);
}
function syncCurrent() {
  for (const b of fileBox.querySelectorAll('[data-id]')) {
    const on = b.title.toLowerCase() === currentPath?.toLowerCase();
    b.classList.toggle('active', on);
    if (on) {
      let parent = b.closest('details');
      while (parent) {
        parent.open = true;
        parent = parent.parentElement.closest('details');
      }
    }
  }
}
