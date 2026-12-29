'use strict';
const $ = (s) => document.querySelector(s),
  body = document.body,
  bridge = chrome.webview;
const cm = CodeMirror($('#source'), {
  mode: 'markdown',
  lineNumbers: true,
  lineWrapping: true,
  styleActiveLine: true,
  indentUnit: 4,
  tabSize: 4,
  extraKeys: { Tab: (c) => c.replaceSelection('    ') },
});
lucide.createIcons();
let raw = false,
  loaded = false,
  original = '',
  richInput = '',
  richBaseline = '',
  lastDirty = false,
  timer,
  updateTimer,
  currentPath;
let theme = localStorage.theme || 'light',
  words = 0,
  letters = 0,
  focused = false;
