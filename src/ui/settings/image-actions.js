function changeChoice() {
  if (feedback.classList.contains('error')) prefsMessage();
  drawImagePath();
}
for (const input of imageMode) input.onchange = changeChoice;
subdir.onpointerdown = () => {
  imageMode.value = 'folder';
  changeChoice();
};
subdir.oninput = () => {
  imageMode.value = 'folder';
  changeChoice();
};
$('#imageBrowse').onclick = () => host('imageBrowse');
function requestPlan(op, plan) {
  bridge.postMessage({
    op,
    text: plan.mode,
    id: String(editingVersion),
    folder: plan.folder,
    library: plan.library,
  });
}
$('#imageOpen').onclick = () => requestPlan('imageOpen', pendingImages());
