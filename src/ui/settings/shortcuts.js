const defaultKeys = { ...shortcuts };
const configurable = ['mode', 'save', 'find', 'quick', 'side', 'search', 'prefs', 'as', 'open', 'new'];
const hotkeys = configurable.map((cmd) => {
  const button = $('header [data-do="' + cmd + '"]');
  const label = document.createElement('label'),
    field = document.createElement('input');
  label.textContent = button.firstChild.nodeValue.replace('…', '');
  field.name = 'key-' + cmd;
  field.readOnly = true;
  field.onkeydown = (e) => {
    if (e.key === 'Tab' || e.key === 'Escape') return;
    e.preventDefault();
    if (!(e.ctrlKey || e.altKey) || !/^Key[A-Z]$/.test(e.code)) return;
    field.value =
      (e.altKey ? 'Alt+' : '') +
      (e.ctrlKey ? 'Ctrl+' : '') +
      (e.shiftKey ? 'Shift+' : '') +
      e.code.slice(-1);
  };
  label.append(field);
  $('#keyList').append(label);
  return { cmd, field, kbd: button.lastChild, defaultKey: button.lastChild.textContent };
});
