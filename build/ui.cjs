'use strict';
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const files = require('./ui-files.json');
const version = require('./version.cjs');
const root = path.resolve(__dirname, '../src/ui');
const load = (name) => fs.readFileSync(path.join(root, name), 'utf8');

// Compose static pages at build time. The WebView can keep its strict CSP and existing resource URLs.
function renderPage(name, chain = []) {
  if (chain.includes(name)) throw Error('Recursive page include: ' + name);
  const html = load(name).replace(
    /<!-- include ([a-z0-9/-]+\.html) -->/g,
    (_, child) => {
      return renderPage(child, [...chain, name]).trimEnd();
    }
  );
  if (/<!-- (include|store|standalone)\b/.test(html)) throw Error('Unresolved include in ' + name);
  return html.replaceAll('@VERSION@', version);
}

function buildUi(dest, { test }) {
  const ui = path.join(dest, 'ui');
  fs.mkdirSync(ui, { recursive: true });
  let page = renderPage('index.html');
  if (test) {
    const anchor = '<script src="/app.js"></script>';
    if (!page.includes(anchor)) throw Error('Missing test entry point');
    page = page.replace(anchor, '<script src="/smoke.js"></script>' + anchor);
    const fixtures = ['smoke', 'writing', 'documents']
      .map((name) => fs.readFileSync('tests/ui/' + name + '.js', 'utf8'))
      .join('\n');
    new vm.Script(fixtures, { filename: 'smoke.js' });
    fs.writeFileSync(path.join(ui, 'smoke.js'), fixtures);
  } else if (fs.existsSync(path.join(ui, 'smoke.js')))
    throw Error('Test script found in production output');
  fs.writeFileSync(path.join(ui, 'index.html'), page);
  for (const [target, sources] of Object.entries(files)) {
    const data = sources.map(load).join('\n');
    if (target.endsWith('.js')) new vm.Script(data, { filename: target });
    fs.writeFileSync(path.join(ui, target), data);
  }
}
module.exports = { buildUi, renderPage };
