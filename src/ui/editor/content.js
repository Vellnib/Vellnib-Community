const host = (op, text = '', id = '') => bridge.postMessage({ op, text, id: String(id) });
const area = () => editor.vditor.wysiwyg.element;
function value() {
  if (raw) return cm.getValue();
  const md = editor.getValue();
  return md === richBaseline ? richInput : md;
}
function setRich(text) {
  editor.setValue(text, true);
  richInput = text;
  richBaseline = editor.getValue();
  area().scrollTop = 0;
  area().parentElement.scrollTop = 0;
}
