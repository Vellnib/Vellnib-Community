'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const path = require('node:path');
const vm = require('node:vm');
const { renderPage } = require('../build/ui.cjs');
const files = require('../build/ui-files.json');

process.chdir(path.join(__dirname, '..'));
const read = (name) => fs.readFileSync(name, 'utf8');
const ui = (name) => read(path.join('src/ui', name));
const version = require('../build/version.cjs');
assert.equal(require('../package.json').version, version);
assert.equal(require('../package.json').license, 'MPL-2.0');
assert.ok(read('LICENSE').startsWith('Mozilla Public License Version 2.0'));
for (const dir of ['src/desktop/updates', 'src/shared/updates', 'packaging/updates']) {
  assert.equal(fs.existsSync(dir), false, 'Unexpected release component: ' + dir);
}
assert.ok(read('packaging/windows/windows.manifest').includes('version="' + version + '.0"'));
assert.ok(read('README.md').includes(version + ' 正式版'));
const used = new Set(['index.html']);

for (const [bundle, sources] of Object.entries(files)) {
  assert.ok(sources.length > 0, 'No sources for ' + bundle);
  for (const source of sources) {
    assert.ok(!used.has(source), 'Duplicate bundle input ' + source);
    used.add(source);
    if (source.endsWith('.js')) new vm.Script(ui(source), { filename: source });
  }
}

{
  const html = renderPage('index.html');
  assert.ok(html.includes('Vellnib ' + version));
  assert.doesNotMatch(html, /预览版|@VERSION@/);
  const ids = [...html.matchAll(/\bid="([^"]+)"/g)].map((m) => m[1]);
  assert.equal(new Set(ids).size, ids.length, 'Duplicate ID in the editor');
  for (const match of html.matchAll(/data-tab="([^"]+)"/g))
    assert.ok(ids.includes(match[1]), 'Missing page ' + match[1]);
  assert.equal(ids.includes('updates'), false);
  assert.equal(html.includes('src="/updates.js"'), false);
  assert.doesNotMatch(html, /软件更新|检查更新|data-update=|updateNotice/);
  assert.ok(!html.includes('smoke.js'));
  assert.ok(!html.includes('<!-- include '));
  // Bundles use classic script tags and share a global scope.
  const scripts = [...html.matchAll(/<script src="\/([^"]+)"/g)].map((m) => m[1]).filter((n) => files[n]);
  const shared = scripts
    .flatMap((n) => files[n])
    .map(ui)
    .join('\n');
  new vm.Script(shared, { filename: 'Community' });
}

function checkPage(name) {
  for (const [, child] of ui(name).matchAll(/<!-- (?:include|store|standalone) ([a-z0-9/-]+\.html) -->/g)) {
    if (used.has(child)) continue;
    used.add(child);
    checkPage(child);
  }
}
checkPage('index.html');
for (const entry of fs.readdirSync('src/ui', { recursive: true, withFileTypes: true })) {
  if (entry.isFile()) {
    const name = path.relative('src/ui', path.join(entry.parentPath, entry.name)).split(path.sep).join('/');
    assert.ok(used.has(name), 'Unreferenced UI file ' + name);
  }
}

for (const doc of ['README.md', 'docs/development.md', 'THIRD_PARTY.md']) {
  for (const [, value] of read(doc).matchAll(/\]\(([^)]+)\)/g)) {
    const dest = value.split('#')[0];
    if (dest && !/^https?:\/\//.test(dest))
      assert.ok(fs.existsSync(path.resolve(path.dirname(doc), dest)), 'Broken link ' + value);
  }
}
console.log('Verified Community, ' + used.size + ' UI inputs and documentation links.');
