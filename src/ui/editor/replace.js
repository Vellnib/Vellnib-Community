$('#replace').addEventListener('click', (e) => {
  if (!e.target.dataset.action) return;
  const q = $('#find input').value,
    replacement = $('#replace input').value;
  if (!q) return;
  if (!raw) {
    toggleMode();
    act('replace');
    $('#find input').value = q;
    find(0);
    tip('已切换到源码进行替换');
  }
  const pos = index;
  find(0);
  index = Math.min(pos, findHits.length - 1);
  if (!findHits.length) return;
  const all = e.target.dataset.action === 'all';
  cm.operation(() => {
    for (const hit of all ? findHits.slice().reverse() : [findHits[index]])
      cm.replaceRange(replacement, ...hit);
  });
  find(0);
});
$('#replace input').onkeydown = (e) => {
  if (e.key === 'Escape') act('hideFind');
  else if (e.key === 'Enter') $('#replace button').click();
};
