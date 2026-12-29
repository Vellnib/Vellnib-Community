function pendingImages() {
  return { mode: imageMode.value, folder: subdir.value.trim() || 'assets', library: imageLibrary };
}
function showImages(plan) {
  imageLibrary = plan.library;
  imageMode.value = plan.mode;
  subdir.value = plan.folder;
  drawImagePath();
}
function subdirValid(name) {
  return (
    !!name &&
    name.length <= 80 &&
    !/[<>:"/\\|?*\x00-\x1f]|\.$/.test(name) &&
    !/^(con|prn|aux|nul|com[1-9]|lpt[1-9])(?:\.|$)/i.test(name)
  );
}
function drawImagePath() {
  const { mode, folder, library } = pendingImages(),
    fixed = mode === 'library';
  const split = (currentPath || '').lastIndexOf('\\'),
    parent = currentPath ? currentPath.slice(0, split) : '文档所在目录';
  const stem = currentPath ? currentPath.slice(split + 1).replace(/\.[^.]*$/, '') : '文档名';
  const bad = mode === 'folder' && !subdirValid(folder);
  let path = fixed ? library : parent;
  if (mode === 'folder') path += '\\' + folder;
  if (mode === 'sidecar') path += '\\' + stem + '.assets';
  $('#imagePrefix').textContent = fixed || currentPath ? '保存到' : '保存位置示例';
  $('#imageDestination').textContent = bad ? '文件夹名称无效' : path || '请先选择图片库文件夹';
  $('#imageHint').textContent = bad
    ? '请使用单个文件夹名，不含斜杠、冒号等特殊字符。'
    : fixed
      ? '使用本机绝对路径。跨电脑分享时建议导出为 HTML 或 PDF。'
      : !currentPath
        ? '第一次插入图片时，请先为文档选择保存位置。'
        : mode === 'beside'
          ? '使用相对路径。移动文档时请带上同目录的图片。'
          : '首次插入时自动建目录。移动文档时请一并带上图片文件夹。';
  $('#imageOpen').hidden = !!bad || !path || (!fixed && !currentPath);
  subdir.setAttribute('aria-invalid', String(bad));
}
