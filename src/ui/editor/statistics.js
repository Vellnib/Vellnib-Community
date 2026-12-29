'use strict';
let metric = Number(localStorage.metric) || 0,
  currentStats = [];
const statsBox = $('#metrics');
function countWords(s) {
  return (
    s.match(
      /[\p{Script=Han}\p{Script=Hiragana}\p{Script=Katakana}\p{Script=Hangul}]|[\p{Script=Latin}\p{N}]+/gu
    ) || []
  ).length;
}
const units = ['词', '字符', '字符（不含空格）', '行', '分钟'];
function refreshMetrics(text, plain) {
  const total = raw
    ? countWords(text.replace(/!\[([^\]]*)\]\([^)]*\)/g, '$1').replace(/\[([^\]]*)\]\([^)]*\)/g, '$1'))
    : countWords(plain);
  currentStats = [
    total,
    text.length,
    Array.from(text.replace(/\s/g, '')).length,
    text ? text.replace(/\n$/, '').split('\n').length : 0,
    Math.ceil(total / (prefs.speed || 400)),
  ];
  paintStats();
}
function paintStats() {
  if (!currentStats.length) return;
  const sel = getSelection(),
    selection = raw ? cm.getSelection() : area().contains(sel.anchorNode) ? sel.toString() : '';
  const n =
    metric === 0
      ? countWords(selection)
      : metric === 1
        ? selection.length
        : metric === 2
          ? selection.replace(/\s/g, '').length
          : metric === 3
            ? selection.split('\n').length
            : Math.ceil(countWords(selection) / prefs.speed);
  $('#count').textContent = (selection ? n + ' / ' : '') + currentStats[metric] + ' ' + units[metric];
  if (statsBox.hidden) return;
  statsBox.replaceChildren();
  for (const [i, unit] of units.entries()) {
    const b = document.createElement('button'),
      v = document.createElement('strong');
    b.textContent = i === 4 ? '预计阅读时间' : unit;
    b.classList.toggle('checked', i === metric);
    v.textContent = currentStats[i] + (i === 4 ? ' 分钟' : '');
    b.append(v);
    b.onclick = () => {
      metric = i;
      localStorage.metric = i;
      statsBox.hidden = true;
      paintStats();
    };
    statsBox.append(b);
  }
}
