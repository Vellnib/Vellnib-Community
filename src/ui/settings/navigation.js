'use strict';
const imageDefaults = { mode: 'folder', folder: 'assets', library: '' };
const imageMode = form.elements.namedItem('imageMode'),
  subdir = $('#imageSubdir'),
  feedback = $('#prefsFeedback');
let imagePlan = { ...imageDefaults },
  imageLibrary = '',
  imageVersion = 0,
  editingVersion = 0;
let undoSettings = null,
  pendingApply = null,
  openingPlan = null;
function pageOf(id) {
  if (id === 'storage') measureStorage();
  for (const page of settings.querySelectorAll('.pages>div')) page.hidden = page.id !== id;
  for (const b of settings.querySelectorAll('[data-tab]')) {
    b.classList.toggle('active', b.dataset.tab === id);
    b.setAttribute('aria-pressed', b.dataset.tab === id);
  }
  settings.querySelector('.pages').scrollTop = 0;
}
for (const b of settings.querySelectorAll('[data-tab]')) b.onclick = () => pageOf(b.dataset.tab);
function prefsMessage(text = '', error = false) {
  feedback.hidden = !text;
  feedback.classList.toggle('error', error);
  feedback.querySelector('span').textContent = text;
  $('#undoDefaults').hidden = !undoSettings || error;
}
