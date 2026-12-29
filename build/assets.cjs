'use strict';
const fs = require('node:fs'),
  path = require('node:path'),
  { webViewSdk } = require('./webview.cjs');
const { Resvg } = require('@resvg/resvg-js');

function installAssets(dest) {
  const copy = (src, tar) => fs.cpSync(src, path.join(dest, tar), { recursive: true });
  const sdk = webViewSdk();
  const refs = ['Core', 'WinForms'].map((x) => 'Microsoft.Web.WebView2.' + x + '.dll');
  for (const dll of refs) copy(path.join(sdk, 'lib/net462', dll), dll);
  copy(path.join(sdk, 'runtimes/win-x64/native/WebView2Loader.dll'), 'WebView2Loader.dll');
  for (const file of ['NOTICE.txt', 'LICENSE.txt']) copy(path.join(sdk, file), 'licenses/WebView2-' + file);
  for (const mod of ['vditor', 'lucide', 'codemirror'])
    copy('node_modules/' + mod + '/LICENSE', 'licenses/' + mod + '.txt');
  copy('notices', 'licenses');
  copy('LICENSE', 'licenses/Vellnib-Community.txt');
  copy('THIRD_PARTY.md', 'licenses/Components.txt');
  copy('node_modules/vditor/dist/js/highlight.js/LICENSE', 'licenses/HighlightJS.txt');
  copy('node_modules/dompurify/dist/purify.min.js', 'ui/purify.js');
  copy('node_modules/dompurify/LICENSE', 'licenses/DOMPurify.txt');
  const v = 'node_modules/vditor/dist/';
  for (const part of [
    'index.css',
    'index.min.js',
    'css/content-theme',
    'images',
    'js/icons',
    'js/i18n/zh_CN.js',
    'js/lute',
    'js/highlight.js',
    'js/katex',
    'js/mermaid',
  ])
    copy(v + part, 'ui/v/dist/' + part);
  for (const src of [
    'lib/codemirror.css',
    'lib/codemirror.js',
    'mode/markdown/markdown.js',
    'addon/selection/active-line.js',
    'addon/search/searchcursor.js',
  ])
    copy('node_modules/codemirror/' + src, 'ui/cm/' + path.basename(src));
  const bundle = path.join(dest, 'ui/v/dist/index.min.js');
  // Use SVG text consistently with export. HTML labels inherit rich-text margins and clip CJK glyphs.
  const vditorSource = fs.readFileSync(bundle, 'utf8');
  if (!vditorSource.includes('securityLevel:"loose"') || !vditorSource.includes('flowchart:{htmlLabels:!0'))
    throw Error('Review Mermaid integration after Vditor update');
  fs.writeFileSync(
    bundle,
    vditorSource
      .replace('securityLevel:"loose"', 'securityLevel:"strict",htmlLabels:!1')
      .replace('flowchart:{htmlLabels:!0', 'flowchart:{htmlLabels:!1')
  );
  copy('node_modules/lucide/dist/umd/lucide.min.js', 'ui/lucide.js');
}

function createIcon(out) {
  const png = new Resvg(fs.readFileSync('src/ui/assets/mark.svg'), { fitTo: { mode: 'width', value: 256 } })
    .render()
    .asPng();
  const header = Buffer.from('00000100010000000000010020000000000016000000', 'hex');
  header.writeUInt32LE(png.length, 14);
  const icon = path.join(out, 'checks', 'app.ico');
  fs.writeFileSync(icon, Buffer.concat([header, png]));
  return icon;
}
module.exports = { installAssets, createIcon };
