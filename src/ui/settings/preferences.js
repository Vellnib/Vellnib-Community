'use strict';
const settings = $('#prefs'),
  form = settings.querySelector('form');
const basePrefs = {
  resume: false,
  speed: 400,
  font: '微软雅黑',
  size: 16,
  width: '800',
  height: '1.78',
  numbers: true,
  toolbar: false,
  hidden: false,
  txt: true,
  auto: false,
  exclude: '',
  accent: '#126d64',
  colorOn: false,
  css: '',
  theme: 'light',
  keys: {},
};
const prefs = { ...basePrefs, ...JSON.parse(localStorage.prefs || '{}'), theme };
let typewriter = false,
  savedKeys = {};
function showPrefs(data) {
  for (const key in basePrefs) {
    const input = form.elements.namedItem(key);
    if (!input) continue;
    if (input.type === 'checkbox') input.checked = data[key];
    else input.value = data[key];
  }
  for (const k of hotkeys) k.field.value = data.keys[k.cmd] || k.defaultKey;
}
function applyPrefs() {
  body.style.setProperty('--size', prefs.size + 'px');
  body.style.setProperty('--lineHeight', prefs.height);
  body.style.setProperty('--measure', prefs.width + 'px');
  body.style.setProperty('--font', '"' + prefs.font + '"');
  if (prefs.colorOn) body.style.setProperty('--accent', prefs.accent);
  else body.style.removeProperty('--accent');
  cm.setOption('lineNumbers', prefs.numbers);
  const rules = new CSSStyleSheet();
  rules.replaceSync(prefs.css);
  let css = '';
  for (const r of rules.cssRules) {
    if (r.type !== 1 || !/^[a-z0-9,: >+-]+$/i.test(r.selectorText)) continue;
    const props = [...r.style].filter(
      (n) =>
        /^(color|background-color|font-.+|text-.+|letter-spacing|line-height|margin.*|border.*|padding.*)$/.test(
          n
        ) && !r.style.getPropertyValue(n).includes('url(')
    );
    css +=
      r.selectorText
        .split(',')
        .map((s) => '#edit .vditor-reset ' + s.trim())
        .join(',') +
      '{' +
      props.map((n) => n + ':' + r.style.getPropertyValue(n) + '!important').join(';') +
      '}\n';
  }
  $('#userStyle').textContent = css;
  for (const key of Object.keys(savedKeys)) delete shortcuts[key];
  savedKeys = {};
  for (const k of hotkeys) {
    if (prefs.keys[k.cmd] === 'Ctrl+Shift+O' && k.cmd === 'quick') delete prefs.keys[k.cmd];
    delete shortcuts[k.defaultKey];
  }
  for (const k of hotkeys) {
    const key = prefs.keys[k.cmd] || k.defaultKey;
    k.kbd.textContent = key;
    savedKeys[key] = shortcuts[key] = () => act(k.cmd);
  }
  $('#toggleSide').title = '切换侧边栏  ' + hotkeys.find((k) => k.cmd === 'side').kbd.textContent;
  $('#viewSwitch').title = '切换编辑模式  ' + hotkeys.find((k) => k.cmd === 'mode').kbd.textContent;
  const settingsKey = hotkeys.find((k) => k.cmd === 'prefs').kbd.textContent;
  $('.menuEnd [data-do=prefs]').title =
    '设置 ' + settingsKey + (shortcuts['Alt+Ctrl+S'] ? '' : ' 或 Ctrl+Alt+S');
  for (const cmd of ['quick', 'new', 'open', 'save']) {
    const key = hotkeys.find((k) => k.cmd === cmd).kbd.textContent;
    const button = $(
      '.menuEnd [data-do="' + cmd + '"],.createRow [data-do="' + cmd + '"],#docLine [data-do="' + cmd + '"]'
    );
    button.title = button.title.split(' ')[0] + ' ' + key;
    if (cmd === 'quick') button.querySelector('kbd').textContent = key.replaceAll('+', ' ');
    if (cmd === 'new') $('#addTab').title = '新建标签页 ' + key;
  }
  $('#float').hidden = true;
  cm.refresh();
}
