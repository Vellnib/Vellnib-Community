function fillSettings(values, images) {
  showPrefs(values);
  showImages(images);
  for (const k of hotkeys) k.field.removeAttribute('aria-invalid');
}
function openSettings(id) {
  if (settings.open) return;
  undoSettings = null;
  pendingApply = null;
  prefsMessage();
  beginStorage();
  openingPlan = { ...imagePlan };
  editingVersion = imageVersion;
  fillSettings({ ...prefs, theme }, imagePlan);
  form.dispatchEvent(new Event('change'));
  pageOf(id);
  settings.showModal();
  settings.querySelector('[data-tab].active').focus({ preventScroll: true });
  settings.querySelector('.pages').scrollTop = 0;
}
function prefsFromForm() {
  const result = { keys: {} };
  for (const name of Object.keys(basePrefs)) {
    const input = form.elements.namedItem(name);
    if (!input) continue;
    result[name] =
      input.type === 'checkbox'
        ? input.checked
        : input.type === 'number'
          ? input.valueAsNumber
          : input.value;
  }
  for (const k of hotkeys) result.keys[k.cmd] = k.field.value;
  return result;
}
$('#defaults').onclick = () => {
  if (!undoSettings)
    undoSettings = { prefs: prefsFromForm(), images: pendingImages(), storage: { ...editStorage } };
  setStorageDraft({ data: '', history: '', browser: '' });
  fillSettings(basePrefs, imageDefaults);
  form.dispatchEvent(new Event('change'));
  prefsMessage('已填入全部默认值。点击「应用」后生效。');
};
$('#undoDefaults').onclick = () => {
  if (!undoSettings) return;
  setStorageDraft(undoSettings.storage);
  fillSettings(undoSettings.prefs, undoSettings.images);
  form.dispatchEvent(new Event('change'));
  undoSettings = null;
  prefsMessage();
};
for (const b of form.querySelectorAll('[value=cancel]'))
  b.onclick = () => {
    if (!pendingApply) settings.close('cancel');
  };
settings.addEventListener('cancel', (e) => {
  if (pendingApply) e.preventDefault();
});
settings.addEventListener('close', () => {
  if (settings.open) return;
  undoSettings = null;
  pendingApply = null;
  openingPlan = null;
  focusBody();
});
