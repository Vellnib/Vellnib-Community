'use strict';
function clearExport() {
  parent.releasePrint(window.name);
  $('#print').classList.remove('preparing', 'picture');
  $('#print').style.removeProperty('left');
  $('#print').replaceChildren();
}
function loadRenderer(name, id) {
  if (document.getElementById(id)) return Promise.resolve();
  return new Promise((resolve, reject) => {
    const script = document.createElement('script');
    script.src = '/v/dist/js/' + name + '/' + name + '.min.js';
    script.onload = () => {
      script.id = id;
      resolve();
    };
    script.onerror = reject;
    document.head.append(script);
  });
}
async function bake(img, w, h, limit = 2400) {
  await img.decode();
  w = w || img.naturalWidth;
  h = h || img.naturalHeight;
  const canvas = document.createElement('canvas'),
    scale = Math.min(1, limit / Math.max(w, h));
  canvas.width = w * scale;
  canvas.height = h * scale;
  canvas.getContext('2d').drawImage(img, 0, 0, canvas.width, canvas.height);
  img.src = canvas.toDataURL();
  img.width = Math.min(620, canvas.width);
  img.removeAttribute('height');
}
async function renderExport(target, cmd) {
  if (cmd === 'print' || cmd === 'png' || cmd === 'jpeg') cmd = 'pdf';
  target.innerHTML = DOMPurify.sanitize(editor.vditor.lute.Md2HTML(value()), {
    USE_PROFILES: { html: true },
    FORBID_TAGS: ['style', 'form', 'audio', 'video', 'source', 'picture', 'button'],
    FORBID_ATTR: ['srcset', 'style', 'id', 'name'],
  });
  target.classList.add('preparing');
  if (cmd === 'plain') {
    for (const el of target.querySelectorAll('.language-math,.language-mermaid'))
      el.replaceWith(document.createTextNode(el.textContent));
    for (const img of target.querySelectorAll('img'))
      img.replaceWith(document.createTextNode(img.alt || '[图片]'));
    return target.innerText;
  }
  const missing = [];
  for (const img of target.querySelectorAll('img')) {
    try {
      if (
        !/^data:image\/(png|jpeg|webp|bmp|gif|avif);/i.test(img.src) &&
        new URL(img.src).origin !== location.origin
      )
        throw Error();
      if (cmd === 'pdf') await img.decode();
      else await bake(img);
    } catch {
      missing.push('图片');
      img.replaceWith(document.createTextNode('[图片未加载 ' + img.alt + ']'));
    }
  }
  const math = target.querySelectorAll('.language-math');
  if (math.length) {
    await loadRenderer('katex', 'vditorKatexScript');
    if (!$('#vditorKatexStyle')) {
      const link = document.createElement('link');
      link.rel = 'stylesheet';
      link.id = 'vditorKatexStyle';
      link.href = '/v/dist/js/katex/katex.min.css';
      await new Promise((r) => {
        link.onload = r;
        link.onerror = r;
        document.head.append(link);
      });
    }
    for (const el of math) {
      const block = el.tagName === 'DIV' || el.parentElement.tagName === 'PRE';
      const holder = document.createElement(block ? 'div' : 'span');
      try {
        katex.render(el.textContent, holder, {
          displayMode: block,
          output: cmd === 'pdf' ? 'html' : 'mathml',
          trust: false,
        });
        for (const a of holder.querySelectorAll('annotation')) a.remove();
        (el.parentElement.tagName === 'PRE' ? el.parentElement : el).replaceWith(holder);
      } catch {
        missing.push('公式');
      }
    }
  }
  const charts = target.querySelectorAll('.language-mermaid');
  if (charts.length) {
    await loadRenderer('mermaid', 'vditorMermaidScript');
    mermaid.initialize({
      startOnLoad: false,
      securityLevel: 'strict',
      flowchart: { htmlLabels: false },
      htmlLabels: false,
    });
    for (const el of charts) {
      try {
        const rendered = await mermaid.render(
          'export' + crypto.randomUUID().replaceAll('-', ''),
          el.textContent
        );
        const container = document.createElement(cmd === 'docx' ? 'p' : 'div');
        container.innerHTML = rendered.svg;
        const svg = container.querySelector('svg');
        if (cmd === 'docx') {
          const box = svg.viewBox.baseVal,
            img = new Image();
          svg.setAttribute('width', box.width);
          svg.setAttribute('height', box.height);
          img.src = 'data:image/svg+xml;charset=utf-8,' + encodeURIComponent(svg.outerHTML);
          await bake(img, box.width * 2, box.height * 2, 1800);
          container.replaceChildren(img);
        }
        (el.parentElement.tagName === 'PRE' ? el.parentElement : el).replaceWith(container);
      } catch {
        missing.push('流程图');
      }
    }
  }
  await document.fonts.ready;
  for (const a of target.querySelectorAll('a'))
    if (!/^(https?:|#|mailto:)/i.test(a.getAttribute('href') || '')) a.removeAttribute('href');
  if (missing.length) tip([...new Set(missing)].join('、') + '未能全部渲染，已保留占位或源码');
  if (cmd === 'pdf') {
    const copy = parent.mountPrint(window.name, target);
    await Promise.all([...copy.querySelectorAll('img')].map((img) => img.decode()));
    void copy.offsetHeight;
    await parent.document.fonts.ready;
    return '';
  }
  if (cmd === 'docx')
    return (
      '<!doctype html><html><head><meta charset="utf-8"></head><body>' + target.innerHTML + '</body></html>'
    );
  const title = document.createElement('title');
  title.textContent =
    target.querySelector('h1')?.textContent || currentPath?.split('\\').pop() || 'Vellnib 文档';
  if (cmd === 'bare')
    return (
      '<!doctype html><html lang="zh-CN"><head><meta charset="utf-8"><meta http-equiv="Content-Security-Policy" content="default-src &apos;none&apos;; img-src data:;">' +
      title.outerHTML +
      '</head><body>' +
      target.innerHTML +
      '</body></html>'
    );
  const css =
    'body{font:16px/1.8 "Segoe UI","Microsoft YaHei",sans-serif;max-width:800px;margin:44px auto;padding:0 28px;color:#292d33}h1,h2{border-bottom:1px solid #ddd;padding-bottom:.28em;line-height:1.35}table{border-collapse:collapse;width:100%}td,th{border:1px solid #ddd;padding:6px 12px;white-space:normal;overflow-wrap:anywhere;vertical-align:top}body{overflow-wrap:anywhere}pre,code,th{background:#f5f6f7}pre{white-space:pre-wrap;padding:16px}blockquote{margin-left:0;padding-left:16px;border-left:4px solid #ccc;color:#666}img,svg{max-width:100%;height:auto}a{color:#256e63}';
  return (
    '<!doctype html><html lang="zh-CN"><head><meta charset="UTF-8"><meta http-equiv="Content-Security-Policy" content="default-src \'none\'; img-src data:; style-src \'unsafe-inline\'"><meta name="viewport" content="width=device-width,initial-scale=1">' +
    title.outerHTML +
    '<style>' +
    css +
    '</style></head><body>' +
    target.innerHTML +
    '</body></html>'
  );
}
let preparing = false;
function prepareImageCapture() {
  const article = parent.document.getElementById('print');
  if (article.dataset.owner !== window.name) throw Error('导出内容已改变，请重新导出');
  article.classList.add('picture');
  article.style.left = Math.ceil(innerWidth) + 32 + 'px';
  const rect = article.getBoundingClientRect();
  return [Math.ceil(rect.width), Math.ceil(rect.height), Math.round(rect.left)];
}
async function exportPayload(f) {
  if (f.mode === 'text' || f.id === 'source') return value();
  const content = await renderExport($('#print'), f.mode === 'rich' ? 'docx' : f.id);
  if (f.id === 'epub3') {
    const title = document.createElement('title');
    title.textContent = $('#print h1')?.textContent || 'Vellnib 文档';
    return content.replace('</head>', () => title.outerHTML + '</head>');
  }
  return ['pdf', 'png', 'jpeg', 'print'].includes(f.id) ? '' : content;
}
async function exportNote(kind) {
  if (preparing) return;
  preparing = true;
  try {
    const fmt = kind === 'print' ? { id: 'print', mode: 'native' } : kind;
    const payload = await exportPayload(fmt);
    if (kind === 'print') {
      host('print');
      preparing = false;
    } else host('exportFile', payload, fmt.id);
  } catch (err) {
    finishExport();
    tip('无法准备导出文档，请检查图片与公式。');
  }
}
function finishExport() {
  preparing = false;
  clearExport();
  $('#progress').hidden = true;
  if (exportBox.open) exportBox.close();
}
