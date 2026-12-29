for (const event of ['paste', 'drop', 'dragover'])
  document.addEventListener(
    event,
    async (e) => {
      if (event === 'paste' && !e.target.closest('#source,#edit')) return;
      const transfer = e.dataTransfer || e.clipboardData;
      if (!transfer || !Array.from(transfer.types).includes('Files')) return;
      e.preventDefault();
      e.stopImmediatePropagation();
      if (event === 'dragover') return;
      const notes = Array.from(transfer.files).filter((f) =>
        /\.(md|mdown|markdown|mkd|txt)$/i.test(f.name)
      );
      if (event === 'drop' && notes.length) {
        bridge.postMessageWithAdditionalObjects({ op: 'dropped', text: value(), id: '' }, notes);
        return;
      }
      const images = Array.from(transfer.files).filter((f) => f.type.startsWith('image/'));
      if (!images.length) {
        tip('使用「文件 → 打开」读取文档');
        return;
      }
      if (!homePage.hidden) enterWriter();
      await pasteFiles(images);
    },
    true
  );
