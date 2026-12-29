cm.on('change', schedule);
const editor = new Vditor('edit', {
  mode: 'wysiwyg',
  icon: '',
  lang: 'zh_CN',
  cdn: '/v',
  height: '100%',
  width: '100%',
  toolbar: formats,
  cache: { enable: false },
  placeholder: '',
  undoDelay: 180,
  tab: '    ',
  preview: {
    maxWidth: 800,
    hljs: { style: 'github' },
    markdown: { sanitize: true, mark: true, toc: true, footnotes: true, sup: true, sub: true },
  },
  customWysiwygToolbar(type, container) {
    container.dataset.kind = type;
    for (const b of container.querySelectorAll('button[aria-label]')) {
      const title = b.getAttribute('aria-label').split('<')[0];
      b.title = title;
      b.setAttribute('aria-label', title);
      b.classList.remove('vditor-tooltipped');
    }
    // Ordinary text should never open Vditor's paragraph movement / removal panel.
    container.querySelectorAll('[data-type="up"],[data-type="down"]').forEach((el) => el.remove());
    if (['block', 'heading', 'li', 'blockquote', 'footnotes-block', 'vditor-toc'].includes(type)) {
      container.replaceChildren();
    }
  },
  input: schedule,
  after: () =>
    setTimeout(() => {
      applyTheme(theme);
      area().spellcheck = false;
      area().addEventListener('input', schedule);
      area().addEventListener('compositionend', schedule);
      area().addEventListener('change', schedule);
      const begin = () => {
        setupWorkspace();
        setupDesktop();
        host('ready', '', prefs.resume ? 'resume' : '');
      };
      if (document.readyState === 'loading')
        document.addEventListener('DOMContentLoaded', begin, { once: true });
      else begin();
    }, 0),
});
