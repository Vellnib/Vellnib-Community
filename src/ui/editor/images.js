'use strict';
// Keep the original file URI in Markdown. srcset is only a rendering hint for the
// editor. The native handler accepts generated images under chosen library roots.
function previewLibraryLink(src) {
  if (
    !/^file:\/\/\/[a-z]:\/(?:[^?#]*\/)?(?:vellnib|moyin)-[\da-f]{32}\.(?:png|jpe?g|gif|bmp|webp|avif)$/i.test(
      src || ''
    )
  )
    return '';
  return '/.vellnib-media?file=' + encodeURIComponent(src);
}
function previewOneImage(img) {
  const src = previewLibraryLink(img.getAttribute('src'));
  if (src) img.setAttribute('srcset', src);
  else if (img.getAttribute('srcset')?.startsWith('/.vellnib-media?file=')) img.removeAttribute('srcset');
}
const imagePreviewObserver = new MutationObserver((changes) => {
  for (const change of changes) {
    if (change.type === 'attributes') {
      if (change.target.tagName === 'IMG') previewOneImage(change.target);
      continue;
    }
    for (const node of change.addedNodes) {
      if (node.nodeType !== 1) continue;
      if (node.tagName === 'IMG') previewOneImage(node);
      else for (const img of node.querySelectorAll('img[src^="file:" i]')) previewOneImage(img);
    }
  }
});
imagePreviewObserver.observe($('#edit'), {
  childList: true,
  subtree: true,
  attributes: true,
  attributeFilter: ['src'],
});
DOMPurify.addHook('uponSanitizeAttribute', (node, attr) => {
  if (node.tagName === 'IMG' && attr.attrName === 'src') {
    const url = previewLibraryLink(attr.attrValue);
    if (url) attr.attrValue = url;
  }
});
let pasteBusy = false;
async function pasteFiles(images) {
  if (pasteBusy) {
    tip('正在保存图片，请稍后再试');
    return;
  }
  if (
    images.some(
      (i) => !/^image\/(png|jpeg|bmp|gif|webp|avif)$/i.test(i.type) || !i.size || i.size > 24 * 1024 * 1024
    )
  ) {
    tip('请选择 24 MB 以内的 PNG、JPEG、GIF、WebP、BMP 或 AVIF 图片');
    return;
  }
  pasteBusy = true;
  try {
    for (const image of images) {
      const path = currentPath;
      const data = await new Promise((resolve, reject) => {
        const reader = new FileReader();
        reader.onload = () => resolve(reader.result);
        reader.onerror = reader.onabort = reject;
        reader.readAsDataURL(image);
      });
      if (path !== currentPath) break;
      const ok = await new Promise((resolve) => {
        let inserted = false;
        const ack = ({ data: m }) => {
          if (m.type === 'insertImages') inserted = true;
          if (m.type === 'done' && m.operation === 'pasteImage') {
            bridge.removeEventListener('message', ack);
            resolve(inserted);
          }
        };
        bridge.addEventListener('message', ack);
        host('pasteImage', data, path || '');
      });
      if (!ok) break;
    }
  } catch {
    tip('图片读取失败，请检查图片能否正常打开。');
  } finally {
    pasteBusy = false;
  }
}
bridge.addEventListener('message', ({ data: m }) => {
  if (m.type === 'imageError') {
    tip(m.message, '图片设置', () => act('imagePrefs'));
    return;
  }
  if (m.type !== 'insertImages') return;
  if (m.path !== currentPath) {
    tip('文档已切换，图片保存在 ' + m.folder);
    return;
  }
  if (!homePage.hidden) enterWriter();
  insertMarkdown(m.text);
  update();
  tip('图片已保存到 ' + m.folder, '打开位置', () => host('imageReveal'));
});
