const gridBox = $('#gridBox');
const dims = gridBox.querySelectorAll('input');
function gridSelect(c, r) {
  dims[0].value = c;
  dims[1].value = r;
  [...$('#grid').children].forEach((b, i) =>
    b.classList.toggle('chosen', i % 10 < c && Math.floor(i / 10) < r)
  );
}
for (let j = 0; j < 80; j++) {
  const b = document.createElement('button');
  b.type = 'button';
  b.tabIndex = -1;
  const c = (j % 10) + 1,
    r = Math.max(2, Math.floor(j / 10) + 1);
  b.title = c + ' 列 × ' + r + ' 行';
  b.onmouseenter = () => gridSelect(c, r);
  b.onclick = () => {
    gridSelect(c, r);
    gridBox.querySelector('form').requestSubmit();
  };
  $('#grid').append(b);
}
gridBox.querySelector('.bottom button').onclick = () => gridBox.close();
for (const d of dims) d.onchange = () => gridSelect(+dims[0].value, +dims[1].value);
gridBox.querySelector('form').onsubmit = (e) => {
  e.preventDefault();
  const c = +dims[0].value,
    r = +dims[1].value;
  const row = (t) => '|' + Array.from({ length: c }, (_, i) => ' ' + t(i) + ' |').join('') + '\n';
  gridBox.close();
  insertMarkdown(
    '\n' + row((i) => '列 ' + (i + 1)) + row(() => '---') + row(() => ' ').repeat(r - 1) + '\n'
  );
};
