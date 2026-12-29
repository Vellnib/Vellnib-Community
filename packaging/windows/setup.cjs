'use strict';
const fs = require('node:fs'),
  path = require('node:path'),
  { execFileSync } = require('node:child_process');
const out = path.resolve(process.env.VELLNIB_OUT || 'bin');
const work = path.join(out, 'checks', 'installer'),
  app = path.join(out, 'checks', 'app');
const makensis = process.env.MAKENSIS || path.join(work, 'nsis', 'makensis.exe');
const files = [],
  dirs = [];
let size = 0;
function collect(dir) {
  for (const item of fs.readdirSync(dir, { withFileTypes: true })) {
    const absolute = path.join(dir, item.name);
    const name = path.relative(app, absolute);
    if (item.isSymbolicLink() || /[$"\r\n]/.test(name)) throw Error('Unexpected path ' + name);
    if (item.isDirectory()) {
      collect(absolute);
      dirs.push(name);
    } else {
      if (
        !/^(ui\\|licenses\\|VellnibCommunity\.exe$|Microsoft\.Web\.WebView2\.(Core|WinForms)\.dll$|WebView2Loader\.dll$)/i.test(
          name
        ) ||
        (/smoke\.js$|\.md$/i.test(name) && !/^ui\\(guide|examples)\.md$/i.test(name))
      )
        throw Error('Unexpected package file ' + name);
      size += fs.statSync(absolute).size;
      if (name !== 'VellnibCommunity.exe') files.push(name);
    }
  }
}
fs.mkdirSync(work, { recursive: true });
for (const file of ['VellnibCommunity.exe', 'ui/index.html', 'WebView2Loader.dll', 'licenses/vditor.txt'])
  fs.accessSync(path.join(app, file));
collect(app);
// The uninstaller removes only files shipped in this build.
const removal = [
  ...files.map((n) => 'Delete "$INSTDIR\\' + n + '"'),
  ...dirs.map((n) => 'RMDir "$INSTDIR\\' + n + '"'),
];
fs.writeFileSync(path.join(work, 'remove-community.nsh'), '\ufeff' + removal.join('\r\n') + '\r\n');
const version = require('../../build/version.cjs');
execFileSync(
  makensis,
  [
    '/V2',
    '/INPUTCHARSET',
    'UTF8',
    '/DVER=' + version,
    '/DOUT=' + out,
    '/DSIZEKB=' + (Math.ceil(size / 1024) + 150),
    path.join(__dirname, 'setup.nsi'),
  ],
  { stdio: 'inherit' }
);
console.log('Installer ready: ' + path.join(out, 'Vellnib-Community-' + version + '-Setup-x64.exe'));
