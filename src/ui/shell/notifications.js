function tip(text, actionLabel, action) {
  const box = $('#toast');
  clearTimeout(timer);
  const msg = document.createElement('span');
  msg.textContent = text;
  msg.title = text;
  box.replaceChildren(msg);
  if (action) {
    const b = document.createElement('button');
    b.textContent = actionLabel;
    b.onmousedown = (e) => e.preventDefault();
    b.onclick = () => {
      box.hidden = true;
      action();
    };
    box.append(b);
  }
  box.hidden = false;
  timer = setTimeout(() => (box.hidden = true), action ? 4800 : 2600);
}
